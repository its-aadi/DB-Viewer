namespace DatabaseViewer.Services;

/// <summary>
/// Factory for creating database providers based on database type
/// </summary>
public static class DatabaseProviderFactory
{
    /// <summary>
    /// Creates a database provider for the specified database type
    /// </summary>
    public static IDatabaseProvider CreateProvider(DatabaseType databaseType)
    {
        return databaseType switch
        {
            DatabaseType.SqlServer => new Providers.SqlServerProvider(),
            DatabaseType.PostgreSQL => new Providers.PostgreSQLProvider(),
            _ => throw new NotSupportedException($"Database type {databaseType} is not supported")
        };
    }
}

