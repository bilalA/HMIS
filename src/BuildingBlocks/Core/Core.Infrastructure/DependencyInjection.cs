using Core.Infrastructure.Authorization;
using Core.Infrastructure.Data;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCoreInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SqlOptions>(configuration.GetSection(SqlOptions.SectionName));
        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<IAuthorizationHandler, HierarchyAuthorizationHandler>();

        ConfigureTypeHandlers();

        return services;
    }

    private static bool _typeHandlersConfigured;

    private static void ConfigureTypeHandlers()
    {
        if (_typeHandlersConfigured)
        {
            return;
        }

        SqlMapper.AddTypeHandler(new DateTimeHandler());
        SqlMapper.AddTypeHandler(new GuidHandler());
        _typeHandlersConfigured = true;
    }

    private sealed class DateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        public override DateTime Parse(object value) => Convert.ToDateTime(value);
        public override void SetValue(System.Data.IDbDataParameter parameter, DateTime value) => parameter.Value = value;
    }

    private sealed class GuidHandler : SqlMapper.TypeHandler<Guid>
    {
        public override Guid Parse(object value) => (Guid)value;
        public override void SetValue(System.Data.IDbDataParameter parameter, Guid value) => parameter.Value = value;
    }
}
