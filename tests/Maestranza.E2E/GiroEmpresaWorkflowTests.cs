using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace Maestranza.E2E;

/// <summary>
/// Requiere app en Development (Login.cshtml expone botones rápidos de super admin).
/// Ejecutar: <c>dotnet run --project src/Maestranza.CSL</c> con PostgreSQL configurado,
/// BD con superadmin y catálogo de planes, y ejecutar antes <c>playwright.ps1 install chromium</c> del paquete.
/// Omitir si <c>MAESTRANZA_SKIP_E2E=1</c>.
/// URL base opcional: <c>MAESTRANZA_E2E_URL=http://localhost:5138</c>.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GiroEmpresaWorkflowTests : PageTest
{
    private static string BaseUrl =>
        Environment.GetEnvironmentVariable("MAESTRANZA_E2E_URL")?.Trim().TrimEnd('/')
        ?? "http://127.0.0.1:5138";

    [SetUp]
    public void SaltarSiCorresponde()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("MAESTRANZA_SKIP_E2E"), "1", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Ignore("MAESTRANZA_SKIP_E2E=1.");
        }
    }

    [Test]
    public async Task SuperAdmin_crea_empresa_login_admin_crud_giro()
    {
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var codigoEmpresa = $"T{suffix}"[..Math.Min($"T{suffix}".Length, 32)];
        var razonSocial = $"E2E Razon {suffix}";
        var adminEmail = $"e2e.{suffix}@test.local";
        const string adminPwd = "E2EPass!";
        await Page.Context.ClearCookiesAsync();

        try
        {
            await Page.GotoAsync($"{BaseUrl}/Auth/Login");
        }
        catch (PlaywrightException)
        {
            Assert.Ignore($"La aplicación no responde en {BaseUrl}. Levantá Maestranza.CSL antes del E2E.");
        }

        await Page.Locator("[data-login-email=\"superadmin@gmail.com\"]").First.ClickAsync(new() { Timeout = 15_000 });
        await Page.Locator("#loginForm button[type=\"submit\"]").ClickAsync();

        await Page.WaitForURLAsync(
            "**/SuperAdmin/**",
            new()
            {
                Timeout = 60_000
            });

        await Page.WaitForFunctionAsync(
            " () => {\n           const sel = document.querySelector('#empPlan');\n           return sel && sel.options && sel.options.length > 1 && !Array.from(sel.options).every(o => o.textContent && o.textContent.includes('Cargando'));\n         } ",
            null,
            new() { Timeout = 120_000 });

        await Page.Locator("#empCodigo").FillAsync(codigoEmpresa);
        await Page.Locator("#empRazon").FillAsync(razonSocial);
        await Page.Locator("#admNombre").FillAsync("Admin E2E");
        await Page.Locator("#admMail").FillAsync(adminEmail);
        await Page.Locator("#admPwd").FillAsync(adminPwd);

        await Page.Locator("#btnCrearEmpresa").ClickAsync();

        await Assertions.Expect(Page.Locator("#crearEmpresaOk")).ToBeVisibleAsync(new() { Timeout = 120_000 });

        await Page.Locator("summary.btn-user-menu").ClickAsync();
        await Page.Locator("#logoutLink").ClickAsync();
        await Page.WaitForURLAsync("**/Auth/Login**", new() { Timeout = 30_000 });

        await Page.Locator("#email").FillAsync(adminEmail);
        await Page.Locator("#password").FillAsync(adminPwd);
        await Page.Locator("#loginForm button[type=\"submit\"]").ClickAsync();
        await Page.WaitForURLAsync("**/Home/**", new() { Timeout = 60_000 });

        await Page.GotoAsync($"{BaseUrl}/Giro/Index");
        await Assertions.Expect(Page.Locator("#tablaGirosBody")).Not.ToContainTextAsync("Cargando", new() { Timeout = 60_000 });

        var nombreGiro = $"Giro E2E {suffix}";
        await Page.Locator("#btnNuevoGiro").ClickAsync();
        await Page.Locator("#nombreGiro").FillAsync(nombreGiro);
        await Page.Locator("#codigoGiro").FillAsync("G1");
        await Page.Locator("#ordenGiro").FillAsync("10");
        await Page.Locator("#btnGuardarGiro").ClickAsync();
        await Assertions.Expect(Page.Locator(".swal2-container")).ToContainTextAsync("Giro guardado", new() { Timeout = 15_000 });

        await Assertions.Expect(Page.Locator("#tablaGirosBody")).ToContainTextAsync(nombreGiro);

        await Page.GetByRole(AriaRole.Row, new() { Name = nombreGiro }).Locator("button[data-action=\"editar\"]").ClickAsync();
        await Page.Locator("#nombreGiro").FillAsync(nombreGiro + " editado");
        await Page.Locator("#btnGuardarGiro").ClickAsync();
        await Assertions.Expect(Page.Locator(".swal2-container")).ToContainTextAsync("Giro guardado", new() { Timeout = 15_000 });

        var nombreEditado = nombreGiro + " editado";
        await Page.GetByRole(AriaRole.Row, new() { Name = nombreEditado }).Locator("button[data-action=\"eliminar\"]").ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Si, confirmar" }).ClickAsync();
        await Assertions.Expect(Page.Locator(".swal2-container")).ToContainTextAsync("Giro eliminado", new() { Timeout = 15_000 });
    }
}
