'use strict';

let modalOportunidad = null;
let listaClientesCache = [];
let listaOrigenesCache = [];
let listaEstadosCache = [];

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

function recalcularFechaEntregaOportunidad() {
    const fechaInicio = get('fechaEstimadaInicio');
    const plazo = parseInt(get('plazoEjecucionDiasHabiles') || '0', 10);
    const ayuda = document.getElementById('ayudaFechaEntregaOportunidad');
    if (!ayuda) return;

    if (!fechaInicio || !plazo) {
        ayuda.textContent = 'Ingresa inicio y plazo para autocalcular la entrega.';
        return;
    }

    fetchGetJsonSinLoading(
        `Oportunidad/CalcularFechaEntrega?fechaInicio=${encodeURIComponent(fechaInicio)}&plazoDiasHabiles=${plazo}`,
        function (resp) {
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
        },
        function () {
            ayuda.textContent = 'No se pudo contactar el servidor para calcular la entrega.';
        }
    );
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

function llenarComboEstados() {
    const select = document.getElementById('estadoOportunidadId');
    if (!select) return;
    let html = '<option value="">Seleccione estado</option>';
    listaEstadosCache.forEach(function (e) {
        const id = Number(e.idEstado || e.IdEstado || 0);
        const nombre = e.nombre || e.Nombre || '';
        html += `<option value="${id}">${escapeHtmlGeneric(nombre)}</option>`;
    });
    select.innerHTML = html;

    // Seleccionar BORRADOR por defecto si existe
    const borrador = listaEstadosCache.find(function (e) {
        const cod = (e.codigo || e.Codigo || '').toUpperCase();
        return cod === 'BORRADOR';
    });
    if (borrador) {
        const id = Number(borrador.idEstado || borrador.IdEstado || 0);
        if (id > 0) select.value = String(id);
    }
}

function cargarCatalogos(callback) {
    let pendientes = 3;
    function listo() {
        pendientes -= 1;
        if (pendientes <= 0) callback?.();
    }

    fetchGetJsonSinLoading(
        'Oportunidad/ListarClientes',
        function (data) {
            listaClientesCache = Array.isArray(data) ? data : [];
            llenarComboClientes();
            listo();
        },
        function () {
            listaClientesCache = [];
            llenarComboClientes();
            listo();
        }
    );

    fetchGetJsonSinLoading(
        'Oportunidad/ListarOrigenes',
        function (data) {
            listaOrigenesCache = Array.isArray(data) ? data : [];
            llenarComboOrigenes();
            listo();
        },
        function () {
            listaOrigenesCache = [];
            llenarComboOrigenes();
            listo();
        }
    );

    fetchGetJsonSinLoading(
        'Oportunidad/ListarEstados',
        function (data) {
            listaEstadosCache = Array.isArray(data) ? data : [];
            llenarComboEstados();
            listo();
        },
        function () {
            listaEstadosCache = [];
            llenarComboEstados();
            listo();
        }
    );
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
    fetchGetJsonSinLoading(
        'Oportunidad/Listar',
        function (data) {
            renderTablaOportunidades(Array.isArray(data) ? data : []);
        },
        function () {
            const body = document.getElementById('tablaOportunidadesBody');
            if (body) {
                body.innerHTML =
                    '<tr><td colspan="4" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function prepararFormularioNuevo() {
    set('idOportunidad', '0');
    set('tituloOportunidad', '');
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

    // Seleccionar BORRADOR en combo estados
    const selEstado = document.getElementById('estadoOportunidadId');
    if (selEstado && listaEstadosCache.length > 0) {
        const borrador = listaEstadosCache.find(function (e) {
            const cod = (e.codigo || e.Codigo || '').toUpperCase();
            return cod === 'BORRADOR';
        });
        if (borrador) {
            selEstado.value = String(borrador.idEstado || borrador.IdEstado || 0);
        }
    }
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
    const estadoId = parseInt(get('estadoOportunidadId') || '0', 10);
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
    if (!estadoId) {
        mostrarError('Debe seleccionar el estado');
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

    formData.append('estadoOportunidadId', String(estadoId));

    const btn = document.getElementById('btnGuardarOportunidad');
    if (btn) {
        btn.disabled = true;
    }

    let errorPostMostrado = false;
    fetchPostFormJsonSinLoading(
        'Oportunidad/Guardar',
        formData,
        function (resp) {
            if (!resp) return;
            if (!resp.success) {
                if (!errorPostMostrado) {
                    mostrarError(resp.message || 'No se pudo guardar');
                }
                return;
            }
            mostrarExito('Oportunidad guardada');
            modalOportunidad?.hide();
            refrescarListado();
        },
        function (e) {
            errorPostMostrado = true;
            mostrarError(e?.message || 'No se pudo guardar');
        },
        function () {
            if (btn) btn.disabled = false;
        }
    );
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
