using System.Net.Mail;
using System.Text.RegularExpressions;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Maestranza.Geografia;

namespace Maestranza.BL.Servicios;

public interface IClienteServicio
{
    Task<IReadOnlyList<ClienteListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ClienteDetalleDto?> ObtenerAsync(long idCliente, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(ClienteGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idCliente, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarDireccionAsync(ClienteDireccionGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarDireccionAsync(
        long idDireccion,
        long idCliente,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default);
}

public sealed class ClienteGuardarParametros
{
    public long IdCliente { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoCliente { get; init; } = "Empresa";
    public string? SegmentoComercial { get; init; }
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string? SitioWeb { get; init; }
    public string? Contacto { get; init; }
    public string? Notas { get; init; }
}

public sealed class ClienteDireccionGuardarParametros
{
    public long IdDireccion { get; init; }
    public long IdCliente { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string TipoDireccion { get; init; } = string.Empty;
    public string? Calle { get; init; }
    public string? Numero { get; init; }
    public string? Departamento { get; init; }
    public string? Region { get; init; }
    public string? Comuna { get; init; }
    public string? Pais { get; init; }
    public string? Notas { get; init; }
}

public sealed class ClienteServicio : IClienteServicio
{
    private static readonly Regex RutCharsRegex = new("[^0-9Kk]", RegexOptions.Compiled);
    private static readonly Regex RutNormalizadoRegex = new(@"^(\d{1,8})-([\dK])$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex ContactoSeparadoresRegex = new(@"[\s+\-()]", RegexOptions.Compiled);

    private static readonly string[] TiposClienteValidos =
        ["Empresa", "PersonaNatural", "Estado", "Otro"];

    private static readonly string[] TiposDireccionValidos =
        ["Facturacion", "Despacho", "Obra", "CasaMatriz", "Otra"];

    private readonly IClienteRepositorio _repository;
    private readonly IDbSession _session;

    public ClienteServicio(IClienteRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<ClienteListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public async Task<ClienteDetalleDto?> ObtenerAsync(long idCliente, long tenantId, CancellationToken cancellationToken = default)
    {
        var raw = await _repository.ObtenerPorTenantAsync(idCliente, tenantId, cancellationToken).ConfigureAwait(false);
        if (raw is null)
        {
            return null;
        }

        var dirs = (await _repository
                .ListarDireccionesPorClienteAsync(idCliente, tenantId, cancellationToken)
                .ConfigureAwait(false)).ToList();

        var parte = ProveedorNotas.Dividir(raw.Notas);

        if (dirs.Count == 0 && !string.IsNullOrWhiteSpace(parte.Direccion))
        {
            dirs.Add(new DireccionClienteItemDto
            {
                IdDireccion = 0,
                IdCliente = raw.IdCliente,
                TipoDireccion = "CasaMatriz",
                Calle = parte.Direccion!.Trim(),
                Pais = "Chile",
                EsPrincipal = 1
            });
        }

        return new ClienteDetalleDto
        {
            IdCliente = raw.IdCliente,
            Rut = raw.Rut,
            RazonSocial = raw.RazonSocial,
            NombreFantasia = raw.NombreFantasia,
            Giro = raw.Giro,
            TipoCliente = raw.TipoCliente,
            SegmentoComercial = raw.SegmentoComercial,
            Telefono = raw.Telefono,
            Email = raw.Email,
            SitioWeb = raw.SitioWeb,
            Contacto = parte.Contacto,
            Notas = parte.NotasLibres,
            Direcciones = dirs
        };
    }

    public async Task<ResultadoServicio<long>> GuardarAsync(ClienteGuardarParametros p, CancellationToken cancellationToken = default)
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

        var tipo = (p.TipoCliente ?? string.Empty).Trim();
        if (Array.IndexOf(TiposClienteValidos, tipo) < 0)
        {
            return ResultadoServicio<long>.Fail("El tipo de cliente no es valido.");
        }

        var nf = string.IsNullOrWhiteSpace(p.NombreFantasia) ? null : p.NombreFantasia.Trim();
        if (nf is { Length: > 200 })
        {
            return ResultadoServicio<long>.Fail("El nombre fantasía supera los 200 caracteres.");
        }

        var giro = string.IsNullOrWhiteSpace(p.Giro) ? null : p.Giro.Trim();
        if (giro is { Length: > 200 })
        {
            return ResultadoServicio<long>.Fail("El giro supera los 200 caracteres.");
        }

        var segmento = string.IsNullOrWhiteSpace(p.SegmentoComercial) ? null : p.SegmentoComercial.Trim();
        if (segmento is { Length: > 120 })
        {
            return ResultadoServicio<long>.Fail("El segmento comercial supera los 120 caracteres.");
        }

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
        var fusionNotas = ProveedorNotas.Fusionar(null, contacto, notasLibres);

        if (await _repository
                .ExisteRutOtroAsync(p.TenantId, cuerpoDb, dv, p.IdCliente <= 0 ? null : p.IdCliente, cancellationToken)
                .ConfigureAwait(false))
        {
            return ResultadoServicio<long>.Fail("Ya existe un cliente con ese RUT en esta empresa.");
        }

        if (await _repository
                .ExisteRazonSocialOtroAsync(
                    p.TenantId,
                    razonSocial.ToLowerInvariant(),
                    p.IdCliente <= 0 ? null : p.IdCliente,
                    cancellationToken)
                .ConfigureAwait(false))
        {
            return ResultadoServicio<long>.Fail("Ya existe un cliente con esa razon social.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdCliente > 0)
            {
                await TryMigrarLegacyDireccionDesdeNotasAsync(
                        p.IdCliente,
                        p.TenantId,
                        p.UsuarioAccion,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            if (p.IdCliente <= 0)
            {
                var inserted = await _repository
                    .InsertarAsync(
                        new ClienteInsertRow
                        {
                            TenantId = p.TenantId,
                            Rut = cuerpoDb,
                            DigitoVerificador = dv,
                            RazonSocial = razonSocial,
                            NombreFantasia = nf,
                            Giro = giro,
                            TipoCliente = tipo,
                            SegmentoComercial = segmento,
                            Email = mail,
                            Telefono = tel,
                            SitioWeb = sitio,
                            Notas = fusionNotas,
                            UsuarioCreacion = p.UsuarioAccion
                        },
                        cancellationToken)
                    .ConfigureAwait(false);

                if (inserted <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail(
                        "No se pudo guardar el cliente. Revise la conexion a base de datos.");
                }

                if (started)
                {
                    _session.Commit();
                }

                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repository
                .ActualizarAsync(
                    new ClienteUpdateRow
                    {
                        Id = p.IdCliente,
                        TenantId = p.TenantId,
                        Rut = cuerpoDb,
                        DigitoVerificador = dv,
                        RazonSocial = razonSocial,
                        NombreFantasia = nf,
                        Giro = giro,
                        TipoCliente = tipo,
                        SegmentoComercial = segmento,
                        Email = mail,
                        Telefono = tel,
                        SitioWeb = sitio,
                        Notas = fusionNotas,
                        UsuarioModificacion = p.UsuarioAccion
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            if (actualizado <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<long>.Fail(
                    "No se encontro el cliente o ya no esta disponible en esta empresa.");
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(p.IdCliente);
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

    private async Task TryMigrarLegacyDireccionDesdeNotasAsync(
        long idCliente,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken)
    {
        var dirs = await _repository.ListarDireccionesPorClienteAsync(idCliente, tenantId, cancellationToken).ConfigureAwait(false);
        if (dirs.Count > 0)
        {
            return;
        }

        var cab = await _repository.ObtenerPorTenantAsync(idCliente, tenantId, cancellationToken).ConfigureAwait(false);
        if (cab is null)
        {
            return;
        }

        var parte = ProveedorNotas.Dividir(cab.Notas);
        if (string.IsNullOrWhiteSpace(parte.Direccion))
        {
            return;
        }

        var calle = parte.Direccion!.Trim();
        if (calle.Length > 180)
        {
            calle = calle[..180];
        }

        await _repository
            .InsertarDireccionAsync(
                new DireccionClienteInsertRow
                {
                    TenantId = tenantId,
                    ClienteId = idCliente,
                    TipoDireccion = "CasaMatriz",
                    Calle = calle,
                    EsPrincipal = 0,
                    Pais = "Chile",
                    UsuarioCreacion = usuarioAccion
                },
                cancellationToken)
            .ConfigureAwait(false);

        await _repository
            .ReasignarPrincipalPrimeraDireccionPorClienteAsync(idCliente, tenantId, usuarioAccion, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ResultadoServicio<long>> GuardarDireccionAsync(
        ClienteDireccionGuardarParametros p,
        CancellationToken cancellationToken = default)
    {
        if (p.IdCliente <= 0 || p.TenantId <= 0 || p.UsuarioAccion <= 0)
        {
            return ResultadoServicio<long>.Fail("Datos incompletos.");
        }

        var cab = await _repository.ObtenerPorTenantAsync(p.IdCliente, p.TenantId, cancellationToken).ConfigureAwait(false);
        if (cab is null)
        {
            return ResultadoServicio<long>.Fail("Cliente no encontrado.");
        }

        var tipoDir = (p.TipoDireccion ?? string.Empty).Trim();
        if (Array.IndexOf(TiposDireccionValidos, tipoDir) < 0)
        {
            return ResultadoServicio<long>.Fail("El tipo de direccion no es valido.");
        }

        var calle = string.IsNullOrWhiteSpace(p.Calle) ? null : p.Calle.Trim();
        if (calle is { Length: > 180 })
        {
            return ResultadoServicio<long>.Fail("La calle supera los 180 caracteres.");
        }

        var numero = string.IsNullOrWhiteSpace(p.Numero) ? null : p.Numero.Trim();
        if (numero is { Length: > 40 })
        {
            return ResultadoServicio<long>.Fail("El numero supera los 40 caracteres.");
        }

        var dept = string.IsNullOrWhiteSpace(p.Departamento) ? null : p.Departamento.Trim();
        if (dept is { Length: > 80 })
        {
            return ResultadoServicio<long>.Fail("El departamento supera los 80 caracteres.");
        }

        var region = string.IsNullOrWhiteSpace(p.Region) ? null : p.Region.Trim();
        if (region is { Length: > 120 })
        {
            return ResultadoServicio<long>.Fail("La region supera los 120 caracteres.");
        }

        var comuna = string.IsNullOrWhiteSpace(p.Comuna) ? null : p.Comuna.Trim();
        if (comuna is { Length: > 120 })
        {
            return ResultadoServicio<long>.Fail("La comuna supera los 120 caracteres.");
        }

        var pais = string.IsNullOrWhiteSpace(p.Pais) ? "Chile" : p.Pais.Trim();
        if (pais.Length > 80)
        {
            return ResultadoServicio<long>.Fail("El pais supera los 80 caracteres.");
        }

        var notasDir = string.IsNullOrWhiteSpace(p.Notas) ? null : p.Notas.Trim();

        if (string.Equals(pais, "Chile", StringComparison.OrdinalIgnoreCase)
            && region is not null
            && comuna is not null
            && RepositorioChile.EsNombreRegionDelCatalogo(region)
            && !RepositorioChile.EsCombinacionRegionComunaValida(region, comuna))
        {
            return ResultadoServicio<long>.Fail("La comuna no corresponde a la region indicada.");
        }

        if (calle is null)
        {
            return ResultadoServicio<long>.Fail("Indique la calle de la direccion.");
        }

        const short esPrincipalTemporal = 0;

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdDireccion <= 0)
            {
                var nuevoId = await _repository
                    .InsertarDireccionAsync(
                        new DireccionClienteInsertRow
                        {
                            TenantId = p.TenantId,
                            ClienteId = p.IdCliente,
                            TipoDireccion = tipoDir,
                            Calle = calle,
                            Numero = numero,
                            Departamento = dept,
                            Region = region,
                            Comuna = comuna,
                            Pais = pais,
                            EsPrincipal = esPrincipalTemporal,
                            Notas = notasDir,
                            UsuarioCreacion = p.UsuarioAccion
                        },
                        cancellationToken)
                    .ConfigureAwait(false);

                if (nuevoId <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se pudo crear la direccion.");
                }

                await _repository
                    .ReasignarPrincipalPrimeraDireccionPorClienteAsync(
                        p.IdCliente,
                        p.TenantId,
                        p.UsuarioAccion,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (started)
                {
                    _session.Commit();
                }

                return ResultadoServicio<long>.Ok(nuevoId);
            }

            var act = await _repository
                .ActualizarDireccionAsync(
                    new DireccionClienteUpdateRow
                    {
                        Id = p.IdDireccion,
                        ClienteId = p.IdCliente,
                        TenantId = p.TenantId,
                        TipoDireccion = tipoDir,
                        Calle = calle,
                        Numero = numero,
                        Departamento = dept,
                        Region = region,
                        Comuna = comuna,
                        Pais = pais,
                        EsPrincipal = esPrincipalTemporal,
                        Notas = notasDir,
                        UsuarioModificacion = p.UsuarioAccion
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            if (act <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<long>.Fail("Direccion no encontrada.");
            }

            await _repository
                .ReasignarPrincipalPrimeraDireccionPorClienteAsync(p.IdCliente, p.TenantId, p.UsuarioAccion, cancellationToken)
                .ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(p.IdDireccion);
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

    public async Task<ResultadoServicio<bool>> EliminarDireccionAsync(
        long idDireccion,
        long idCliente,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idDireccion <= 0 || idCliente <= 0)
        {
            return ResultadoServicio<bool>.Fail("Solicitud invalida.");
        }

        var cab = await _repository.ObtenerPorTenantAsync(idCliente, tenantId, cancellationToken).ConfigureAwait(false);
        if (cab is null)
        {
            return ResultadoServicio<bool>.Fail("Cliente no encontrado.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var rows = await _repository
                .MarcarInhabilitadaDireccionAsync(idDireccion, idCliente, tenantId, usuarioAccion, cancellationToken)
                .ConfigureAwait(false);

            if (rows <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<bool>.Fail("No se encontro la direccion.");
            }

            await _repository
                .ReasignarPrincipalPrimeraDireccionPorClienteAsync(idCliente, tenantId, usuarioAccion, cancellationToken)
                .ConfigureAwait(false);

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

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idCliente,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idCliente <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (await _repository.TieneReferenciasActivasAsync(idCliente, tenantId, cancellationToken).ConfigureAwait(false))
        {
            return ResultadoServicio<bool>.Fail(
                "No se puede eliminar el cliente porque esta asociado a oportunidades, proyectos o facturas activas.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository
                .MarcarInhabilitadasTodasDireccionesClienteAsync(idCliente, tenantId, usuarioAccion, cancellationToken)
                .ConfigureAwait(false);

            var filas = await _repository
                .MarcarInhabilitadoAsync(idCliente, tenantId, usuarioAccion, cancellationToken)
                .ConfigureAwait(false);

            if (filas <= 0)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<bool>.Fail(
                    "No se encontro el cliente o no pertenece a esta empresa.");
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
