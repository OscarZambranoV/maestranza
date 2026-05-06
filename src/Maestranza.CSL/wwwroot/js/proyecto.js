'use strict';

/**
 * ══════════════════════════════════════════════════
 * PROYECTO.JS — Maestranza (FASE 1: prototipo HTML)
 * Layout 3 paneles: Proyectos | Secciones | Detalle
 * Datos mock — sin conexión a BD.
 * Usa Generic.js exclusivamente para HTTP/CSRF/errores.
 * ══════════════════════════════════════════════════
 */

/** @typedef {'completada'|'en_curso'|'pendiente'|'no_aplica'} EstadoSeccion */

/**
 * Definición de secciones por tipo de proyecto.
 * @type {Array<{tipo: string, etiqueta: string, icon: string, soloConPropuesta: boolean, soloDirecto: boolean}>}
 */
const SECCIONES_DEF = [
    { tipo: 'General',        etiqueta: 'General',            icon: 'mdi-view-dashboard-outline', soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Oportunidad',    etiqueta: 'Oportunidad',        icon: 'mdi-file-document-outline',  soloConPropuesta: true,  soloDirecto: false },
    { tipo: 'Cotizacion',     etiqueta: 'Cotización',         icon: 'mdi-clipboard-text-outline', soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Planificacion',  etiqueta: 'Planificación / OT', icon: 'mdi-sitemap-outline',        soloConPropuesta: false, soloDirecto: false },
    { tipo: 'ChangeOrders',   etiqueta: 'Change Orders',      icon: 'mdi-swap-horizontal',        soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Bitacora',       etiqueta: 'Bitácora',           icon: 'mdi-notebook-outline',       soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Despachos',      etiqueta: 'Despachos',          icon: 'mdi-truck-outline',          soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Calidad',        etiqueta: 'Control Calidad',    icon: 'mdi-check-circle-outline',   soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Facturacion',    etiqueta: 'Facturación',        icon: 'mdi-cash-multiple',          soloConPropuesta: false, soloDirecto: false },
    { tipo: 'Adjuntos',       etiqueta: 'Adjuntos',           icon: 'mdi-paperclip',             soloConPropuesta: false, soloDirecto: false },
];

/**
 * Datos de demostración.
 * @type {Array<<{
 *   id: string,
 *   codigo: string,
 *   titulo: string,
 *   cliente: string,
 *   faseActual: string,
 *   fechaInicio: string,
 *   conPropuesta: boolean,
 *   secciones: Record<string, { estado: EstadoSeccion, resumen: string }>,
 *   detalle: Record<string, Record<string, string>>
 * }>>}
 */
const MOCK_PROYECTOS = [
    {
        id: 'p-demo-1',
        codigo: 'PRY-2026-0001',
        titulo: 'Mantención línea de producción sur',
        cliente: 'Faenas del Norte',
        faseActual: 'Cotización',
        fechaInicio: '02/05/2026',
        conPropuesta: true,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En cotización · 0% avance' },
            Oportunidad:   { estado: 'completada', resumen: 'OPO-2026-001 · Ganada · 02/05' },
            Cotizacion:    { estado: 'en_curso',  resumen: 'COT-2026-005 · En evaluación' },
            Planificacion: { estado: 'pendiente', resumen: 'Pendiente adjudicación' },
            ChangeOrders:  { estado: 'pendiente', resumen: '0 change orders' },
            Bitacora:      { estado: 'pendiente', resumen: '0 entradas' },
            Despachos:     { estado: 'pendiente', resumen: '0 despachos' },
            Calidad:       { estado: 'pendiente', resumen: '0 controles' },
            Facturacion:   { estado: 'pendiente', resumen: '$0 / $45.458.000' },
            Adjuntos:      { estado: 'pendiente', resumen: '2 archivos' },
        },
        detalle: {
            General: {
                'Código': 'PRY-2026-0001',
                'Título': 'Mantención línea de producción sur',
                'Cliente': 'Faenas del Norte',
                'Estado': 'EnCotizacion',
                'Jefe de proyecto': 'M. Soto',
                'Fecha inicio planificada': '—',
                'Fecha término planificada': '—',
                'Monto adjudicado': '—',
                '% Avance': '0%',
            },
            Oportunidad: {
                'Código': 'OPO-2026-001',
                'Título': 'Mantención línea de producción sur',
                'Cliente': 'Faenas del Norte',
                'Origen': 'Contacto comercial',
                'Estado': 'Ganada',
                'Monto estimado': '$ 45.000.000 CLP',
                'Plazo respuesta': '15/04/2026',
                'Responsable': 'M. Soto',
            },
            Cotizacion: {
                'Código': 'COT-2026-005',
                'Origen': 'Oportunidad',
                'Emisión': '04/05/2026',
                'Vencimiento': '19/05/2026',
                'Subtotal': '$ 38.200.000',
                'IVA': '$ 7.258.000',
                'Total': '$ 45.458.000 CLP',
                'Forma de pago': '50% anticipo, 50% contra entrega',
                'Estado': 'EnEvaluacion',
                'Versión': '1',
            },
            Planificacion: {},
            ChangeOrders: {},
            Bitacora: {},
            Despachos: {},
            Calidad: {},
            Facturacion: {},
            Adjuntos: {},
        },
    },
    {
        id: 'p-demo-2',
        codigo: 'PRY-2026-0002',
        titulo: 'Reparación compresor principal',
        cliente: 'Minera Atacama',
        faseActual: 'Oportunidad',
        fechaInicio: '05/05/2026',
        conPropuesta: true,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En oportunidad · 0% avance' },
            Oportunidad:   { estado: 'en_curso',  resumen: 'OPO-2026-014 · Borrador' },
            Cotizacion:    { estado: 'pendiente', resumen: 'Pendiente aprobación' },
            Planificacion: { estado: 'pendiente', resumen: 'Pendiente' },
            ChangeOrders:  { estado: 'pendiente', resumen: '0 change orders' },
            Bitacora:      { estado: 'pendiente', resumen: '0 entradas' },
            Despachos:     { estado: 'pendiente', resumen: '0 despachos' },
            Calidad:       { estado: 'pendiente', resumen: '0 controles' },
            Facturacion:   { estado: 'pendiente', resumen: '$0 / $0' },
            Adjuntos:      { estado: 'pendiente', resumen: '0 archivos' },
        },
        detalle: {
            General: {
                'Código': 'PRY-2026-0002',
                'Título': 'Reparación compresor principal',
                'Cliente': 'Minera Atacama',
                'Estado': 'EnOportunidad',
                'Jefe de proyecto': 'L. Fuentes',
                'Fecha inicio planificada': '—',
                'Fecha término planificada': '—',
                'Monto adjudicado': '—',
                '% Avance': '0%',
            },
            Oportunidad: {
                'Código': 'OPO-2026-014',
                'Título': 'Reparación compresor principal',
                'Cliente': 'Minera Atacama',
                'Origen': 'Licitación interna',
                'Estado': 'Borrador',
                'Monto estimado': '$ 12.500.000 CLP',
                'Plazo respuesta': '20/05/2026',
                'Responsable': 'L. Fuentes',
            },
            Cotizacion: {},
            Planificacion: {},
            ChangeOrders: {},
            Bitacora: {},
            Despachos: {},
            Calidad: {},
            Facturacion: {},
            Adjuntos: {},
        },
    },
    {
        id: 'p-demo-3',
        codigo: 'PRY-2026-0003',
        titulo: 'Servicio correctivo bomba RA-02',
        cliente: 'Agroindustrial Valle Verde',
        faseActual: 'Cotización',
        fechaInicio: '01/05/2026',
        conPropuesta: false,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En cotización · 0% avance' },
            Cotizacion:    { estado: 'en_curso',  resumen: 'COT-2026-012 · Borrador' },
            Planificacion: { estado: 'pendiente', resumen: 'Pendiente' },
            ChangeOrders:  { estado: 'pendiente', resumen: '0 change orders' },
            Bitacora:      { estado: 'pendiente', resumen: '0 entradas' },
            Despachos:     { estado: 'pendiente', resumen: '0 despachos' },
            Calidad:       { estado: 'pendiente', resumen: '0 controles' },
            Facturacion:   { estado: 'pendiente', resumen: '$0 / $4.879.000' },
            Adjuntos:      { estado: 'pendiente', resumen: '1 archivo' },
        },
        detalle: {
            General: {
                'Código': 'PRY-2026-0003',
                'Título': 'Servicio correctivo bomba RA-02',
                'Cliente': 'Agroindustrial Valle Verde',
                'Estado': 'EnCotizacion',
                'Jefe de proyecto': '—',
                'Fecha inicio planificada': '—',
                'Fecha término planificada': '—',
                'Monto adjudicado': '—',
                '% Avance': '0%',
            },
            Cotizacion: {
                'Código': 'COT-2026-012',
                'Origen': 'Directa',
                'Emisión': '01/05/2026',
                'Vencimiento': '16/05/2026',
                'Subtotal': '$ 4.100.000',
                'IVA': '$ 779.000',
                'Total': '$ 4.879.000 CLP',
                'Forma de pago': 'Pago único a 30 días',
                'Estado': 'Borrador',
                'Versión': '1',
            },
            Planificacion: {},
            ChangeOrders: {},
            Bitacora: {},
            Despachos: {},
            Calidad: {},
            Facturacion: {},
            Adjuntos: {},
        },
    },
    {
        id: 'p-demo-4',
        codigo: 'PRY-2026-0004',
        titulo: 'Fabricación tolva de descarga',
        cliente: 'SIDER Corp',
        faseActual: 'Ejecución',
        fechaInicio: '15/04/2026',
        conPropuesta: true,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En ejecución · 55% avance' },
            Oportunidad:   { estado: 'completada', resumen: 'OPO-2026-003 · Ganada · 15/04' },
            Cotizacion:    { estado: 'completada', resumen: 'COT-2026-003 · Adjudicada' },
            Planificacion: { estado: 'completada', resumen: '4 OT · 4 completadas' },
            ChangeOrders:  { estado: 'en_curso',  resumen: '1 CO · Pendiente aprobación' },
            Bitacora:      { estado: 'en_curso',  resumen: '8 entradas recientes' },
            Despachos:     { estado: 'en_curso',  resumen: '1 / 2 despachos' },
            Calidad:       { estado: 'en_curso',  resumen: '2 controles · 1 pendiente' },
            Facturacion:   { estado: 'en_curso',  resumen: '$22.5M / $38.2M' },
            Adjuntos:      { estado: 'en_curso',  resumen: '7 archivos' },
        },
        detalle: {
            General: {
                'Código': 'PRY-2026-0004',
                'Título': 'Fabricación tolva de descarga',
                'Cliente': 'SIDER Corp',
                'Estado': 'EnEjecucion',
                'Jefe de proyecto': 'R. Díaz',
                'Fecha inicio planificada': '20/04/2026',
                'Fecha término planificada': '15/06/2026',
                'Monto adjudicado': '$ 38.200.000 CLP',
                '% Avance': '55%',
            },
            Oportunidad: {
                'Código': 'OPO-2026-003',
                'Título': 'Fabricación tolva de descarga',
                'Cliente': 'SIDER Corp',
                'Origen': 'Contacto comercial',
                'Estado': 'Ganada',
                'Monto estimado': '$ 40.000.000 CLP',
                'Plazo respuesta': '10/04/2026',
                'Responsable': 'R. Díaz',
            },
            Cotizacion: {
                'Código': 'COT-2026-003',
                'Origen': 'Oportunidad',
                'Emisión': '11/04/2026',
                'Vencimiento': '—',
                'Subtotal': '$ 32.100.000',
                'IVA': '$ 6.099.000',
                'Total': '$ 38.199.000 CLP',
                'Forma de pago': '30% anticipo, 70% contra despacho final',
                'Estado': 'Adjudicada',
                'Versión': '2',
            },
            Planificacion: {
                'Total OT': '4',
                'Completadas': '4',
                'En curso': '0',
                'Pendientes': '0',
            },
            ChangeOrders: {
                'CO-001': 'Ampliación soporte lateral — Pendiente aprobación interna',
                'Monto adicional estimado': '$ 2.400.000',
            },
            Bitacora: {
                'Entradas recientes': '8',
                'Última entrada': '04/05/2026 — Avance soldadura tolva completa',
            },
            Despachos: {
                'Parciales': '1 de 2',
                'DES-001': 'Despacho parcial (componentes soldados) — 02/05/2026',
                'DES-002': 'Pendiente — armado final',
            },
            Calidad: {
                'Controles': '2',
                'CC-001': 'Inspección dimensional — Conforme',
                'CC-002': 'Inspección soldadura — Pendiente',
            },
            Facturacion: {
                'Facturas emitidas': '1',
                'FAC-001': 'Anticipo 30% — $11.430.000 — Pagada',
                'Saldo pendiente': '$26.769.000',
            },
            Adjuntos: {
                'Total archivos': '7',
                'Planos': '3',
                'Certificados': '2',
                'Otros': '2',
            },
        },
    },
];

let _listaProyectos = MOCK_PROYECTOS.slice();
let _proyectoSeleccionadoId = null;
let _seccionActiva = null;

/* ── Utilidades ── */

function esc(txt) {
    if (typeof escapeHtmlGeneric === 'function') return escapeHtmlGeneric(String(txt ?? ''));
    const d = document.createElement('div');
    d.textContent = txt == null ? '' : String(txt);
    return d.innerHTML;
}

/** @param {EstadoSeccion} estado */
function badgeSeccion(estado) {
    switch (estado) {
        case 'completada':  return '<span class="badge bg-success" title="Completada">✓</span>';
        case 'en_curso':    return '<span class="badge bg-warning text-dark" title="En curso">⏳</span>';
        case 'no_aplica':  return '<span class="badge bg-dark" title="No aplica">∅</span>';
        default:           return '<span class="badge bg-secondary" title="Pendiente">—</span>';
    }
}

function cerrarModalBootstrap(id) {
    const el = document.getElementById(id);
    if (!el || typeof bootstrap === 'undefined') return;
    const inst = bootstrap.Modal.getInstance(el) || new bootstrap.Modal(el);
    inst.hide();
}

function generarIdDemo() {
    return 'p-demo-' + Date.now();
}

function fechaHoyStr() {
    return new Date().toLocaleDateString('es-CL', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

/* ── Panel 1: Lista de proyectos ── */

function renderPanelProyectos() {
    const cont = document.getElementById('listaProyectos');
    if (!cont) return;

    if (!_listaProyectos.length) {
        cont.innerHTML = '<div class="text-muted text-center small py-4">Sin proyectos. Use los botones de arriba para iniciar.</div>';
        return;
    }

    let html = '';
    _listaProyectos.forEach(function (p) {
        const active = p.id === _proyectoSeleccionadoId ? ' active' : '';
        html +=
            '<div class="proyecto-item' + active + '" data-proyecto-id="' + esc(p.id) + '">' +
                '<div class="pry-codigo">' + esc(p.codigo) + '</div>' +
                '<div class="pry-titulo">' + esc(p.titulo) + '</div>' +
                '<div class="pry-cliente">' + esc(p.cliente) + '</div>' +
            '</div>';
    });
    cont.innerHTML = html;
}

/* ── Panel 2: Secciones ── */

function obtenerSeccionesVisibles(proyecto) {
    return SECCIONES_DEF.filter(function (s) {
        if (s.soloConPropuesta && !proyecto.conPropuesta) return false;
        if (s.soloDirecto && proyecto.conPropuesta) return false;
        return true;
    });
}

function renderPanelSecciones(proyecto) {
    const panel = document.getElementById('panelSecciones');
    if (!panel) return;

    panel.classList.remove('vacio');

    const secciones = obtenerSeccionesVisibles(proyecto);
    const data = proyecto.secciones || {};

    let headerHtml =
        '<div class="panel-header">' +
            '<div class="small fw-semibold text-truncate">' + esc(proyecto.codigo) + '</div>' +
            '<div class="small text-muted text-truncate">' + esc(proyecto.titulo) + '</div>' +
        '</div>';

    let itemsHtml = '';
    secciones.forEach(function (s) {
        const secData = data[s.tipo] || { estado: 'pendiente', resumen: 'Pendiente' };
        const active = _seccionActiva === s.tipo ? ' active' : '';
        const disabled = secData.estado === 'no_aplica' ? ' disabled' : '';

        itemsHtml +=
            '<div class="seccion-item' + active + disabled + '" data-tipo="' + esc(s.tipo) + '">' +
                '<i class="mdi ' + s.icon + ' sec-icon"></i>' +
                '<div class="sec-body">' +
                    '<div class="d-flex align-items-center gap-1">' +
                        '<span class="sec-label">' + esc(s.etiqueta) + '</span>' +
                        badgeSeccion(secData.estado) +
                    '</div>' +
                    '<div class="sec-resumen text-truncate">' + esc(secData.resumen) + '</div>' +
                '</div>' +
            '</div>';
    });

    panel.innerHTML =
        headerHtml +
        '<div class="seccion-lista">' + itemsHtml + '</div>';
}

function renderPanelSeccionesVacio() {
    const panel = document.getElementById('panelSecciones');
    if (!panel) return;
    panel.classList.add('vacio');
    panel.innerHTML = 'Seleccione un proyecto';
}

/* ── Panel 3: Detalle ── */

function renderPanelDetalle(proyecto, tipo) {
    const panel = document.getElementById('panelDetalle');
    if (!panel) return;

    panel.classList.remove('vacio');

    const secDef = SECCIONES_DEF.find(function (s) { return s.tipo === tipo; });
    if (!secDef) {
        panel.innerHTML = '<div class="detalle-vacio"><span>Sección no encontrada</span></div>';
        return;
    }

    const secData = (proyecto.secciones || {})[tipo];
    if (secData && secData.estado === 'no_aplica') {
        panel.innerHTML =
            '<div class="detalle-header"><h2>' + esc(secDef.etiqueta) + '</h2></div>' +
            '<div class="alert alert-secondary mb-0"><strong>No aplica.</strong> Este proyecto no tiene esta sección.</div>';
        return;
    }

    const det = (proyecto.detalle || {})[tipo] || {};

    let headerHtml =
        '<div class="detalle-header">' +
            '<h2><i class="mdi ' + secDef.icon + ' me-2"></i>' + esc(secDef.etiqueta) + '</h2>' +
        '</div>';

    const filas = Object.keys(det);
    if (!filas.length) {
        panel.innerHTML =
            headerHtml +
            '<div class="alert alert-light border text-muted mb-0">Sin datos de demostración para esta sección. Se implementará en fases posteriores.</div>';
        return;
    }

    let rowsHtml = '';
    filas.forEach(function (k) {
        const v = det[k];
        if (v == null || String(v).trim() === '') return;
        rowsHtml +=
            '<div class="detalle-campo">' +
                '<div class="dc-label">' + esc(k) + '</div>' +
                '<div class="dc-valor">' + esc(v) + '</div>' +
            '</div>';
    });

    panel.innerHTML = headerHtml + rowsHtml;
}

function renderPanelDetalleVacio() {
    const panel = document.getElementById('panelDetalle');
    if (!panel) return;
    panel.classList.add('vacio');
    panel.innerHTML = '<div class="detalle-vacio"><span>Seleccione un proyecto y una sección</span></div>';
}

/* ── Selecciones ── */

function seleccionarProyecto(proyectoId) {
    _seccionActiva = null;
    _proyectoSeleccionadoId = proyectoId;

    const proyecto = _listaProyectos.find(function (p) { return p.id === proyectoId; });

    renderPanelProyectos();

    if (!proyecto) {
        renderPanelSeccionesVacio();
        renderPanelDetalleVacio();
        return;
    }

    renderPanelSecciones(proyecto);

    // Auto-seleccionar la primera sección relevante (General o la primera en_curso)
    const secciones = obtenerSeccionesVisibles(proyecto);
    const primeraActiva = secciones.find(function (s) {
        const secData = (proyecto.secciones || {})[s.tipo];
        return secData && secData.estado !== 'no_aplica';
    });
    if (primeraActiva) {
        seleccionarSeccion(primeraActiva.tipo);
    } else {
        renderPanelDetalleVacio();
    }
}

function seleccionarSeccion(tipo) {
    const proyecto = _listaProyectos.find(function (p) { return p.id === _proyectoSeleccionadoId; });
    if (!proyecto) return;

    const secData = (proyecto.secciones || {})[tipo];
    if (secData && secData.estado === 'no_aplica') return;

    _seccionActiva = tipo;

    // Refrescar highlight en panel 2
    const items = document.querySelectorAll('#panelSecciones .seccion-item');
    items.forEach(function (el) {
        el.classList.toggle('active', el.getAttribute('data-tipo') === tipo);
    });

    renderPanelDetalle(proyecto, tipo);
}

/* ── Crear proyecto demo ── */

function crearProyectoConPropuesta() {
    const titulo = (document.getElementById('demoTituloPropuesta') || {}).value?.trim() || '';
    const cliente = (document.getElementById('demoClientePropuesta') || {}).value?.trim() || '';
    const origen  = (document.getElementById('demoOrigenPropuesta') || {}).value || 'Contacto comercial';

    if (!titulo) { if (typeof mostrarError === 'function') mostrarError('Ingrese el título'); return; }
    if (!cliente) { if (typeof mostrarError === 'function') mostrarError('Ingrese el cliente'); return; }

    const id = generarIdDemo();
    const codigo = 'PRY-2026-' + String(_listaProyectos.length + 1).padStart(4, '0');
    const fecha = fechaHoyStr();
    const opoCodigo = 'OPO-DEMO-' + String(Math.floor(Math.random() * 900) + 100);

    _listaProyectos.unshift({
        id: id,
        codigo: codigo,
        titulo: titulo,
        cliente: cliente,
        faseActual: 'Oportunidad',
        fechaInicio: fecha,
        conPropuesta: true,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En oportunidad · 0% avance' },
            Oportunidad:   { estado: 'en_curso',  resumen: opoCodigo + ' · Borrador' },
            Cotizacion:    { estado: 'pendiente', resumen: 'Pendiente aprobación' },
            Planificacion: { estado: 'pendiente', resumen: 'Pendiente' },
            ChangeOrders:  { estado: 'pendiente', resumen: '0 change orders' },
            Bitacora:      { estado: 'pendiente', resumen: '0 entradas' },
            Despachos:     { estado: 'pendiente', resumen: '0 despachos' },
            Calidad:       { estado: 'pendiente', resumen: '0 controles' },
            Facturacion:   { estado: 'pendiente', resumen: '$0 / $0' },
            Adjuntos:      { estado: 'pendiente', resumen: '0 archivos' },
        },
        detalle: {
            General: {
                'Código': codigo,
                'Título': titulo,
                'Cliente': cliente,
                'Estado': 'EnOportunidad',
                'Jefe de proyecto': '—',
                'Fecha inicio planificada': '—',
                'Fecha término planificada': '—',
                'Monto adjudicado': '—',
                '% Avance': '0%',
            },
            Oportunidad: {
                'Código': opoCodigo,
                'Título': titulo,
                'Cliente': cliente,
                'Origen': origen,
                'Estado': 'Borrador',
                'Monto estimado': '—',
                'Plazo respuesta': '—',
                'Responsable': '—',
            },
            Cotizacion: {},
            Planificacion: {},
            ChangeOrders: {},
            Bitacora: {},
            Despachos: {},
            Calidad: {},
            Facturacion: {},
            Adjuntos: {},
        },
    });

    document.getElementById('demoTituloPropuesta').value = '';
    document.getElementById('demoClientePropuesta').value = '';

    renderPanelProyectos();
    seleccionarProyecto(id);
    cerrarModalBootstrap('modalIniciarPropuesta');

    if (typeof mostrarExito === 'function') mostrarExito('Proyecto creado (demo — sin persistir en BD).');
}

function crearProyectoDirecto() {
    const titulo = (document.getElementById('demoTituloDirecto') || {}).value?.trim() || '';
    const cliente = (document.getElementById('demoClienteDirecto') || {}).value?.trim() || '';

    if (!titulo) { if (typeof mostrarError === 'function') mostrarError('Ingrese el título'); return; }
    if (!cliente) { if (typeof mostrarError === 'function') mostrarError('Ingrese el cliente'); return; }

    const id = generarIdDemo();
    const codigo = 'PRY-2026-' + String(_listaProyectos.length + 1).padStart(4, '0');
    const fecha = fechaHoyStr();
    const cotCodigo = 'COT-DEMO-' + String(Math.floor(Math.random() * 900) + 100);

    _listaProyectos.unshift({
        id: id,
        codigo: codigo,
        titulo: titulo,
        cliente: cliente,
        faseActual: 'Cotización',
        fechaInicio: fecha,
        conPropuesta: false,
        secciones: {
            General:       { estado: 'en_curso',  resumen: 'En cotización · 0% avance' },
            Cotizacion:    { estado: 'en_curso',  resumen: cotCodigo + ' · Borrador' },
            Planificacion: { estado: 'pendiente', resumen: 'Pendiente' },
            ChangeOrders:  { estado: 'pendiente', resumen: '0 change orders' },
            Bitacora:      { estado: 'pendiente', resumen: '0 entradas' },
            Despachos:     { estado: 'pendiente', resumen: '0 despachos' },
            Calidad:       { estado: 'pendiente', resumen: '0 controles' },
            Facturacion:   { estado: 'pendiente', resumen: '$0 / $0' },
            Adjuntos:      { estado: 'pendiente', resumen: '0 archivos' },
        },
        detalle: {
            General: {
                'Código': codigo,
                'Título': titulo,
                'Cliente': cliente,
                'Estado': 'EnCotizacion',
                'Jefe de proyecto': '—',
                'Fecha inicio planificada': '—',
                'Fecha término planificada': '—',
                'Monto adjudicado': '—',
                '% Avance': '0%',
            },
            Cotizacion: {
                'Código': cotCodigo,
                'Origen': 'Directa',
                'Emisión': fecha,
                'Vencimiento': '—',
                'Subtotal': '—',
                'IVA': '—',
                'Total': '—',
                'Forma de pago': '—',
                'Estado': 'Borrador',
                'Versión': '1',
            },
            Planificacion: {},
            ChangeOrders: {},
            Bitacora: {},
            Despachos: {},
            Calidad: {},
            Facturacion: {},
            Adjuntos: {},
        },
    });

    document.getElementById('demoTituloDirecto').value = '';
    document.getElementById('demoClienteDirecto').value = '';

    renderPanelProyectos();
    seleccionarProyecto(id);
    cerrarModalBootstrap('modalIniciarDirecto');

    if (typeof mostrarExito === 'function') mostrarExito('Proyecto creado (demo — sin persistir en BD).');
}

/* ── Inicialización ── */

function inicializarProyecto() {
    const page = document.getElementById('proyectoPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    // Click en proyecto del Panel 1
    document.getElementById('listaProyectos')?.addEventListener('click', function (ev) {
        const item = ev.target.closest('.proyecto-item');
        if (!item) return;
        const pid = item.getAttribute('data-proyecto-id');
        if (pid) seleccionarProyecto(pid);
    });

    // Click en sección del Panel 2
    document.getElementById('panelSecciones')?.addEventListener('click', function (ev) {
        const item = ev.target.closest('.seccion-item');
        if (!item || item.classList.contains('disabled')) return;
        const tipo = item.getAttribute('data-tipo');
        if (tipo) seleccionarSeccion(tipo);
    });

    // Botones crear
    document.getElementById('btnDemoAgregarPropuesta')?.addEventListener('click', crearProyectoConPropuesta);
    document.getElementById('btnDemoAgregarDirecto')?.addEventListener('click', crearProyectoDirecto);

    // Abrir modales
    document.getElementById('btnIniciarPropuesta')?.addEventListener('click', function () {
        const el = document.getElementById('modalIniciarPropuesta');
        if (el && typeof bootstrap !== 'undefined') new bootstrap.Modal(el).show();
    });
    document.getElementById('btnIniciarDirecto')?.addEventListener('click', function () {
        const el = document.getElementById('modalIniciarDirecto');
        if (el && typeof bootstrap !== 'undefined') new bootstrap.Modal(el).show();
    });

    // Render inicial
    renderPanelProyectos();
    renderPanelSeccionesVacio();
    renderPanelDetalleVacio();
}

window.inicializarProyecto = inicializarProyecto;
