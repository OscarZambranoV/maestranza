'use strict';

let cotTabla = null;
let cotLista = [];
let cotActual = null;
let cotCatalogos = { materiales: [], categoriasManoObra: [], proveedores: [], unidadesMedida: [], usuarios: [], formasPago: [] };
let cotModalLinea = null;

function cotEsc(v) { return typeof escapeHtmlGeneric === 'function' ? escapeHtmlGeneric(v == null ? '' : String(v)) : String(v ?? ''); }
function cotAttr(v) { return typeof escapeAttrGeneric === 'function' ? escapeAttrGeneric(v == null ? '' : String(v)) : cotEsc(v).replace(/"/g, '&quot;'); }
function cotGet(id) { const el = document.getElementById(id); return el ? el.value : ''; }
function cotSet(id, value) { const el = document.getElementById(id); if (el) el.value = value == null ? '' : String(value); }
function cotMoney(v) { return Number(v || 0).toLocaleString('es-CL', { style: 'currency', currency: 'CLP', maximumFractionDigits: 0 }); }
function cotDate(v) { if (!v) return ''; const d = new Date(v); return Number.isNaN(d.getTime()) ? String(v).slice(0, 10) : d.toISOString().slice(0, 10); }
function cotRead(o, n) { return o ? (o[n] ?? o[n.charAt(0).toUpperCase() + n.slice(1)]) : null; }

function cotListar(selectId) {
    fetchGetJsonSinLoading('Cotizacion/Listar', function (data) {
        cotLista = Array.isArray(data) ? data : [];
        cotRenderTabla();
        const id = selectId || (cotActual && cotRead(cotActual, 'idCotizacion')) || (cotLista[0] && cotRead(cotLista[0], 'idCotizacion'));
        if (id) cotSeleccionar(id);
    }, function () {
        const body = document.getElementById('tablaCotizacionesBody');
        if (body) body.innerHTML = '<tr><td colspan="4" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
    });
}

function cotRenderTabla() {
    const body = document.getElementById('tablaCotizacionesBody');
    const badge = document.getElementById('badgeConteoCotizaciones');
    if (badge) badge.textContent = String(cotLista.length);
    if (!body) return;

    if (cotTabla && window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaCotizaciones')) {
        cotTabla.destroy();
        cotTabla = null;
    }

    if (!cotLista.length) {
        body.innerHTML = '<tr><td colspan="4" class="text-muted text-center py-3">Sin cotizaciones registradas.</td></tr>';
        return;
    }

    const actualId = cotActual ? Number(cotRead(cotActual, 'idCotizacion') || 0) : 0;
    body.innerHTML = cotLista.map(function (c) {
        const id = Number(cotRead(c, 'idCotizacion') || 0);
        return `<tr data-id="${id}" class="${id === actualId ? 'table-primary' : ''}">
            <td><div class="fw-semibold">${cotEsc(cotRead(c, 'codigo'))}</div><div class="small text-muted">${cotEsc(cotRead(c, 'titulo'))}</div></td>
            <td>${cotEsc(cotRead(c, 'cliente') || '-')}</td>
            <td><span class="badge bg-light text-dark border">${cotEsc(cotRead(c, 'estado'))}</span></td>
            <td class="text-end text-nowrap">${cotEsc(cotMoney(cotRead(c, 'totalConIVA')))}</td>
        </tr>`;
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        const config = typeof obtenerConfiguracionDataTables === 'function'
            ? obtenerConfiguracionDataTables({ pageLength: 10, lengthChange: false, order: [[0, 'desc']] })
            : { pageLength: 10, lengthChange: false };
        cotTabla = $('#tablaCotizaciones').DataTable(config);
    }
}

function cotSeleccionar(id) {
    fetchGetJsonSinLoading(`Cotizacion/Obtener?id=${encodeURIComponent(id)}`, function (data) {
        cotActual = data;
        cotRenderTabla();
        cotRenderDetalle();
    }, function () {
        mostrarError('No se pudo cargar la cotizacion.');
    });
}

function cotRenderDetalle() {
    const p = document.getElementById('cotizacionDetallePanel');
    if (!p || !cotActual) return;
    const id = Number(cotRead(cotActual, 'idCotizacion') || 0);
    const estado = cotRead(cotActual, 'estado') || '';
    const puedeEditar = estado === 'Borrador' || estado === 'EnEvaluacion';
    const lineas = cotRead(cotActual, 'lineas') || [];
    p.innerHTML = `<div class="d-flex flex-wrap align-items-start justify-content-between gap-3 border-bottom pb-3 mb-3">
        <div>
            <h2 class="h5 mb-1">${cotEsc(cotRead(cotActual, 'codigo'))} · ${cotEsc(cotRead(cotActual, 'titulo'))}</h2>
            <div class="small text-muted">${cotEsc(cotRead(cotActual, 'cliente') || 'Sin cliente')} · Estado: ${cotEsc(estado)}</div>
        </div>
        <div class="d-flex flex-wrap gap-2">
            ${puedeEditar ? '<button type="button" class="btn btn-sm btn-primary" data-action="guardar-cabecera"><i class="mdi mdi-content-save"></i> Guardar</button>' : ''}
            ${puedeEditar ? '<button type="button" class="btn btn-sm btn-success" data-action="nueva-linea"><i class="mdi mdi-plus"></i> Linea</button>' : ''}
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="enviar-cliente"><i class="mdi mdi-send"></i> Enviar</button>
            <button type="button" class="btn btn-sm btn-warning" data-action="adjudicar"><i class="mdi mdi-check-decagram"></i> Adjudicar</button>
        </div>
    </div>
    <form id="frmCotCabecera" autocomplete="off" onsubmit="return false;">
        <div class="row g-3 mb-3">
            <div class="col-md-8"><label class="form-label">Titulo</label><input class="form-control" id="cotTitulo" maxlength="220" value="${cotAttr(cotRead(cotActual, 'titulo'))}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Validez dias</label><input type="number" class="form-control" id="cotValidez" min="1" value="${cotAttr(cotRead(cotActual, 'validezDias') || 15)}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Emision</label><input type="date" class="form-control" id="cotFechaEmision" value="${cotAttr(cotDate(cotRead(cotActual, 'fechaEmision')))}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Inicio estimado</label><input type="date" class="form-control" id="cotInicio" value="${cotAttr(cotDate(cotRead(cotActual, 'fechaEstimadaInicio')))}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Entrega estimada</label><input type="date" class="form-control" id="cotEntrega" value="${cotAttr(cotDate(cotRead(cotActual, 'fechaEstimadaEntrega')))}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Plazo ejecucion dias</label><input type="number" class="form-control" id="cotPlazo" min="0" value="${cotAttr(cotRead(cotActual, 'plazoEjecucionDiasHabiles') || '')}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Tasa IVA</label><input type="number" class="form-control" id="cotTasaIva" min="0" step="0.01" value="${cotAttr(cotRead(cotActual, 'tasaIVA') || 19)}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4 d-flex align-items-end"><div class="form-check mb-2"><input class="form-check-input" type="checkbox" id="cotExento" ${cotRead(cotActual, 'esExentoIVA') ? 'checked' : ''} ${puedeEditar ? '' : 'disabled'} /><label class="form-check-label" for="cotExento">Exento IVA</label></div></div>
            <div class="col-md-4"><label class="form-label">Forma pago catalogo</label><select class="form-select" id="cotFormaPagoId" ${puedeEditar ? '' : 'disabled'}>${cotRenderFormasPagoOptions(cotRead(cotActual, 'formaPagoId'))}</select></div>
            <div class="col-md-4"><label class="form-label">Forma pago texto</label><input class="form-control" id="cotFormaPago" value="${cotAttr(cotRead(cotActual, 'formaPago') || '')}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-md-4"><label class="form-label">Condiciones</label><input class="form-control" id="cotCondiciones" value="${cotAttr(cotRead(cotActual, 'condicionesComerciales') || '')}" ${puedeEditar ? '' : 'disabled'} /></div>
            <div class="col-12"><label class="form-label">Descripcion</label><textarea class="form-control" id="cotDescripcion" rows="2" ${puedeEditar ? '' : 'disabled'}>${cotEsc(cotRead(cotActual, 'descripcion') || '')}</textarea></div>
            <div class="col-md-6"><label class="form-label">Notas cliente</label><textarea class="form-control" id="cotNotasCliente" rows="2" ${puedeEditar ? '' : 'disabled'}>${cotEsc(cotRead(cotActual, 'notasCliente') || '')}</textarea></div>
            <div class="col-md-6"><label class="form-label">Notas internas</label><textarea class="form-control" id="cotNotasInternas" rows="2" ${puedeEditar ? '' : 'disabled'}>${cotEsc(cotRead(cotActual, 'notasInternas') || '')}</textarea></div>
        </div>
    </form>
    <div class="table-responsive">${cotRenderLineas(lineas, puedeEditar)}</div>
    <div class="d-flex justify-content-end mt-3">
        <div class="border rounded p-3" style="min-width: 280px;">
            <div class="d-flex justify-content-between"><span>Subtotal</span><strong>${cotEsc(cotMoney(cotRead(cotActual, 'subtotalLineas')))}</strong></div>
            <div class="d-flex justify-content-between"><span>IVA</span><strong>${cotEsc(cotMoney(cotRead(cotActual, 'montoIVA')))}</strong></div>
            <hr class="my-2" />
            <div class="d-flex justify-content-between fs-5"><span>Total</span><strong>${cotEsc(cotMoney(cotRead(cotActual, 'totalConIVA')))}</strong></div>
        </div>
    </div>`;
}

function cotRenderLineas(lineas, puedeEditar) {
    if (!lineas.length) return '<div class="alert alert-light border mb-0">Sin lineas. Agregue materiales, mano de obra, subcontratos o indirectos.</div>';
    return `<table class="table table-sm align-middle">
        <thead><tr><th>#</th><th>Tipo</th><th>Descripcion</th><th>Unidad</th><th class="text-end">Cant.</th><th class="text-end">Precio</th><th class="text-end">Subtotal</th><th class="text-end">Acciones</th></tr></thead>
        <tbody>${lineas.map(function (l) {
            return `<tr>
                <td>${cotEsc(cotRead(l, 'orden'))}</td>
                <td>${cotEsc(cotRead(l, 'tipoLinea'))}</td>
                <td>${cotEsc(cotRead(l, 'descripcion'))}</td>
                <td>${cotEsc(cotRead(l, 'unidadMedidaCodigo'))}</td>
                <td class="text-end">${cotEsc(Number(cotRead(l, 'cantidad') || 0).toLocaleString('es-CL'))}</td>
                <td class="text-end">${cotEsc(cotMoney(cotRead(l, 'precioUnitario')))}</td>
                <td class="text-end">${cotEsc(cotMoney(cotRead(l, 'subtotal')))}</td>
                <td class="text-end">
                    ${puedeEditar ? `<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar-linea" data-linea-id="${cotAttr(cotRead(l, 'idLineaCotizacion'))}">Editar</button>
                    <button type="button" class="btn btn-sm btn-outline-danger" data-action="eliminar-linea" data-linea-id="${cotAttr(cotRead(l, 'idLineaCotizacion'))}">Eliminar</button>` : ''}
                </td>
            </tr>`;
        }).join('')}</tbody></table>`;
}

function cotCargarCatalogos() {
    fetchGetJsonSinLoading('Cotizacion/Catalogos', function (data) {
        cotCatalogos = {
            materiales: data?.materiales || data?.Materiales || [],
            categoriasManoObra: data?.categoriasManoObra || data?.CategoriasManoObra || [],
            proveedores: data?.proveedores || data?.Proveedores || [],
            unidadesMedida: data?.unidadesMedida || data?.UnidadesMedida || [],
            usuarios: data?.usuarios || data?.Usuarios || [],
            formasPago: data?.formasPago || data?.FormasPago || []
        };
        if (cotActual) cotRenderDetalle();
    });
}

function cotGuardarCabecera() {
    if (!cotActual) return;
    const payload = {
        idCotizacion: Number(cotRead(cotActual, 'idCotizacion') || 0),
        titulo: cotGet('cotTitulo'),
        descripcion: cotGet('cotDescripcion') || null,
        fechaEmision: cotGet('cotFechaEmision'),
        validezDias: Number(cotGet('cotValidez') || 15),
        plazoEjecucionDiasHabiles: Number(cotGet('cotPlazo') || 0) || null,
        fechaEstimadaInicio: cotGet('cotInicio') || null,
        fechaEstimadaEntrega: cotGet('cotEntrega') || null,
        formaPagoId: Number(cotGet('cotFormaPagoId') || 0) || null,
        formaPago: cotGet('cotFormaPago') || null,
        condicionesComerciales: cotGet('cotCondiciones') || null,
        notasInternas: cotGet('cotNotasInternas') || null,
        notasCliente: cotGet('cotNotasCliente') || null,
        esExentoIVA: !!document.getElementById('cotExento')?.checked,
        tasaIVA: Number(cotGet('cotTasaIva') || 19)
    };
    fetchPostJsonSinLoading('Cotizacion/GuardarCabecera', payload, function (resp) {
        if (!resp || !resp.success) { mostrarError(resp?.message || 'No se pudo guardar.'); return; }
        mostrarExito('Cotizacion guardada');
        cotSeleccionar(payload.idCotizacion);
    });
}

function cotAbrirLinea(linea) {
    cotSet('cotLineaId', cotRead(linea, 'idLineaCotizacion') || 0);
    cotSet('cotLineaOrden', cotRead(linea, 'orden') || ((cotRead(cotActual, 'lineas') || []).length + 1));
    cotSet('cotLineaTipo', cotRead(linea, 'tipoLinea') || 'Material');
    cotSet('cotLineaDescripcion', cotRead(linea, 'descripcion') || '');
    cotSet('cotLineaUnidadId', cotRead(linea, 'unidadMedidaId') || '');
    cotSet('cotLineaCantidad', cotRead(linea, 'cantidad') || 1);
    cotSet('cotLineaPrecio', cotRead(linea, 'precioUnitario') || 0);
    cotSet('cotLineaMerma', cotRead(linea, 'mermaPorcentaje') || 0);
    cotSet('cotLineaDescuento', cotRead(linea, 'descuentoPorcentaje') || 0);
    cotSet('cotLineaFuente', cotRead(linea, 'fuentePrecio') || 'Manual');
    cotSet('cotLineaSupuestos', cotRead(linea, 'supuestos') || '');
    cotSet('cotLineaNotas', cotRead(linea, 'notas') || '');
    cotPoblarLineaCatalogos(linea);
    cotModalLinea?.show();
}

function cotPoblarLineaCatalogos(linea) {
    const unidad = document.getElementById('cotLineaUnidadId');
    if (unidad) unidad.innerHTML = cotCatalogos.unidadesMedida.map(x => `<option value="${cotAttr(cotRead(x, 'id'))}">${cotEsc(cotRead(x, 'codigo'))} - ${cotEsc(cotRead(x, 'nombre'))}</option>`).join('');
    const tipo = cotGet('cotLineaTipo');
    const lista = tipo === 'ManoObra' ? cotCatalogos.categoriasManoObra : tipo === 'Subcontrato' ? cotCatalogos.proveedores : tipo === 'Indirecto' ? [] : cotCatalogos.materiales;
    const cat = document.getElementById('cotLineaCatalogoId');
    if (cat) {
        cat.innerHTML = '<option value="">Sin catalogo</option>' + lista.map(x => `<option value="${cotAttr(cotRead(x, 'id'))}" data-precio="${cotAttr(cotRead(x, 'precio') || 0)}" data-unidad="${cotAttr(cotRead(x, 'unidadMedidaId') || '')}">${cotEsc(cotRead(x, 'codigo') ? cotRead(x, 'codigo') + ' - ' : '')}${cotEsc(cotRead(x, 'nombre'))}</option>`).join('');
        const selected = tipo === 'ManoObra' ? cotRead(linea, 'categoriaManoObraId') : tipo === 'Subcontrato' ? cotRead(linea, 'proveedorId') : cotRead(linea, 'materialId');
        cat.value = selected || '';
    }
    if (linea && cotRead(linea, 'unidadMedidaId')) cotSet('cotLineaUnidadId', cotRead(linea, 'unidadMedidaId'));
}

function cotGuardarLinea() {
    const tipo = cotGet('cotLineaTipo');
    const catalogoId = Number(cotGet('cotLineaCatalogoId') || 0) || null;
    const payload = {
        idLineaCotizacion: Number(cotGet('cotLineaId') || 0),
        cotizacionId: Number(cotRead(cotActual, 'idCotizacion') || 0),
        orden: Number(cotGet('cotLineaOrden') || 1),
        tipoLinea: tipo,
        descripcion: cotGet('cotLineaDescripcion'),
        materialId: tipo === 'Material' || tipo === 'Consumible' ? catalogoId : null,
        categoriaManoObraId: tipo === 'ManoObra' ? catalogoId : null,
        proveedorId: tipo === 'Subcontrato' ? catalogoId : null,
        unidadMedidaId: Number(cotGet('cotLineaUnidadId') || 0),
        cantidad: Number(cotGet('cotLineaCantidad') || 0),
        precioUnitario: Number(cotGet('cotLineaPrecio') || 0),
        mermaPorcentaje: Number(cotGet('cotLineaMerma') || 0),
        descuentoPorcentaje: Number(cotGet('cotLineaDescuento') || 0),
        fuentePrecio: cotGet('cotLineaFuente') || 'Manual',
        supuestos: cotGet('cotLineaSupuestos') || null,
        notas: cotGet('cotLineaNotas') || null
    };
    fetchPostJsonSinLoading('Cotizacion/GuardarLinea', payload, function (resp) {
        if (!resp || !resp.success) { mostrarError(resp?.message || 'No se pudo guardar la linea.'); return; }
        mostrarExito('Linea guardada');
        cotModalLinea?.hide();
        cotSeleccionar(payload.cotizacionId);
    });
}

function cotEliminarLinea(id) {
    const ejecutar = function () {
        fetchPostJsonSinLoading('Cotizacion/EliminarLinea', { idLineaCotizacion: Number(id), cotizacionId: Number(cotRead(cotActual, 'idCotizacion')) }, function (resp) {
            if (!resp || !resp.success) { mostrarError(resp?.message || 'No se pudo eliminar.'); return; }
            mostrarExito('Linea eliminada');
            cotSeleccionar(cotRead(cotActual, 'idCotizacion'));
        });
    };
    if (typeof confirmar === 'function') confirmar('La linea se eliminara logicamente.', 'Eliminar linea', ejecutar);
    else ejecutar();
}

function cotEnviar() {
    fetchPostJsonSinLoading('Cotizacion/EnviarCliente', { idCotizacion: Number(cotRead(cotActual, 'idCotizacion')) }, function (resp) {
        if (!resp || !resp.success) { mostrarError(resp?.message || 'No se pudo enviar.'); return; }
        mostrarExito('Cotizacion enviada');
        cotListar(cotRead(cotActual, 'idCotizacion'));
    });
}

function cotAdjudicar() {
    const opciones = cotCatalogos.usuarios.map(u => `<option value="${cotAttr(cotRead(u, 'id'))}">${cotEsc(cotRead(u, 'nombre'))}</option>`).join('');
    if (typeof Swal === 'undefined') return;
    Swal.fire({
        title: 'Adjudicar cotizacion',
        html: `<label class="form-label text-start d-block">Jefe de proyecto</label><select class="form-select" id="cotJefeProyectoId">${opciones}</select>`,
        showCancelButton: true,
        confirmButtonText: 'Adjudicar y crear proyecto',
        cancelButtonText: 'Cancelar',
        preConfirm: function () {
            const id = Number(document.getElementById('cotJefeProyectoId')?.value || 0);
            if (!id) { Swal.showValidationMessage('Seleccione jefe de proyecto.'); return false; }
            return id;
        }
    }).then(function (r) {
        if (!r.isConfirmed) return;
        fetchPostJsonSinLoading('Cotizacion/Adjudicar', { idCotizacion: Number(cotRead(cotActual, 'idCotizacion')), jefeProyectoId: r.value }, function (resp) {
            if (!resp || !resp.success) { mostrarError(resp?.message || 'No se pudo adjudicar.'); return; }
            mostrarExito('Proyecto creado con tareas, ODT y bitacora inicial');
            cotListar(cotRead(cotActual, 'idCotizacion'));
        });
    });
}

function inicializarCotizaciones() {
    const page = document.getElementById('cotizacionPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';
    cotModalLinea = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalLineaCotizacion') : null;
    cotCargarCatalogos();
    cotListar();

    document.getElementById('tablaCotizacionesBody')?.addEventListener('click', function (ev) {
        const row = ev.target.closest('tr[data-id]');
        if (row) cotSeleccionar(row.getAttribute('data-id'));
    });
    document.getElementById('cotizacionDetallePanel')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        if (action === 'guardar-cabecera') cotGuardarCabecera();
        else if (action === 'nueva-linea') cotAbrirLinea(null);
        else if (action === 'editar-linea') {
            const id = Number(btn.getAttribute('data-linea-id') || 0);
            const linea = (cotRead(cotActual, 'lineas') || []).find(l => Number(cotRead(l, 'idLineaCotizacion')) === id);
            cotAbrirLinea(linea);
        } else if (action === 'eliminar-linea') cotEliminarLinea(btn.getAttribute('data-linea-id'));
        else if (action === 'enviar-cliente') cotEnviar();
        else if (action === 'adjudicar') cotAdjudicar();
    });
    document.getElementById('cotizacionDetallePanel')?.addEventListener('change', function (ev) {
        if (ev.target && ev.target.id === 'cotFormaPagoId') cotAplicarFormaPagoSeleccionada();
    });
    document.getElementById('cotLineaTipo')?.addEventListener('change', function () { cotPoblarLineaCatalogos(null); });
    document.getElementById('cotLineaCatalogoId')?.addEventListener('change', function () {
        const opt = this.options[this.selectedIndex];
        const precio = Number(opt?.getAttribute('data-precio') || 0);
        const unidad = opt?.getAttribute('data-unidad');
        if (precio > 0) cotSet('cotLineaPrecio', precio);
        if (unidad) cotSet('cotLineaUnidadId', unidad);
        if (this.value && !cotGet('cotLineaDescripcion')) cotSet('cotLineaDescripcion', opt.textContent || '');
        cotSet('cotLineaFuente', this.value ? 'Catalogo' : 'Manual');
    });
    document.getElementById('btnGuardarLineaCotizacion')?.addEventListener('click', cotGuardarLinea);
}

window.inicializarCotizaciones = inicializarCotizaciones;

function cotRenderFormasPagoOptions(selectedId) {
    const seleccionado = Number(selectedId || 0);
    const opciones = ['<option value="">Sin catalogo</option>'];
    (cotCatalogos.formasPago || []).forEach(function (fp) {
        const id = Number(cotRead(fp, 'id') || 0);
        const codigo = cotRead(fp, 'codigo') || '';
        const nombre = cotRead(fp, 'nombre') || '';
        opciones.push(`<option value="${cotAttr(id)}" ${id === seleccionado ? 'selected' : ''}>${cotEsc(codigo ? codigo + ' - ' : '')}${cotEsc(nombre)}</option>`);
    });

    return opciones.join('');
}

function cotAplicarFormaPagoSeleccionada() {
    const select = document.getElementById('cotFormaPagoId');
    const inputTexto = document.getElementById('cotFormaPago');
    if (!select || !inputTexto || inputTexto.value.trim()) return;

    const item = (cotCatalogos.formasPago || []).find(x => Number(cotRead(x, 'id') || 0) === Number(select.value || 0));
    if (!item) return;

    inputTexto.value = cotRead(item, 'nombre') || '';
}
