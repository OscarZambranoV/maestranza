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

function mzHeadersCsrf(extra = {}) {
    const cookie = document.cookie
        .split(';')
        .map((row) => row.trim())
        .find((row) => row.startsWith(`${MZ_CSRF_COOKIE}=`));
    const token = cookie ? decodeURIComponent(cookie.substring(MZ_CSRF_COOKIE.length + 1)) : '';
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

function escapeHtmlPlanAdmin(value) {
    const div = document.createElement('div');
    div.textContent = value ?? '';
    return div.innerHTML;
}

function mostrarError(mensaje, titulo = 'Error') {
    if (typeof Swal !== 'undefined') {
        Swal.fire({ icon: 'error', title: titulo, text: mensaje, confirmButtonColor: '#2c5282' });
    } else {
        alert(`${titulo}: ${mensaje}`);
    }
}

function mostrarExito(mensaje) {
    if (typeof Swal !== 'undefined') {
        Swal.fire({
            position: 'top-end',
            icon: 'success',
            title: mensaje || 'Listo',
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
        text: mensaje,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#2c5282',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'Confirmar',
        cancelButtonText: 'Cancelar'
    }).then(function (r) {
        if (r.isConfirmed && callback) callback();
    });
}

async function fetchPostJsonPlanAdmin(url, datos, callback) {
    try {
        const response = await fetch(mzBuildUrl(url), {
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
        let data = null;
        if (contentType.includes('application/json') && bodyText) {
            try {
                data = JSON.parse(bodyText);
            } catch {
                data = null;
            }
        }

        if (!response.ok) {
            const msg =
                (data && (data.message || data.title)) ||
                bodyText ||
                `Error (${response.status})`;
            throw new Error(typeof msg === 'string' ? msg : 'Error del servidor');
        }

        if (callback) callback(data);
    } catch (e) {
        console.error(e);
        mostrarError(e?.message || 'Error al enviar datos');
        if (callback) callback({ success: false });
    }
}

function get(id) {
    const el = document.getElementById(id);
    return el ? el.value : '';
}

function set(id, v) {
    const el = document.getElementById(id);
    if (el) el.value = v ?? '';
}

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
        orden: Number(r.orden ?? r.Orden ?? 0),
        activo: Number(r.activo ?? r.Activo ?? 1) === 1
    };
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
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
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
            '<tr><td colspan="7" class="text-center text-muted py-4">No hay planes registrados. Ejecuta el script <code>sql/plan_suscripcion_catalogo.sql</code> en la base de datos.</td></tr>';
        return;
    }

    tbody.innerHTML = datos
        .map(function (raw) {
            const p = normalizarPlan(raw);
            const desc = p.descripcion ? escapeHtmlPlanAdmin(p.descripcion) : '<span class="text-muted">-</span>';
            const activoBadge = p.activo
                ? '<span class="badge bg-success">Si</span>'
                : '<span class="badge bg-secondary">No</span>';
            return `
            <tr>
                <td><span class="fw-semibold">${escapeHtmlPlanAdmin(p.plan)}</span></td>
                <td>${escapeHtmlPlanAdmin(p.titulo || p.plan)}</td>
                <td class="small">${desc}</td>
                <td class="text-end">${escapeHtmlPlanAdmin(formatoMontoCl(p.montoMensualReferencia))}</td>
                <td class="text-end">${escapeHtmlPlanAdmin(String(p.orden))}</td>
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
        order: [[4, 'asc']],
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
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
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
    const activo = document.getElementById('activoPlan') ? document.getElementById('activoPlan').checked : true;

    const payload = {
        idPlan,
        plan: planTexto,
        titulo: tituloVal || null,
        descripcion: get('descripcionPlan') || null,
        montoMensualReferencia: Number.isFinite(monto) ? monto : 0,
        orden: Number.isFinite(orden) ? orden : 0,
        activo
    };

    fetchPostJsonPlanAdmin('PlanAdmin/Guardar', payload, function (res) {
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
            fetchPostJsonPlanAdmin(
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
