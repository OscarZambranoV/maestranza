'use strict';

let modalPlan = null;
let listaPlanesCache = [];

function normalizarPlan(raw) {
    const r = raw || {};
    return {
        id: Number(r.id || r.Id || 0),
        plan: r.plan ?? r.Plan ?? '',
        titulo: r.titulo ?? r.Titulo ?? '',
        descripcion: r.descripcion || r.Descripcion || '',
        montoMensualReferencia: Number(r.montoMensualReferencia ?? r.MontoMensualReferencia ?? 0),
        limiteUsuariosReferencia: (function () {
            const v = r.limiteUsuariosReferencia ?? r.LimiteUsuariosReferencia;
            if (v === undefined || v === null || v === '') {
                return null;
            }
            const n = Number(v);
            return Number.isFinite(n) ? n : null;
        })(),
        orden: Number(r.orden ?? r.Orden ?? 0),
        activo: Number(r.activo ?? r.Activo ?? 1) === 1
    };
}

function formatoCupoCatalogo(raw) {
    if (raw === null || raw === undefined || raw === '') {
        return '<span class="text-muted">Sin tope</span>';
    }
    const n = Number(raw);
    if (!Number.isFinite(n)) {
        return '<span class="text-muted">Sin tope</span>';
    }
    return escapeHtmlGeneric(String(n));
}

function formatoMontoCl(monto) {
    const n = Number(monto);
    if (!Number.isFinite(n)) return '-';
    try {
        return n.toLocaleString('es-CL', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
    } catch {
        return String(n);
    }
}

function listarPlanes() {
    fetch(mzBuildUrl('PlanAdmin/Listar'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({
            Accept: 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (datos) {
            listaPlanesCache = Array.isArray(datos) ? datos : [];
            pintarTablaPlanes(listaPlanesCache);
        })
        .catch(function () {
            mostrarError('No se pudo cargar el listado de planes.');
            listaPlanesCache = [];
            pintarTablaPlanes([]);
        });
}

function pintarTablaPlanes(datos) {
    const tbody = document.getElementById('tbodyPlanes');
    const badge = document.getElementById('badgeConteoPlanes');
    if (badge) badge.textContent = Array.isArray(datos) ? String(datos.length) : '0';
    if (!tbody) return;

    if ($.fn.DataTable.isDataTable('#tablaPlanes')) {
        $('#tablaPlanes').DataTable().destroy();
    }

    if (!Array.isArray(datos) || datos.length === 0) {
        tbody.innerHTML =
            '<tr><td colspan="8" class="text-center text-muted py-4">No hay planes registrados. Ejecuta el script <code>sql/plan_suscripcion_catalogo.sql</code> en la base de datos.</td></tr>';
        return;
    }

    tbody.innerHTML = datos
        .map(function (raw) {
            const p = normalizarPlan(raw);
            const desc = p.descripcion ? escapeHtmlGeneric(p.descripcion) : '<span class="text-muted">-</span>';
            const activoBadge = p.activo
                ? '<span class="badge bg-success">Si</span>'
                : '<span class="badge bg-secondary">No</span>';
            return `
            <tr>
                <td><span class="fw-semibold">${escapeHtmlGeneric(p.plan)}</span></td>
                <td>${escapeHtmlGeneric(p.titulo || p.plan)}</td>
                <td class="small">${desc}</td>
                <td class="text-end">${escapeHtmlGeneric(formatoMontoCl(p.montoMensualReferencia))}</td>
                <td class="text-end">${formatoCupoCatalogo(p.limiteUsuariosReferencia)}</td>
                <td class="text-end">${escapeHtmlGeneric(String(p.orden))}</td>
                <td>${activoBadge}</td>
                <td class="text-end">
                    <button type="button" class="btn btn-sm btn-outline-primary me-1" onclick="editarPlan(${p.id})">Editar</button>
                    <button type="button" class="btn btn-sm btn-outline-danger" onclick="eliminarPlan(${p.id})">Eliminar</button>
                </td>
            </tr>`;
        })
        .join('');

    $('#tablaPlanes').DataTable({
        pageLength: 15,
        lengthChange: false,
        searching: true,
        order: [[5, 'asc']],
        language: {
            search: 'Buscar',
            zeroRecords: 'Sin resultados',
            info: 'Mostrando _START_ a _END_ de _TOTAL_',
            infoEmpty: 'Sin planes',
            paginate: {
                first: 'Primero',
                last: 'Ultimo',
                next: 'Siguiente',
                previous: 'Anterior'
            }
        }
    });
}

function abrirModalNuevoPlan() {
    set('idPlan', '0');
    set('textoPlanSuscripcion', '');
    set('tituloPlan', '');
    set('descripcionPlan', '');
    set('montoPlan', '0');
    set('ordenPlan', '0');
    set('limiteUsuariosRefPlan', '');
    const chk = document.getElementById('activoPlan');
    if (chk) chk.checked = true;
    const titulo = document.getElementById('modalPlanLabel');
    if (titulo) titulo.innerHTML = '<i class="mdi mdi-layers-outline me-2"></i>Nuevo plan';
    if (modalPlan) modalPlan.show();
}

function editarPlan(id) {
    const planId = Number(id || 0);
    if (planId <= 0) return;
    fetch(`${mzBuildUrl('PlanAdmin/Obtener')}?id=${planId}`, {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({
            Accept: 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            if (r.status === 404) {
                mostrarError('El plan no existe o fue inhabilitado.');
                return null;
            }
            return r.json();
        })
        .then(function (data) {
            if (!data) return;
            const p = normalizarPlan(data);
            set('idPlan', String(p.id));
            set('textoPlanSuscripcion', p.plan);
            set('tituloPlan', p.titulo || '');
            set('descripcionPlan', p.descripcion);
            set('montoPlan', String(p.montoMensualReferencia));
            set(
                'limiteUsuariosRefPlan',
                p.limiteUsuariosReferencia !== null && p.limiteUsuariosReferencia !== undefined ? String(p.limiteUsuariosReferencia) : ''
            );
            set('ordenPlan', String(p.orden));
            const chk = document.getElementById('activoPlan');
            if (chk) chk.checked = p.activo;
            const titulo = document.getElementById('modalPlanLabel');
            if (titulo) titulo.innerHTML = '<i class="mdi mdi-layers-outline me-2"></i>Editar plan';
            if (modalPlan) modalPlan.show();
        })
        .catch(function () {
            mostrarError('No se pudo obtener el plan.');
        });
}

function guardarPlan() {
    const idPlan = Number(get('idPlan') || 0);
    const planTexto = (get('textoPlanSuscripcion') || '').trim();
    if (!planTexto) {
        mostrarError('Plan es obligatorio (igual que SuscripcionTenant.Plan).');
        return;
    }
    const tituloVal = (get('tituloPlan') || '').trim();
    const monto = Number(get('montoPlan') || 0);
    const orden = Number(get('ordenPlan') || 0);
    const limTxt = (get('limiteUsuariosRefPlan') || '').trim();
    var limPayload = limTxt === '' ? null : parseInt(limTxt, 10);
    if (limTxt !== '' && (!Number.isFinite(limPayload) || limPayload < 1)) {
        mostrarError('El cupo referencia debe ser un entero mayor o igual a 1.');
        return;
    }
    const activo = document.getElementById('activoPlan') ? document.getElementById('activoPlan').checked : true;

    const payload = {
        idPlan,
        plan: planTexto,
        titulo: tituloVal || null,
        descripcion: get('descripcionPlan') || null,
        montoMensualReferencia: Number.isFinite(monto) ? monto : 0,
        limiteUsuariosReferencia: limTxt === '' ? null : limPayload,
        orden: Number.isFinite(orden) ? orden : 0,
        activo
    };

    fetchPostJsonSinLoading('PlanAdmin/Guardar', payload, function (res) {
        if (!res || res.success !== true) {
            if (res && res.message) mostrarError(res.message);
            return;
        }
        mostrarExito('Plan guardado');
        if (modalPlan) modalPlan.hide();
        listarPlanes();
    });
}

function eliminarPlan(id) {
    const planId = Number(id || 0);
    if (planId <= 0) return;
    confirmar(
        'Se inhabilitara la fila en el catalogo. No podras eliminarla si alguna SuscripcionTenant sigue usando el mismo texto Plan.',
        'Eliminar plan',
        function () {
            fetchPostJsonSinLoading(
                'PlanAdmin/Eliminar',
                { idPlan: planId },
                function (res) {
                    if (!res || res.success !== true) {
                        if (res && res.message) mostrarError(res.message);
                        return;
                    }
                    mostrarExito('Plan eliminado del catalogo');
                    listarPlanes();
                }
            );
        }
    );
}

window.editarPlan = editarPlan;
window.eliminarPlan = eliminarPlan;

function inicializarPlanAdmin() {
    const el = document.getElementById('planAdminPage');
    if (!el) return;

    modalPlan = typeof bootstrap !== 'undefined' ? new bootstrap.Modal(document.getElementById('modalPlan')) : null;

    const btnNuevo = document.getElementById('btnNuevoPlan');
    if (btnNuevo) btnNuevo.addEventListener('click', abrirModalNuevoPlan);
    const btnGuardar = document.getElementById('btnGuardarPlan');
    if (btnGuardar) btnGuardar.addEventListener('click', guardarPlan);

    listarPlanes();
}

if (typeof window !== 'undefined') {
    window.inicializarPlanAdmin = inicializarPlanAdmin;
}
