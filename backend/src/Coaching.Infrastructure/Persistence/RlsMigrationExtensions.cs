using Microsoft.EntityFrameworkCore.Migrations;

namespace Coaching.Infrastructure.Persistence;

/// <summary>
/// Har nayi tenant table ke migration me:  migrationBuilder.EnableTenantRls("table_name");
///
/// Policy: row tabhi dikhegi/likhi jayegi jab
///   - app.bypass_rls = 'on' ho (System mode), YA
///   - row ka tenant_id == app.tenant_id
/// Setting na ho to current_setting(..., true) NULL deta hai -> koi row nahi (fail closed).
///
/// FORCE: table ka owner (coaching_app) bhi policy ke under rahe. Iske bina owner par RLS lagu nahi hoti.
///
/// Dhyan do: purane migrations bhi isi helper ko call karte hain. Policy badalni ho to is helper ko
/// mat badlo - naya migration banao jo policy DROP karke nayi CREATE kare.
/// </summary>
public static class RlsMigrationExtensions
{
    private const string Predicate =
        "current_setting('app.bypass_rls', true) = 'on' " +
        "OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::uuid";

    public static void EnableTenantRls(this MigrationBuilder migrationBuilder, string table) =>
        migrationBuilder.Sql($"""
            ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
            ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
            CREATE POLICY tenant_isolation ON {table}
                USING ({Predicate})
                WITH CHECK ({Predicate});
            """);

    public static void DisableTenantRls(this MigrationBuilder migrationBuilder, string table) =>
        migrationBuilder.Sql($"""
            DROP POLICY IF EXISTS tenant_isolation ON {table};
            ALTER TABLE {table} NO FORCE ROW LEVEL SECURITY;
            ALTER TABLE {table} DISABLE ROW LEVEL SECURITY;
            """);
}
