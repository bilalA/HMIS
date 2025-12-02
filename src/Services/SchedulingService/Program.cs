using System.Security.Claims;
using System.Text;
using Core.Contracts.Scheduling;
using Core.Contracts.Security;
using Core.Infrastructure;
using Core.Infrastructure.Authorization;
using SchedulingService.Features.Appointments;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCoreInfrastructure(builder.Configuration);
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
});

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Hierarchy:Department", policy =>
        policy.Requirements.Add(new HierarchyRequirement("Department")));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

var schedulingGroup = app.MapGroup("/api/scheduling").RequireAuthorization("Hierarchy:Department");

schedulingGroup.MapGet("/availability", async (Guid providerId, Guid departmentId, DateTime fromUtc, DateTime toUtc, ClaimsPrincipal user, IAppointmentRepository repository, CancellationToken cancellationToken) =>
{
    if (!IsWithinScope(user, organizationId: null, departmentId: departmentId))
    {
        return Results.Forbid();
    }

    var slots = await repository.GetAvailabilityAsync(providerId, fromUtc, toUtc, cancellationToken);
    return Results.Ok(slots);
});

schedulingGroup.MapPost("/appointments", async (CreateAppointmentRequest request, ClaimsPrincipal user, IAppointmentRepository repository, CancellationToken cancellationToken) =>
{
    if (!IsWithinScope(user, request.OrganizationId, request.FacilityId, request.DepartmentId))
    {
        return Results.Forbid();
    }

    var userId = GetUserId(user);
    var appointmentId = await repository.CreateAsync(request, userId, cancellationToken);
    return Results.Created($"/api/scheduling/appointments/{appointmentId}", new { appointmentId });
});

schedulingGroup.MapGet("/appointments/upcoming", async (Guid departmentId, DateTime fromUtc, DateTime toUtc, ClaimsPrincipal user, IAppointmentRepository repository, CancellationToken cancellationToken) =>
{
    if (!IsWithinScope(user, organizationId: null, departmentId: departmentId))
    {
        return Results.Forbid();
    }

    var appointments = await repository.GetUpcomingAsync(departmentId, fromUtc, toUtc, cancellationToken);
    return Results.Ok(appointments);
});

app.Run();

static bool IsWithinScope(ClaimsPrincipal user, Guid? organizationId = null, Guid? facilityId = null, Guid? departmentId = null, Guid? unitId = null)
{
    var orgClaim = user.FindFirst(HierarchyClaimTypes.OrganizationId)?.Value;
    if (organizationId.HasValue && (!Guid.TryParse(orgClaim, out var orgId) || orgId != organizationId))
    {
        return false;
    }

    var scopeLevel = user.FindFirst(HierarchyClaimTypes.ScopeLevel)?.Value;
    return scopeLevel switch
    {
        "Organization" => true,
        "Facility" => MatchesClaim(user, HierarchyClaimTypes.FacilityId, facilityId),
        "Department" => MatchesClaim(user, HierarchyClaimTypes.DepartmentId, departmentId),
        "Unit" => MatchesClaim(user, HierarchyClaimTypes.UnitId, unitId),
        _ => false
    };
}

static bool MatchesClaim(ClaimsPrincipal user, string claimType, Guid? expected)
{
    if (!expected.HasValue)
    {
        return true;
    }

    var claimValue = user.FindFirst(claimType)?.Value;
    return Guid.TryParse(claimValue, out var claimGuid) && claimGuid == expected;
}

static Guid GetUserId(ClaimsPrincipal user)
{
    var sub = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("sub")?.Value;
    return sub is not null && Guid.TryParse(sub, out var id) ? id : Guid.Empty;
}
