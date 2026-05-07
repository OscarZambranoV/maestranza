'use strict';

let modalCategoriaManoObra = null;
let listaCategoriaManoObraCache = [];

function listarCategoriaManoObra() {
    fetchGetJsonSinLoading(
        'CategoriaManoObra/Listar',
        function (datos) {
            listaCategoriaManoObraCache = Array.isArray(datos) ? datos : [];
            pintarTablaCategoriaManoObra(listaCategoriaManoObraCache);
        },
        function () {
            const body = document.getElementById('tablaCategoriaManoObraBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="6" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function formatearMonedaCategoriaManoObra(valor) {
    const numero = Number(valor || 0);
    return numero.toLocaleString('es-CL', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

function calcularUsoCategoriaManoObra(c) {
    return (Number(c.cantidadLineasCotizacion || 0) +
        Number(c.cantidadLineasChangeOrder || 0) +
        Number(c.cantidadUsuarios || 0) +
        Number(c.cantidadRecargos || 0));
}

function pintarTablaCategoriaManoObra(datos) {
    const body = document.getElementById('tablaCategoriaManoObraBody');
    const badge = document.getElementById('badgeConteoCategoriaManoObra');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Sin categorias registradas</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (c) {
            const id = Number(c.idCategoriaManoObra || 0);
            const uso = calcularUsoCategoriaManoObra(c);
            return '<tr>' +
                '<td>' + escapeHtmlGeneric(c.codigo || '') + '</td>' +
                '<td>' +
                    '<div class="fw-semibold">' + escapeHtmlGeneric(c.nombre || '') + '</div>' +
                    (c.descripcion ? '<div class="text-muted small">' + escapeHtmlGeneric(c.descripcion) + '</div>' : '') +
                '</td>' +
                '<td>' + escapeHtmlGeneric(c.modoPago || '') + '</td>' +
                '<td class="text-end">' + formatearMonedaCategoriaManoObra(c.tarifaBase) + '</td>' +
                '<td class="text-center">' + uso + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + id + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + id + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevaCategoriaManoObra() {
    set('idCategoriaManoObra', '0');
    set('nombreCategoriaManoObra', '');
    set('codigoCategoriaManoObra', '');
    set('descripcionCategoriaManoObra', '');
    set('modoPagoCategoriaManoObra', 'Hora');
    set('tarifaBaseCategoriaManoObra', '0');
    set('monedaCategoriaManoObra', 'CLP');

    const t = document.getElementById('modalCategoriaManoObraLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-account-hard-hat-outline me-2"></i>Nueva categoria';
}

function abrirNuevaCategoriaManoObra() {
    prepararNuevaCategoriaManoObra();
    modalCategoriaManoObra?.show();
}

function cargarCategoriaManoObraEnFormulario(data) {
    set('idCategoriaManoObra', String(data.idCategoriaManoObra || 0));
    set('nombreCategoriaManoObra', data.nombre || '');
    set('codigoCategoriaManoObra', data.codigo || '');
    set('descripcionCategoriaManoObra', data.descripcion || '');
    set('modoPagoCategoriaManoObra', data.modoPago || 'Hora');
    set('tarifaBaseCategoriaManoObra', String(data.tarifaBase || 0));
    set('monedaCategoriaManoObra', data.moneda || 'CLP');

    const t = document.getElementById('modalCategoriaManoObraLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-account-hard-hat-outline me-2"></i>Editar categoria';
}

function editarCategoriaManoObra(id) {
    fetchGetJsonSinLoading(
        'CategoriaManoObra/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data || !data.idCategoriaManoObra) {
                mostrarError('No se encontro la categoria.');
                return;
            }

            cargarCategoriaManoObraEnFormulario(data);
            modalCategoriaManoObra?.show();
        },
        function () {
            mostrarError('No se pudo cargar la categoria.');
        }
    );
}

function guardarCategoriaManoObra() {
    const tarifa = Number(get('tarifaBaseCategoriaManoObra') || 0);
    const payload = {
        idCategoriaManoObra: parseInt(get('idCategoriaManoObra') || '0', 10),
        nombre: get('nombreCategoriaManoObra'),
        codigo: get('codigoCategoriaManoObra') || null,
        descripcion: get('descripcionCategoriaManoObra') || null,
        modoPago: get('modoPagoCategoriaManoObra'),
        tarifaBase: Number.isFinite(tarifa) ? tarifa : 0,
        moneda: get('monedaCategoriaManoObra') || 'CLP'
    };

    if (!(payload.nombre || '').trim()) {
        mostrarError('Debe ingresar el nombre');
        return;
    }

    if (!(payload.modoPago || '').trim()) {
        mostrarError('Debe seleccionar el modo de pago');
        return;
    }

    if (payload.tarifaBase < 0) {
        mostrarError('La tarifa base no puede ser negativa');
        return;
    }

    const btn = document.getElementById('btnGuardarCategoriaManoObra');
    if (btn) btn.disabled = true;

    fetchPostJsonSinLoading('CategoriaManoObra/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Categoria guardada');
            modalCategoriaManoObra?.hide();
            listarCategoriaManoObra();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar la categoria');
        }

        if (btn) btn.disabled = false;
    });
}

function eliminarCategoriaManoObra(id) {
    confirmar(
        'Esta seguro que desea deshabilitar esta categoria de mano de obra?',
        'Confirmar',
        function () {
            fetchPostJsonSinLoading('CategoriaManoObra/Eliminar', { idCategoriaManoObra: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Categoria eliminada');
                    listarCategoriaManoObra();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar la categoria', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarCategoriaManoObra() {
    const page = document.getElementById('categoriaManoObraPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    modalCategoriaManoObra = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalCategoriaManoObra') : null;

    document.getElementById('btnNuevaCategoriaManoObra')?.addEventListener('click', abrirNuevaCategoriaManoObra);
    document.getElementById('btnGuardarCategoriaManoObra')?.addEventListener('click', guardarCategoriaManoObra);

    document.getElementById('tablaCategoriaManoObraBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') editarCategoriaManoObra(id);
        else if (action === 'eliminar') eliminarCategoriaManoObra(id);
    });

    listarCategoriaManoObra();
}
