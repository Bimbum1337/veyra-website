using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Infrastructure.Data;

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _accountCs;
    private readonly string _portalCs;
    private readonly string _shardCs;
    private readonly string _shardLogCs;
    private readonly string _vanguardCs;
    private readonly string _eventsCs;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _accountCs = RequireCs(configuration, "AccountDb");
        _portalCs = RequireCs(configuration, "PortalDb");
        _shardCs = RequireCs(configuration, "ShardDb");
        _shardLogCs = configuration.GetConnectionString("ShardLogDb") ?? _shardCs;
        _vanguardCs = RequireCs(configuration, "VanguardDb");
        _eventsCs = configuration.GetConnectionString("EventsDb") ?? _vanguardCs;
    }

    public IDbConnection CreateAccountConnection() => new SqlConnection(_accountCs);
    public IDbConnection CreatePortalConnection() => new SqlConnection(_portalCs);
    public IDbConnection CreateShardConnection() => new SqlConnection(_shardCs);
    public IDbConnection CreateShardLogConnection() => new SqlConnection(_shardLogCs);
    public IDbConnection CreateVanguardConnection() => new SqlConnection(_vanguardCs);
    public IDbConnection CreateEventsConnection() => new SqlConnection(_eventsCs);

    private static string RequireCs(IConfiguration configuration, string name) =>
        configuration.GetConnectionString(name)
        ?? throw new InvalidOperationException($"Missing connection string '{name}'.");
}
