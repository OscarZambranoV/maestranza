'use strict';

var modalUnidadMedida = null;

function normalizarUnidadMedida(raw) {
    var r = raw || {};
    return {
        idUnidadMedida: Number(r.idUnidadMedida || r.IdUnidadMedida || 0),
        codigo: r.codigo || r.Codigo || '',
        nombre: r.nombre || r.Nombre || '',
        tipo: r.tipo || r.Tipo || '',
        decimales: Number(r.decimales || r.Decimales || 0)
    };
}

function listarUnidadesMedida() {
    fetchGetJsonSinLoading(
        'UnidadMedida/Listar',
        function (datos) {
            var lista = Array.isArray(datos) ? datos.map(normalizarUnidadMedida) : [];
            pintarTablaUnidadesMedida(lista);
        },
        function () {
            var body = document.getElementById('tablaUnidadesMedidaBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="5" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaUnidadesMedida(datos) {
    var body = document.getElementById('tablaUnidadesMedidaBody');
    var badge = document.getElementById('badgeConteoUnidadesMedida');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="5" class="text-muted text-center py-3">Sin unidades de medida registradas</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (d) {
            var codigoHtml = '<code>' + escapeHtmlGeneric(d.codigo) + '</code>';
            return '<tr>' +
                '<td>' + codigoHtml + '</td>' +
                '<td>' + escapeHtmlGeneric(d.nombre) + '</td>' +
                '<td>' + escapeHtmlGeneric(d.tipo) + '</td>' +
                '<td class="text-center">' + d.decimales + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + d.idUnidadMedida + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + d.idUnidadMedida + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevaUnidadMedida() {
    set('idUnidadMedida', '0');
    set('codigoUnidadMedida', '');
    set('nombreUnidadMedida', '');
    set('tipoUnidadMedida', '');
    set('decimalesUnidadMedida', '2');

    var codigoInput = document.getElementById('codigoUnidadMedida');
    if (codigoInput) {
        codigoInput.removeAttribute('readonly');
        codigoInput.classList.remove('bg-light');
    }

    var t = document.getElementById('modalUnidadMedidaLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-ruler me-2"></i>Nueva unidad de medida';
    }
}

function abrirNuevaUnidadMedida() {
    prepararNuevaUnidadMedida();
    modalUnidadMedida?.show();
}

function cargarUnidadMedidaEnFormulario(data) {
    var d = normalizarUnidadMedida(data);
    set('idUnidadMedida', String(d.idUnidadMedida));
    set('codigoUnidadMedida', d.codigo);
    set('nombreUnidadMedida', d.nombre);
    set('tipoUnidadMedida', d.tipo);
    set('decimalesUnidadMedida', String(d.decimales));

    var codigoInput = document.getElementById('codigoUnidadMedida');
    if (codigoInput) {
        codigoInput.setAttribute('readonly', 'readonly');
        codigoInput.classList.add('bg-light');
    }

    var t = document.getElementById('modalUnidadMedidaLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-ruler me-2"></i>Editar unidad de medida';
    }
}

function editarUnidadMedida(id) {
    fetchGetJsonSinLoading(
        'UnidadMedida/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarUnidadMedidaEnFormulario(data);
            modalUnidadMedida?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('La unidad de medida no existe o fue inhabilitada.');
                return;
            }
            mostrarError('No se pudo cargar la unidad de medida.');
        }
    );
}

function guardarUnidadMedida() {
    var idUnidadMedida = parseInt(get('idUnidadMedida') || '0', 10);
    var codigo = (get('codigoUnidadMedida') || '').trim();
    var nombre = (get('nombreUnidadMedida') || '').trim();
    var tipo = (get('tipoUnidadMedida') || '').trim();
    var decimales = parseInt(get('decimalesUnidadMedida') || '2', 10);

    if (!codigo && idUnidadMedida <= 0) {
        mostrarError('Debe ingresar el codigo de la unidad de medida');
        return;
    }

    if (!nombre) {
        mostrarError('Debe ingresar el nombre de la unidad de medida');
        return;
    }

    if (!tipo) {
        mostrarError('Debe seleccionar el tipo de unidad de medida');
        return;
    }

    var payload = {
        idUnidadMedida: idUnidadMedida,
        codigo: codigo,
        nombre: nombre,
        tipo: tipo,
        decimales: decimales
    };

    fetchPostJsonSinLoading('UnidadMedida/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Unidad de medida guardada');
            modalUnidadMedida?.hide();
            listarUnidadesMedida();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar la unidad de medida');
        }
    });
}

function eliminarUnidadMedida(id) {
    confirmar(
        'Se inhabilitara la unidad de medida. Podria afectar materiales y cotizaciones que la usen.',
        'Eliminar unidad de medida',
        function () {
            fetchPostJsonSinLoading('UnidadMedida/Eliminar', { idUnidadMedida: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Unidad de medida eliminada');
                    listarUnidadesMedida();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar la unidad de medida', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarUnidadMedida() {
    var page = document.getElementById('unidadMedidaPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalUnidadMedida = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalUnidadMedida') : null;

    document.getElementById('btnNuevoUnidadMedida')?.addEventListener('click', abrirNuevaUnidadMedida);
    document.getElementById('btnGuardarUnidadMedida')?.addEventListener('click', guardarUnidadMedida);
    document.getElementById('tablaUnidadesMedidaBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarUnidadMedida(id);
        } else if (action === 'eliminar') {
            eliminarUnidadMedida(id);
        }
    });

    listarUnidadesMedida();
}
