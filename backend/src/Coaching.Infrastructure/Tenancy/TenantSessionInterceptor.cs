using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Coaching.Infrastructure.Tenancy;

/// <summary>
/// Layer 2 (database): har baar DB connection khulne par Postgres ko batata hai ki ye kis coaching ki request hai.
/// RLS policies inhi settings ko padhti hain:
///   app.tenant_id  = current coaching ka id ('' agar koi nahi)
///   app.bypass_rls = 'on' sirf System mode me
///
/// Har open par dono values set hoti hain, isliye pool se aaye purane connection ki koi value
/// agli request me "leak" nahi ho sakti.
/// </summary>
public sealed class TenantSessionInterceptor(ITenantContext tenantContext) : DbConnectionInterceptor
{
    private const string Sql =
        "SELECT set_config('app.tenant_id', @tenant_id, false), set_config('app.bypass_rls', @bypass_rls, false)";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateCommand(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = Sql;
        AddParameter(command, "tenant_id", tenantContext.Tenant?.Id.ToString() ?? "");
        AddParameter(command, "bypass_rls", tenantContext.IsSystem ? "on" : "off");
        return command;
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
