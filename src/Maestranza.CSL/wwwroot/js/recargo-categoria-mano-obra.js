'use strict';

var modalRecargo = null;

function normalizarRecargo(raw) {
    var r = raw || {};
    return {
        idRecargo: Number(r.idRecargo || r.IdRecargo || 0),
        categoriaManoObraId: Number(r.categoriaManoObraId || r.CategoriaManoObraId || 0),
        nombre: r.nombre || r.Nombre || '',
        porcentaje: Number(r.porcentaje || r.Porcentaje || 0),
        descripcion: r.descripcion || r.Descripcion || '',
        esAutomatico: Number(r.esAutomatico || r.EsAutomatico || 0) === 1
    };
}

function getCategoriaId() {
    var page = document.getElementById('recargoCMOPage');
    return page ? parseInt(page.dataset.categoriaId || '0', 10) : 0;
}

function listarRecargos() {
    var categoriaId = getCategoriaId();
    if (!categoriaId) return;

    fetchGetJsonSinLoading(
        'RecargoCategoriaManoObra/Listar?categoriaId=' + encodeURIComponent(categoriaId),
        function (datos) {
            var lista = Array.isArray(datos) ? datos.map(normalizarRecargo) : [];
            pintarTablaRecargos(lista);
        },
        function () {
            var body = document.getElementById('tablaRecargosBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="5" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaRecargos(datos) {
    var body = document.getElementById('tablaRecargosBody');
    var badge = document.getElementById('badgeConteoRecargos');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="5" class="text-muted text-center py-3">Sin recargos configurados para esta categoría</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (d) {
            var autoBadge = d.esAutomatico
                ? '<span class="badge bg-info">Sí</span>'
                : '<span class="badge bg-secondary">No</span>';

            return '<tr>' +
                '<td>' + escapeHtmlGeneric(d.nombre) + '</td>' +
                '<td class="text-center">' + d.porcentaje + '%</td>' +
                '<td>' + (d.descripcion ? escapeHtmlGeneric(d.descripcion) : '<span class="text-muted">-</span>') + '</td>' +
                '<td class="text-center">' + autoBadge + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + d.idRecargo + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + d.idRecargo + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoRecargo() {
    set('idRecargo', '0');
    set('categoriaManoObraId', String(getCategoriaId()));
    set('nombreRecargo', '');
    set('porcentajeRecargo', '0');
    set('descripcionRecargo', '');
    document.getElementById('esAutomaticoRecargo').checked = false;

    var t = document.getElementById('modalRecargoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-percent me-2"></i>Nuevo recargo';
    }
}

function abrirNuevoRecargo() {
    prepararNuevoRecargo();
    modalRecargo?.show();
}

function cargarRecargoEnFormulario(data) {
    var d = normalizarRecargo(data);
    set('idRecargo', String(d.idRecargo));
    set('categoriaManoObraId', String(d.categoriaManoObraId));
    set('nombreRecargo', d.nombre);
    set('porcentajeRecargo', String(d.porcentaje));
    set('descripcionRecargo', d.descripcion || '');
    document.getElementById('esAutomaticoRecargo').checked = d.esAutomatico;

    var t = document.getElementById('modalRecargoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-percent me-2"></i>Editar recargo';
    }
}

function editarRecargo(id) {
    fetchGetJsonSinLoading(
        'RecargoCategoriaManoObra/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarRecargoEnFormulario(data);
            modalRecargo?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El recargo no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el recargo.');
        }
    );
}

function guardarRecargo() {
    var idRecargo = parseInt(get('idRecargo') || '0', 10);
    var categoriaId = parseInt(get('categoriaManoObraId') || '0', 10);
    var nombre = (get('nombreRecargo') || '').trim();
    var porcentaje = parseFloat(get('porcentajeRecargo') || '0');
    var descripcion = (get('descripcionRecargo') || '').trim() || null;
    var esAutomatico = document.getElementById('esAutomaticoRecargo')?.checked ? true : false;

    if (!nombre) {
        mostrarError('Debe ingresar el nombre del recargo');
        return;
    }

    if (!categoriaId) {
        mostrarError('No se pudo determinar la categoría de mano de obra');
        return;
    }

    var payload = {
        idRecargo: idRecargo,
        categoriaManoObraId: categoriaId,
        nombre: nombre,
        porcentaje: porcentaje,
        descripcion: descripcion,
        esAutomatico: esAutomatico
    };

    fetchPostJsonSinLoading('RecargoCategoriaManoObra/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Recargo guardado');
            modalRecargo?.hide();
            listarRecargos();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el recargo');
        }
    });
}

function eliminarRecargo(id) {
    confirmar(
        'Se inhabilitará el recargo de la categoría.',
        'Eliminar recargo',
        function () {
            fetchPostJsonSinLoading('RecargoCategoriaManoObra/Eliminar', { idRecargo: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Recargo eliminado');
                    listarRecargos();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el recargo', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarRecargoCMO() {
    var page = document.getElementById('recargoCMOPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalRecargo = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalRecargo') : null;

    document.getElementById('btnNuevoRecargo')?.addEventListener('click', abrirNuevoRecargo);
    document.getElementById('btnGuardarRecargo')?.addEventListener('click', guardarRecargo);
    document.getElementById('tablaRecargosBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarRecargo(id);
        } else if (action === 'eliminar') {
            eliminarRecargo(id);
        }
    });

    listarRecargos();
}