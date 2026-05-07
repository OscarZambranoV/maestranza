'use strict';

let modalMaterial = null;
let modalProveedorMaterial = null;
let listaMaterialesCache = [];
let listaCategoriasCache = [];
let listaUnidadesMedidaCache = [];
let listaProveedoresCache = [];
let materialIdEnEdicion = 0;

function listarMateriales() {
    fetchGetJsonSinLoading(
        'Material/Listar',
        function (datos) {
            listaMaterialesCache = Array.isArray(datos) ? datos : [];
            pintarTablaMateriales(listaMaterialesCache);
        },
        function () {
            const body = document.getElementById('tablaMaterialesBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="8" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function cargarCombosMaterial(callback) {
    let pendientes = 3;

    function checkDone() {
        pendientes -= 1;
        if (pendientes === 0 && typeof callback === 'function') callback();
    }

    fetchGetJsonSinLoading('CategoriaMaterial/Listar', function (datos) {
        listaCategoriasCache = Array.isArray(datos) ? datos : [];
        pintarSelectCategorias();
        checkDone();
    }, function () { listaCategoriasCache = []; checkDone(); });

    fetchGetJsonSinLoading('UnidadMedida/Listar', function (datos) {
        listaUnidadesMedidaCache = Array.isArray(datos) ? datos : [];
        pintarSelectUnidadesMedida();
        checkDone();
    }, function () { listaUnidadesMedidaCache = []; checkDone(); });

    fetchGetJsonSinLoading('Proveedor/Listar', function (datos) {
        listaProveedoresCache = Array.isArray(datos) ? datos : [];
        checkDone();
    }, function () { listaProveedoresCache = []; checkDone(); });
}

function pintarSelectCategorias(valorSeleccionado) {
    const sel = document.getElementById('categoriaIdMaterial');
    if (!sel) return;
    const actual = valorSeleccionado !== undefined ? String(valorSeleccionado || '') : sel.value;
    const opciones = ['<option value="">-- Sin categoria --</option>'];
    (listaCategoriasCache || []).forEach(function (c) {
        const id = Number(c.idCategoria || 0);
        const nombre = c.nombre || '';
        if (id > 0 && nombre) {
            opciones.push('<option value="' + id + '">' + escapeHtmlGeneric(nombre) + '</option>');
        }
    });
    sel.innerHTML = opciones.join('');
    sel.value = actual;
}

function pintarSelectUnidadesMedida(valorSeleccionado) {
    const sel = document.getElementById('unidadMedidaIdMaterial');
    if (!sel) return;
    const actual = valorSeleccionado !== undefined ? String(valorSeleccionado || '') : sel.value;
    const opciones = ['<option value="">-- Seleccione --</option>'];
    (listaUnidadesMedidaCache || []).forEach(function (u) {
        const id = Number(u.idUnidadMedida || 0);
        const codigo = u.codigo || '';
        const nombre = u.nombre || '';
        if (id > 0) {
            opciones.push('<option value="' + id + '">' + escapeHtmlGeneric(codigo + ' - ' + nombre) + '</option>');
        }
    });
    sel.innerHTML = opciones.join('');
    sel.value = actual;
}

function pintarSelectProveedores(valorSeleccionado) {
    const sel = document.getElementById('proveedorIdMaterial');
    if (!sel) return;
    const actual = valorSeleccionado !== undefined ? String(valorSeleccionado || '') : sel.value;
    const opciones = ['<option value="">-- Seleccione proveedor --</option>'];
    (listaProveedoresCache || []).forEach(function (p) {
        const id = Number(p.idProveedor || 0);
        const razon = p.razonSocial || '';
        if (id > 0 && razon) {
            opciones.push('<option value="' + id + '">' + escapeHtmlGeneric(razon) + '</option>');
        }
    });
    sel.innerHTML = opciones.join('');
    sel.value = actual;
}

function pintarTablaMateriales(datos) {
    const body = document.getElementById('tablaMaterialesBody');
    const badge = document.getElementById('badgeConteoMateriales');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="8" class="text-muted text-center py-3">Sin materiales registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (m) {
            const id = Number(m.idMaterial || 0);
            return '<tr>' +
                '<td>' + escapeHtmlGeneric(m.sku || '') + '</td>' +
                '<td>' + escapeHtmlGeneric(m.nombre || '') + '</td>' +
                '<td>' + escapeHtmlGeneric(m.categoriaNombre || '') + '</td>' +
                '<td>' + escapeHtmlGeneric(m.unidadMedidaCodigo || '') + '</td>' +
                '<td class="text-end">' + Number(m.precioReferencia || 0).toLocaleString('es-CL') + ' ' + escapeHtmlGeneric(m.monedaReferencia || 'CLP') + '</td>' +
                '<td class="text-center">' + (m.esConsumible ? '<i class="mdi mdi-check text-success"></i>' : '') + '</td>' +
                '<td class="text-center">' + (m.esInventariable ? '<i class="mdi mdi-check text-success"></i>' : '') + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + id + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + id + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoMaterial() {
    materialIdEnEdicion = 0;
    set('idMaterial', '0');
    set('skuMaterial', '');
    set('nombreMaterial', '');
    set('descripcionMaterial', '');
    pintarSelectCategorias('');
    pintarSelectUnidadesMedida('');
    set('normaMaterial', '');
    set('materialTipoMaterial', '');
    set('espesorMaterial', '');
    set('largoMaterial', '');
    set('anchoMaterial', '');
    set('altoMaterial', '');
    set('diametroMaterial', '');
    set('precioReferenciaMaterial', '0');
    set('monedaReferenciaMaterial', 'CLP');
    set('mermaPorcentajeMaterial', '0');
    document.getElementById('esConsumibleMaterial').checked = false;
    document.getElementById('esInventariableMaterial').checked = true;

    document.getElementById('seccionProveedoresMaterial').classList.add('d-none');
    document.getElementById('seccionProveedoresMaterialNuevo').classList.remove('d-none');

    const t = document.getElementById('modalMaterialLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-hexagon-multiple-outline me-2"></i>Nuevo material';
}

function abrirNuevoMaterial() {
    prepararNuevoMaterial();
    modalMaterial?.show();
}

function cargarMaterialEnFormulario(data) {
    materialIdEnEdicion = Number(data.idMaterial || 0);
    set('idMaterial', String(materialIdEnEdicion));
    set('skuMaterial', data.sku || '');
    set('nombreMaterial', data.nombre || '');
    set('descripcionMaterial', data.descripcion || '');
    pintarSelectCategorias(data.categoriaId || '');
    pintarSelectUnidadesMedida(data.unidadMedidaId || '');
    set('normaMaterial', data.norma || '');
    set('materialTipoMaterial', data.materialTipo || '');
    set('espesorMaterial', data.espesor != null ? String(data.espesor) : '');
    set('largoMaterial', data.largo != null ? String(data.largo) : '');
    set('anchoMaterial', data.ancho != null ? String(data.ancho) : '');
    set('altoMaterial', data.alto != null ? String(data.alto) : '');
    set('diametroMaterial', data.diametro != null ? String(data.diametro) : '');
    set('precioReferenciaMaterial', data.precioReferencia != null ? String(data.precioReferencia) : '0');
    set('monedaReferenciaMaterial', data.monedaReferencia || 'CLP');
    set('mermaPorcentajeMaterial', data.mermaPorcentaje != null ? String(data.mermaPorcentaje) : '0');
    document.getElementById('esConsumibleMaterial').checked = !!data.esConsumible;
    document.getElementById('esInventariableMaterial').checked = data.esInventariable !== false;

    document.getElementById('seccionProveedoresMaterial').classList.remove('d-none');
    document.getElementById('seccionProveedoresMaterialNuevo').classList.add('d-none');

    const t = document.getElementById('modalMaterialLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-hexagon-multiple-outline me-2"></i>Editar material';

    pintarTablaProveedoresMaterial(data.proveedores || []);
}

function editarMaterial(id) {
    fetchGetJsonSinLoading(
        'Material/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data || !data.idMaterial) {
                mostrarError('No se encontro el material.');
                return;
            }
            cargarMaterialEnFormulario(data);
            modalMaterial?.show();
        },
        function () {
            mostrarError('No se pudo cargar el material.');
        }
    );
}

function guardarMaterial() {
    const payload = {
        idMaterial: parseInt(get('idMaterial') || '0', 10),
        sku: get('skuMaterial'),
        nombre: get('nombreMaterial'),
        descripcion: get('descripcionMaterial') || null,
        categoriaId: parseInt(get('categoriaIdMaterial') || '0', 10) || null,
        unidadMedidaId: parseInt(get('unidadMedidaIdMaterial') || '0', 10),
        norma: get('normaMaterial') || null,
        materialTipo: get('materialTipoMaterial') || null,
        espesor: get('espesorMaterial') ? parseFloat(get('espesorMaterial')) : null,
        largo: get('largoMaterial') ? parseFloat(get('largoMaterial')) : null,
        ancho: get('anchoMaterial') ? parseFloat(get('anchoMaterial')) : null,
        alto: get('altoMaterial') ? parseFloat(get('altoMaterial')) : null,
        diametro: get('diametroMaterial') ? parseFloat(get('diametroMaterial')) : null,
        precioReferencia: parseFloat(get('precioReferenciaMaterial') || '0'),
        monedaReferencia: get('monedaReferenciaMaterial') || 'CLP',
        mermaPorcentaje: parseFloat(get('mermaPorcentajeMaterial') || '0'),
        esConsumible: document.getElementById('esConsumibleMaterial').checked,
        esInventariable: document.getElementById('esInventariableMaterial').checked
    };

    if (!(payload.sku || '').trim()) {
        mostrarError('Debe ingresar el SKU');
        return;
    }
    if (!(payload.nombre || '').trim()) {
        mostrarError('Debe ingresar el nombre');
        return;
    }
    if (!payload.unidadMedidaId) {
        mostrarError('Debe seleccionar la unidad de medida');
        return;
    }

    const btn = document.getElementById('btnGuardarMaterial');
    if (btn) btn.disabled = true;

    fetchPostJsonSinLoading('Material/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Material guardado');
            if (resp.id && !payload.idMaterial) {
                materialIdEnEdicion = resp.id;
                set('idMaterial', String(resp.id));
                document.getElementById('seccionProveedoresMaterial').classList.remove('d-none');
                document.getElementById('seccionProveedoresMaterialNuevo').classList.add('d-none');
                pintarTablaProveedoresMaterial([]);
            } else {
                modalMaterial?.hide();
                listarMateriales();
            }
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el material');
        }
        if (btn) btn.disabled = false;
    });
}

function eliminarMaterial(id) {
    confirmar(
        'Esta seguro que desea deshabilitar este material?',
        'Confirmar',
        function () {
            fetchPostJsonSinLoading('Material/Eliminar', { idMaterial: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Material eliminado');
                    listarMateriales();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el material', 'No se puede eliminar');
                }
            });
        }
    );
}

function pintarTablaProveedoresMaterial(datos) {
    const body = document.getElementById('tablaProveedoresMaterialBody');
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-2">Sin proveedores</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (mp) {
            const id = Number(mp.id || 0);
            return '<tr>' +
                '<td>' + escapeHtmlGeneric(mp.proveedorRazonSocial || '') + '</td>' +
                '<td>' + escapeHtmlGeneric(mp.codigoProveedor || '') + '</td>' +
                '<td class="text-end">' + Number(mp.precioActual || 0).toLocaleString('es-CL') + ' ' + escapeHtmlGeneric(mp.moneda || 'CLP') + '</td>' +
                '<td class="text-center">' + (mp.leadTimeDias != null ? mp.leadTimeDias + ' dias' : '') + '</td>' +
                '<td class="text-center">' + (mp.esPreferido ? '<i class="mdi mdi-star text-warning"></i>' : '') + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-danger" data-action="eliminarProveedor" data-id="' + id + '">Quitar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function recargarProveedoresMaterial() {
    if (!materialIdEnEdicion) return;
    fetchGetJsonSinLoading(
        'Material/ListarProveedores?materialId=' + encodeURIComponent(materialIdEnEdicion),
        function (datos) {
            pintarTablaProveedoresMaterial(Array.isArray(datos) ? datos : []);
        },
        function () {}
    );
}

function abrirAgregarProveedorMaterial() {
    set('idMaterialProveedor', '0');
    set('materialIdProveedor', String(materialIdEnEdicion));
    pintarSelectProveedores('');
    set('precioActualProveedor', '0');
    set('monedaProveedor', 'CLP');
    set('codigoProveedorMaterial', '');
    set('leadTimeDiasProveedor', '');
    document.getElementById('esPreferidoProveedor').checked = false;
    set('notasProveedorMaterial', '');

    const t = document.getElementById('modalProveedorMaterialLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-truck me-2"></i>Agregar proveedor';

    modalProveedorMaterial?.show();
}

function guardarProveedorMaterial() {
    const payload = {
        id: parseInt(get('idMaterialProveedor') || '0', 10),
        materialId: parseInt(get('materialIdProveedor') || '0', 10),
        proveedorId: parseInt(get('proveedorIdMaterial') || '0', 10),
        precioActual: parseFloat(get('precioActualProveedor') || '0'),
        moneda: get('monedaProveedor') || 'CLP',
        codigoProveedor: get('codigoProveedorMaterial') || null,
        leadTimeDias: get('leadTimeDiasProveedor') ? parseInt(get('leadTimeDiasProveedor'), 10) : null,
        esPreferido: document.getElementById('esPreferidoProveedor').checked,
        notas: get('notasProveedorMaterial') || null
    };

    if (!payload.materialId) {
        mostrarError('Debe indicar el material');
        return;
    }
    if (!payload.proveedorId) {
        mostrarError('Debe seleccionar el proveedor');
        return;
    }

    const btn = document.getElementById('btnGuardarProveedorMaterial');
    if (btn) btn.disabled = true;

    fetchPostJsonSinLoading('Material/GuardarProveedor', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Proveedor del material guardado');
            modalProveedorMaterial?.hide();
            recargarProveedoresMaterial();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el proveedor del material');
        }
        if (btn) btn.disabled = false;
    });
}

function eliminarProveedorMaterial(id) {
    confirmar(
        'Esta seguro que desea quitar este proveedor del material?',
        'Confirmar',
        function () {
            fetchPostJsonSinLoading('Material/EliminarProveedor', { id: id, materialId: materialIdEnEdicion }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Proveedor quitado del material');
                    recargarProveedoresMaterial();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo quitar el proveedor');
                }
            });
        }
    );
}

function inicializarMaterial() {
    const page = document.getElementById('materialPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    modalMaterial = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalMaterial') : null;
    modalProveedorMaterial = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalProveedorMaterial') : null;

    document.getElementById('btnNuevoMaterial')?.addEventListener('click', abrirNuevoMaterial);
    document.getElementById('btnGuardarMaterial')?.addEventListener('click', guardarMaterial);
    document.getElementById('btnAgregarProveedorMaterial')?.addEventListener('click', abrirAgregarProveedorMaterial);
    document.getElementById('btnGuardarProveedorMaterial')?.addEventListener('click', guardarProveedorMaterial);

    document.getElementById('tablaMaterialesBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;
        if (action === 'editar') editarMaterial(id);
        else if (action === 'eliminar') eliminarMaterial(id);
    });

    document.getElementById('tablaProveedoresMaterialBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;
        if (action === 'eliminarProveedor') eliminarProveedorMaterial(id);
    });

    cargarCombosMaterial(function () {
        listarMateriales();
    });
}
