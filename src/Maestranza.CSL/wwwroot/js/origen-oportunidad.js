'use strict';

let modalOrigen = null;
let listaOrigenesCache = [];

function normalizarOrigen(raw) {
    var r = raw || {};
    return {
        idOrigen: Number(r.idOrigen || r.IdOrigen || 0),
        nombre: r.nombre || r.Nombre || '',
        descripcion: r.descripcion || r.Descripcion || ''
    };
}

function listarOrigenes() {
    fetchGetJsonSinLoading(
        'OrigenOportunidad/Listar',
        function (datos) {
            listaOrigenesCache = Array.isArray(datos) ? datos.map(normalizarOrigen) : [];
            pintarTablaOrigenes(listaOrigenesCache);
        },
        function () {
            var body = document.getElementById('tablaOrigenesBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="3" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaOrigenes(datos) {
    var body = document.getElementById('tablaOrigenesBody');
    var badge = document.getElementById('badgeConteoOrigenes');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="3" class="text-muted text-center py-3">Sin orígenes registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (o) {
            return '<tr>' +
                '<td>' + escapeHtmlGeneric(o.nombre) + '</td>' +
                '<td>' + escapeHtmlGeneric(o.descripcion || '') + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + o.idOrigen + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + o.idOrigen + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoOrigen() {
    set('idOrigen', '0');
    set('nombreOrigen', '');
    set('descripcionOrigen', '');

    var t = document.getElementById('modalOrigenLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-source-branch me-2"></i>Nuevo origen';
    }
}

function abrirNuevoOrigen() {
    prepararNuevoOrigen();
    modalOrigen?.show();
}

function cargarOrigenEnFormulario(data) {
    var o = normalizarOrigen(data);
    set('idOrigen', String(o.idOrigen));
    set('nombreOrigen', o.nombre);
    set('descripcionOrigen', o.descripcion || '');

    var t = document.getElementById('modalOrigenLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-source-branch me-2"></i>Editar origen';
    }
}

function editarOrigen(id) {
    fetchGetJsonSinLoading(
        'OrigenOportunidad/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarOrigenEnFormulario(data);
            modalOrigen?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El origen no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el origen.');
        }
    );
}

function guardarOrigen() {
    var nombre = (get('nombreOrigen') || '').trim();
    if (!nombre) {
        mostrarError('Debe ingresar el nombre del origen');
        return;
    }

    var payload = {
        idOrigen: parseInt(get('idOrigen') || '0', 10),
        nombre: nombre,
        descripcion: (get('descripcionOrigen') || '').trim() || null
    };

    fetchPostJsonSinLoading('OrigenOportunidad/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Origen guardado');
            modalOrigen?.hide();
            listarOrigenes();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el origen');
        }
    });
}

function eliminarOrigen(id) {
    confirmar(
        'Se inhabilitara el origen. No podras eliminarlo si esta usado por oportunidades.',
        'Eliminar origen',
        function () {
            fetchPostJsonSinLoading('OrigenOportunidad/Eliminar', { idOrigen: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Origen eliminado');
                    listarOrigenes();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el origen', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarOrigenOportunidad() {
    var page = document.getElementById('origenOportunidadPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalOrigen = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalOrigen') : null;

    document.getElementById('btnNuevoOrigen')?.addEventListener('click', abrirNuevoOrigen);
    document.getElementById('btnGuardarOrigen')?.addEventListener('click', guardarOrigen);
    document.getElementById('tablaOrigenesBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarOrigen(id);
        } else if (action === 'eliminar') {
            eliminarOrigen(id);
        }
    });

    listarOrigenes();
}
