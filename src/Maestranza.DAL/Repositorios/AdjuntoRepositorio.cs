using Dapper;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class AdjuntoRepositorio : IAdjuntoRepositorio
{
    private readonly IDbSession _session;

    public AdjuntoRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<AdjuntoDto>> ListarAsync(long tenantId, string entidadTabla, long entidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                a.""Id"",
                a.""EntidadTabla"",
                a.""EntidadId"",
                a.""TipoAdjunto"",
                a.""Titulo"",
                a.""Descripcion"",
                a.""NombreOriginal"",
                a.""NombreAlmacenado"",
                a.""Extension"",
                a.""MimeType"",
                a.""TamanoBytes"",
                a.""HashSha256"",
                a.""RutaAlmacenamiento"",
                a.""ProveedorAlmacenamiento"",
                a.""Version"",
                (a.""bEsPrincipal"" = 1) AS ""bEsPrincipal"",
                a.""Visibilidad"",
                a.""SubidoPorId"",
                u.""NombreCompleto"" AS ""SubidoPor"",
                a.""FechaCreacion""
            FROM public.""Adjunto"" a
            LEFT JOIN public.""Usuario"" u ON u.""Id"" = a.""SubidoPorId""
            WHERE a.""TenantId"" = @TenantId
              AND a.""EntidadTabla"" = @EntidadTabla
              AND a.""EntidadId"" = @EntidadId
              AND COALESCE(a.""bHabilitado"", 1) = 1
              AND COALESCE(a.""bEsUltimaVersion"", 1) = 1
            ORDER BY a.""FechaCreacion"" DESC, a.""Id"" DESC";

        var rows = await _session.Connection.QueryAsync<AdjuntoDto>(
            sql,
            new { TenantId = tenantId, EntidadTabla = entidadTabla, EntidadId = entidadId },
            _session.Transaction);
        return rows.ToList();
    }

    public Task<AdjuntoDto?> ObtenerAsync(long tenantId, long adjuntoId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                a.""Id"",
                a.""EntidadTabla"",
                a.""EntidadId"",
                a.""TipoAdjunto"",
                a.""Titulo"",
                a.""Descripcion"",
                a.""NombreOriginal"",
                a.""NombreAlmacenado"",
                a.""Extension"",
                a.""MimeType"",
                a.""TamanoBytes"",
                a.""HashSha256"",
                a.""RutaAlmacenamiento"",
                a.""ProveedorAlmacenamiento"",
                a.""Version"",
                (a.""bEsPrincipal"" = 1) AS ""bEsPrincipal"",
                a.""Visibilidad"",
                a.""SubidoPorId"",
                u.""NombreCompleto"" AS ""SubidoPor"",
                a.""FechaCreacion""
            FROM public.""Adjunto"" a
            LEFT JOIN public.""Usuario"" u ON u.""Id"" = a.""SubidoPorId""
            WHERE a.""TenantId"" = @TenantId
              AND a.""Id"" = @AdjuntoId
              AND COALESCE(a.""bHabilitado"", 1) = 1";

        return _session.Connection.QueryFirstOrDefaultAsync<AdjuntoDto>(
            sql,
            new { TenantId = tenantId, AdjuntoId = adjuntoId },
            _session.Transaction);
    }

    public Task<long> InsertarAsync(AdjuntoCrearParametros p, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Adjunto"" (
                ""TenantId"",
                ""EntidadTabla"",
                ""EntidadId"",
                ""TipoAdjunto"",
                ""Titulo"",
                ""Descripcion"",
                ""NombreOriginal"",
                ""NombreAlmacenado"",
                ""Extension"",
                ""MimeType"",
                ""TamanoBytes"",
                ""HashSha256"",
                ""RutaAlmacenamiento"",
                ""ProveedorAlmacenamiento"",
                ""Version"",
                ""bEsUltimaVersion"",
                ""bEsPrincipal"",
                ""Visibilidad"",
                ""SubidoPorId"",
                ""bHabilitado"",
                ""FechaCreacion"",
                ""UsuarioCreacion""
            )
            VALUES (
                @TenantId,
                @EntidadTabla,
                @EntidadId,
                @TipoAdjunto,
                @Titulo,
                @Descripcion,
                @NombreOriginal,
                @NombreAlmacenado,
                @Extension,
                @MimeType,
                @TamanoBytes,
                @HashSha256,
                @RutaAlmacenamiento,
                @ProveedorAlmacenamiento,
                1,
                1,
                @bEsPrincipal,
                @Visibilidad,
                @UsuarioAccion,
                1,
                now(),
                @UsuarioAccion
            )
            RETURNING ""Id"";";

        return _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                p.TenantId,
                p.EntidadTabla,
                p.EntidadId,
                p.TipoAdjunto,
                p.Titulo,
                p.Descripcion,
                p.NombreOriginal,
                p.NombreAlmacenado,
                p.Extension,
                p.MimeType,
                p.TamanoBytes,
                p.HashSha256,
                p.RutaAlmacenamiento,
                p.ProveedorAlmacenamiento,
                bEsPrincipal = p.bEsPrincipal ? 1 : 0,
                p.Visibilidad,
                p.UsuarioAccion
            },
            _session.Transaction);
    }

    public Task EliminarLogicoAsync(long tenantId, long adjuntoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Adjunto""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = now(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @AdjuntoId
              AND COALESCE(""bHabilitado"", 1) = 1";

        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, AdjuntoId = adjuntoId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }
}
