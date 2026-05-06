using System.Data;
using Maestranza.BL.Servicios;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Moq;
using Xunit;

namespace Maestranza.Tests.Servicios;

public sealed class GiroServicioTests
{
    private static Mock<IDbSession> CrearSesionSinTransaccionActiva(Mock<IDbTransaction> txStub)
    {
        IDbTransaction? actual = null;
        var sesion = new Mock<IDbSession>();
        sesion.SetupGet(s => s.Transaction).Returns(() => actual);
        sesion.Setup(s => s.BeginTransaction()).Callback(() => actual = txStub.Object);
        return sesion;
    }

    [Fact]
    public async Task GuardarAsync_nombre_vacio_retorna_error()
    {
        var repo = new Mock<IGiroRepositorio>();
        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros
            {
                IdGiro = 0,
                TenantId = 1,
                UsuarioAccion = 9,
                Nombre = "   ",
                Codigo = null,
                Descripcion = null,
                Orden = 0
            });

        Assert.False(r.Success);
        Assert.Contains("nombre", r.Error!, StringComparison.OrdinalIgnoreCase);
        sesion.Verify(s => s.BeginTransaction(), Times.Never);
        repo.Verify(x => x.InsertarAsync(It.IsAny<GiroInsertRow>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GuardarAsync_nombre_muy_largo_retorna_error()
    {
        var repo = new Mock<IGiroRepositorio>();
        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros
            {
                IdGiro = 0,
                TenantId = 1,
                UsuarioAccion = 9,
                Nombre = new string('x', 161),
                Orden = 0
            });

        Assert.False(r.Success);
        Assert.Contains("160", r.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GuardarAsync_codigo_muy_largo_retorna_error()
    {
        var repo = new Mock<IGiroRepositorio>();
        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros
            {
                IdGiro = 0,
                TenantId = 1,
                UsuarioAccion = 9,
                Nombre = "Valido",
                Codigo = new string('y', 81),
                Orden = 0
            });

        Assert.False(r.Success);
        Assert.Contains("80", r.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GuardarAsync_duplicado_mismo_tenant_retorna_error()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo
            .Setup(r => r.ExisteNombreOtroAsync(5, "textil", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var sesionMock = CrearSesionSinTransaccionActiva(new Mock<IDbTransaction>());
        var svc = new GiroServicio(repo.Object, sesionMock.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros
            {
                IdGiro = 0,
                TenantId = 5,
                UsuarioAccion = 2,
                Nombre = "  TextIL  ",
                Orden = 1
            });

        Assert.False(r.Success);
        Assert.Contains("Ya existe un giro", r.Error!, StringComparison.OrdinalIgnoreCase);
        repo.Verify(r => r.InsertarAsync(It.IsAny<GiroInsertRow>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GuardarAsync_inserta_hace_commit_y_devuelve_id()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.ExisteNombreOtroAsync(1, "minero", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo
            .Setup(r => r.InsertarAsync(It.IsAny<GiroInsertRow>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(42L);

        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros
            {
                IdGiro = 0,
                TenantId = 1,
                UsuarioAccion = 88,
                Nombre = " Minero ",
                Codigo = " MN ",
                Descripcion = " x ",
                Orden = 3
            });

        Assert.True(r.Success);
        Assert.Equal(42L, r.Data);
        sesion.Verify(s => s.BeginTransaction(), Times.Once);
        sesion.Verify(s => s.Commit(), Times.Once);
        sesion.Verify(s => s.Rollback(), Times.Never);
        repo.Verify(
            r => r.InsertarAsync(
                    It.Is<GiroInsertRow>(row =>
                        row.TenantId == 1 &&
                        row.Nombre == "Minero" &&
                        row.Codigo == "MN" &&
                        row.Descripcion == "x" &&
                        row.Orden == 3 &&
                        row.UsuarioCreacion == 88),
                    It.IsAny<CancellationToken>()),
                Times.Once);
    }

    [Fact]
    public async Task GuardarAsync_actualiza_cuando_filas_afectadas_hacer_commit()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.ExisteNombreOtroAsync(1, "a", 7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo.Setup(r => r.ActualizarAsync(It.IsAny<GiroUpdateRow>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros { IdGiro = 7, TenantId = 1, UsuarioAccion = 2, Nombre = "A", Orden = 9 });

        Assert.True(r.Success);
        Assert.Equal(7L, r.Data);
        sesion.Verify(s => s.Commit(), Times.Once);
        sesion.Verify(s => s.Rollback(), Times.Never);
        repo.Verify(
            r => r.ActualizarAsync(
                    It.Is<GiroUpdateRow>(row => row.Id == 7 && row.TenantId == 1 && row.UsuarioModificacion == 2 && row.Nombre == "A" && row.Orden == 9),
                    It.IsAny<CancellationToken>()),
                Times.Once);
    }

    [Fact]
    public async Task GuardarAsync_actualizar_sin_coincidencias_revierte_y_retorna_error()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.ExisteNombreOtroAsync(1, "a", 99, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo.Setup(r => r.ActualizarAsync(It.IsAny<GiroUpdateRow>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros { IdGiro = 99, TenantId = 1, UsuarioAccion = 3, Nombre = "A", Orden = 1 });

        Assert.False(r.Success);
        sesion.Verify(s => s.Rollback(), Times.Once);
        sesion.Verify(s => s.Commit(), Times.Never);
    }

    [Fact]
    public async Task GuardarAsync_si_ya_hay_transaccion_no_la_reabre_pero_confirmar()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.ExisteNombreOtroAsync(1, "nuevo", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo.Setup(r => r.InsertarAsync(It.IsAny<GiroInsertRow>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

        var txAbierta = new Mock<IDbTransaction>();
        var sesion = new Mock<IDbSession>();
        sesion.SetupGet(s => s.Transaction).Returns(txAbierta.Object);

        var svc = new GiroServicio(repo.Object, sesion.Object);

        var r = await svc.GuardarAsync(
            new GiroGuardarParametros { IdGiro = 0, TenantId = 1, UsuarioAccion = 1, Nombre = "Nuevo", Orden = 0 });

        Assert.True(r.Success);
        sesion.Verify(s => s.BeginTransaction(), Times.Never);
        // Con transacción externa el servicio no hace Commit (lo confirma la capa llamadora).
        sesion.Verify(s => s.Commit(), Times.Never);
    }

    [Fact]
    public async Task ObtenerAsync_id_invalido_sin_llamar_repositorio()
    {
        var repo = new Mock<IGiroRepositorio>();
        var sesion = new Mock<IDbSession>();
        var svc = new GiroServicio(repo.Object, sesion.Object);

        Assert.Null(await svc.ObtenerAsync(0, 1));
        Assert.Null(await svc.ObtenerAsync(-1, 1));
        repo.Verify(r => r.ObtenerPorTenantAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EliminarAsync_id_invalido()
    {
        var repo = new Mock<IGiroRepositorio>();
        var svc = new GiroServicio(repo.Object, new Mock<IDbSession>().Object);

        var r = await svc.EliminarAsync(0, 1, 1);
        Assert.False(r.Success);
        repo.Verify(x => x.MarcarInhabilitadoAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EliminarAsync_usado_por_proveedor()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.EstaUsadoPorProveedorAsync(3, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var svc = new GiroServicio(repo.Object, new Mock<IDbSession>().Object);

        var r = await svc.EliminarAsync(3, 1, 9);
        Assert.False(r.Success);
        Assert.Contains("proveedores", r.Error!, StringComparison.OrdinalIgnoreCase);
        repo.Verify(r => r.MarcarInhabilitadoAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EliminarAsync_ok()
    {
        var repo = new Mock<IGiroRepositorio>();
        repo.Setup(r => r.EstaUsadoPorProveedorAsync(2, 1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo.Setup(r => r.MarcarInhabilitadoAsync(2, 1, 5, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var svc = new GiroServicio(repo.Object, new Mock<IDbSession>().Object);

        var r = await svc.EliminarAsync(2, 1, 5);
        Assert.True(r.Success);
        Assert.True(r.Data);
    }
}
