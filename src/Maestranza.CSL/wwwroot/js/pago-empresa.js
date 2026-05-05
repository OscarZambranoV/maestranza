'use strict';

const MZ_CSRF_COOKIE = 'XSRF-TOKEN';
const MZ_CSRF_HEADER = 'X-CSRF-TOKEN';

function mzBuildUrl(path) {
    const hdf = document.getElementById('hdfOculto');
    let raiz = hdf ? hdf.value : '';
    raiz = raiz.replace(/^\/+|\/+$/g, '');
    path = String(path || '').replace(/^\/+/, '');
    const base = `${window.location.protocol}//${window.location.host}`;
    return raiz ? `${base}/${raiz}/${path}` : `${base}/${path}`;
}

function construirUrl(path) {
    return mzBuildUrl(path);
}

function obtenerCookieMZ(nombre) {
    const cookie = document.cookie
        .split(';')
        .map((row) => row.trim())
        .find((row) => row.startsWith(`${nombre}=`));
    if (!cookie) return '';
    return decodeURIComponent(cookie.substring(nombre.length + 1));
}

function mzHeadersCsrf(extra = {}) {
    const token = obtenerCookieMZ(MZ_CSRF_COOKIE);
    if (!token) return extra;
    return { ...extra, [MZ_CSRF_HEADER]: token };
}

function manejarRespuestaNoAutorizada(response) {
    if (!response) return false;
    if (response.status === 401 || response.status === 440) {
        window.location.href = mzBuildUrl('Auth/Login');
        return true;
    }
    return false;
}

function mostrarLoadingPagoMZ(visible) {
    const el = document.getElementById('divLoading');
    if (!el) return;
    el.style.display = visible ? 'flex' : 'none';
}

function mostrarLoading(visible) {
    mostrarLoadingPagoMZ(!!visible);
}

function escapeHtmlGeneric(value) {
    const div = document.createElement('div');
    div.textContent = value ?? '';
    return div.innerHTML;
}

function escapeAttrGeneric(value) {
    return escapeHtmlGeneric(value).replace(/"/g, '&quot;').replace(/'/g, '&#39;');
}

function mostrarError(mensaje, titulo = 'Error') {
    if (typeof Swal !== 'undefined') {
        Swal.fire({ icon: 'error', title: titulo, text: mensaje, confirmButtonColor: '#2c5282' });
    } else {
        alert(`${titulo}: ${mensaje}`);
    }
}

function mostrarExito(mensaje = 'Operacion realizada correctamente') {
    if (typeof Swal !== 'undefined') {
        Swal.fire({
            position: 'top-end',
            icon: 'success',
            title: mensaje,
            showConfirmButton: false,
            timer: 1800
        });
    }
}

function confirmar(mensaje, titulo, callback) {
    if (typeof Swal === 'undefined') {
        if (confirm(mensaje)) callback?.();
        return;
    }
    Swal.fire({
        title: titulo,
        html: mensaje,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#2c5282',
        cancelButtonColor: '#e74c3c',
        confirmButtonText: 'Confirmar',
        cancelButtonText: 'Cancelar'
    }).then((result) => {
        if (result.isConfirmed && callback) callback();
    });
}

async function fetchGetJsonSinLoading(url, callback) {
    try {
        const response = await fetch(construirUrl(url), {
            credentials: 'same-origin',
            headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
        });
        if (manejarRespuestaNoAutorizada(response)) return;

        const contentType = (response.headers.get('content-type') || '').toLowerCase();
        const bodyText = await response.text();

        if (!response.ok) {
            let extracted = '';
            try {
                if (contentType.includes('application/json')) {
                    const j = JSON.parse(bodyText);
                    const cand = [j.detail, j.title, j.message, j.error].find(
                        (x) => x !== undefined && x !== null && String(x).trim() !== ''
                    );
                    if (cand !== undefined && cand !== null) {
                        extracted = String(cand).trim();
                    } else if (j.errors && typeof j.errors === 'object') {
                        extracted = JSON.stringify(j.errors).slice(0, 400);
                    }
                }
            } catch {
                /* intentar texto / titulo HTML */
            }
            let msg = extracted;
            if (!msg) {
                const m = bodyText.match(/<title[^>]*>([^<]*)<\/title>/i);
                if (m && m[1]) {
                    msg = m[1].trim();
                }
            }
            if (!msg) {
                const plano = bodyText.replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim();
                if (plano.length > 0) {
                    msg = plano.slice(0, 400) + (plano.length > 400 ? '...' : '');
                }
            }
            if (!msg) {
                msg = `HTTP ${response.status}${response.statusText ? ' ' + response.statusText : ''}`.trim();
            }
            throw new Error(msg);
        }

        if (!contentType.includes('application/json')) {
            const plano = bodyText.replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim();
            const detalle = plano ? plano.slice(0, 280) : 'cuerpo vacio o HTML';
            throw new Error(`Se esperaba JSON; servidor envio: ${detalle}`);
        }

        const data = JSON.parse(bodyText);
        if (callback) callback(data);
    } catch (e) {
        console.error(e);
        const msj = e instanceof Error && e.message ? e.message : String(e);
        mostrarError(msj, 'Error');
    }
}

async function fetchPostJson(url, datos, callback, onFinally) {
    try {
        mostrarLoading(true);
        const response = await fetch(construirUrl(url), {
            method: 'POST',
            credentials: 'same-origin',
            headers: mzHeadersCsrf({
                'Content-Type': 'application/json',
                Accept: 'application/json'
            }),
            body: JSON.stringify(datos)
        });
        if (manejarRespuestaNoAutorizada(response)) return;
        const contentType = response.headers.get('content-type') || '';
        const bodyText = await response.text();
        if (!response.ok) {
            let msg = `Error (${response.status})`;
            try {
                if (contentType.includes('application/json')) {
                    const j = JSON.parse(bodyText);
                    const cand = [j.detail, j.message, j.title, j.error].find(
                        (x) => x !== undefined && x !== null && String(x).trim() !== ''
                    );
                    msg = cand !== undefined ? String(cand).trim() : msg;
                }
            } catch {
                msg = bodyText || msg;
            }
            throw new Error(msg);
        }
        const data = contentType.includes('application/json') ? JSON.parse(bodyText) : null;
        if (callback) callback(data);
    } catch (e) {
        console.error(e);
        mostrarError(e?.message || 'Error al enviar datos al servidor');
        if (callback) callback({ success: false, message: e?.message || 'Error de red' });
    } finally {
        if (typeof onFinally === 'function') onFinally();
        mostrarLoading(false);
    }
}

var pagosEmpresaCache = [];
var pagoHistorialCache = [];
var pagoConfigModal = null;
var pagoHistorialModal = null;
var pagoHistorialEmpresaId = 0;
var pagoHistorialAnio = new Date().getFullYear();
var filtroEstadoPagoEmpresa = 'TODOS';

var mesesPagoEmpresa = [
    'Enero',
    'Febrero',
    'Marzo',
    'Abril',
    'Mayo',
    'Junio',
    'Julio',
    'Agosto',
    'Septiembre',
    'Octubre',
    'Noviembre',
    'Diciembre'
];

var metodosPagoEmpresa = [
    { value: 'TRANSFERENCIA', text: 'Transferencia' },
    { value: 'EFECTIVO', text: 'Efectivo' },
    { value: 'CHEQUE', text: 'Cheque' },
    { value: 'WEBPAY', text: 'Webpay' },
    { value: 'TARJETA', text: 'Tarjeta' },
    { value: 'OTRO', text: 'Otro' }
];

function inicializarPagoEmpresa() {
    const page = document.getElementById('pagoEmpresaPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    const configModalEl = document.getElementById('pagoConfigModal');
    const historialModalEl = document.getElementById('pagoHistorialModal');

    if (!configModalEl || !historialModalEl) {
        return;
    }

    page.dataset.initialized = 'true';

    if (configModalEl && typeof bootstrap !== 'undefined') {
        pagoConfigModal = bootstrap.Modal.getOrCreateInstance(configModalEl);
    }

    if (historialModalEl && typeof bootstrap !== 'undefined') {
        pagoHistorialModal = bootstrap.Modal.getOrCreateInstance(historialModalEl);
    }

    inicializarSelectorAnioPago();
    document.getElementById('btnGuardarPagoConfig')?.addEventListener('click', guardarConfiguracionPagoEmpresa);
    document.getElementById('pagoConfigTipoPago')?.addEventListener('change', actualizarVisibilidadMesPago);
    document.getElementById('pagoHistorialAnio')?.addEventListener('change', cambiarAnioHistorialPago);
    document.getElementById('btnSeleccionarPendientesPago')?.addEventListener('click', seleccionarPendientesHistorialPago);
    document.getElementById('btnMarcarSeleccionPagada')?.addEventListener('click', marcarSeleccionHistorialPagada);
    document.getElementById('btnExportarPagosEmpresa')?.addEventListener('click', exportarResumenPagosEmpresa);
    document.getElementById('btnExportarHistorialPago')?.addEventListener('click', exportarHistorialPagosEmpresa);
    document.getElementById('chkPagoHistorialTodos')?.addEventListener('change', alternarSeleccionHistorialPago);

    document.querySelectorAll('.pago-filtro-estado').forEach(function (btn) {
        btn.addEventListener('click', function () {
            filtroEstadoPagoEmpresa = btn.dataset.estado || 'TODOS';
            actualizarBotonesFiltroPagoEmpresa();
            pintarTablaPagosEmpresas(filtrarPagosEmpresa(pagosEmpresaCache));
        });
    });

    listarPagosEmpresas();
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', inicializarPagoEmpresa);
} else {
    inicializarPagoEmpresa();
}

function listarPagosEmpresas() {
    fetchGetJsonSinLoading('PagoEmpresa/Listar', function (datos) {
        pagosEmpresaCache = Array.isArray(datos) ? datos : [];
        actualizarResumenPagosEmpresa(pagosEmpresaCache);
        pintarTablaPagosEmpresas(filtrarPagosEmpresa(pagosEmpresaCache));
    });
}

function pintarTablaPagosEmpresas(datos) {
    const tbody = document.getElementById('tbodyPagosEmpresas');
    if (!tbody) return;

    if ($.fn.DataTable.isDataTable('#tablaPagosEmpresas')) {
        $('#tablaPagosEmpresas').DataTable().destroy();
    }

    if (!Array.isArray(datos) || datos.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">No hay empresas para el filtro seleccionado.</td></tr>';
        return;
    }

    tbody.innerHTML = datos.map(function (raw) {
        const item = normalizarPagoEmpresa(raw);
        const empresa = `
            <button type="button" class="btn btn-link p-0 text-start text-decoration-none" onclick="abrirHistorialPagosEmpresa(${item.idEmpresa})">
                <span class="fw-semibold d-block">${escapeHtmlGeneric(item.nombreEmpresa)}</span>
                <span class="small text-muted d-block">${escapeHtmlGeneric(item.codigoEmpresa)}</span>
            </button>`;

        return `
            <tr>
                <td>${empresa}</td>
                <td>${escapeHtmlGeneric(formatearPlanPago(item.planPago))}</td>
                <td>${escapeHtmlGeneric(formatearDiaCobro(item))}</td>
                <td>${formatearFechaPagoEmpresa(item.fechaCobroActual)}</td>
                <td>${renderUltimoPago(item)}</td>
                <td>${renderEstadoCobro(item)}</td>
                <td class="text-end">${renderAccionesPagoEmpresa(item)}</td>
            </tr>`;
    }).join('');

    $('#tablaPagosEmpresas').DataTable({
        pageLength: 10,
        lengthChange: false,
        searching: true,
        order: [[0, 'asc']],
        language: {
            search: 'Buscar',
            zeroRecords: 'Sin resultados',
            info: 'Mostrando _START_ a _END_ de _TOTAL_',
            infoEmpty: 'Sin empresas',
            paginate: {
                first: 'Primero',
                last: 'Ultimo',
                next: 'Siguiente',
                previous: 'Anterior'
            }
        }
    });
}

function abrirHistorialPagosEmpresa(idEmpresa, mostrarModal = true) {
    const id = Number(idEmpresa || 0);
    if (id <= 0) {
        mostrarError('No se pudo abrir el historial de la empresa.');
        return;
    }

    pagoHistorialEmpresaId = id;
    const empresa = buscarEmpresaPago(id);
    const titulo = document.getElementById('pagoHistorialModalLabel');
    const resumen = document.getElementById('pagoHistorialResumen');
    const tbody = document.getElementById('tbodyPagoHistorial');

    if (titulo) {
        titulo.textContent = empresa ? `Historial de pagos - ${obtenerValor(empresa, 'nombreEmpresa', 'NombreEmpresa')}` : 'Historial de pagos';
    }

    if (resumen) {
        resumen.textContent = empresa
            ? `${obtenerValor(empresa, 'codigoEmpresa', 'CodigoEmpresa') || ''} | ${formatearDiaCobro(normalizarPagoEmpresa(empresa))}`
            : '';
    }

    if (tbody) {
        tbody.innerHTML = '<tr><td colspan="9" class="text-center text-muted py-4">Cargando historial...</td></tr>';
    }

    if (mostrarModal) {
        pagoHistorialModal?.show();
    }

    fetchGetJsonSinLoading(`PagoEmpresa/Historial?idEmpresa=${encodeURIComponent(id)}&anio=${encodeURIComponent(pagoHistorialAnio)}`, function (datos) {
        pagoHistorialCache = Array.isArray(datos) ? datos.map(normalizarPagoEmpresa) : [];
        pintarHistorialPagosEmpresa(pagoHistorialCache);
    });
}

function pintarHistorialPagosEmpresa(datos) {
    const tbody = document.getElementById('tbodyPagoHistorial');
    if (!tbody) return;

    const chkTodos = document.getElementById('chkPagoHistorialTodos');
    if (chkTodos) {
        chkTodos.checked = false;
    }

    if (!Array.isArray(datos) || datos.length === 0) {
        tbody.innerHTML = '<tr><td colspan="9" class="text-center text-muted py-4">Esta empresa aun no tiene pagos registrados.</td></tr>';
        return;
    }

    tbody.innerHTML = datos.map(function (item) {
        const comprobante = item.numeroComprobante
            ? escapeHtmlGeneric(item.numeroComprobante)
            : '<span class="text-muted">-</span>';
        const metodo = item.metodoPago
            ? `<div class="small text-muted">${escapeHtmlGeneric(formatearMetodoPago(item.metodoPago))}</div>`
            : '';

        return `
            <tr>
                <td>
                    <input type="checkbox" class="form-check-input chk-pago-periodo" value="${escapeAttrGeneric(item.periodo)}" data-id-empresa="${item.idEmpresa}">
                </td>
                <td>${escapeHtmlGeneric(formatearPeriodoPago(item))}</td>
                <td>${formatearMonedaPagoEmpresa(item.monto)}</td>
                <td>${escapeHtmlGeneric(formatearPlanPago(item.planPago))}</td>
                <td>${formatearFechaPagoEmpresa(item.fechaVencimiento)}</td>
                <td>${renderUltimoPago(item)}${metodo}</td>
                <td>${comprobante}</td>
                <td>${renderEstadoCobro(item)}</td>
                <td class="text-end">${renderAccionesFactura(item)}</td>
            </tr>`;
    }).join('');
}

function abrirConfiguracionPagoEmpresa(idEmpresa) {
    const id = Number(idEmpresa || 0);
    const empresa = buscarEmpresaPago(id);
    if (!empresa) {
        mostrarError('No se encontro la empresa seleccionada.');
        return;
    }

    const item = normalizarPagoEmpresa(empresa);
    setValuePagoEmpresa('pagoConfigIdEmpresa', item.idEmpresa);
    setValuePagoEmpresa('pagoConfigEmpresa', `${item.nombreEmpresa} (${item.codigoEmpresa})`);
    setValuePagoEmpresa('pagoConfigTipoPago', item.planPago === 'ANUAL' ? 'ANUAL' : 'MENSUAL');
    setValuePagoEmpresa('pagoConfigDiaPago', item.diaPagoDefault || 5);
    setValuePagoEmpresa('pagoConfigMesPago', item.mesPagoDefault || 1);
    const chkIni = document.getElementById('pagoConfigPrimerMesInmediato');
    if (chkIni) {
        chkIni.checked = !!item.cobroPrimerMesInmediato;
    }
    actualizarVisibilidadMesPago();
    pagoConfigModal?.show();
}

function guardarConfiguracionPagoEmpresa() {
    const payload = {
        idEmpresa: Number(document.getElementById('pagoConfigIdEmpresa')?.value || 0),
        tipoPagoDefault: document.getElementById('pagoConfigTipoPago')?.value || '',
        diaPagoDefault: Number(document.getElementById('pagoConfigDiaPago')?.value || 0),
        mesPagoDefault: Number(document.getElementById('pagoConfigMesPago')?.value || 1),
        cobroPrimerMesInmediato: document.getElementById('pagoConfigPrimerMesInmediato')?.checked === true
    };

    if (payload.idEmpresa <= 0) {
        mostrarError('Debes seleccionar una empresa valida.');
        return;
    }

    if (payload.tipoPagoDefault !== 'MENSUAL' && payload.tipoPagoDefault !== 'ANUAL') {
        mostrarError('Debes seleccionar pago mensual o anual.');
        return;
    }

    if (payload.diaPagoDefault < 1 || payload.diaPagoDefault > 31) {
        mostrarError('El dia de pago debe estar entre 1 y 31.');
        return;
    }

    if (payload.mesPagoDefault < 1 || payload.mesPagoDefault > 12) {
        mostrarError('El mes de pago anual debe estar entre 1 y 12.');
        return;
    }

    fetchPostJson('PagoEmpresa/GuardarConfiguracion', payload, function (resp) {
        if (!resp?.success) {
            mostrarError(resp?.message || 'No se pudo guardar la configuracion de pago.');
            return;
        }

        pagoConfigModal?.hide();
        mostrarExito('Configuracion de pago guardada.');
        listarPagosEmpresas();
    });
}

function marcarFacturaPagada(idEmpresa, periodo, planPago) {
    const item = buscarPeriodoHistorial(idEmpresa, periodo) || normalizarPagoEmpresa({
        idEmpresa: idEmpresa,
        periodo: periodo,
        planPago: planPago
    });

    abrirModalPagoPeriodos([item]);
}

function marcarSeleccionHistorialPagada() {
    const seleccion = obtenerPeriodosSeleccionados();
    if (seleccion.length === 0) {
        mostrarError('Selecciona al menos un periodo.');
        return;
    }

    abrirModalPagoPeriodos(seleccion);
}

function abrirModalPagoPeriodos(periodos) {
    const seleccion = Array.isArray(periodos) ? periodos.filter(x => x && x.idEmpresa > 0 && x.periodo) : [];
    if (seleccion.length === 0) {
        mostrarError('No se pudo identificar el periodo de pago.');
        return;
    }

    const planActual = normalizarPlanParaPanel(seleccion[0].planPago);
    const fechaHoy = obtenerFechaInputHoy();
    const metodos = metodosPagoEmpresa.map(function (metodo) {
        return `<option value="${escapeAttrGeneric(metodo.value)}">${escapeHtmlGeneric(metodo.text)}</option>`;
    }).join('');

    Swal.fire({
        title: seleccion.length === 1 ? 'Confirmar pago' : `Confirmar ${seleccion.length} pagos`,
        html: `
            <div class="text-start">
                <label class="form-label">Fecha de pago</label>
                <input type="date" id="swalFechaPagoEmpresa" class="form-control mb-3" value="${escapeAttrGeneric(fechaHoy)}">
                <label class="form-label">Modalidad</label>
                <select id="swalModalidadPago" class="form-select mb-3">
                    <option value="MENSUAL" ${planActual === 'MENSUAL' ? 'selected' : ''}>Mensual</option>
                    <option value="ANUAL" ${planActual === 'ANUAL' ? 'selected' : ''}>Anual</option>
                </select>
                <label class="form-label">Metodo de pago</label>
                <select id="swalMetodoPagoEmpresa" class="form-select mb-3">${metodos}</select>
                <label class="form-label">Numero de comprobante</label>
                <input type="text" id="swalComprobantePagoEmpresa" class="form-control mb-3" maxlength="100">
                <label class="form-label">Observacion</label>
                <textarea id="swalObservacionPagoEmpresa" class="form-control" rows="2" maxlength="300"></textarea>
            </div>`,
        icon: 'question',
        showCancelButton: true,
        confirmButtonText: 'Marcar pagado',
        cancelButtonText: 'Cancelar',
        preConfirm: function () {
            const fechaPago = document.getElementById('swalFechaPagoEmpresa')?.value || '';
            const planPago = document.getElementById('swalModalidadPago')?.value || '';
            const metodoPago = document.getElementById('swalMetodoPagoEmpresa')?.value || '';
            const numeroComprobante = document.getElementById('swalComprobantePagoEmpresa')?.value || '';
            const observacion = document.getElementById('swalObservacionPagoEmpresa')?.value || '';

            if (!fechaPago) {
                Swal.showValidationMessage('Debes indicar la fecha de pago.');
                return false;
            }

            if (planPago !== 'MENSUAL' && planPago !== 'ANUAL') {
                Swal.showValidationMessage('Debes seleccionar pago mensual o anual.');
                return false;
            }

            if (!metodoPago) {
                Swal.showValidationMessage('Debes seleccionar un metodo de pago.');
                return false;
            }

            return {
                fechaPago: fechaPago,
                planPago: planPago,
                metodoPago: metodoPago,
                numeroComprobante: numeroComprobante.trim(),
                observacion: observacion.trim()
            };
        }
    }).then(async function (result) {
        if (!result.isConfirmed) return;

        for (const item of seleccion) {
            const resp = await postPagoEmpresa('PagoEmpresa/MarcarPagada', {
                idEmpresa: item.idEmpresa,
                periodo: item.periodo,
                fechaPago: result.value.fechaPago,
                planPago: result.value.planPago,
                metodoPago: result.value.metodoPago,
                numeroComprobante: result.value.numeroComprobante,
                observacion: result.value.observacion
            });

            if (!resp?.success) {
                mostrarError(resp?.message || 'No se pudo actualizar el estado de pago.');
                return;
            }
        }

        mostrarExito(seleccion.length === 1 ? 'Pago marcado como realizado.' : 'Pagos marcados como realizados.');
        recargarPanelPagoEmpresa();
    });
}

function marcarFacturaPorPagar(idEmpresa, periodo) {
    const id = Number(idEmpresa || 0);
    const periodoPago = String(periodo || '').trim();
    if (id <= 0 || !periodoPago) {
        mostrarError('No se pudo identificar el periodo de pago.');
        return;
    }

    confirmar('Deseas volver este periodo a pago pendiente?', 'Revertir pago', function () {
        fetchPostJson('PagoEmpresa/MarcarPorPagar', {
            idEmpresa: id,
            periodo: periodoPago
        }, function (resp) {
            if (!resp?.success) {
                mostrarError(resp?.message || 'No se pudo actualizar el estado de pago.');
                return;
            }

            mostrarExito('Pago marcado como pendiente.');
            recargarPanelPagoEmpresa();
        });
    });
}

function recargarPanelPagoEmpresa() {
    listarPagosEmpresas();
    if (pagoHistorialEmpresaId > 0 && document.getElementById('pagoHistorialModal')?.classList.contains('show')) {
        abrirHistorialPagosEmpresa(pagoHistorialEmpresaId, false);
    }
}

function renderAccionesPagoEmpresa(item) {
    return `
        <div class="d-flex flex-wrap justify-content-end gap-2">
            <button type="button" class="btn btn-sm btn-outline-secondary" onclick="abrirConfiguracionPagoEmpresa(${item.idEmpresa})">
                Configurar
            </button>
            ${renderAccionesFactura(item)}
        </div>`;
}

function renderAccionesFactura(item) {
    if (!item.periodo) {
        return '<button type="button" class="btn btn-sm btn-outline-secondary" disabled>Sin periodo</button>';
    }

    if (item.estadoCobro === 'PAGADO') {
        return `<button type="button" class="btn btn-sm btn-outline-warning" onclick="marcarFacturaPorPagar(${item.idEmpresa}, '${escapeAttrGeneric(item.periodo)}')">Revertir</button>`;
    }

    return `<button type="button" class="btn btn-sm btn-primary" onclick="marcarFacturaPagada(${item.idEmpresa}, '${escapeAttrGeneric(item.periodo)}', '${escapeAttrGeneric(item.planPago)}')">Marcar pago</button>`;
}

function renderEstadoCobro(item) {
    if (item.estadoCobro === 'PAGADO') {
        return '<span class="badge text-bg-success">Pago realizado</span>';
    }

    const atraso = Number(item.diasAtraso || 0);
    const clase = atraso > 5 ? 'danger' : 'warning';
    const detalle = atraso > 0
        ? `<div class="small text-${clase} mt-1">${atraso} dia${atraso === 1 ? '' : 's'} de atraso</div>`
        : '';
    const alertaConfig = item.tienePlanActivo !== 1
        ? '<div class="small text-danger mt-1">Falta plan activo</div>'
        : '';

    return `<span class="badge text-bg-${clase}">Pago pendiente</span>${detalle}${alertaConfig}`;
}

function renderUltimoPago(item) {
    if (!item.fechaPago) {
        return '<span class="text-muted">Sin pago</span>';
    }

    return formatearFechaPagoEmpresa(item.fechaPago);
}

function actualizarResumenPagosEmpresa(datos) {
    const normalizados = (datos || []).map(normalizarPagoEmpresa);
    const pendientes = normalizados.filter(x => x.estadoCobro !== 'PAGADO');
    const atrasados = pendientes.filter(x => Number(x.diasAtraso || 0) > 0);
    const realizados = normalizados.filter(x => x.estadoCobro === 'PAGADO');
    const montoPendiente = pendientes.reduce((total, item) => total + Number(item.monto || 0), 0);

    setTextPagoEmpresa('resumenEmpresasActivos', normalizados.length);
    setTextPagoEmpresa('resumenPagosPendientes', pendientes.length);
    setTextPagoEmpresa('resumenPagosAtrasados', atrasados.length);
    setTextPagoEmpresa('resumenPagosRealizados', realizados.length);
    setTextPagoEmpresa('resumenMontoPendiente', formatearMonedaPagoEmpresa(montoPendiente));
}

function filtrarPagosEmpresa(datos) {
    const normalizados = (datos || []).map(normalizarPagoEmpresa);
    if (filtroEstadoPagoEmpresa === 'PAGADO') {
        return normalizados.filter(x => x.estadoCobro === 'PAGADO');
    }

    if (filtroEstadoPagoEmpresa === 'PENDIENTE') {
        return normalizados.filter(x => x.estadoCobro !== 'PAGADO');
    }

    if (filtroEstadoPagoEmpresa === 'ATRASADO') {
        return normalizados.filter(x => x.estadoCobro !== 'PAGADO' && Number(x.diasAtraso || 0) > 0);
    }

    return normalizados;
}

function actualizarBotonesFiltroPagoEmpresa() {
    document.querySelectorAll('.pago-filtro-estado').forEach(function (btn) {
        const activo = (btn.dataset.estado || 'TODOS') === filtroEstadoPagoEmpresa;
        btn.classList.toggle('btn-primary', activo);
        btn.classList.toggle('btn-outline-secondary', !activo);
    });
}

function seleccionarPendientesHistorialPago() {
    document.querySelectorAll('.chk-pago-periodo').forEach(function (chk) {
        const item = buscarPeriodoHistorial(chk.dataset.idEmpresa, chk.value);
        chk.checked = !!item && item.estadoCobro !== 'PAGADO';
    });
}

function alternarSeleccionHistorialPago(event) {
    const checked = !!event.target.checked;
    document.querySelectorAll('.chk-pago-periodo').forEach(function (chk) {
        chk.checked = checked;
    });
}

function obtenerPeriodosSeleccionados() {
    return Array.from(document.querySelectorAll('.chk-pago-periodo:checked'))
        .map(function (chk) {
            return buscarPeriodoHistorial(chk.dataset.idEmpresa, chk.value);
        })
        .filter(Boolean);
}

function cambiarAnioHistorialPago(event) {
    pagoHistorialAnio = Number(event.target.value || new Date().getFullYear());
    if (pagoHistorialEmpresaId > 0) {
        abrirHistorialPagosEmpresa(pagoHistorialEmpresaId, false);
    }
}

function inicializarSelectorAnioPago() {
    const select = document.getElementById('pagoHistorialAnio');
    if (!select) return;

    const actual = new Date().getFullYear();
    const opciones = [];
    for (let anio = actual - 3; anio <= actual + 1; anio++) {
        opciones.push(`<option value="${anio}" ${anio === actual ? 'selected' : ''}>${anio}</option>`);
    }
    select.innerHTML = opciones.join('');
    pagoHistorialAnio = actual;
}

function actualizarVisibilidadMesPago() {
    const tipoPago = document.getElementById('pagoConfigTipoPago')?.value || '';
    const contenedor = document.getElementById('pagoConfigMesContainer');
    if (!contenedor) return;

    contenedor.style.display = tipoPago === 'ANUAL' ? '' : 'none';
}

function exportarResumenPagosEmpresa() {
    const filas = filtrarPagosEmpresa(pagosEmpresaCache).map(function (raw) {
        const item = normalizarPagoEmpresa(raw);
        return {
            Empresa: item.nombreEmpresa,
            Codigo: item.codigoEmpresa,
            Modalidad: formatearPlanPago(item.planPago),
            DiaCobro: formatearDiaCobro(item),
            CobroActual: formatearFechaPagoEmpresa(item.fechaCobroActual),
            UltimoPago: item.fechaPago ? formatearFechaPagoEmpresa(item.fechaPago) : '',
            Estado: item.estadoCobro,
            DiasAtraso: item.diasAtraso,
            Monto: item.monto
        };
    });

    descargarCsvPagoEmpresa(`pagos-empresas-${obtenerFechaInputHoy()}.csv`, filas);
}

function exportarHistorialPagosEmpresa() {
    const empresa = buscarEmpresaPago(pagoHistorialEmpresaId);
    const nombre = empresa ? normalizarPagoEmpresa(empresa).codigoEmpresa : 'empresa';
    const filas = (pagoHistorialCache || []).map(function (item) {
        return {
            Periodo: formatearPeriodoPago(item),
            Monto: item.monto,
            Modalidad: formatearPlanPago(item.planPago),
            Vencimiento: formatearFechaPagoEmpresa(item.fechaVencimiento),
            Pago: item.fechaPago ? formatearFechaPagoEmpresa(item.fechaPago) : '',
            Metodo: formatearMetodoPago(item.metodoPago),
            Comprobante: item.numeroComprobante,
            Observacion: item.observacion,
            Estado: item.estadoCobro,
            DiasAtraso: item.diasAtraso
        };
    });

    descargarCsvPagoEmpresa(`historial-pagos-${nombre}-${pagoHistorialAnio}.csv`, filas);
}

function descargarCsvPagoEmpresa(nombreArchivo, filas) {
    if (!Array.isArray(filas) || filas.length === 0) {
        mostrarError('No hay datos para exportar.');
        return;
    }

    const headers = Object.keys(filas[0]);
    const csv = [
        headers.join(';'),
        ...filas.map(fila => headers.map(header => escaparCsvPagoEmpresa(fila[header])).join(';'))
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

function escaparCsvPagoEmpresa(valor) {
    const texto = String(valor ?? '');
    if (texto.includes(';') || texto.includes('"') || texto.includes('\n')) {
        return `"${texto.replace(/"/g, '""')}"`;
    }

    return texto;
}

function normalizarPagoEmpresa(item) {
    const estadoCobroRaw = String(obtenerValor(item, 'estadoCobro', 'EstadoCobro') || '').toUpperCase();
    const estadoPagoRaw = String(obtenerValor(item, 'estadoPago', 'EstadoPago') || '').toUpperCase();
    const planPago = normalizarPlanParaPanel(obtenerValor(item, 'planPago', 'PlanPago'));

    return {
        idFactura: Number(obtenerValor(item, 'idFactura', 'IdFactura') || 0),
        idEmpresa: Number(obtenerValor(item, 'idEmpresa', 'IdEmpresa') || 0),
        codigoEmpresa: String(obtenerValor(item, 'codigoEmpresa', 'CodigoEmpresa') || ''),
        nombreEmpresa: String(obtenerValor(item, 'nombreEmpresa', 'NombreEmpresa') || ''),
        numeroFactura: String(obtenerValor(item, 'numeroFactura', 'NumeroFactura') || ''),
        tienePlanActivo: Number(obtenerValor(item, 'tienePlanActivo', 'TienePlanActivo') || 0),
        monto: Number(obtenerValor(item, 'monto', 'Monto') || 0),
        estadoPago: estadoPagoRaw || 'POR_PAGAR',
        estadoCobro: estadoCobroRaw || (estadoPagoRaw === 'PAGADA' ? 'PAGADO' : 'PENDIENTE'),
        planPago: planPago,
        diaPagoDefault: Number(obtenerValor(item, 'diaPagoDefault', 'DiaPagoDefault') || 5),
        mesPagoDefault: Number(obtenerValor(item, 'mesPagoDefault', 'MesPagoDefault') || 1),
        cobroPrimerMesInmediato: !!(obtenerValor(item, 'cobroPrimerMesInmediato', 'CobroPrimerMesInmediato')),
        fechaFactura: obtenerValor(item, 'fechaFactura', 'FechaFactura'),
        fechaVencimiento: obtenerValor(item, 'fechaVencimiento', 'FechaVencimiento'),
        fechaPago: obtenerValor(item, 'fechaPago', 'FechaPago'),
        periodo: normalizarFechaIsoPagoEmpresa(obtenerValor(item, 'periodo', 'Periodo') || obtenerValor(item, 'fechaCobroActual', 'FechaCobroActual') || obtenerValor(item, 'fechaVencimiento', 'FechaVencimiento')),
        fechaCobroActual: obtenerValor(item, 'fechaCobroActual', 'FechaCobroActual') || obtenerValor(item, 'periodo', 'Periodo') || obtenerValor(item, 'fechaVencimiento', 'FechaVencimiento'),
        metodoPago: String(obtenerValor(item, 'metodoPago', 'MetodoPago') || ''),
        numeroComprobante: String(obtenerValor(item, 'numeroComprobante', 'NumeroComprobante') || ''),
        observacion: String(obtenerValor(item, 'observacion', 'Observacion') || ''),
        diasAtraso: Number(obtenerValor(item, 'diasAtraso', 'DiasAtraso') || 0)
    };
}

function buscarEmpresaPago(idEmpresa) {
    const id = Number(idEmpresa || 0);
    return pagosEmpresaCache.find(function (item) {
        return Number(obtenerValor(item, 'idEmpresa', 'IdEmpresa') || 0) === id;
    });
}

function buscarPeriodoHistorial(idEmpresa, periodo) {
    const id = Number(idEmpresa || 0);
    const periodoNormalizado = normalizarFechaIsoPagoEmpresa(periodo);
    return (pagoHistorialCache || []).find(function (item) {
        return item.idEmpresa === id && item.periodo === periodoNormalizado;
    });
}

function obtenerValor(obj, propCamel, propPascal) {
    if (!obj) return null;
    if (obj[propCamel] !== undefined && obj[propCamel] !== null) return obj[propCamel];
    if (obj[propPascal] !== undefined && obj[propPascal] !== null) return obj[propPascal];
    return null;
}

function normalizarPlanParaPanel(planPago) {
    const valor = String(planPago || '').trim().toUpperCase();
    return valor === 'ANUAL' ? 'ANUAL' : 'MENSUAL';
}

function formatearPlanPago(planPago) {
    return normalizarPlanParaPanel(planPago) === 'MENSUAL' ? 'Mensual' : 'Anual';
}

function formatearDiaCobro(item) {
    const dia = Number(item.diaPagoDefault || 5);
    if (normalizarPlanParaPanel(item.planPago) === 'MENSUAL') {
        return `Dia ${dia} de cada mes`;
    }

    const mes = mesesPagoEmpresa[Math.max(0, Math.min(11, Number(item.mesPagoDefault || 1) - 1))];
    return `Dia ${dia} de ${mes}`;
}

function formatearPeriodoPago(item) {
    const fecha = parsearFechaPagoEmpresa(item.periodo || item.fechaCobroActual);
    if (!fecha) return '-';
    const mes = mesesPagoEmpresa[fecha.getMonth()] || '';
    return `${mes} ${fecha.getFullYear()}`;
}

function formatearMetodoPago(metodoPago) {
    const valor = String(metodoPago || '').toUpperCase();
    const metodo = metodosPagoEmpresa.find(x => x.value === valor);
    return metodo ? metodo.text : valor;
}

function formatearMonedaPagoEmpresa(valor) {
    const number = Number(valor || 0);
    return number.toLocaleString('es-CL', { style: 'currency', currency: 'CLP', maximumFractionDigits: 0 });
}

function formatearFechaPagoEmpresa(valor) {
    const fecha = parsearFechaPagoEmpresa(valor);
    if (!fecha) return '-';
    return fecha.toLocaleDateString('es-CL');
}

function parsearFechaPagoEmpresa(valor) {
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

function normalizarFechaIsoPagoEmpresa(valor) {
    if (!valor) return '';
    if (typeof valor === 'string') {
        const match = valor.match(/^(\d{4})-(\d{2})-(\d{2})/);
        if (match) {
            return `${match[1]}-${match[2]}-${match[3]}`;
        }
    }

    const fecha = parsearFechaPagoEmpresa(valor);
    if (!fecha) return '';
    const year = fecha.getFullYear();
    const month = String(fecha.getMonth() + 1).padStart(2, '0');
    const day = String(fecha.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

function obtenerFechaInputHoy() {
    const hoy = new Date();
    const year = hoy.getFullYear();
    const month = String(hoy.getMonth() + 1).padStart(2, '0');
    const day = String(hoy.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

function setValuePagoEmpresa(id, value) {
    const input = document.getElementById(id);
    if (input) {
        input.value = value ?? '';
    }
}

function setTextPagoEmpresa(id, value) {
    const el = document.getElementById(id);
    if (el) {
        el.textContent = value ?? '';
    }
}

function postPagoEmpresa(url, payload) {
    return new Promise(function (resolve) {
        fetchPostJson(url, payload, function (resp) {
            resolve(resp);
        });
    });
}


