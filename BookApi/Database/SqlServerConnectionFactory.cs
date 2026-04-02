using Microsoft.Data.SqlClient;

namespace BookApi.Database;

public sealed class SqlServerConnectionFactory
{
    private readonly IReadOnlyList<string> _databaseConnectionStrings;
    private readonly IReadOnlyList<string> _masterConnectionStrings;

    public SqlServerConnectionFactory(IConfiguration configuration)
    {
        var databaseName = configuration["SqlServer:DatabaseName"] ?? "BookStoreDb";
        var serverCandidates = configuration.GetSection("SqlServer:ServerCandidates").Get<string[]>()
            ?? Array.Empty<string>();

        var connectionStrings = new List<string>();
        var primaryConnectionString = configuration.GetConnectionString("BookDb");
        if (!string.IsNullOrWhiteSpace(primaryConnectionString))
        {
            connectionStrings.Add(primaryConnectionString);
        }

        foreach (var serverName in serverCandidates.Where(server => !string.IsNullOrWhiteSpace(server)))
        {
            connectionStrings.Add(BuildConnectionString(serverName, databaseName));
        }

        _databaseConnectionStrings = connectionStrings
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (_databaseConnectionStrings.Count == 0)
        {
            throw new InvalidOperationException("Khong tim thay cau hinh ket noi SQL Server cho BookApi.");
        }

        _masterConnectionStrings = _databaseConnectionStrings
            .Select(ToMasterConnectionString)
            .ToArray();
    }

    public async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        return await OpenFromCandidatesAsync(_databaseConnectionStrings, cancellationToken);
    }

    public async Task<SqlConnection> OpenMasterConnectionAsync(CancellationToken cancellationToken = default)
    {
        return await OpenFromCandidatesAsync(_masterConnectionStrings, cancellationToken);
    }

    private static string BuildConnectionString(string serverName, string databaseName)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = serverName,
            InitialCatalog = databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            Encrypt = false,
            MultipleActiveResultSets = true,
            ConnectTimeout = 5
        };

        return builder.ConnectionString;
    }

    private static string ToMasterConnectionString(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };

        return builder.ConnectionString;
    }

    private static async Task<SqlConnection> OpenFromCandidatesAsync(IEnumerable<string> candidates, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        foreach (var connectionString in candidates)
        {
            var connection = new SqlConnection(connectionString);
            try
            {
                await connection.OpenAsync(cancellationToken);
                return connection;
            }
            catch (Exception exception)
            {
                errors.Add($"{Describe(connectionString)} => {exception.Message}");
                await connection.DisposeAsync();
            }
        }

        throw new InvalidOperationException(
            "Khong the ket noi SQL Server. Hay mo SQL Server va thu mot trong cac server name sau trong SSMS: DESKTOP-73NRIRM hoac DESKTOP-73NRIRM\\SQLEXPRESS. Chi tiet: "
            + string.Join(" | ", errors));
    }

    private static string Describe(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return $"Server={builder.DataSource};Database={builder.InitialCatalog}";
    }
}
