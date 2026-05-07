using System.Data;
using Maestranza.BL.Modelos.PagosCliente;
using Maestranza.BL.Servicios;
using Maestranza.Compartido.PagosCliente;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Moq;
using Xunit;

namespace Maestranza.Tests.Servicios;

public sealed class PagoClienteServicioTests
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
    public async Task MarcarPagada_total_actualiza_y_recalcula_proyecto()
    {
        var repo = new Mock<IPagoClienteRepositorio>();
        repo.Setup(r => r.ObtenerFacturaParaPagoAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagoClienteFacturaSnapshotDto
            {
                IdFacturaCliente = 10,
                ProyectoId = 77,
                MontoTotal = 100_000,
                Estado = "EnviadaCliente"
            });
        repo.Setup(r => r.MarcarPagadaAsync(1, 10, It.IsAny<DateOnly>(), "TRANSFERENCIA", "TRX-1", "ok", 100_000, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        repo.Setup(r => r.RecalcularResumenProyectoAsync(1, 77, "ok", 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new PagoClienteServicio(repo.Object, sesion.Object);

        var result = await svc.MarcarPagadaAsync(
            1,
            new PagoClienteMarcarPagadaSolicitud
            {
                IdFacturaCliente = 10,
                FechaPago = new DateOnly(2026, 5, 6),
                MetodoPago = " transferencia ",
                ReferenciaPago = " TRX-1 ",
                NotasPago = " ok ",
                MontoPagado = null,
                UsuarioAccion = 9
            });

        Assert.True(result.Success);
        sesion.Verify(s => s.BeginTransaction(), Times.Once);
        sesion.Verify(s => s.Commit(), Times.Once);
        repo.VerifyAll();
    }

    [Fact]
    public async Task MarcarPagada_parcial_permite_monto_menor_al_total()
    {
        var repo = new Mock<IPagoClienteRepositorio>();
        repo.Setup(r => r.ObtenerFacturaParaPagoAsync(1, 11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagoClienteFacturaSnapshotDto
            {
                IdFacturaCliente = 11,
                ProyectoId = 78,
                MontoTotal = 200_000,
                Estado = "Emitida"
            });
        repo.Setup(r => r.MarcarPagadaAsync(1, 11, It.IsAny<DateOnly>(), "CHEQUE", null, null, 80_000, 4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        repo.Setup(r => r.RecalcularResumenProyectoAsync(1, 78, null, 4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var svc = new PagoClienteServicio(repo.Object, CrearSesionSinTransaccionActiva(new Mock<IDbTransaction>()).Object);

        var result = await svc.MarcarPagadaAsync(
            1,
            new PagoClienteMarcarPagadaSolicitud
            {
                IdFacturaCliente = 11,
                MetodoPago = "cheque",
                MontoPagado = 80_000,
                UsuarioAccion = 4
            });

        Assert.True(result.Success);
        repo.VerifyAll();
    }

    [Fact]
    public async Task MarcarPagada_monto_mayor_total_retorna_error_sin_transaccion()
    {
        var repo = new Mock<IPagoClienteRepositorio>();
        repo.Setup(r => r.ObtenerFacturaParaPagoAsync(1, 12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagoClienteFacturaSnapshotDto
            {
                IdFacturaCliente = 12,
                ProyectoId = 79,
                MontoTotal = 50_000,
                Estado = "Emitida"
            });

        var sesion = CrearSesionSinTransaccionActiva(new Mock<IDbTransaction>());
        var svc = new PagoClienteServicio(repo.Object, sesion.Object);

        var result = await svc.MarcarPagadaAsync(
            1,
            new PagoClienteMarcarPagadaSolicitud
            {
                IdFacturaCliente = 12,
                MetodoPago = "EFECTIVO",
                MontoPagado = 60_000,
                UsuarioAccion = 4
            });

        Assert.False(result.Success);
        sesion.Verify(s => s.BeginTransaction(), Times.Never);
        repo.Verify(r => r.MarcarPagadaAsync(
                It.IsAny<long>(),
                It.IsAny<long>(),
                It.IsAny<DateOnly>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<decimal>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MarcarPorPagar_requiere_factura_pagada_y_recalcula()
    {
        var repo = new Mock<IPagoClienteRepositorio>();
        repo.Setup(r => r.ObtenerFacturaParaPagoAsync(1, 13, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagoClienteFacturaSnapshotDto
            {
                IdFacturaCliente = 13,
                ProyectoId = 80,
                MontoTotal = 90_000,
                MontoPagado = 90_000,
                Estado = "Pagada"
            });
        repo.Setup(r => r.MarcarPorPagarAsync(1, 13, 6, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        repo.Setup(r => r.RecalcularResumenProyectoAsync(1, 80, null, 6, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var tx = new Mock<IDbTransaction>();
        var sesion = CrearSesionSinTransaccionActiva(tx);
        var svc = new PagoClienteServicio(repo.Object, sesion.Object);

        var result = await svc.MarcarPorPagarAsync(
            1,
            new PagoClienteMarcarPorPagarSolicitud
            {
                IdFacturaCliente = 13,
                UsuarioAccion = 6
            });

        Assert.True(result.Success);
        sesion.Verify(s => s.Commit(), Times.Once);
        repo.VerifyAll();
    }
}
