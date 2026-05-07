'use strict';

let dashTablaPendientes = null;
let dashTablaRecientes = null;

function dashEsc(value) {
    return typeof escapeHtmlGeneric === 'function'
        ? escapeHtmlGeneric(value == null ? '' : String(value))
        : String(value ?? '');
}

function dashAttr(value) {
    return typeof escapeAttrGeneric === 'function'
        ? escapeAttrGeneric(value == null ? '' : String(value))
        : dashEsc(value).replace(/"/g, '&quot;');
}

function dashRead(data, name) {
    if (!data) return '';
    return data[name] ?? data[name.charAt(0).toUpperCase() + name.slice(1)] ?? '';
}

function dashNumber(value) {
    return Number(value || 0).toLocaleString('es-CL');
}

function dashMoney(value) {
    return Number(value || 0).toLocaleString('es-CL', {
        style: 'currency',
        currency: 'CLP',
        maximumFractionDigits: 0
    });
}

function dashFecha(value) {
    if (!value) return '-';
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return String(value);
    return d.toLocaleDateString('es-CL');
}

function dashSetText(id, value) {
    const el = document.getElementById(id);
    if (el) el.textContent = value;
}

function dashDestroyTables() {
    if (dashTablaPendientes && window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaDashboardPendientes')) {
        dashTablaPendientes.destroy();
        dashTablaPendientes = null;
    }

    if (dashTablaRecientes && window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaDashboardRecientes')) {
        dashTablaRecientes.destroy();
        dashTablaRecientes = null;
    }
}

function dashRenderMetricas(metricas) {
    const m = metricas || {};
    dashSetText('dashPendientesAprobacion', dashNumber(dashRead(m, 'pendientesAprobacion')));
    dashSetText('dashBadgePendientes', dashNumber(dashRead(m, 'pendientesAprobacion')));
    dashSetText('dashEnAprobacion', dashNumber(dashRead(m, 'enAprobacion')));
    dashSetText('dashAprobadas', dashNumber(dashRead(m, 'aprobadas')));
    dashSetText('dashTotalOportunidades', dashNumber(dashRead(m, 'totalOportunidades')));
}

function dashRenderPendientes(pendientes) {
    const body = document.getElementById('tablaDashboardPendientesBody');
    if (!body) return;

    if (!pendientes.length) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin propuestas pendientes.</td></tr>';
        return;
    }

    body.innerHTML = pendientes.map(function (p) {
        const oportunidadId = Number(dashRead(p, 'oportunidadId') || 0);
        const flujoId = dashRead(p, 'flujoId') || `OP-${oportunidadId}`;
        return `<tr>
            <td class="text-nowrap">
                <a class="fw-semibold text-decoration-none" href="${dashAttr(construirUrl('Proyectos'))}">${dashEsc(dashRead(p, 'codigo'))}</a>
            </td>
            <td>
                <div class="fw-semibold">${dashEsc(dashRead(p, 'titulo'))}</div>
                <div class="small text-muted">${dashEsc(dashRead(p, 'responsable'))} - ${dashEsc(flujoId)}</div>
            </td>
            <td>${dashEsc(dashRead(p, 'cliente'))}</td>
            <td>
                <div>${dashEsc(dashRead(p, 'departamentoAprobador'))}</div>
                <div class="small text-muted">${dashEsc(dashRead(p, 'rolRequerido') || 'Admin/Jefe')}</div>
            </td>
            <td class="text-end text-nowrap">${dashEsc(dashMoney(dashRead(p, 'montoEstimado')))}</td>
            <td class="text-nowrap">${dashEsc(dashFecha(dashRead(p, 'plazoRespuesta')))}</td>
            <td class="text-end text-nowrap">
                <button type="button" class="btn btn-sm btn-success" data-action="aprobar" data-id="${dashAttr(oportunidadId)}">
                    <i class="mdi mdi-check"></i> Aprobar
                </button>
                <button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="rechazar" data-id="${dashAttr(oportunidadId)}">
                    <i class="mdi mdi-close"></i> Rechazar
                </button>
            </td>
        </tr>`;
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        const config = typeof obtenerConfiguracionDataTables === 'function'
            ? obtenerConfiguracionDataTables({ pageLength: 8, lengthChange: false, order: [[5, 'asc']], columnDefs: [{ targets: 6, orderable: false, searchable: false }] })
            : { pageLength: 8, lengthChange: false, order: [[5, 'asc']] };
        dashTablaPendientes = $('#tablaDashboardPendientes').DataTable(config);
    }
}

function dashRenderRecientes(recientes) {
    const body = document.getElementById('tablaDashboardRecientesBody');
    if (!body) return;

    if (!recientes.length) {
        body.innerHTML = '<tr><td colspan="3" class="text-muted text-center py-3">Sin actividad reciente.</td></tr>';
        return;
    }

    body.innerHTML = recientes.map(function (r) {
        return `<tr>
            <td>
                <div class="fw-semibold">${dashEsc(dashRead(r, 'codigo'))}</div>
                <div class="small text-muted">${dashEsc(dashRead(r, 'titulo'))}</div>
            </td>
            <td><span class="badge bg-light text-dark border">${dashEsc(dashRead(r, 'faseActual'))}</span></td>
            <td class="text-end text-nowrap">${dashEsc(dashMoney(dashRead(r, 'monto')))}</td>
        </tr>`;
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        const config = typeof obtenerConfiguracionDataTables === 'function'
            ? obtenerConfiguracionDataTables({ pageLength: 6, lengthChange: false, searching: false, info: false, order: [[0, 'desc']], columnDefs: [] })
            : { pageLength: 6, lengthChange: false, searching: false, info: false };
        dashTablaRecientes = $('#tablaDashboardRecientes').DataTable(config);
    }
}

function dashCargar() {
    fetchGetJsonSinLoading('Home/DashboardComercial', function (resp) {
        const pendientes = resp?.pendientesAprobacion || resp?.PendientesAprobacion || [];
        const recientes = resp?.recientes || resp?.Recientes || [];

        dashDestroyTables();
        dashRenderMetricas(resp?.metricas || resp?.Metricas || {});
        dashRenderPendientes(pendientes);
        dashRenderRecientes(recientes);
    }, function () {
        const pendientesBody = document.getElementById('tablaDashboardPendientesBody');
        const recientesBody = document.getElementById('tablaDashboardRecientesBody');
        if (pendientesBody) pendientesBody.innerHTML = '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar el dashboard.</td></tr>';
        if (recientesBody) recientesBody.innerHTML = '<tr><td colspan="3" class="text-danger text-center py-3">No se pudo cargar la actividad.</td></tr>';
    });
}

function dashEjecutarAccion(oportunidadId, accion) {
    const aprobar = accion === 'aprobar';
    const endpoint = aprobar ? 'Proyectos/AprobarOportunidad' : 'Proyectos/RechazarOportunidad';
    const titulo = aprobar ? 'Aprobar propuesta' : 'Rechazar propuesta';
    const mensaje = aprobar
        ? 'La oportunidad quedara aprobada para continuar hacia cotizacion.'
        : 'La oportunidad volvera a borrador para que el trabajador pueda corregirla.';

    confirmar(mensaje, titulo, function () {
        fetchPostJsonSinLoading(endpoint, { oportunidadId: Number(oportunidadId || 0), comentario: null }, function (resp) {
            if (!resp || !resp.success) {
                mostrarError(resp?.message || 'No se pudo actualizar la propuesta.');
                return;
            }

            mostrarExito(aprobar ? 'Propuesta aprobada' : 'Propuesta rechazada');
            dashCargar();
        });
    });
}

function inicializarDashboardComercial() {
    const page = document.getElementById('dashboardComercialPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    document.getElementById('tablaDashboardPendientesBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        dashEjecutarAccion(btn.getAttribute('data-id'), btn.getAttribute('data-action'));
    });

    dashCargar();
}

window.inicializarDashboardComercial = inicializarDashboardComercial;
