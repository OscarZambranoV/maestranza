using System.Security.Cryptography;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public interface IAdjuntoServicio
{
    Task<IReadOnlyList<AdjuntoDto>> ListarOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdjuntoDto>> ListarExpedienteAsync(long tenantId, long expedienteComercialId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> SubirOportunidadAsync(AdjuntoOportunidadSubirParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> SubirExpedienteAsync(AdjuntoExpedienteSubirParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarOportunidadAsync(long tenantId, long adjuntoId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<AdjuntoDto>> ObtenerParaDescargaAsync(long tenantId, long adjuntoId, CancellationToken cancellationToken = default);
}

public sealed class AdjuntoOportunidadSubirParametros
{
    public long TenantId { get; init; }
    public long OportunidadId { get; init; }
    public long UsuarioAccion { get; init; }
    public Stream Archivo { get; init; } = Stream.Null;
    public string NombreOriginal { get; init; } = string.Empty;
    public string? MimeType { get; init; }
    public long TamanoBytes { get; init; }
    public string StorageRootPath { get; init; } = string.Empty;
    public string TipoAdjunto { get; init; } = "Documento";
    public string? Titulo { get; init; }
    public string? Descripcion { get; init; }
    public string Visibilidad { get; init; } = "Interno";
    public bool bEsPrincipal { get; init; }
}

public sealed class AdjuntoExpedienteSubirParametros
{
    public long TenantId { get; init; }
    public long ExpedienteComercialId { get; init; }
    public long UsuarioAccion { get; init; }
    public Stream Archivo { get; init; } = Stream.Null;
    public string NombreOriginal { get; init; } = string.Empty;
    public string? MimeType { get; init; }
    public long TamanoBytes { get; init; }
    public string StorageRootPath { get; init; } = string.Empty;
    public string TipoAdjunto { get; init; } = "Documento";
    public string? Titulo { get; init; }
    public string? Descripcion { get; init; }
    public string Visibilidad { get; init; } = "Interno";
    public bool bEsPrincipal { get; init; }
}

public sealed class AdjuntoServicio : IAdjuntoServicio
{
    private static readonly HashSet<string> TiposPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "Plano", "Foto", "Documento", "Factura", "GuiaDespacho", "Certificado", "Acta", "DTE", "Otro"
    };

    private static readonly HashSet<string> VisibilidadesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "Interno", "Proyecto", "Cliente"
    };

    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".webp", ".dwg", ".dxf", ".doc", ".docx", ".xls", ".xlsx", ".csv", ".txt"
    };

    private const long MaxTamanoBytes = 25L * 1024L * 1024L;

    private readonly IAdjuntoRepositorio _adjuntos;
    private readonly IProyectoFlujoRepositorio _proyectos;

    public AdjuntoServicio(IAdjuntoRepositorio adjuntos, IProyectoFlujoRepositorio proyectos)
    {
        _adjuntos = adjuntos;
        _proyectos = proyectos;
    }

    public async Task<IReadOnlyList<AdjuntoDto>> ListarOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default)
    {
        if (oportunidadId <= 0 || !await _proyectos.ExisteOportunidadAsync(tenantId, oportunidadId, cancellationToken))
        {
            return Array.Empty<AdjuntoDto>();
        }

        return await _adjuntos.ListarAsync(tenantId, "Oportunidad", oportunidadId, cancellationToken);
    }

    public async Task<IReadOnlyList<AdjuntoDto>> ListarExpedienteAsync(long tenantId, long expedienteComercialId, CancellationToken cancellationToken = default)
    {
        if (expedienteComercialId <= 0 || !await _proyectos.ExisteExpedienteComercialAsync(tenantId, expedienteComercialId, cancellationToken))
        {
            return Array.Empty<AdjuntoDto>();
        }

        var propios = await _adjuntos.ListarAsync(tenantId, "ExpedienteComercial", expedienteComercialId, cancellationToken);
        var flujo = await _proyectos.ObtenerFlujoAsync(tenantId, $"EXP-{expedienteComercialId}", cancellationToken);
        if (flujo?.OportunidadId is not long oportunidadId)
        {
            return propios;
        }

        var legacy = await _adjuntos.ListarAsync(tenantId, "Oportunidad", oportunidadId, cancellationToken);
        return propios.Concat(legacy).OrderByDescending(x => x.FechaCreacion).ToList();
    }

    public async Task<ResultadoServicio<long>> SubirOportunidadAsync(AdjuntoOportunidadSubirParametros p, CancellationToken cancellationToken = default)
    {
        if (p.OportunidadId <= 0 || !await _proyectos.ExisteOportunidadAsync(p.TenantId, p.OportunidadId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("La oportunidad no existe o no pertenece a la empresa actual.");
        }

        if (p.Archivo == Stream.Null || !p.Archivo.CanRead || p.TamanoBytes <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un archivo valido.");
        }

        if (p.TamanoBytes > MaxTamanoBytes)
        {
            return ResultadoServicio<long>.Fail("El archivo supera el maximo permitido de 25 MB.");
        }

        var extension = Path.GetExtension(p.NombreOriginal)?.ToLowerInvariant() ?? string.Empty;
        if (!ExtensionesPermitidas.Contains(extension))
        {
            return ResultadoServicio<long>.Fail("Extension de archivo no permitida para adjuntos de oportunidad.");
        }

        var tipoAdjunto = NormalizarOpcion(p.TipoAdjunto, TiposPermitidos, "Documento");
        var visibilidad = NormalizarOpcion(p.Visibilidad, VisibilidadesPermitidas, "Interno");
        var storageRoot = Path.GetFullPath(p.StorageRootPath);
        var relativeDir = Path.Combine("App_Data", "Adjuntos", "Oportunidad", p.TenantId.ToString(), p.OportunidadId.ToString());
        var targetDir = Path.GetFullPath(Path.Combine(storageRoot, relativeDir));

        if (!targetDir.StartsWith(storageRoot, StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoServicio<long>.Fail("Ruta de almacenamiento no valida.");
        }

        Directory.CreateDirectory(targetDir);

        var nombreAlmacenado = $"{Guid.NewGuid():N}{extension}";
        var targetPath = Path.Combine(targetDir, nombreAlmacenado);
        string hash;

        await using (var output = File.Create(targetPath))
        {
            using var sha = SHA256.Create();
            await using var crypto = new CryptoStream(output, sha, CryptoStreamMode.Write);
            await p.Archivo.CopyToAsync(crypto, cancellationToken);
            await crypto.FlushAsync(cancellationToken);
            crypto.FlushFinalBlock();
            hash = Convert.ToHexString(sha.Hash ?? Array.Empty<byte>()).ToLowerInvariant();
        }

        var relativePath = Path.Combine(relativeDir, nombreAlmacenado).Replace('\\', '/');
        var id = await _adjuntos.InsertarAsync(new AdjuntoCrearParametros
        {
            TenantId = p.TenantId,
            EntidadTabla = "Oportunidad",
            EntidadId = p.OportunidadId,
            TipoAdjunto = tipoAdjunto,
            Titulo = LimpiarTexto(p.Titulo, 220),
            Descripcion = LimpiarTexto(p.Descripcion, 2000),
            NombreOriginal = Path.GetFileName(p.NombreOriginal),
            NombreAlmacenado = nombreAlmacenado,
            Extension = extension.TrimStart('.'),
            MimeType = LimpiarTexto(p.MimeType, 120),
            TamanoBytes = p.TamanoBytes,
            HashSha256 = hash,
            RutaAlmacenamiento = relativePath,
            ProveedorAlmacenamiento = "Local",
            bEsPrincipal = p.bEsPrincipal,
            Visibilidad = visibilidad,
            UsuarioAccion = p.UsuarioAccion
        }, cancellationToken);

        return ResultadoServicio<long>.Ok(id);
    }

    public async Task<ResultadoServicio<long>> SubirExpedienteAsync(AdjuntoExpedienteSubirParametros p, CancellationToken cancellationToken = default)
    {
        if (p.ExpedienteComercialId <= 0 || !await _proyectos.ExisteExpedienteComercialAsync(p.TenantId, p.ExpedienteComercialId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El expediente comercial no existe o no pertenece a la empresa actual.");
        }

        if (p.Archivo == Stream.Null || !p.Archivo.CanRead || p.TamanoBytes <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un archivo valido.");
        }

        if (p.TamanoBytes > MaxTamanoBytes)
        {
            return ResultadoServicio<long>.Fail("El archivo supera el maximo permitido de 25 MB.");
        }

        var extension = Path.GetExtension(p.NombreOriginal)?.ToLowerInvariant() ?? string.Empty;
        if (!ExtensionesPermitidas.Contains(extension))
        {
            return ResultadoServicio<long>.Fail("Extension de archivo no permitida para adjuntos de expediente.");
        }

        var tipoAdjunto = NormalizarOpcion(p.TipoAdjunto, TiposPermitidos, "Documento");
        var visibilidad = NormalizarOpcion(p.Visibilidad, VisibilidadesPermitidas, "Interno");
        var storageRoot = Path.GetFullPath(p.StorageRootPath);
        var relativeDir = Path.Combine("App_Data", "Adjuntos", "ExpedienteComercial", p.TenantId.ToString(), p.ExpedienteComercialId.ToString());
        var targetDir = Path.GetFullPath(Path.Combine(storageRoot, relativeDir));

        if (!targetDir.StartsWith(storageRoot, StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoServicio<long>.Fail("Ruta de almacenamiento no valida.");
        }

        Directory.CreateDirectory(targetDir);

        var nombreAlmacenado = $"{Guid.NewGuid():N}{extension}";
        var targetPath = Path.Combine(targetDir, nombreAlmacenado);
        string hash;

        await using (var output = File.Create(targetPath))
        {
            using var sha = SHA256.Create();
            await using var crypto = new CryptoStream(output, sha, CryptoStreamMode.Write);
            await p.Archivo.CopyToAsync(crypto, cancellationToken);
            await crypto.FlushAsync(cancellationToken);
            crypto.FlushFinalBlock();
            hash = Convert.ToHexString(sha.Hash ?? Array.Empty<byte>()).ToLowerInvariant();
        }

        var relativePath = Path.Combine(relativeDir, nombreAlmacenado).Replace('\\', '/');
        var id = await _adjuntos.InsertarAsync(new AdjuntoCrearParametros
        {
            TenantId = p.TenantId,
            EntidadTabla = "ExpedienteComercial",
            EntidadId = p.ExpedienteComercialId,
            TipoAdjunto = tipoAdjunto,
            Titulo = LimpiarTexto(p.Titulo, 220),
            Descripcion = LimpiarTexto(p.Descripcion, 2000),
            NombreOriginal = Path.GetFileName(p.NombreOriginal),
            NombreAlmacenado = nombreAlmacenado,
            Extension = extension.TrimStart('.'),
            MimeType = LimpiarTexto(p.MimeType, 120),
            TamanoBytes = p.TamanoBytes,
            HashSha256 = hash,
            RutaAlmacenamiento = relativePath,
            ProveedorAlmacenamiento = "Local",
            bEsPrincipal = p.bEsPrincipal,
            Visibilidad = visibilidad,
            UsuarioAccion = p.UsuarioAccion
        }, cancellationToken);

        return ResultadoServicio<long>.Ok(id);
    }

    public async Task<ResultadoServicio<bool>> EliminarOportunidadAsync(long tenantId, long adjuntoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var adjunto = await _adjuntos.ObtenerAsync(tenantId, adjuntoId, cancellationToken);
        if (adjunto is null || (!string.Equals(adjunto.EntidadTabla, "Oportunidad", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(adjunto.EntidadTabla, "ExpedienteComercial", StringComparison.OrdinalIgnoreCase)))
        {
            return ResultadoServicio<bool>.Fail("El adjunto no existe o no pertenece a este flujo.");
        }

        await _adjuntos.EliminarLogicoAsync(tenantId, adjuntoId, usuarioAccion, cancellationToken);
        return ResultadoServicio<bool>.Ok(true);
    }

    public async Task<ResultadoServicio<AdjuntoDto>> ObtenerParaDescargaAsync(long tenantId, long adjuntoId, CancellationToken cancellationToken = default)
    {
        var adjunto = await _adjuntos.ObtenerAsync(tenantId, adjuntoId, cancellationToken);
        if (adjunto is null || (!string.Equals(adjunto.EntidadTabla, "Oportunidad", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(adjunto.EntidadTabla, "ExpedienteComercial", StringComparison.OrdinalIgnoreCase)))
        {
            return ResultadoServicio<AdjuntoDto>.Fail("El adjunto no existe o no pertenece a este flujo.");
        }

        return ResultadoServicio<AdjuntoDto>.Ok(adjunto);
    }

    private static string NormalizarOpcion(string? valor, HashSet<string> permitidos, string fallback)
    {
        var limpio = (valor ?? string.Empty).Trim();
        return permitidos.Contains(limpio) ? limpio : fallback;
    }

    private static string? LimpiarTexto(string? valor, int max)
    {
        var limpio = (valor ?? string.Empty).Trim();
        if (limpio.Length == 0)
        {
            return null;
        }

        return limpio.Length <= max ? limpio : limpio[..max];
    }
}
