using System.Text;
using BCryptNet = BCrypt.Net.BCrypt;
using Core.Contracts.Identity;
using Core.Contracts.Security;
using Core.Infrastructure;
using Core.Infrastructure.Authorization;
using IdentityService.Features.Auth;
using IdentityService.Features.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCoreInfrastructure(builder.Configuration);
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
});

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
    options.AddPolicy("Hierarchy:Facility", policy =>
        policy.Requirements.Add(new HierarchyRequirement("Facility")));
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

var identityGroup = app.MapGroup("/api/identity");
identityGroup.MapPost("/tokens", async (LoginRequest request, IUserRepository userRepository, IJwtTokenService tokenService, CancellationToken cancellationToken) =>
{
    var normalizedEmail = EmailNormalizer.Normalize(request.Email);
    var user = await userRepository.FindByEmailAsync(normalizedEmail, cancellationToken);
    if (user is null || !user.IsActive)
    {
        return Results.Unauthorized();
    }

    if (!BCryptNet.Verify(request.Password, user.PasswordHash))
    {
        return Results.Unauthorized();
    }

    var assignments = await userRepository.GetAssignmentsAsync(user.UserId, cancellationToken);
    var scope = HierarchyScopeFactory.FromAssignment(user.OrganizationId, assignments
        .OrderByDescending(a => a.IsPrimary)
        .ThenBy(a => a.ScopeLevel)
        .FirstOrDefault());

    var token = tokenService.CreateToken(user, scope, assignments.Select(a => a.RoleName));
    return Results.Ok(token);
}).AllowAnonymous();

identityGroup.MapPost("/users", async (CreateUserRequest request, IUserRepository userRepository, CancellationToken cancellationToken) =>
{
    var user = new UserRecord
    {
        UserId = Guid.NewGuid(),
        OrganizationId = request.OrganizationId,
        DisplayName = request.DisplayName,
        Email = request.Email,
        NormalizedEmail = EmailNormalizer.Normalize(request.Email),
        PasswordHash = BCryptNet.HashPassword(request.Password),
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };

    var userId = await userRepository.CreateUserAsync(user, cancellationToken);

    var assignment = new UserAssignmentRecord
    {
        AssignmentId = Guid.NewGuid(),
        UserId = userId,
        RoleId = request.RoleId,
        RoleName = string.Empty,
        ScopeLevel = request.ScopeLevel,
        ScopeId = request.ScopeId,
        IsPrimary = request.IsPrimaryAssignment
    };

    await userRepository.CreateAssignmentAsync(assignment, cancellationToken);

    return Results.Created($"/api/identity/users/{userId}", new { userId });
}).RequireAuthorization(policy => policy.RequireRole("SystemAdmin"));

app.Run();
