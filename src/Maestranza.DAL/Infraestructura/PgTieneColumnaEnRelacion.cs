using System.Data;
using Dapper;

namespace Maestranza.DAL.Infraestructura;

/// <summary>Comprobaciones DDL ligeras (ramificar SQL cuando el esquema aún no migró).</summary>
public static class PgTieneColumnaEnRelacion
{
    public static async Task<bool> RelacionTieneColumnaAsync(
        IDbConnection cn,
        IDbTransaction? tr,
        string nombreRelacion,
        string nombreColumna,
        CancellationToken cancellationToken = default)
    {
        const string sqlCheck = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_attribute a
             INNER JOIN pg_catalog.pg_class c ON c.oid = a.attrelid AND c.relkind = 'r'
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = @Rel
               AND a.attname = @Col
               AND NOT a.attisdropped";

        var n = await cn.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sqlCheck,
                new { Rel = nombreRelacion, Col = nombreColumna },
                tr,
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return n >= 1;
    }
}
