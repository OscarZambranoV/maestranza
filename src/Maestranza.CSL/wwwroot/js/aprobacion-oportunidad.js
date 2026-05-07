'use strict';

let modalEtapaAprobacion = null;
let etapasAprobacionCache = [];
let departamentosAprobacionCache = [];
let rolesAprobacionCache = [];

function apEsc(value) {
    return escapeHtmlGeneric(value == null ? '' : String(value));
}

function apAttr(value) {
    return escapeAttrGeneric(value == null ? '' : String(value));
}

function normalizarEtapaAprobacion(raw) {
    const r = raw || {};
    return {
        idEtapa: Number(r.idEtapa || r.IdEtapa || 0),
        orden: Number(r.orden || r.Orden || 0),
        departamentoId: Number(r.departamentoId || r.DepartamentoId || 0),
        departamento: r.departamento || r.Departamento || '',
        jefeDepartamento: r.jefeDepartamento || r.JefeDepartamento || '',
        rolRequeridoId: Number(r.rolRequeridoId || r.RolRequeridoId || 0) || null,
        rolRequerido: r.rolRequerido || r.RolRequerido || '',
        bEsObligatoria: Boolean(r.bEsObligatoria ?? r.BEsObligatoria ?? r.BesObligatoria ?? true),
        plazoMaxHoras: r.plazoMaxHoras ?? r.PlazoMaxHoras ?? null
    };
}

function cargarCatalogosAprobacion(callback) {
    fetchGetJsonSinLoading('AprobacionOportunidad/Catalogos', function (resp) {
        departamentosAprobacionCache = resp?.departamentos || resp?.Departamentos || [];
        rolesAprobacionCache = resp?.roles || resp?.Roles || [];
        pintarCombosAprobacion();
        if (typeof callback === 'function') callback();
    });
}

function pintarCombosAprobacion() {
    const dep = document.getElementById('departamentoEtapaAprobacion');
    if (dep) {
        dep.innerHTML = '<option value="">Seleccione departamento</option>' + departamentosAprobacionCache.map(function (d) {
            const id = d.id || d.Id || 0;
            const nombre = d.nombre || d.Nombre || '';
            const jefe = d.jefeDepartamento || d.JefeDepartamento || '';
            return `<option value="${apAttr(id)}">${apEsc(nombre)}${jefe ? ' - jefe: ' + apEsc(jefe) : ''}</option>`;
        }).join('');
    }

    const rol = document.getElementById('rolEtapaAprobacion');
    if (rol) {
        rol.innerHTML = '<option value="">Sin rol especifico</option>' + rolesAprobacionCache.map(function (r) {
            const id = r.id || r.Id || 0;
            return `<option value="${apAttr(id)}">${apEsc(r.nombre || r.Nombre || '')}</option>`;
        }).join('');
    }
}

function listarEtapasAprobacion() {
    fetchGetJsonSinLoading('AprobacionOportunidad/Listar', function (datos) {
        etapasAprobacionCache = Array.isArray(datos) ? datos.map(normalizarEtapaAprobacion) : [];
        pintarTablaEtapasAprobacion();
    }, function () {
        const body = document.getElementById('tablaEtapasAprobacionBody');
        if (body) body.innerHTML = '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar la ruta.</td></tr>';
    });
}

function pintarTablaEtapasAprobacion() {
    const body = document.getElementById('tablaEtapasAprobacionBody');
    const badge = document.getElementById('badgeConteoEtapasAprobacion');
    if (badge) badge.textContent = String(etapasAprobacionCache.length);
    if (!body) return;

    if (!etapasAprobacionCache.length) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin etapas. Las oportunidades no podran enviarse a aprobacion hasta configurar una ruta.</td></tr>';
        return;
    }

    body.innerHTML = etapasAprobacionCache.map(function (e) {
        return `<tr>
            <td class="text-end">${apEsc(e.orden)}</td>
            <td>${apEsc(e.departamento)}</td>
            <td>${apEsc(e.jefeDepartamento || '-')}</td>
            <td>${apEsc(e.rolRequerido || '-')}</td>
            <td>${e.bEsObligatoria ? '<span class="badge bg-success">Si</span>' : '<span class="badge bg-secondary">No</span>'}</td>
            <td class="text-end">${apEsc(e.plazoMaxHoras || '-')}</td>
            <td class="text-end text-nowrap">
                <button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="${apAttr(e.idEtapa)}">Editar</button>
                <button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="${apAttr(e.idEtapa)}">Eliminar</button>
            </td>
        </tr>`;
    }).join('');
}

function prepararNuevaEtapaAprobacion() {
    set('idEtapaAprobacion', '0');
    set('ordenEtapaAprobacion', String(etapasAprobacionCache.length + 1));
    set('departamentoEtapaAprobacion', '');
    set('rolEtapaAprobacion', '');
    set('plazoEtapaAprobacion', '');
    const chk = document.getElementById('obligatoriaEtapaAprobacion');
    if (chk) chk.checked = true;
    const title = document.getElementById('modalEtapaAprobacionLabel');
    if (title) title.innerHTML = '<i class="mdi mdi-account-check-outline me-2"></i>Nueva etapa';
}

function abrirNuevaEtapaAprobacion() {
    cargarCatalogosAprobacion(function () {
        prepararNuevaEtapaAprobacion();
        modalEtapaAprobacion?.show();
    });
}

function editarEtapaAprobacion(id) {
    fetchGetJsonSinLoading('AprobacionOportunidad/Obtener?id=' + encodeURIComponent(id), function (data) {
        const e = normalizarEtapaAprobacion(data);
        cargarCatalogosAprobacion(function () {
            set('idEtapaAprobacion', String(e.idEtapa));
            set('ordenEtapaAprobacion', String(e.orden));
            set('departamentoEtapaAprobacion', String(e.departamentoId));
            set('rolEtapaAprobacion', e.rolRequeridoId ? String(e.rolRequeridoId) : '');
            set('plazoEtapaAprobacion', e.plazoMaxHoras ? String(e.plazoMaxHoras) : '');
            const chk = document.getElementById('obligatoriaEtapaAprobacion');
            if (chk) chk.checked = e.bEsObligatoria;
            const title = document.getElementById('modalEtapaAprobacionLabel');
            if (title) title.innerHTML = '<i class="mdi mdi-account-check-outline me-2"></i>Editar etapa';
            modalEtapaAprobacion?.show();
        });
    });
}

function guardarEtapaAprobacion() {
    const orden = Number(get('ordenEtapaAprobacion') || 0);
    const departamentoId = Number(get('departamentoEtapaAprobacion') || 0);
    if (!orden || orden <= 0) { mostrarError('Debe ingresar un orden valido.'); return; }
    if (!departamentoId) { mostrarError('Debe seleccionar el departamento aprobador.'); return; }

    const plazoRaw = get('plazoEtapaAprobacion');
    const payload = {
        idEtapa: Number(get('idEtapaAprobacion') || 0),
        orden,
        departamentoId,
        rolRequeridoId: Number(get('rolEtapaAprobacion') || 0) || null,
        bEsObligatoria: Boolean(document.getElementById('obligatoriaEtapaAprobacion')?.checked),
        plazoMaxHoras: plazoRaw ? Number(plazoRaw) : null
    };

    fetchPostJsonSinLoading('AprobacionOportunidad/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Etapa guardada');
            modalEtapaAprobacion?.hide();
            listarEtapasAprobacion();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar la etapa');
        }
    });
}

function eliminarEtapaAprobacion(id) {
    confirmar('La etapa quedara inhabilitada para nuevos flujos.', 'Eliminar etapa', function () {
        fetchPostJsonSinLoading('AprobacionOportunidad/Eliminar', { idEtapa: id }, function (resp) {
            if (resp && resp.success) {
                mostrarExito('Etapa eliminada');
                listarEtapasAprobacion();
            } else if (resp) {
                mostrarError(resp.message || 'No se pudo eliminar la etapa');
            }
        });
    });
}

function inicializarAprobacionOportunidad() {
    const page = document.getElementById('aprobacionOportunidadPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    modalEtapaAprobacion = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalEtapaAprobacion') : null;
    document.getElementById('btnNuevaEtapaAprobacion')?.addEventListener('click', abrirNuevaEtapaAprobacion);
    document.getElementById('btnGuardarEtapaAprobacion')?.addEventListener('click', guardarEtapaAprobacion);
    document.getElementById('tablaEtapasAprobacionBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const id = Number(btn.getAttribute('data-id') || 0);
        if (!id) return;
        if (btn.getAttribute('data-action') === 'editar') editarEtapaAprobacion(id);
        if (btn.getAttribute('data-action') === 'eliminar') eliminarEtapaAprobacion(id);
    });

    cargarCatalogosAprobacion();
    listarEtapasAprobacion();
}

window.inicializarAprobacionOportunidad = inicializarAprobacionOportunidad;
