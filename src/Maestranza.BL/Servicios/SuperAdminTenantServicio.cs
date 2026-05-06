using System.Text.RegularExpressions;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.Compartido.Tenant;

namespace Maestranza.BL.Servicios;

public sealed class SuperAdminTenantServicio : ISuperAdminTenantServicio
{
    private readonly ITenantAltaRepositorio _repositorio;
    private readonly IPlanAdminServicio _planes;

    public SuperAdminTenantServicio(ITenantAltaRepositorio repositorio, IPlanAdminServicio planes)
    {
        _repositorio = repositorio;
        _planes = planes;
    }

    public async Task<ResultadoServicio<TenantCreadoDto>> CrearTenantConAdministradorAsync(
        TenantAltaSolicitud solicitud,
        long actorUsuarioId)
    {
        if (actorUsuarioId <= 0)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("Sesión invalida.");
        }

        solicitud.Codigo = NormalizarCodigoEmpresa(solicitud.Codigo);
        solicitud.RazonSocial = solicitud.RazonSocial.Trim();
        solicitud.AdminNombre = solicitud.AdminNombre.Trim();
        solicitud.AdminApellido = string.IsNullOrWhiteSpace(solicitud.AdminApellido)
            ? null
            : solicitud.AdminApellido.Trim();
        solicitud.AdminEmail = solicitud.AdminEmail.Trim();
        solicitud.AdminPassword = solicitud.AdminPassword ?? string.Empty;

        if (string.IsNullOrWhiteSpace(solicitud.Codigo))
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El código de empresa es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.RazonSocial))
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("La razón social es obligatoria.");
        }

        if (solicitud.RazonSocial.Length > 200)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("La razón social no puede superar 200 caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(solicitud.NombreFantasia) && solicitud.NombreFantasia.Trim().Length > 200)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El nombre fantasía no puede superar 200 caracteres.");
        }

        solicitud.NombreFantasia = string.IsNullOrWhiteSpace(solicitud.NombreFantasia)
            ? null
            : solicitud.NombreFantasia.Trim();

        if (string.IsNullOrWhiteSpace(solicitud.AdminNombre))
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El nombre del administrador es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.AdminEmail) || !EmailValido(solicitud.AdminEmail))
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El email del administrador es inválido.");
        }

        if (solicitud.AdminEmail.Length > 180)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El email del administrador es demasiado largo.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.AdminPassword) || solicitud.AdminPassword.Length < 6)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("La contraseña del administrador debe tener al menos 6 caracteres.");
        }

        if (solicitud.AdminPassword.Length > 200)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("La contraseña no puede superar 200 caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(solicitud.Rut))
        {
            solicitud.Rut = solicitud.Rut.Trim();
            if (solicitud.Rut.Length > 20)
            {
                return ResultadoServicio<TenantCreadoDto>.Fail("El RUT de la empresa no puede superar 20 caracteres.");
            }
        }
        else
        {
            solicitud.Rut = null;
            solicitud.DigitoVerificador = null;
        }

        if (!string.IsNullOrWhiteSpace(solicitud.DigitoVerificador))
        {
            solicitud.DigitoVerificador = solicitud.DigitoVerificador.Trim().ToUpperInvariant();
            if (solicitud.DigitoVerificador.Length > 2)
            {
                return ResultadoServicio<TenantCreadoDto>.Fail("El dígito verificador debe tener hasta 2 caracteres.");
            }
        }

        solicitud.EmailContacto = string.IsNullOrWhiteSpace(solicitud.EmailContacto)
            ? null
            : solicitud.EmailContacto.Trim();
        if (solicitud.EmailContacto is { Length: > 180 })
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El email de contacto no puede superar 180 caracteres.");
        }

        solicitud.Telefono = string.IsNullOrWhiteSpace(solicitud.Telefono) ? null : solicitud.Telefono.Trim();
        if (solicitud.Telefono is { Length: > 60 })
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El teléfono de la empresa no puede superar 60 caracteres.");
        }

        solicitud.AdminTelefono = string.IsNullOrWhiteSpace(solicitud.AdminTelefono) ? null : solicitud.AdminTelefono.Trim();
        if (solicitud.AdminTelefono is { Length: > 60 })
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El teléfono del administrador no puede superar 60 caracteres.");
        }

        solicitud.AdminRut = string.IsNullOrWhiteSpace(solicitud.AdminRut) ? null : solicitud.AdminRut.Trim();

        var planNombre = string.IsNullOrWhiteSpace(solicitud.PlanNombre)
            ? "Standard"
            : solicitud.PlanNombre.Trim();

        if (planNombre.Length > 60)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El nombre del plan no puede superar 60 caracteres.");
        }

        solicitud.PlanNombre = planNombre;

        if (solicitud.LimiteUsuariosSuscripcion is int cupoManual && cupoManual < 1)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El cupo de usuarios debe ser mayor o igual a 1.");
        }

        var planCatalogo = await _planes
            .ObtenerActivoPorTextoPlanAsync(planNombre, CancellationToken.None)
            .ConfigureAwait(false);

        decimal montoMensual = solicitud.MontoMensualSuscripcion ?? planCatalogo?.MontoMensualReferencia ?? 0m;
        if (montoMensual < 0 || montoMensual > 999_999_999_999.99m)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail("El monto mensual pactado no es valido.");
        }

        var limiteSuscripcion =
            solicitud.LimiteUsuariosSuscripcion ?? planCatalogo?.LimiteUsuariosReferencia;

        var slugFinal = SlugDesdeCodigo(solicitud.Codigo);

        var hash = BCrypt.Net.BCrypt.HashPassword(solicitud.AdminPassword);
        var resultado = await _repositorio
            .CrearTenantConAdministradorAsync(
                solicitud,
                hash,
                slugFinal,
                actorUsuarioId,
                montoMensual,
                limiteSuscripcion)
            .ConfigureAwait(false);

        if (!resultado.Exito || resultado.Error is not null)
        {
            return ResultadoServicio<TenantCreadoDto>.Fail(resultado.Error ?? "No se pudo crear la empresa.");
        }

        return ResultadoServicio<TenantCreadoDto>.Ok(new TenantCreadoDto
        {
            IdTenant = resultado.IdTenant,
            Slug = resultado.Slug,
            AdminEmail = solicitud.AdminEmail
        });
    }

    private static string NormalizarCodigoEmpresa(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return string.Empty;
        }

        return codigo.Trim().ToUpperInvariant();
    }

    private static string SlugDesdeCodigo(string codigo)
    {
        var lower = codigo.Trim().ToLowerInvariant();
        var compact = Regex.Replace(lower, @"[^a-z0-9]+", "-", RegexOptions.CultureInvariant);
        compact = Regex.Replace(compact, @"-{2,}", "-", RegexOptions.CultureInvariant).Trim('-');
        if (string.IsNullOrEmpty(compact))
        {
            compact = "tenant-" + Guid.NewGuid().ToString("N")[..8];
        }

        if (compact.Length > 120)
        {
            compact = compact[..120].TrimEnd('-');
        }

        return compact;
    }

    private static bool EmailValido(string email) =>
        Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant);
}
