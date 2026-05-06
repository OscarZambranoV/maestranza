'use strict';

let modalEstado = null;
let listaEstadosCache = [];

function normalizarEstado(raw) {
    var r = raw || {};
    return {
        idEstado: Number(r.idEstado || r.IdEstado || 0),
        codigo: r.codigo || r.Codigo || '',
        nombre: r.nombre || r.Nombre || '',
        orden: Number(r.orden ?? r.Orden ?? 0),
        bEsEstadoSistema: Boolean(r.bEsEstadoSistema ?? r.BEsEstadoSistema ?? false),
        bEsEstadoFinal: Boolean(r.bEsEstadoFinal ?? r.BEsEstadoFinal ?? false),
        color: r.color || r.Color || ''
    };
}

function listarEstados() {
    fetchGetJsonSinLoading(
        'EstadoOportunidad/Listar',
        function (datos) {
            listaEstadosCache = Array.isArray(datos) ? datos.map(normalizarEstado) : [];
            pintarTablaEstados(listaEstadosCache);
        },
        function () {
            var body = document.getElementById('tablaEstadosBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaEstados(datos) {
    var body = document.getElementById('tablaEstadosBody');
    var badge = document.getElementById('badgeConteoEstados');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin estados registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (e) {
            var badgeSistema = e.bEsEstadoSistema ? '<span class="badge bg-info">Si</span>' : '<span class="text-muted">No</span>';
            var badgeFinal = e.bEsEstadoFinal ? '<span class="badge bg-warning text-dark">Si</span>' : '<span class="text-muted">No</span>';
            return '<tr>' +
                '<td><code>' + escapeHtmlGeneric(e.codigo) + '</code></td>' +
                '<td>' + escapeHtmlGeneric(e.nombre) + '</td>' +
                '<td class="text-end">' + escapeHtmlGeneric(String(e.orden || 0)) + '</td>' +
                '<td>' + badgeSistema + '</td>' +
                '<td>' + badgeFinal + '</td>' +
                '<td>' + (e.color ? '<span class="badge" style="background:' + escapeHtmlGeneric(e.color) + '">' + escapeHtmlGeneric(e.color) + '</span>' : '<span class="text-muted">-</span>') + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + e.idEstado + '">Editar</button>' +
                    (e.bEsEstadoSistema ? '' : '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + e.idEstado + '">Eliminar</button>') +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoEstado() {
    set('idEstado', '0');
    set('codigoEstado', '');
    set('nombreEstado', '');
    set('ordenEstado', '0');
    set('colorEstado', '');
    set('descripcionEstado', '');
    document.getElementById('bEsEstadoSistema').checked = false;
    document.getElementById('bEsEstadoFinal').checked = false;
    document.getElementById('codigoEstado').removeAttribute('readonly');

    var t = document.getElementById('modalEstadoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-tag me-2"></i>Nuevo estado';
    }
}

function abrirNuevoEstado() {
    prepararNuevoEstado();
    modalEstado?.show();
}

function cargarEstadoEnFormulario(data) {
    var e = normalizarEstado(data);
    set('idEstado', String(e.idEstado));
    set('codigoEstado', e.codigo);
    set('nombreEstado', e.nombre);
    set('ordenEstado', String(e.orden || 0));
    set('colorEstado', e.color || '');
    set('descripcionEstado', '');
    document.getElementById('bEsEstadoSistema').checked = e.bEsEstadoSistema;
    document.getElementById('bEsEstadoFinal').checked = e.bEsEstadoFinal;
    document.getElementById('codigoEstado').setAttribute('readonly', 'readonly');

    var t = document.getElementById('modalEstadoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-tag me-2"></i>Editar estado';
    }
}

function editarEstado(id) {
    fetchGetJsonSinLoading(
        'EstadoOportunidad/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarEstadoEnFormulario(data);
            modalEstado?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El estado no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el estado.');
        }
    );
}

function guardarEstado() {
    var idEstado = parseInt(get('idEstado') || '0', 10);
    var codigo = (get('codigoEstado') || '').trim();
    var nombre = (get('nombreEstado') || '').trim();

    if (!nombre) {
        mostrarError('Debe ingresar el nombre del estado');
        return;
    }

    if (idEstado <= 0 && !codigo) {
        mostrarError('Debe ingresar el codigo del estado');
        return;
    }

    var payload = {
        idEstado: idEstado,
        codigo: codigo,
        nombre: nombre,
        orden: Number(get('ordenEstado') || 0),
        bEsEstadoSistema: document.getElementById('bEsEstadoSistema').checked,
        bEsEstadoFinal: document.getElementById('bEsEstadoFinal').checked,
        color: (get('colorEstado') || '').trim() || null,
        descripcion: (get('descripcionEstado') || '').trim() || null
    };

    fetchPostJsonSinLoading('EstadoOportunidad/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Estado guardado');
            modalEstado?.hide();
            listarEstados();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el estado');
        }
    });
}

function eliminarEstado(id) {
    confirmar(
        'Se inhabilitara el estado. No podras eliminarlo si esta usado por oportunidades o es estado del sistema.',
        'Eliminar estado',
        function () {
            fetchPostJsonSinLoading('EstadoOportunidad/Eliminar', { idEstado: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Estado eliminado');
                    listarEstados();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el estado', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarEstadoOportunidad() {
    var page = document.getElementById('estadoOportunidadPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalEstado = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalEstado') : null;

    document.getElementById('btnNuevoEstado')?.addEventListener('click', abrirNuevoEstado);
    document.getElementById('btnGuardarEstado')?.addEventListener('click', guardarEstado);
    document.getElementById('tablaEstadosBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarEstado(id);
        } else if (action === 'eliminar') {
            eliminarEstado(id);
        }
    });

    listarEstados();
}
