using System.Data;
using Dapper;
using Maestranza.Compartido.Planes;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class PlanAdminRepositorio : IPlanAdminRepositorio
{
    private readonly IDbSession _session;

    public PlanAdminRepositorio(IDbSession session) =>
        _session = session;

    public async Task<IReadOnlyList<PlanSuscripcionListaDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"",
                trim(p.""Plan"") AS ""Plan"",
                trim(p.""Titulo"") AS ""Titulo"",
                p.""Descripcion"",
                COALESCE(p.""MontoMensualReferencia"", 0)::numeric AS ""MontoMensualReferencia"",
                p.""LimiteUsuariosReferencia"" AS ""LimiteUsuariosReferencia"",
                COALESCE(p.""Orden"", 0)::int AS ""Orden"",
                CASE WHEN COALESCE(p.""bHabilitado"", 1) = 1 THEN 1 ELSE 0 END AS ""Activo""
            FROM public.""PlanSuscripcion"" p
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(p.""Orden"", 0), trim(p.""Titulo"")";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<PlanSuscripcionListaDto>(sql, transaction: _session.Transaction).ConfigureAwait(false);
        return rows.ToList();
    }

    public async Task<PlanSuscripcionListaDto?> ObtenerAsync(long idPlan, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"",
                trim(p.""Plan"") AS ""Plan"",
                trim(p.""Titulo"") AS ""Titulo"",
                p.""Descripcion"",
                COALESCE(p.""MontoMensualReferencia"", 0)::numeric AS ""MontoMensualReferencia"",
                p.""LimiteUsuariosReferencia"" AS ""LimiteUsuariosReferencia"",
                COALESCE(p.""Orden"", 0)::int AS ""Orden"",
                CASE WHEN COALESCE(p.""bHabilitado"", 1) = 1 THEN 1 ELSE 0 END AS ""Activo""
            FROM public.""PlanSuscripcion"" p
            WHERE p.""Id"" = @Id
              AND COALESCE(p.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<PlanSuscripcionListaDto>(
            sql,
            new { Id = idPlan },
            _session.Transaction).ConfigureAwait(false);
    }

    public async Task<PlanSuscripcionListaDto?> ObtenerActivoPorTextoPlanAsync(
        string textoPlan,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(textoPlan))
        {
            return null;
        }

        const string sql = @"
            SELECT
                p.""Id"",
                trim(p.""Plan"") AS ""Plan"",
                trim(p.""Titulo"") AS ""Titulo"",
                p.""Descripcion"",
                COALESCE(p.""MontoMensualReferencia"", 0)::numeric AS ""MontoMensualReferencia"",
                p.""LimiteUsuariosReferencia"" AS ""LimiteUsuariosReferencia"",
                COALESCE(p.""Orden"", 0)::int AS ""Orden"",
                CASE WHEN COALESCE(p.""bHabilitado"", 1) = 1 THEN 1 ELSE 0 END AS ""Activo""
            FROM public.""PlanSuscripcion"" p
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
              AND lower(trim(p.""Plan"")) = lower(trim(@Texto))
            ORDER BY COALESCE(p.""Orden"", 0), p.""Id""
            LIMIT 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<PlanSuscripcionListaDto>(
            new CommandDefinition(
                sql,
                new { Texto = textoPlan.Trim() },
                _session.Transaction,
                cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<long> GuardarAsync(PlanSuscripcionPersistenciaDto fila, CancellationToken cancellationToken = default)
    {
        var cn = _session.Connection;
        var tx = _session.Transaction;

        short hab = fila.Activo ? (short)1 : (short)0;

        if (fila.Id <= 0)
        {
            const string sql = @"
                INSERT INTO public.""PlanSuscripcion"" (
                    ""Plan"",
                    ""Titulo"",
                    ""Descripcion"",
                    ""MontoMensualReferencia"",
                    ""LimiteUsuariosReferencia"",
                    ""Orden"",
                    ""bHabilitado"",
                    ""FechaCreacion"",
                    ""UsuarioCreacion"",
                    ""FechaModificacion"",
                    ""UsuarioModificacion"")
                VALUES (
                    @TextoPlan,
                    @Titulo,
                    @Descripcion,
                    @MontoMensualReferencia,
                    @LimiteUsuariosReferencia,
                    @Orden,
                    @bHabilitado,
                    now(),
                    @UsuarioCreacion,
                    NULL,
                    NULL)
                RETURNING ""Id"";";

            return await cn.QuerySingleAsync<long>(
                    sql,
                    new
                    {
                        TextoPlan = fila.Plan.Trim(),
                        Titulo = fila.Titulo.Trim(),
                        Descripcion = string.IsNullOrWhiteSpace(fila.Descripcion) ? null : fila.Descripcion.Trim(),
                        MontoMensualReferencia = fila.MontoMensualReferencia,
                        LimiteUsuariosReferencia = fila.LimiteUsuariosReferencia,
                        Orden = fila.Orden,
                        bHabilitado = hab,
                        UsuarioCreacion = fila.UsuarioAccion,
                    },
                    tx)
                .ConfigureAwait(false);
        }

        const string sqlUpd = @"
            UPDATE public.""PlanSuscripcion""
            SET
                ""Plan"" = @TextoPlan,
                ""Titulo"" = @Titulo,
                ""Descripcion"" = @Descripcion,
                ""MontoMensualReferencia"" = @MontoMensualReferencia,
                ""LimiteUsuariosReferencia"" = @LimiteUsuariosReferencia,
                ""Orden"" = @Orden,
                ""bHabilitado"" = @bHabilitado,
                ""FechaModificacion"" = now(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND COALESCE(""bHabilitado"", 1) = 1;";

        var rows = await cn.ExecuteAsync(
                sqlUpd,
                new
                {
                    Id = fila.Id,
                    TextoPlan = fila.Plan.Trim(),
                    Titulo = fila.Titulo.Trim(),
                    Descripcion = string.IsNullOrWhiteSpace(fila.Descripcion) ? null : fila.Descripcion.Trim(),
                    MontoMensualReferencia = fila.MontoMensualReferencia,
                    LimiteUsuariosReferencia = fila.LimiteUsuariosReferencia,
                    Orden = fila.Orden,
                    bHabilitado = hab,
                    UsuarioModificacion = fila.UsuarioAccion,
                },
                tx)
            .ConfigureAwait(false);

        return rows > 0 ? fila.Id : 0;
    }

    public async Task<int> ContarUsoSuscripcionPorPlanAsync(long idPlan, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT COUNT(*)::int
            FROM public.""SuscripcionTenant"" st
            WHERE COALESCE(st.""bHabilitado"", 1) = 1
              AND EXISTS (
                  SELECT 1
                  FROM public.""PlanSuscripcion"" ps
                  WHERE ps.""Id"" = @IdPlan
                    AND lower(trim(st.""Plan"")) = lower(trim(ps.""Plan""))
              );";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<int>(sql, new { Id = idPlan }, _session.Transaction).ConfigureAwait(false);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idPlan, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""PlanSuscripcion""
            SET
                ""bHabilitado"" = 0,
                ""FechaModificacion"" = now(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND COALESCE(""bHabilitado"", 1) = 1;";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idPlan, Usuario = usuarioAccion }, _session.Transaction).ConfigureAwait(false);
    }

    public async Task<bool> ExisteOtroPlanHabilitadoAsync(string plan, long excludeId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""PlanSuscripcion"" p
                WHERE COALESCE(p.""bHabilitado"", 1) = 1
                  AND lower(trim(p.""Plan"")) = lower(trim(@TextoPlan))
                  AND (@ExcludeId IS NULL OR p.""Id"" <> @ExcludeId)
            );";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TextoPlan = plan.Trim(), ExcludeId = excludeId <= 0 ? (long?)null : excludeId },
            _session.Transaction).ConfigureAwait(false);
    }
}
