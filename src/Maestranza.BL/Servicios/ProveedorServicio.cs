using System.Net.Mail;
using System.Text.RegularExpressions;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IProveedorServicio
{
    Task<IReadOnlyList<ProveedorListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ProveedorDetalleDto?> ObtenerAsync(long idProveedor, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(ProveedorGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idProveedor, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class ProveedorGuardarParametros
{
    public long IdProveedor { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public long? GiroId { get; init; }
    public string? Giro { get; init; }
    public string TipoProveedor { get; init; } = "Materiales";
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string? SitioWeb { get; init; }
    public string? Direccion { get; init; }
    public string? Contacto { get; init; }
    public string? Notas { get; init; }
}

public sealed class ProveedorServicio : IProveedorServicio
{
    private static readonly Regex RutCharsRegex = new("[^0-9Kk]", RegexOptions.Compiled);
    private static readonly Regex RutNormalizadoRegex = new(@"^(\d{1,8})-([\dK])$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex ContactoSeparadoresRegex = new(@"[\s+\-()]", RegexOptions.Compiled);

    private static readonly string[] TiposProveedorValidos =
        ["Materiales", "Subcontrato", "Servicios", "Mixto"];

    private readonly IProveedorRepositorio _repository;
    private readonly IGiroRepositorio _giroRepository;
    private readonly IDbSession _session;

    public ProveedorServicio(IProveedorRepositorio repository, IGiroRepositorio giroRepository, IDbSession session)
    {
        _repository = repository;
        _giroRepository = giroRepository;
        _session = session;
    }

    public Task<IReadOnlyList<ProveedorListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public async Task<ProveedorDetalleDto?> ObtenerAsync(long idProveedor, long tenantId, CancellationToken cancellationToken = default)
    {
        var raw = await _repository.ObtenerPorTenantAsync(idProveedor, tenantId, cancellationToken);
        if (raw is null)
        {
            return null;
        }

        var parte = ProveedorNotas.Dividir(raw.Notas);
        return new ProveedorDetalleDto
        {
            IdProveedor = raw.IdProveedor,
            Rut = raw.Rut,
            RazonSocial = raw.RazonSocial,
            NombreFantasia = raw.NombreFantasia,
            GiroId = raw.GiroId,
            Giro = raw.Giro,
            TipoProveedor = raw.TipoProveedor,
            Telefono = raw.Telefono,
            Email = raw.Email,
            SitioWeb = raw.SitioWeb,
            Direccion = parte.Direccion,
            Contacto = parte.Contacto,
            Notas = parte.NotasLibres
        };
    }

    public async Task<ResultadoServicio<long>> GuardarAsync(ProveedorGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var rutNorm = NormalizarRut(p.Rut);
        if (string.IsNullOrWhiteSpace(rutNorm))
        {
            return ResultadoServicio<long>.Fail("El RUT es obligatorio.");
        }

        if (!EsRutNormalizadoValido(rutNorm))
        {
            return ResultadoServicio<long>.Fail("El RUT es invalido. Verifique formato y digito verificador.");
        }

        var m = RutNormalizadoRegex.Match(rutNorm);
        if (!m.Success)
        {
            return ResultadoServicio<long>.Fail("El RUT es invalido.");
        }

        var cuerpoDb = RutCuerpoParaAlmacenar(m.Groups[1].Value);
        var dv = char.ToUpperInvariant(m.Groups[2].Value[0]).ToString();

        if (cuerpoDb.Length > 20)
        {
            return ResultadoServicio<long>.Fail("El cuerpo del RUT es demasiado largo.");
        }

        var razonSocial = (p.RazonSocial ?? string.Empty).Trim();
        if (razonSocial.Length == 0)
        {
            return ResultadoServicio<long>.Fail("La razon social es obligatoria.");
        }

        if (razonSocial.Length > 200)
        {
            return ResultadoServicio<long>.Fail("La razon social supera los 200 caracteres.");
        }

        var tipo = (p.TipoProveedor ?? string.Empty).Trim();
        if (Array.IndexOf(TiposProveedorValidos, tipo) < 0)
        {
            return ResultadoServicio<long>.Fail("El tipo de proveedor no es valido.");
        }

        var nf = string.IsNullOrWhiteSpace(p.NombreFantasia) ? null : p.NombreFantasia.Trim();
        if (nf is { Length: > 200 })
        {
            return ResultadoServicio<long>.Fail("El nombre fantasía supera los 200 caracteres.");
        }

        if (!p.GiroId.HasValue || p.GiroId.Value <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un giro.");
        }

        var giroCatalogo = await _giroRepository.ObtenerPorTenantAsync(p.GiroId.Value, p.TenantId, cancellationToken);
        if (giroCatalogo is null)
        {
            return ResultadoServicio<long>.Fail("El giro seleccionado no existe o no pertenece a esta empresa.");
        }

        var giro = giroCatalogo.Nombre.Trim();

        var tel = NormalizarTelefono(p.Telefono);
        if (tel is { Length: > 60 })
        {
            return ResultadoServicio<long>.Fail("El telefono supera los 60 caracteres.");
        }

        if (!EsTelefonoValido(tel))
        {
            return ResultadoServicio<long>.Fail("El telefono es invalido. Use digitos y un '+' inicial opcional.");
        }

        var mail = string.IsNullOrWhiteSpace(p.Email) ? null : p.Email.Trim();
        if (mail is { Length: > 180 })
        {
            return ResultadoServicio<long>.Fail("El email supera los 180 caracteres.");
        }

        if (mail is not null && !EsEmailValido(mail))
        {
            return ResultadoServicio<long>.Fail("El email no tiene un formato valido.");
        }

        var sitio = string.IsNullOrWhiteSpace(p.SitioWeb) ? null : p.SitioWeb.Trim();

        var direccion = string.IsNullOrWhiteSpace(p.Direccion) ? null : p.Direccion.Trim();
        if (tel is null)
        {
            return ResultadoServicio<long>.Fail("El telefono es obligatorio.");
        }

        if (mail is null)
        {
            return ResultadoServicio<long>.Fail("El email es obligatorio.");
        }

        if (direccion is null)
        {
            return ResultadoServicio<long>.Fail("La direccion es obligatoria.");
        }

        var contacto = string.IsNullOrWhiteSpace(p.Contacto) ? null : p.Contacto.Trim();
        if (contacto is { Length: > 150 })
        {
            return ResultadoServicio<long>.Fail("El contacto supera los 150 caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(contacto) && EsContactoSoloNumeros(contacto))
        {
            return ResultadoServicio<long>.Fail("La persona de contacto debe ser un nombre, no solo numeros.");
        }

        var notasLibres = string.IsNullOrWhiteSpace(p.Notas) ? null : p.Notas.Trim();
        var fusionNotas = ProveedorNotas.Fusionar(direccion, contacto, notasLibres);

        if (await _repository.ExisteRutOtroAsync(p.TenantId, cuerpoDb, dv, p.IdProveedor <= 0 ? null : p.IdProveedor, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un proveedor con ese RUT en esta empresa.");
        }

        if (await _repository.ExisteRazonSocialOtroAsync(
                p.TenantId,
                razonSocial.ToLowerInvariant(),
                p.IdProveedor <= 0 ? null : p.IdProveedor,
                cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un proveedor con esa razon social.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdProveedor <= 0)
            {
                var inserted = await _repository.InsertarAsync(new ProveedorInsertRow
                {
                    TenantId = p.TenantId,
                    Rut = cuerpoDb,
                    DigitoVerificador = dv,
                    RazonSocial = razonSocial,
                    NombreFantasia = nf,
                    GiroId = p.GiroId.Value,
                    Giro = giro,
                    TipoProveedor = tipo,
                    Email = mail,
                    Telefono = tel,
                    SitioWeb = sitio,
                    Notas = fusionNotas,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);

                if (inserted <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail(
                        "No se pudo guardar el proveedor. Revise la conexion a base de datos.");
                }

                if (started)
                {
                    _session.Commit();
                }

                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repository.ActualizarAsync(new ProveedorUpdateRow
            {
                Id = p.IdProveedor,
                TenantId = p.TenantId,
                Rut = cuerpoDb,
                DigitoVerificador = dv,
                RazonSocial = razonSocial,
                NombreFantasia = nf,
                GiroId = p.GiroId.Value,
                Giro = giro,
                TipoProveedor = tipo,
                Email = mail,
                Telefono = tel,
                SitioWeb = sitio,
                Notas = fusionNotas,
                UsuarioModificacion = p.UsuarioAccion
            }, cancellationToken);

            if (actualizado <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<long>.Fail(
                    "No se encontro el proveedor o ya no esta disponible en esta empresa.");
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(p.IdProveedor);
        }
        catch
        {
            if (started)
            {
                _session.Rollback();
            }

            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idProveedor,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idProveedor <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (await _repository.TieneOrdenCompraActivaAsync(idProveedor, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail(
                "No se puede eliminar el proveedor porque existe al menos una orden de compra asociada.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var filas = await _repository.MarcarInhabilitadoAsync(idProveedor, tenantId, usuarioAccion, cancellationToken);

            if (filas <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<bool>.Fail(
                    "No se encontro el proveedor o no pertenece a esta empresa.");
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<bool>.Ok(true);
        }
        catch
        {
            if (started)
            {
                _session.Rollback();
            }

            throw;
        }
    }

    private static string RutCuerpoParaAlmacenar(string cuerpoConCeros)
    {
        var t = cuerpoConCeros.TrimStart('0');
        return t.Length == 0 ? "0" : t;
    }

    private static string NormalizarRut(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut))
        {
            return string.Empty;
        }

        var compactado = RutCharsRegex.Replace(rut, string.Empty).ToUpperInvariant();
        if (compactado.Length < 2)
        {
            return string.Empty;
        }

        var cuerpo = compactado[..^1];
        var dv = compactado[^1];
        return $"{cuerpo}-{dv}";
    }

    private static bool EsRutNormalizadoValido(string rutNormalizado)
    {
        var match = RutNormalizadoRegex.Match(rutNormalizado);
        if (!match.Success)
        {
            return false;
        }

        var cuerpo = match.Groups[1].Value;
        var dv = match.Groups[2].Value[0];
        return CalcularDigitoVerificadorRut(cuerpo) == dv;
    }

    private static char CalcularDigitoVerificadorRut(string cuerpo)
    {
        var suma = 0;
        var multiplicador = 2;

        for (var i = cuerpo.Length - 1; i >= 0; i--)
        {
            suma += (cuerpo[i] - '0') * multiplicador;
            multiplicador = multiplicador == 7 ? 2 : multiplicador + 1;
        }

        var resultado = 11 - (suma % 11);
        return resultado switch
        {
            11 => '0',
            10 => 'K',
            _ => (char)('0' + resultado)
        };
    }

    private static string? NormalizarTelefono(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return null;
        }

        var t = telefono.Trim();
        var sb = new System.Text.StringBuilder();
        foreach (var ch in t)
        {
            if (char.IsDigit(ch))
            {
                sb.Append(ch);
            }
            else if (ch == '+' && sb.Length == 0)
            {
                sb.Append(ch);
            }
            else if (ch is ' ' or '-' or '(' or ')')
            {
                continue;
            }
            else
            {
                return null;
            }
        }

        return sb.Length > 0 ? sb.ToString() : null;
    }

    private static bool EsTelefonoValido(string? telefono)
    {
        if (telefono is null)
        {
            return true;
        }

        if (telefono.StartsWith("+", StringComparison.Ordinal))
        {
            return telefono.Length <= 61 && telefono.Skip(1).All(c => char.IsDigit(c));
        }

        return telefono.All(c => char.IsDigit(c)) && telefono.Length <= 60;
    }

    private static bool EsEmailValido(string email)
    {
        try
        {
            _ = new MailAddress(email);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool EsContactoSoloNumeros(string contacto)
    {
        var valor = ContactoSeparadoresRegex.Replace(contacto, string.Empty);
        return valor.All(char.IsDigit) && valor.Length > 0;
    }
}
