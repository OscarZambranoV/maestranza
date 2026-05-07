'use strict';

let modalDepartamento = null;

function normalizarDepartamento(raw) {
    var r = raw || {};
    return {
        idDepartamento: Number(r.idDepartamento || r.IdDepartamento || 0),
        codigo: r.codigo || r.Codigo || '',
        nombre: r.nombre || r.Nombre || '',
        descripcion: r.descripcion || r.Descripcion || '',
        jefeDepartamentoId: r.jefeDepartamentoId || r.JefeDepartamentoId || null,
        jefeDepartamentoNombre: r.jefeDepartamentoNombre || r.JefeDepartamentoNombre || ''
    };
}

function listarDepartamentos() {
    fetchGetJsonSinLoading(
        'Departamento/Listar',
        function (datos) {
            var lista = Array.isArray(datos) ? datos.map(normalizarDepartamento) : [];
            pintarTablaDepartamentos(lista);
        },
        function () {
            var body = document.getElementById('tablaDepartamentosBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="5" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaDepartamentos(datos) {
    var body = document.getElementById('tablaDepartamentosBody');
    var badge = document.getElementById('badgeConteoDepartamentos');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="5" class="text-muted text-center py-3">Sin departamentos registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (d) {
            var codigoHtml = d.codigo ? '<code>' + escapeHtmlGeneric(d.codigo) + '</code>' : '<span class="text-muted">-</span>';
            var jefeHtml = d.jefeDepartamentoNombre ? escapeHtmlGeneric(d.jefeDepartamentoNombre) : '<span class="text-muted">Sin asignar</span>';
            var descHtml = d.descripcion ? escapeHtmlGeneric(d.descripcion) : '<span class="text-muted">-</span>';
            if (descHtml.length > 60) descHtml = descHtml.substring(0, 57) + '...';
            return '<tr>' +
                '<td>' + codigoHtml + '</td>' +
                '<td>' + escapeHtmlGeneric(d.nombre) + '</td>' +
                '<td>' + jefeHtml + '</td>' +
                '<td><small>' + descHtml + '</small></td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + d.idDepartamento + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + d.idDepartamento + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoDepartamento() {
    set('idDepartamento', '0');
    set('codigoDepartamento', '');
    set('nombreDepartamento', '');
    set('descripcionDepartamento', '');

    var t = document.getElementById('modalDepartamentoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-office-building me-2"></i>Nuevo departamento';
    }
}

function abrirNuevoDepartamento() {
    prepararNuevoDepartamento();
    modalDepartamento?.show();
}

function cargarDepartamentoEnFormulario(data) {
    var d = normalizarDepartamento(data);
    set('idDepartamento', String(d.idDepartamento));
    set('codigoDepartamento', d.codigo);
    set('nombreDepartamento', d.nombre);
    set('descripcionDepartamento', d.descripcion || '');

    var t = document.getElementById('modalDepartamentoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-office-building me-2"></i>Editar departamento';
    }
}

function editarDepartamento(id) {
    fetchGetJsonSinLoading(
        'Departamento/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarDepartamentoEnFormulario(data);
            modalDepartamento?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El departamento no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el departamento.');
        }
    );
}

function guardarDepartamento() {
    var idDepartamento = parseInt(get('idDepartamento') || '0', 10);
    var nombre = (get('nombreDepartamento') || '').trim();

    if (!nombre) {
        mostrarError('Debe ingresar el nombre del departamento');
        return;
    }

    var payload = {
        idDepartamento: idDepartamento,
        codigo: (get('codigoDepartamento') || '').trim(),
        nombre: nombre,
        descripcion: (get('descripcionDepartamento') || '').trim() || null,
        jefeDepartamentoId: null
    };

    fetchPostJsonSinLoading('Departamento/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Departamento guardado');
            modalDepartamento?.hide();
            listarDepartamentos();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el departamento');
        }
    });
}

function eliminarDepartamento(id) {
    confirmar(
        'Se inhabilitara el departamento. No podras eliminarlo si tiene usuarios asignados.',
        'Eliminar departamento',
        function () {
            fetchPostJsonSinLoading('Departamento/Eliminar', { idDepartamento: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Departamento eliminado');
                    listarDepartamentos();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el departamento', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarDepartamento() {
    var page = document.getElementById('departamentoPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalDepartamento = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalDepartamento') : null;

    document.getElementById('btnNuevoDepartamento')?.addEventListener('click', abrirNuevoDepartamento);
    document.getElementById('btnGuardarDepartamento')?.addEventListener('click', guardarDepartamento);
    document.getElementById('tablaDepartamentosBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarDepartamento(id);
        } else if (action === 'eliminar') {
            eliminarDepartamento(id);
        }
    });

    listarDepartamentos();
}
