'use strict';

let pagosClienteCache = [];
let filtroPagoCliente = 'TODOS';
let pagoClientePuedePagar = false;

const metodosPagoCliente = [
    { value: 'TRANSFERENCIA', text: 'Transferencia' },
    { value: 'EFECTIVO', text: 'Efectivo' },
    { value: 'CHEQUE', text: 'Cheque' },
    { value: 'WEBPAY', text: 'Webpay' },
    { value: 'TARJETA', text: 'Tarjeta' },
    { value: 'OTRO', text: 'Otro' }
];

function inicializarPagoCliente() {
    const page = document.getElementById('pagoClientePage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';

    document.querySelectorAll('.pago-cliente-filtro').forEach(function (btn) {
        btn.addEventListener('click', function () {
            filtroPagoCliente = btn.dataset.estado || 'TODOS';
            actualizarBotonesFiltroPagoCliente();
            pintarTablaPagosCliente(filtrarPagosCliente(pagosClienteCache));
        });
    });

    document.getElementById('btnExportarPagosCliente')?.addEventListener('click', exportarPagosCliente);
    cargarPermisosPagoCliente(listarPagosCliente);
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', inicializarPagoCliente);
} else {
    inicializarPagoCliente();
}

function listarPagosCliente() {
    fetchGetJsonSinLoading('PagoCliente/Listar', function (datos) {
        pagosClienteCache = Array.isArray(datos) ? datos.map(normalizarPagoCliente) : [];
        actualizarResumenPagosCliente(pagosClienteCache);
        pintarTablaPagosCliente(filtrarPagosCliente(pagosClienteCache));
    }, function () {
        const tbody = document.getElementById('tbodyPagosCliente');
        if (tbody) {
            tbody.innerHTML = '<tr><td colspan="10" class="text-center text-danger py-4">No se pudo cargar la cobranza.</td></tr>';
        }
    });
}

function cargarPermisosPagoCliente(callback) {
    fetchGetJsonSinLoading('Auth/Menu', function (menu) {
        pagoClientePuedePagar = Array.isArray(menu)
            && menu.some(function (item) {
                return String(item.codigo || '').toUpperCase() === 'FACTURACLIENTE.PAY'
                    && Number(item.puedeVer || 0) === 1;
            });

        if (typeof callback === 'function') {
            callback();
        }
    }, function () {
        pagoClientePuedePagar = false;
        if (typeof callback === 'function') {
            callback();
        }
    });
}

function pintarTablaPagosCliente(datos) {
    const tbody = document.getElementById('tbodyPagosCliente');
    if (!tbody) return;

    if ($.fn.DataTable.isDataTable('#tablaPagosCliente')) {
        $('#tablaPagosCliente').DataTable().destroy();
    }

    if (!Array.isArray(datos) || datos.length === 0) {
        tbody.innerHTML = '<tr><td colspan="10" class="text-center text-muted py-4">No hay facturas para el filtro seleccionado.</td></tr>';
        return;
    }

    tbody.innerHTML = datos.map(function (item) {
        return `
            <tr>
                <td>
                    <div class="fw-semibold">${pagoClienteEsc(item.codigo)}</div>
                    <div class="small text-muted">${pagoClienteEsc(item.numeroDocumento || item.tipoDocumento || '-')}</div>
                </td>
                <td>${pagoClienteEsc(item.cliente)}</td>
                <td>
                    <div>${pagoClienteEsc(item.proyectoCodigo)}</div>
                    <div class="small text-muted">${pagoClienteEsc(item.proyectoNombre)}</div>
                </td>
                <td>${pagoClienteEsc(formatearFechaPagoCliente(item.fechaEmision))}</td>
                <td>${pagoClienteEsc(formatearFechaPagoCliente(item.fechaVencimiento))}</td>
                <td class="text-end">${pagoClienteEsc(formatearMonedaPagoCliente(item.montoTotal, item.moneda))}</td>
                <td class="text-end">${pagoClienteEsc(formatearMonedaPagoCliente(item.montoPagado, item.moneda))}</td>
                <td class="text-end">${pagoClienteEsc(formatearMonedaPagoCliente(item.saldoPendiente, item.moneda))}</td>
                <td>${renderEstadoPagoCliente(item)}</td>
                <td class="text-end">${renderAccionesPagoCliente(item)}</td>
            </tr>`;
    }).join('');

    $('#tablaPagosCliente').DataTable(obtenerConfiguracionDataTables({
        pageLength: 10,
        lengthChange: false,
        order: [[4, 'asc']],
        columnDefs: [{ orderable: false, searchable: false, targets: [9] }]
    }));
}

function abrirModalPagoCliente(idFacturaCliente) {
    if (!pagoClientePuedePagar) {
        mostrarError('No tienes permiso para registrar pagos de clientes.');
        return;
    }

    const item = buscarPagoCliente(idFacturaCliente);
    if (!item) {
        mostrarError('No se encontro la factura seleccionada.');
        return;
    }

    const fechaHoy = obtenerFechaInputPagoCliente();
    const montoDefault = item.estadoCobro === 'PARCIAL' && item.montoPagado > 0 ? item.montoPagado : item.montoTotal;
    const metodos = metodosPagoCliente.map(function (metodo) {
        return `<option value="${pagoClienteAttr(metodo.value)}">${pagoClienteEsc(metodo.text)}</option>`;
    }).join('');

    Swal.fire({
        title: 'Registrar pago de cliente',
        html: `
            <div class="text-start">
                <div class="mb-2 small text-muted">${pagoClienteEsc(item.codigo)} · ${pagoClienteEsc(item.cliente)}</div>
                <label class="form-label">Fecha de pago</label>
                <input type="date" id="swalPagoClienteFecha" class="form-control mb-3" value="${pagoClienteAttr(fechaHoy)}">
                <label class="form-label">Monto pagado</label>
                <input type="number" id="swalPagoClienteMonto" class="form-control mb-3" min="0.01" step="0.01" value="${pagoClienteAttr(montoDefault)}">
                <label class="form-label">Metodo de pago</label>
                <select id="swalPagoClienteMetodo" class="form-select mb-3">${metodos}</select>
                <label class="form-label">Referencia</label>
                <input type="text" id="swalPagoClienteReferencia" class="form-control mb-3" maxlength="160">
                <label class="form-label">Observacion</label>
                <textarea id="swalPagoClienteNotas" class="form-control" rows="2" maxlength="500"></textarea>
            </div>`,
        icon: 'question',
        showCancelButton: true,
        confirmButtonText: 'Marcar pago',
        cancelButtonText: 'Cancelar',
        preConfirm: function () {
            const fechaPago = document.getElementById('swalPagoClienteFecha')?.value || '';
            const montoPagado = Number(document.getElementById('swalPagoClienteMonto')?.value || 0);
            const metodoPago = document.getElementById('swalPagoClienteMetodo')?.value || '';
            const referenciaPago = document.getElementById('swalPagoClienteReferencia')?.value || '';
            const notasPago = document.getElementById('swalPagoClienteNotas')?.value || '';

            if (!fechaPago) {
                Swal.showValidationMessage('Debes indicar la fecha de pago.');
                return false;
            }

            if (!Number.isFinite(montoPagado) || montoPagado <= 0) {
                Swal.showValidationMessage('El monto pagado debe ser mayor a cero.');
                return false;
            }

            if (montoPagado > item.montoTotal) {
                Swal.showValidationMessage('El monto pagado no puede superar el total de la factura.');
                return false;
            }

            if (!metodoPago) {
                Swal.showValidationMessage('Debes seleccionar un metodo de pago.');
                return false;
            }

            return {
                fechaPago: fechaPago,
                montoPagado: montoPagado,
                metodoPago: metodoPago,
                referenciaPago: referenciaPago.trim(),
                notasPago: notasPago.trim()
            };
        }
    }).then(function (result) {
        if (!result.isConfirmed) return;

        fetchPostJson('PagoCliente/MarcarPagada', {
            idFacturaCliente: item.idFacturaCliente,
            fechaPago: result.value.fechaPago,
            montoPagado: result.value.montoPagado,
            metodoPago: result.value.metodoPago,
            referenciaPago: result.value.referenciaPago,
            notasPago: result.value.notasPago
        }, function (resp) {
            if (!resp?.success) {
                mostrarError(resp?.message || 'No se pudo registrar el pago.');
                return;
            }

            mostrarExito('Pago de cliente registrado.');
            listarPagosCliente();
        });
    });
}

function marcarPagoClientePorPagar(idFacturaCliente) {
    if (!pagoClientePuedePagar) {
        mostrarError('No tienes permiso para revertir pagos de clientes.');
        return;
    }

    const id = Number(idFacturaCliente || 0);
    if (id <= 0) {
        mostrarError('No se pudo identificar la factura.');
        return;
    }

    confirmar('Deseas volver esta factura a pago pendiente?', 'Revertir pago', function () {
        fetchPostJson('PagoCliente/MarcarPorPagar', { idFacturaCliente: id }, function (resp) {
            if (!resp?.success) {
                mostrarError(resp?.message || 'No se pudo revertir el pago.');
                return;
            }

            mostrarExito('Factura marcada como pendiente.');
            listarPagosCliente();
        });
    });
}

function renderAccionesPagoCliente(item) {
    if (!pagoClientePuedePagar) {
        return '<span class="badge text-bg-light text-muted">Solo lectura</span>';
    }

    if (item.estadoCobro === 'PAGADO' || item.estadoCobro === 'PARCIAL') {
        return `
            <div class="d-flex flex-wrap justify-content-end gap-2">
                <button type="button" class="btn btn-sm btn-outline-primary" onclick="abrirModalPagoCliente(${item.idFacturaCliente})">Editar pago</button>
                <button type="button" class="btn btn-sm btn-outline-warning" onclick="marcarPagoClientePorPagar(${item.idFacturaCliente})">Revertir</button>
            </div>`;
    }

    if (item.estado === 'Borrador') {
        return '<button type="button" class="btn btn-sm btn-outline-secondary" disabled>Borrador</button>';
    }

    return `<button type="button" class="btn btn-sm btn-primary" onclick="abrirModalPagoCliente(${item.idFacturaCliente})">Marcar pago</button>`;
}

function renderEstadoPagoCliente(item) {
    if (item.estadoCobro === 'PAGADO') {
        const detalle = item.fechaPago ? `<div class="small text-muted mt-1">${pagoClienteEsc(formatearFechaPagoCliente(item.fechaPago))}</div>` : '';
        return `<span class="badge text-bg-success">Pagada</span>${detalle}`;
    }

    if (item.estadoCobro === 'PARCIAL') {
        return '<span class="badge text-bg-info">Pago parcial</span>';
    }

    if (item.estadoCobro === 'VENCIDO') {
        const dias = Number(item.diasAtraso || 0);
        return `<span class="badge text-bg-danger">Vencida</span><div class="small text-danger mt-1">${dias} dia${dias === 1 ? '' : 's'} de atraso</div>`;
    }

    return '<span class="badge text-bg-warning">Pendiente</span>';
}

function actualizarResumenPagosCliente(datos) {
    const lista = Array.isArray(datos) ? datos : [];
    const pendientes = lista.filter(x => x.estadoCobro === 'PENDIENTE' || x.estadoCobro === 'PARCIAL');
    const vencidas = lista.filter(x => x.estadoCobro === 'VENCIDO');
    const pagadas = lista.filter(x => x.estadoCobro === 'PAGADO');
    const saldo = lista.reduce((total, item) => total + Number(item.saldoPendiente || 0), 0);

    setTextPagoCliente('resumenPagoClienteFacturas', lista.length);
    setTextPagoCliente('resumenPagoClientePendientes', pendientes.length);
    setTextPagoCliente('resumenPagoClienteVencidas', vencidas.length);
    setTextPagoCliente('resumenPagoClientePagadas', pagadas.length);
    setTextPagoCliente('resumenPagoClienteSaldo', formatearMonedaPagoCliente(saldo, 'CLP'));
}

function filtrarPagosCliente(datos) {
    const lista = Array.isArray(datos) ? datos : [];
    if (filtroPagoCliente === 'PAGADO') {
        return lista.filter(x => x.estadoCobro === 'PAGADO');
    }

    if (filtroPagoCliente === 'PENDIENTE') {
        return lista.filter(x => x.estadoCobro === 'PENDIENTE' || x.estadoCobro === 'PARCIAL');
    }

    if (filtroPagoCliente === 'VENCIDO') {
        return lista.filter(x => x.estadoCobro === 'VENCIDO');
    }

    return lista;
}

function actualizarBotonesFiltroPagoCliente() {
    document.querySelectorAll('.pago-cliente-filtro').forEach(function (btn) {
        const activo = (btn.dataset.estado || 'TODOS') === filtroPagoCliente;
        btn.classList.toggle('btn-primary', activo);
        btn.classList.toggle('btn-outline-secondary', !activo);
    });
}

function exportarPagosCliente() {
    const filas = filtrarPagosCliente(pagosClienteCache).map(function (item) {
        return {
            Factura: item.codigo,
            Documento: item.numeroDocumento || '',
            Cliente: item.cliente,
            Proyecto: item.proyectoCodigo,
            Emision: formatearFechaPagoCliente(item.fechaEmision),
            Vencimiento: formatearFechaPagoCliente(item.fechaVencimiento),
            Total: item.montoTotal,
            Pagado: item.montoPagado,
            Saldo: item.saldoPendiente,
            Estado: item.estadoCobro,
            Metodo: item.metodoPago,
            Referencia: item.referenciaPago
        };
    });

    descargarCsvPagoCliente(`pagos-clientes-${obtenerFechaInputPagoCliente()}.csv`, filas);
}

function descargarCsvPagoCliente(nombreArchivo, filas) {
    if (!Array.isArray(filas) || filas.length === 0) {
        mostrarError('No hay datos para exportar.');
        return;
    }

    const headers = Object.keys(filas[0]);
    const csv = [
        headers.join(';'),
        ...filas.map(fila => headers.map(header => escaparCsvPagoCliente(fila[header])).join(';'))
    ].join('\n');

    const blob = new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = nombreArchivo;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);
}

function escaparCsvPagoCliente(valor) {
    const texto = String(valor ?? '');
    if (texto.includes(';') || texto.includes('"') || texto.includes('\n')) {
        return `"${texto.replace(/"/g, '""')}"`;
    }

    return texto;
}

function normalizarPagoCliente(item) {
    return {
        idFacturaCliente: Number(pagoClienteRead(item, 'idFacturaCliente') || 0),
        codigo: String(pagoClienteRead(item, 'codigo') || ''),
        numeroDocumento: String(pagoClienteRead(item, 'numeroDocumento') || ''),
        tipoFactura: String(pagoClienteRead(item, 'tipoFactura') || ''),
        tipoDocumento: String(pagoClienteRead(item, 'tipoDocumento') || ''),
        proyectoId: Number(pagoClienteRead(item, 'proyectoId') || 0),
        proyectoCodigo: String(pagoClienteRead(item, 'proyectoCodigo') || ''),
        proyectoNombre: String(pagoClienteRead(item, 'proyectoNombre') || ''),
        clienteId: Number(pagoClienteRead(item, 'clienteId') || 0),
        cliente: String(pagoClienteRead(item, 'cliente') || ''),
        cotizacionCodigo: String(pagoClienteRead(item, 'cotizacionCodigo') || ''),
        fechaEmision: pagoClienteRead(item, 'fechaEmision'),
        fechaVencimiento: pagoClienteRead(item, 'fechaVencimiento'),
        fechaEnvioCliente: pagoClienteRead(item, 'fechaEnvioCliente'),
        fechaPago: pagoClienteRead(item, 'fechaPago'),
        moneda: String(pagoClienteRead(item, 'moneda') || 'CLP'),
        montoTotal: Number(pagoClienteRead(item, 'montoTotal') || 0),
        montoPagado: Number(pagoClienteRead(item, 'montoPagado') || 0),
        saldoPendiente: Number(pagoClienteRead(item, 'saldoPendiente') || 0),
        estado: String(pagoClienteRead(item, 'estado') || ''),
        estadoCobro: String(pagoClienteRead(item, 'estadoCobro') || '').toUpperCase(),
        diasAtraso: Number(pagoClienteRead(item, 'diasAtraso') || 0),
        metodoPago: String(pagoClienteRead(item, 'metodoPago') || ''),
        referenciaPago: String(pagoClienteRead(item, 'referenciaPago') || ''),
        notasPago: String(pagoClienteRead(item, 'notasPago') || '')
    };
}

function buscarPagoCliente(idFacturaCliente) {
    const id = Number(idFacturaCliente || 0);
    return pagosClienteCache.find(x => x.idFacturaCliente === id);
}

function pagoClienteRead(obj, prop) {
    if (!obj) return null;
    if (obj[prop] !== undefined && obj[prop] !== null) return obj[prop];
    const pascal = prop.charAt(0).toUpperCase() + prop.slice(1);
    return obj[pascal] !== undefined && obj[pascal] !== null ? obj[pascal] : null;
}

function formatearMonedaPagoCliente(valor, moneda) {
    const numero = Number(valor || 0);
    const codigo = String(moneda || 'CLP').toUpperCase();
    try {
        return numero.toLocaleString('es-CL', {
            style: 'currency',
            currency: codigo,
            maximumFractionDigits: codigo === 'CLP' ? 0 : 2
        });
    } catch {
        return numero.toLocaleString('es-CL', { maximumFractionDigits: 2 });
    }
}

function formatearFechaPagoCliente(valor) {
    const fecha = parsearFechaPagoCliente(valor);
    return fecha ? fecha.toLocaleDateString('es-CL') : '-';
}

function parsearFechaPagoCliente(valor) {
    if (!valor) return null;
    if (typeof valor === 'string') {
        const match = valor.match(/^(\d{4})-(\d{2})-(\d{2})/);
        if (match) {
            return new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]));
        }
    }

    const fecha = new Date(valor);
    return Number.isNaN(fecha.getTime()) ? null : fecha;
}

function obtenerFechaInputPagoCliente() {
    const hoy = new Date();
    const year = hoy.getFullYear();
    const month = String(hoy.getMonth() + 1).padStart(2, '0');
    const day = String(hoy.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

function setTextPagoCliente(id, value) {
    const el = document.getElementById(id);
    if (el) {
        el.textContent = value ?? '';
    }
}

function pagoClienteEsc(value) {
    return escapeHtmlGeneric(value == null ? '' : String(value));
}

function pagoClienteAttr(value) {
    return escapeAttrGeneric(value == null ? '' : String(value));
}
