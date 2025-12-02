namespace Core.Infrastructure.Data;

public sealed class SqlOptions
{
    public const string SectionName = "Sql";
    public string ConnectionString { get; set; } = string.Empty;
}
