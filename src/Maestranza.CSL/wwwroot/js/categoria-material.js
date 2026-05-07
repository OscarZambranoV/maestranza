'use strict';

let modalCategoria = null;
let listaCategoriasCache = [];

function esCategoriaRaiz(c) {
    return !c || !c.categoriaPadreId;
}

function listarCategorias() {
    fetchGetJsonSinLoading(
        'CategoriaMaterial/Listar',
        function (datos) {
            listaCategoriasCache = Array.isArray(datos) ? datos : [];
            pintarTablaCategorias(listaCategoriasCache);
            pintarSelectCategoriaPadre();
        },
        function () {
            const body = document.getElementById('tablaCategoriasBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="6" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaCategorias(datos) {
    const body = document.getElementById('tablaCategoriasBody');
    const badge = document.getElementById('badgeConteoCategorias');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Sin categorias registradas</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (c) {
            const id = Number(c.idCategoria || 0);
            const esSub = !!c.categoriaPadreId;
            return '<tr>' +
                '<td>' + escapeHtmlGeneric(c.codigo || '') + '</td>' +
                '<td>' + escapeHtmlGeneric(c.nombre || '') + '</td>' +
                '<td>' + (esSub ? escapeHtmlGeneric(c.categoriaPadreNombre || '') : '<span class="text-muted">Principal</span>') + '</td>' +
                '<td class="text-center">' + (c.cantidadMateriales || 0) + '</td>' +
                '<td class="text-center">' + (c.cantidadSubcategorias || 0) + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + id + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + id + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function pintarSelectCategoriaPadre(valorSeleccionado) {
    const sel = document.getElementById('categoriaPadreId');
    if (!sel) return;

    const actual = valorSeleccionado !== undefined ? String(valorSeleccionado || '') : sel.value;
    const idActual = parseInt(get('idCategoria') || '0', 10) || 0;
    const opciones = ['<option value="">-- Seleccione categoria --</option>'];
    (listaCategoriasCache || []).forEach(function (c) {
        const id = Number(c.idCategoria || 0);
        const nombre = c.nombre || '';
        if (id > 0 && nombre && esCategoriaRaiz(c) && id !== idActual) {
            opciones.push('<option value="' + id + '">' + escapeHtmlGeneric(nombre) + '</option>');
        }
    });

    sel.innerHTML = opciones.join('');
    sel.value = actual;
}

function setNivelCategoria(nivel) {
    const cont = document.getElementById('contenedorCategoriaPadre');
    const sel = document.getElementById('categoriaPadreId');
    if (!cont || !sel) return;

    if (nivel === 'sub') {
        cont.style.display = '';
    } else {
        cont.style.display = 'none';
        sel.value = '';
    }
}

function getNivelCategoria() {
    const isSub = document.getElementById('categoriaNivelSub')?.checked;
    return isSub ? 'sub' : 'principal';
}

function prepararNuevaCategoria() {
    set('idCategoria', '0');
    set('nombreCategoria', '');
    set('codigoCategoria', '');
    set('descripcionCategoria', '');
    document.getElementById('categoriaNivelPrincipal').checked = true;
    document.getElementById('categoriaNivelSub').checked = false;
    pintarSelectCategoriaPadre('');
    setNivelCategoria('principal');

    const t = document.getElementById('modalCategoriaLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-tag-multiple-outline me-2"></i>Nueva categoria';
}

function abrirNuevaCategoria() {
    prepararNuevaCategoria();
    modalCategoria?.show();
}

function cargarCategoriaEnFormulario(data) {
    set('idCategoria', String(data.idCategoria || 0));
    set('nombreCategoria', data.nombre || '');
    set('codigoCategoria', data.codigo || '');
    set('descripcionCategoria', data.descripcion || '');
    const tienePadre = !!data.categoriaPadreId;
    document.getElementById('categoriaNivelPrincipal').checked = !tienePadre;
    document.getElementById('categoriaNivelSub').checked = tienePadre;
    pintarSelectCategoriaPadre(data.categoriaPadreId || '');
    setNivelCategoria(tienePadre ? 'sub' : 'principal');

    const t = document.getElementById('modalCategoriaLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-tag-multiple-outline me-2"></i>Editar categoria';
}

function editarCategoria(id) {
    fetchGetJsonSinLoading(
        'CategoriaMaterial/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data || !data.idCategoria) {
                mostrarError('No se encontro la categoria.');
                return;
            }
            cargarCategoriaEnFormulario(data);
            modalCategoria?.show();
        },
        function () {
            mostrarError('No se pudo cargar la categoria.');
        }
    );
}

function guardarCategoria() {
    const nivel = getNivelCategoria();
    const payload = {
        idCategoria: parseInt(get('idCategoria') || '0', 10),
        nombre: get('nombreCategoria'),
        codigo: get('codigoCategoria') || null,
        descripcion: get('descripcionCategoria') || null,
        categoriaPadreId: nivel === 'sub' ? (parseInt(get('categoriaPadreId') || '0', 10) || null) : null
    };

    if (!(payload.nombre || '').trim()) {
        mostrarError('Debe ingresar el nombre');
        return;
    }

    if (nivel === 'sub' && !payload.categoriaPadreId) {
        mostrarError('Debe seleccionar la categoria principal');
        return;
    }

    const btn = document.getElementById('btnGuardarCategoria');
    if (btn) btn.disabled = true;

    fetchPostJsonSinLoading('CategoriaMaterial/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Categoria guardada');
            modalCategoria?.hide();
            listarCategorias();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar la categoria');
        }
        if (btn) btn.disabled = false;
    });
}

function eliminarCategoria(id) {
    confirmar(
        'Esta seguro que desea deshabilitar esta categoria?',
        'Confirmar',
        function () {
            fetchPostJsonSinLoading('CategoriaMaterial/Eliminar', { idCategoria: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Categoria eliminada');
                    listarCategorias();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar la categoria', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarCategoriaMaterial() {
    const page = document.getElementById('categoriaMaterialPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    modalCategoria = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalCategoria') : null;

    document.getElementById('btnNuevaCategoria')?.addEventListener('click', abrirNuevaCategoria);
    document.getElementById('btnGuardarCategoria')?.addEventListener('click', guardarCategoria);
    document.getElementById('categoriaNivelPrincipal')?.addEventListener('change', function () { setNivelCategoria(getNivelCategoria()); });
    document.getElementById('categoriaNivelSub')?.addEventListener('change', function () { setNivelCategoria(getNivelCategoria()); });

    document.getElementById('tablaCategoriasBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;
        if (action === 'editar') editarCategoria(id);
        else if (action === 'eliminar') eliminarCategoria(id);
    });

    listarCategorias();
}
