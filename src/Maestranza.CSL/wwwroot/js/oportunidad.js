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

function escapeHtmlGeneric(value) {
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
            title: mensaje || 'Operacion realizada',
            showConfirmButton: false,
            timer: 1800
        });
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

function toInputDate(d) {
    if (!(d instanceof Date) || Number.isNaN(d.getTime())) return '';
    const y = d.getFullYear();
    const m = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${y}-${m}-${day}`;
}

function formatearFechaHora(iso) {
    if (!iso) return '-';
    try {
        const d = new Date(iso);
        return d.toLocaleString('es-CL', { dateStyle: 'short', timeStyle: 'short' });
    } catch {
        return iso;
    }
}

let modalOportunidad = null;
let listaClientesCache = [];
let listaOrigenesCache = [];

function recalcularFechaEntregaOportunidad() {
    const fechaInicio = get('fechaEstimadaInicio');
    const plazo = parseInt(get('plazoEjecucionDiasHabiles') || '0', 10);
    const ayuda = document.getElementById('ayudaFechaEntregaOportunidad');
    if (!ayuda) return;

    if (!fechaInicio || !plazo) {
        ayuda.textContent = 'Ingresa inicio y plazo para autocalcular la entrega.';
        return;
    }

    fetch(
        mzBuildUrl(
            `Oportunidad/CalcularFechaEntrega?fechaInicio=${encodeURIComponent(fechaInicio)}&plazoDiasHabiles=${plazo}`
        ),
        { credentials: 'same-origin', headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' } }
    )
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (resp) {
            if (!resp) return;
            if (!resp.success) {
                ayuda.textContent = resp.message || 'No se pudo calcular la fecha estimada de entrega.';
                return;
            }
            set('fechaEstimadaEntrega', resp.fechaEntrega || '');
            const feriados = Array.isArray(resp.feriados) ? resp.feriados : [];
            if (feriados.length > 0) {
                const resumen = feriados
                    .slice(0, 3)
                    .map(function (item) {
                        return `${item.fecha} (${item.nombre})`;
                    })
                    .join(', ');
                ayuda.textContent = `Entrega estimada con ${feriados.length} feriado(s) de Chile: ${resumen}${feriados.length > 3 ? '...' : ''}`;
            } else {
                ayuda.textContent = 'Entrega estimada calculada con calendario hábil de Chile.';
            }
        })
        .catch(function () {
            ayuda.textContent = 'No se pudo contactar el servidor para calcular la entrega.';
        });
}

function llenarComboClientes() {
    const select = document.getElementById('clienteIdOportunidad');
    if (!select) return;
    let html = '<option value="">Seleccione cliente</option>';
    listaClientesCache.forEach(function (c) {
        const id = Number(c.id || 0);
        const texto = c.nombreMostrar || c.razonSocial || `Cliente #${id}`;
        html += `<option value="${id}">${escapeHtmlGeneric(texto)}</option>`;
    });
    select.innerHTML = html;
}

function llenarComboOrigenes() {
    const select = document.getElementById('origenOportunidadId');
    if (!select) return;
    let html = '<option value="">Seleccione origen</option>';
    listaOrigenesCache.forEach(function (o) {
        const id = Number(o.id || 0);
        html += `<option value="${id}">${escapeHtmlGeneric(o.nombre || '-')}</option>`;
    });
    select.innerHTML = html;
}

function cargarCatalogos(callback) {
    let pendientes = 2;
    function listo() {
        pendientes -= 1;
        if (pendientes <= 0) callback?.();
    }

    fetch(mzBuildUrl('Oportunidad/ListarClientes'), {
        credentials: 'same-origin',
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            listaClientesCache = Array.isArray(data) ? data : [];
            llenarComboClientes();
            listo();
        })
        .catch(function () {
            listaClientesCache = [];
            llenarComboClientes();
            listo();
        });

    fetch(mzBuildUrl('Oportunidad/ListarOrigenes'), {
        credentials: 'same-origin',
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            listaOrigenesCache = Array.isArray(data) ? data : [];
            llenarComboOrigenes();
            listo();
        })
        .catch(function () {
            listaOrigenesCache = [];
            llenarComboOrigenes();
            listo();
        });
}

function renderTablaOportunidades(filas) {
    const body = document.getElementById('tablaOportunidadesBody');
    if (!body) return;
    if (!filas || filas.length === 0) {
        body.innerHTML = '<tr><td colspan="4" class="text-muted text-center py-3">Sin registros</td></tr>';
        return;
    }
    body.innerHTML = filas
        .map(function (item) {
            return `<tr>
                <td>${escapeHtmlGeneric(item.codigo || '')}</td>
                <td>${escapeHtmlGeneric(item.titulo || '')}</td>
                <td>${escapeHtmlGeneric(item.estado || '')}</td>
                <td>${escapeHtmlGeneric(formatearFechaHora(item.fechaCreacion))}</td>
            </tr>`;
        })
        .join('');
}

function refrescarListado() {
    fetch(mzBuildUrl('Oportunidad/Listar'), {
        credentials: 'same-origin',
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            renderTablaOportunidades(Array.isArray(data) ? data : []);
        })
        .catch(function () {
            const body = document.getElementById('tablaOportunidadesBody');
            if (body) {
                body.innerHTML =
                    '<tr><td colspan="4" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        });
}

function prepararFormularioNuevo() {
    set('idOportunidad', '0');
    set('tituloOportunidad', '');
    set('estadoOportunidad', 'Borrador');
    set('clienteIdOportunidad', '');
    set('origenOportunidadId', '');
    set('codigoReferenciaOportunidad', '');
    set('origenDetalleOportunidad', '');
    set('contactoNombreOportunidad', '');
    set('telefonoContactoOportunidad', '');
    set('plazoRespuestaOportunidad', '');
    set('plazoEjecucionDiasHabiles', '');
    set('fechaEstimadaInicio', '');
    set('fechaEstimadaEntrega', '');
    set('descripcionOportunidad', '');
    const ayuda = document.getElementById('ayudaFechaEntregaOportunidad');
    if (ayuda) ayuda.textContent = 'Ingresa inicio y plazo para autocalcular la entrega.';
}

function abrirModalNuevo() {
    prepararFormularioNuevo();
    const t = document.getElementById('modalOportunidadLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-file-document-outline me-2"></i>Nueva oportunidad';
    modalOportunidad?.show();
}

function guardarOportunidad() {
    const id = parseInt(get('idOportunidad') || '0', 10);
    const clienteId = parseInt(get('clienteIdOportunidad') || '0', 10);
    const origenId = parseInt(get('origenOportunidadId') || '0', 10);
    const titulo = (get('tituloOportunidad') || '').trim();

    if (!clienteId) {
        mostrarError('Debe seleccionar un cliente');
        return;
    }
    if (!titulo) {
        mostrarError('Debe ingresar el titulo');
        return;
    }
    if (!origenId) {
        mostrarError('Debe seleccionar el origen');
        return;
    }

    const fi = get('fechaEstimadaInicio');
    const fe = get('fechaEstimadaEntrega');
    if (fi && fe && fe < fi) {
        mostrarError('La fecha estimada de entrega no puede ser anterior a la fecha de inicio.');
        return;
    }

    const telefono = (get('telefonoContactoOportunidad') || '').trim();
    if (telefono.length > 60) {
        mostrarError('El telefono admite hasta 60 caracteres');
        return;
    }

    const formData = new FormData();
    formData.append('id', String(id));
    formData.append('clienteId', String(clienteId));
    formData.append('titulo', titulo);
    formData.append('descripcion', get('descripcionOportunidad') || '');
    formData.append('origenOportunidadId', String(origenId));
    formData.append('origenDetalle', get('origenDetalleOportunidad') || '');
    formData.append('codigoReferencia', get('codigoReferenciaOportunidad') || '');
    formData.append('contactoNombre', get('contactoNombreOportunidad') || '');
    formData.append('telefonoContacto', telefono);

    const plazoR = get('plazoRespuestaOportunidad');
    if (plazoR) formData.append('plazoRespuesta', plazoR);
    const plazoD = get('plazoEjecucionDiasHabiles');
    if (plazoD) formData.append('plazoEjecucionDiasHabiles', plazoD);
    if (fi) formData.append('fechaEstimadaInicio', fi);
    if (fe) formData.append('fechaEstimadaEntrega', fe);

    formData.append('estado', get('estadoOportunidad') || 'Borrador');

    const btn = document.getElementById('btnGuardarOportunidad');
    if (btn) {
        btn.disabled = true;
    }

    fetch(mzBuildUrl('Oportunidad/Guardar'), {
        method: 'POST',
        credentials: 'same-origin',
        headers: mzHeadersCsrf({ Accept: 'application/json' }),
        body: formData
    })
        .then(async function (response) {
            if (manejarRespuestaNoAutorizada(response)) return null;
            const bodyText = await response.text();
            const contentType = response.headers.get('content-type') || '';
            if (!response.ok) {
                let msg = 'No se pudo guardar';
                try {
                    if (contentType.includes('application/json')) {
                        const j = JSON.parse(bodyText);
                        msg = j.message || j.title || msg;
                    } else {
                        msg = bodyText || msg;
                    }
                } catch {
                    msg = bodyText || msg;
                }
                throw new Error(msg);
            }
            return contentType.includes('application/json') ? JSON.parse(bodyText) : { success: false };
        })
        .then(function (resp) {
            if (!resp) return;
            if (!resp.success) {
                mostrarError(resp.message || 'No se pudo guardar');
                return;
            }
            mostrarExito('Oportunidad guardada');
            modalOportunidad?.hide();
            refrescarListado();
        })
        .catch(function (e) {
            console.error(e);
            mostrarError(e?.message || 'No se pudo guardar');
        })
        .finally(function () {
            if (btn) btn.disabled = false;
        });
}

function inicializarOportunidad() {
    const page = document.getElementById('oportunidadPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    modalOportunidad = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalOportunidad') : null;

    document.getElementById('btnNuevaOportunidad')?.addEventListener('click', function () {
        cargarCatalogos(function () {
            abrirModalNuevo();
        });
    });

    document.getElementById('btnGuardarOportunidad')?.addEventListener('click', guardarOportunidad);

    document.getElementById('fechaEstimadaInicio')?.addEventListener('change', recalcularFechaEntregaOportunidad);
    document.getElementById('plazoEjecucionDiasHabiles')?.addEventListener('input', recalcularFechaEntregaOportunidad);

    refrescarListado();
}
