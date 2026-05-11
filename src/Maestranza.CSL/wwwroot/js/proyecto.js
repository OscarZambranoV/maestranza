'use strict';

let proyTabla = null;
let proyFlujos = [];
let proyCatalogos = { clientes: [], origenes: [], departamentos: [] };
let proyFlujoActivo = null;
let proyFaseActiva = 'Oportunidad';
let proyModalPropuesta = null;
let proyModalDirecto = null;

const PROY_FASE_ICON = {
    Expediente: 'mdi-folder-outline',
    Oportunidad: 'mdi-file-document-outline',
    Aprobacion: 'mdi-check-decagram-outline',
    Cotizacion: 'mdi-clipboard-text-outline',
    Aceptacion: 'mdi-account-check-outline',
    Planificacion: 'mdi-sitemap-outline',
    Cobranza: 'mdi-cash-register'
};

function proyEsc(value) {
    return typeof escapeHtmlGeneric === 'function'
        ? escapeHtmlGeneric(value == null ? '' : String(value))
        : String(value ?? '');
}

function proyAttr(value) {
    return typeof escapeAttrGeneric === 'function'
        ? escapeAttrGeneric(value == null ? '' : String(value))
        : proyEsc(value).replace(/"/g, '&quot;');
}

function proyMoney(value) {
    return Number(value || 0).toLocaleString('es-CL', {
        style: 'currency',
        currency: 'CLP',
        maximumFractionDigits: 0
    });
}

function proyFecha(value) {
    if (!value) return '-';
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return String(value);
    return d.toLocaleDateString('es-CL');
}

function proyBytes(value) {
    const n = Number(value || 0);
    if (n < 1024) return `${n} B`;
    if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} KB`;
    return `${(n / 1024 / 1024).toFixed(1)} MB`;
}

function proyGet(id) {
    const el = document.getElementById(id);
    return el ? el.value : '';
}

function proySet(id, value) {
    const el = document.getElementById(id);
    if (el) el.value = value || '';
}

function proyNormalizeFlujo(raw) {
    const r = raw || {};
    return {
        flujoId: r.flujoId || r.FlujoId || '',
        expedienteComercialId: Number(r.expedienteComercialId || r.ExpedienteComercialId || 0) || null,
        codigoExpediente: r.codigoExpediente || r.CodigoExpediente || '',
        estadoExpediente: r.estadoExpediente || r.EstadoExpediente || '',
        oportunidadId: Number(r.oportunidadId || r.OportunidadId || 0) || null,
        cotizacionId: Number(r.cotizacionId || r.CotizacionId || 0) || null,
        proyectoId: Number(r.proyectoId || r.ProyectoId || 0) || null,
        codigo: r.codigo || r.Codigo || '',
        titulo: r.titulo || r.Titulo || '',
        cliente: r.cliente || r.Cliente || '',
        origen: r.origen || r.Origen || '',
        faseActual: r.faseActual || r.FaseActual || '',
        fechaInicio: r.fechaInicio || r.FechaInicio || '',
        monto: Number(r.monto || r.Monto || 0),
        estadoOportunidad: r.estadoOportunidad || r.EstadoOportunidad || '',
        estadoFlujoAprobacion: r.estadoFlujoAprobacion || r.EstadoFlujoAprobacion || '',
        estadoCotizacion: r.estadoCotizacion || r.EstadoCotizacion || '',
        estadoProyecto: r.estadoProyecto || r.EstadoProyecto || ''
    };
}

function proyToastOk(message) {
    if (typeof mostrarExito === 'function') mostrarExito(message);
}

function proyToastError(message) {
    if (typeof mostrarError === 'function') {
        mostrarError(message);
        return;
    }
    alert(message);
}

function proyBadgeFase(fase) {
    const estado = fase.estadoVisual || fase.EstadoVisual || 'pendiente';
    if (estado === 'completada') return '<span class="badge bg-success proy-status-badge">OK</span>';
    if (estado === 'curso') return '<span class="badge bg-warning text-dark proy-status-badge">Curso</span>';
    if (estado === 'no_aplica') return '<span class="badge bg-dark proy-status-badge">N/A</span>';
    return '<span class="badge bg-secondary proy-status-badge">Pend.</span>';
}

function proyActionButton(action, label, style, icon) {
    return `<button type="button" class="btn btn-sm ${proyAttr(style || 'btn-outline-primary')}" data-action="${proyAttr(action)}">
        <i class="mdi ${proyAttr(icon || 'mdi-play')}"></i> ${proyEsc(label)}
    </button>`;
}

function proyRenderTabla() {
    const body = document.getElementById('tablaProyectosBody');
    if (!body) return;

    if (proyTabla && window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaProyectos')) {
        proyTabla.destroy();
        proyTabla = null;
    }

    if (!proyFlujos.length) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin expedientes comerciales registrados.</td></tr>';
        return;
    }

    body.innerHTML = proyFlujos.map(function (f) {
        const active = f.flujoId === proyFlujoActivo ? 'table-primary' : '';
        return `<tr class="${active}" data-flujo-id="${proyAttr(f.flujoId)}">
            <td class="text-nowrap">${proyEsc(f.codigo)}</td>
            <td>${proyEsc(f.titulo)}</td>
            <td>${proyEsc(f.cliente)}</td>
            <td><span class="badge bg-light text-dark border">${proyEsc(f.origen)}</span></td>
            <td>${proyEsc(f.faseActual)}${f.estadoOportunidad === 'Aprobada' && f.cotizacionId && (!f.estadoCotizacion || f.estadoCotizacion === 'Borrador') ? ' <span class="badge bg-info">Lista cot.</span>' : ''}</td>
            <td class="text-nowrap">${proyEsc(proyFecha(f.fechaInicio))}</td>
            <td class="text-end text-nowrap">${proyEsc(proyMoney(f.monto))}</td>
        </tr>`;
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        const config = typeof obtenerConfiguracionDataTables === 'function'
            ? obtenerConfiguracionDataTables({ pageLength: 10, lengthChange: false, order: [[5, 'desc']], columnDefs: [{ targets: 6, className: 'text-end' }] })
            : { pageLength: 10, lengthChange: false, order: [[5, 'desc']] };
        proyTabla = $('#tablaProyectos').DataTable(config);
    }
}

function proyRenderFases(fases) {
    const cont = document.getElementById('listaFasesProyecto');
    if (!cont) return;

    if (!fases || !fases.length) {
        cont.innerHTML = '<div class="text-muted small py-3">Seleccione un expediente.</div>';
        return;
    }

    cont.innerHTML = '<div class="list-group list-group-flush border-0">' + fases.map(function (fase) {
        const tipo = fase.tipo || fase.Tipo || '';
        const nombre = fase.nombre || fase.Nombre || tipo;
        const resumen = fase.resumen || fase.Resumen || '';
        const puedeAbrir = fase.puedeAbrir ?? fase.PuedeAbrir ?? true;
        const active = tipo === proyFaseActiva ? ' active border-start border-4 border-primary rounded-0' : ' list-group-item-action';
        const disabled = puedeAbrir ? '' : ' opacity-50';
        return `<button type="button" class="list-group-item border-0 border-bottom${active}${disabled} py-2" data-fase="${proyAttr(tipo)}" ${puedeAbrir ? '' : 'disabled'}>
            <div class="d-flex align-items-center justify-content-between mb-1">
                <div class="fw-semibold small"><i class="mdi ${proyAttr(PROY_FASE_ICON[tipo] || 'mdi-rhombus-medium')} me-1"></i>${proyEsc(nombre)}</div>
                ${proyBadgeFase(fase)}
            </div>
            <div class="text-muted" style="font-size: 0.8rem;">${proyEsc(resumen)}</div>
        </button>`;
    }).join('') + '</div>';
}

function proyRenderDetalleVacio() {
    const panel = document.getElementById('panelDetalleFaseProyecto');
    if (!panel) return;
    panel.innerHTML = '<div class="proy-empty-state"><div><i class="mdi mdi-cursor-default-click-outline fs-1 d-block mb-2"></i><span>Seleccione un expediente para revisar sus fases.</span></div></div>';
}

function proyKv(label, value) {
    return `<div class="col-md-6 col-xl-4">
        <div class="border rounded p-2 h-100">
            <div class="small text-muted fw-semibold">${proyEsc(label)}</div>
            <div>${proyEsc(value == null || value === '' ? '-' : value)}</div>
        </div>
    </div>`;
}

function proyRead(data, name) {
    if (!data) return '';
    const pascal = name.charAt(0).toUpperCase() + name.slice(1);
    const camel = name.charAt(0).toLowerCase() + name.slice(1);
    return data[name] ?? data[pascal] ?? data[camel] ?? '';
}

function proyRenderCobranza(detalle) {
    const resumen = detalle.resumen || detalle.Resumen || {};
    const facturas = detalle.facturas || detalle.Facturas || [];
    const rows = Array.isArray(facturas) ? facturas : [];

    return `<div class="row g-2 mb-3">
        ${proyKv('Facturas', proyRead(resumen, 'facturas') || 0)}
        ${proyKv('Total facturado', proyMoney(proyRead(resumen, 'totalFacturado')))}
        ${proyKv('Pagado', proyMoney(proyRead(resumen, 'totalPagado')))}
        ${proyKv('Saldo', proyMoney(proyRead(resumen, 'saldo')))}
    </div>
    ${rows.length ? `<div class="table-responsive">
        <table class="table table-sm align-middle mb-0">
            <thead><tr><th>Factura</th><th>Estado</th><th>Emision</th><th>Vencimiento</th><th class="text-end">Total</th><th class="text-end">Pagado</th><th class="text-end">Saldo</th></tr></thead>
            <tbody>${rows.map(function (f) {
                return `<tr>
                    <td>
                        <div class="fw-semibold">${proyEsc(proyRead(f, 'numero'))}</div>
                        <div class="small text-muted">${proyEsc(proyRead(f, 'codigoProyecto') || proyRead(f, 'codigoCotizacion') || '-')}</div>
                    </td>
                    <td>${proyEsc(proyRead(f, 'estado'))}</td>
                    <td>${proyEsc(proyFecha(proyRead(f, 'fechaEmision')))}</td>
                    <td>${proyEsc(proyFecha(proyRead(f, 'fechaVencimiento')))}</td>
                    <td class="text-end text-nowrap">${proyEsc(proyMoney(proyRead(f, 'total')))}</td>
                    <td class="text-end text-nowrap">${proyEsc(proyMoney(proyRead(f, 'montoPagado')))}</td>
                    <td class="text-end text-nowrap">${proyEsc(proyMoney(proyRead(f, 'saldo')))}</td>
                </tr>`;
            }).join('')}</tbody>
        </table>
    </div>` : '<div class="alert alert-light border mb-0">Sin facturas asociadas a este expediente.</div>'}`;
}

function proyRenderDetalle(tipo, data) {
    const panel = document.getElementById('panelDetalleFaseProyecto');
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    if (!panel || !flujo) return;

    const detalle = data?.data || data?.Data || data || {};
    let actions = '';
    let body = '';

    if (tipo === 'Expediente') {
        body = `<div class="row g-2">
            ${proyKv('Folio', proyRead(detalle, 'codigo') || flujo.codigoExpediente || flujo.codigo)}
            ${proyKv('Estado expediente', proyRead(detalle, 'estado') || flujo.estadoExpediente)}
            ${proyKv('Cliente', proyRead(detalle, 'cliente') || flujo.cliente)}
            ${proyKv('Responsable', proyRead(detalle, 'responsable'))}
            ${proyKv('Oportunidad', proyRead(detalle, 'codigoOportunidad') || '-')}
            ${proyKv('Cotizacion', proyRead(detalle, 'codigoCotizacion') || '-')}
            ${proyKv('Proyecto', proyRead(detalle, 'codigoProyecto') || '-')}
            ${proyKv('Creacion', proyFecha(proyRead(detalle, 'fechaCreacion') || flujo.fechaInicio))}
        </div>
        <div class="border rounded p-3 mt-3"><div class="small text-muted fw-semibold mb-1">Descripcion</div>${proyEsc(proyRead(detalle, 'descripcion') || '-')}</div>
        ${proyRenderAdjuntosOportunidad()}`;
    } else if (tipo === 'Oportunidad') {
        actions = [
            proyActionButton('enviar-aprobacion-oportunidad', 'Enviar a aprobacion', 'btn-outline-primary', 'mdi-send-check-outline')
        ].join('');
        body = `<div class="row g-2">
            ${proyKv('Codigo', proyRead(detalle, 'Codigo'))}
            ${proyKv('Cliente', proyRead(detalle, 'Cliente'))}
            ${proyKv('Estado', proyRead(detalle, 'Estado'))}
            ${proyKv('Origen', proyRead(detalle, 'Origen'))}
            ${proyKv('Departamento', proyRead(detalle, 'Departamento'))}
            ${proyKv('Monto estimado', proyMoney(proyRead(detalle, 'MontoEstimadoCliente')))}
            ${proyKv('Costo estimado', proyMoney(proyRead(detalle, 'CostoEstimadoInterno')))}
            ${proyKv('Margen', proyMoney(proyRead(detalle, 'MargenEstimado')))}
            ${proyKv('Plazo respuesta', proyFecha(proyRead(detalle, 'PlazoRespuesta')))}
            ${proyKv('Entrega estimada', proyFecha(proyRead(detalle, 'FechaEstimadaEntrega')))}
        </div>
        <div class="border rounded p-3 mt-3"><div class="small text-muted fw-semibold mb-1">Descripcion</div>${proyEsc(proyRead(detalle, 'Descripcion') || '-')}</div>`;
    } else if (tipo === 'Aprobacion') {
        const flujoAp = detalle.flujo || detalle.Flujo || {};
        const pasos = detalle.pasos || detalle.Pasos || [];
        actions = [
            proyActionButton('aprobar-oportunidad', 'Aprobar paso', 'btn-success', 'mdi-check'),
            proyActionButton('rechazar-oportunidad', 'Rechazar paso', 'btn-outline-danger', 'mdi-close')
        ].join('');
        body = `<div class="row g-2 mb-3">
            ${proyKv('Estado flujo', proyRead(flujoAp, 'EstadoFlujo') || 'Sin flujo')}
            ${proyKv('Inicio', proyFecha(proyRead(flujoAp, 'FechaInicio')))}
            ${proyKv('Cierre', proyFecha(proyRead(flujoAp, 'FechaCierre')))}
        </div>
        ${proyRenderPasos(pasos)}`;
    } else if (tipo === 'Cotizacion') {
        if (detalle && (proyRead(detalle, 'Id') || proyRead(detalle, 'Codigo'))) {
            var estadoCot = proyRead(detalle, 'Estado');
            var tieneAprobInterna = proyRead(detalle, 'AprobadorInternoId') != null && proyRead(detalle, 'AprobadorInternoId') !== '' && Number(proyRead(detalle, 'AprobadorInternoId')) !== 0;
            var linkEditor = '<a href="' + proyAttr(typeof construirUrl === 'function' ? construirUrl('Cotizacion/Index') : 'Cotizacion/Index') + '" class="btn btn-sm btn-outline-primary"><i class="mdi mdi-pencil"></i> Editar lineas</a>';

            if (estadoCot === 'Borrador') {
                actions = linkEditor + proyActionButton('enviar-evaluacion-cotizacion', 'Enviar a evaluacion', 'btn-primary', 'mdi-send-check-outline');
            } else if (estadoCot === 'EnEvaluacion' && !tieneAprobInterna) {
                actions = linkEditor + proyActionButton('aprobar-interna-cotizacion', 'Aprobar', 'btn-success', 'mdi-check') + proyActionButton('rechazar-interna-cotizacion', 'Rechazar', 'btn-outline-danger', 'mdi-close');
            } else if (estadoCot === 'EnEvaluacion' && tieneAprobInterna) {
                actions = linkEditor + proyActionButton('enviar-cliente-cotizacion', 'Enviar al cliente', 'btn-primary', 'mdi-send');
            } else {
                actions = linkEditor;
            }

            body = `<div class="row g-2">
                ${proyKv('Codigo', proyRead(detalle, 'Codigo'))}
                ${proyKv('Estado', proyRead(detalle, 'Estado'))}
                ${proyKv('Version', proyRead(detalle, 'Version'))}
                ${proyKv('Emision', proyFecha(proyRead(detalle, 'FechaEmision')))}
                ${proyKv('Vencimiento', proyFecha(proyRead(detalle, 'FechaVencimiento')))}
                ${proyKv('Total', proyMoney(proyRead(detalle, 'TotalConIVA')))}
            </div>`;
        } else {
            actions = proyActionButton('crear-cotizacion-oportunidad', 'Crear cotizacion desde oportunidad', 'btn-primary', 'mdi-clipboard-plus-outline');
            body = '<div class="alert alert-light border mb-0">La oportunidad aprobada queda lista para generar una cotizacion Borrador con origen Oportunidad.</div>';
        }
    } else if (tipo === 'Aceptacion') {
        var estadoAcep = proyRead(detalle, 'Estado');
        if (estadoAcep === 'Enviada') {
            actions = proyActionButton('cliente-acepto', 'Cliente acepto', 'btn-success', 'mdi-check') + proyActionButton('cliente-rechazo', 'Cliente rechazo', 'btn-outline-danger', 'mdi-close');
        }
        body = `<div class="row g-2">
            ${proyKv('Estado cotizacion', proyRead(detalle, 'Estado'))}
            ${proyKv('Fecha envio cliente', proyFecha(proyRead(detalle, 'FechaEnvioCliente')))}
            ${proyKv('Fecha respuesta cliente', proyFecha(proyRead(detalle, 'FechaRespuestaCliente')))}
            ${proyKv('Total', proyMoney(proyRead(detalle, 'TotalConIVA')))}
        </div>`;
    } else if (tipo === 'Cobranza') {
        var linkFacturacion = typeof construirUrl === 'function' ? construirUrl('PagoCliente/Index') : 'PagoCliente/Index';
        actions = '<a href="' + proyAttr(linkFacturacion) + '" class="btn btn-sm btn-outline-primary"><i class="mdi mdi-cash-plus"></i> Ir a facturacion</a>';
        body = proyRenderCobranza(detalle);
    } else {
        body = detalle && proyRead(detalle, 'Id')
            ? `<div class="row g-2">
                ${proyKv('Codigo', proyRead(detalle, 'Codigo'))}
                ${proyKv('Nombre', proyRead(detalle, 'Nombre'))}
                ${proyKv('Estado', proyRead(detalle, 'Estado'))}
                ${proyKv('Monto adjudicado', proyMoney(proyRead(detalle, 'MontoAdjudicado')))}
            </div>`
            : '<div class="alert alert-light border mb-0">El proyecto nace manualmente desde una cotizacion adjudicada. Esa accion se implementara con el modulo de cotizaciones/proyecto.</div>';
    }

    panel.innerHTML = `<div class="d-flex flex-wrap align-items-start justify-content-between gap-3 border-bottom pb-3 mb-3">
        <div>
            <h2 class="h5 mb-1 text-primary"><i class="mdi ${proyAttr(PROY_FASE_ICON[tipo] || 'mdi-rhombus-medium')} me-1"></i>${proyEsc(tipo)}</h2>
            <p class="text-muted small mb-0">${proyEsc(flujo.titulo)} · ${proyEsc(flujo.cliente)}</p>
        </div>
        <div class="d-flex flex-wrap gap-2">${actions}</div>
    </div>${body}`;

    if (tipo === 'Expediente' && (flujo.expedienteComercialId || flujo.oportunidadId)) {
        proyCargarAdjuntosOportunidad();
    }
}

function proyRenderAdjuntosOportunidad() {
    return `<div class="border rounded p-3 mt-3" id="proyAdjuntosOportunidadBox">
        <div class="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-3">
            <div>
                <div class="fw-semibold"><i class="mdi mdi-paperclip me-1"></i>Adjuntos de expediente</div>
                <div class="small text-muted">Archivos guardados por ruta en la tabla Adjunto.</div>
            </div>
        </div>
        <form id="frmProyAdjuntoOportunidad" class="row g-2 align-items-end" autocomplete="off" onsubmit="return false;">
            <div class="col-md-3">
                <label class="form-label small">Tipo</label>
                <select class="form-select form-select-sm" id="proyAdjTipo">
                    <option value="Documento">Documento</option>
                    <option value="Plano">Plano</option>
                    <option value="Foto">Foto</option>
                    <option value="Certificado">Certificado</option>
                    <option value="Acta">Acta</option>
                    <option value="Otro">Otro</option>
                </select>
            </div>
            <div class="col-md-3">
                <label class="form-label small">Titulo</label>
                <input type="text" class="form-control form-control-sm" id="proyAdjTitulo" maxlength="220" placeholder="Plano, correo, bases..." />
            </div>
            <div class="col-md-3">
                <label class="form-label small">Archivo</label>
                <input type="file" class="form-control form-control-sm" id="proyAdjArchivo" />
            </div>
            <div class="col-md-2">
                <label class="form-label small">Visibilidad</label>
                <select class="form-select form-select-sm" id="proyAdjVisibilidad">
                    <option value="Interno">Interno</option>
                    <option value="Proyecto">Proyecto</option>
                    <option value="Cliente">Cliente</option>
                </select>
            </div>
            <div class="col-md-1 d-grid">
                <button type="button" class="btn btn-sm btn-primary" data-action="subir-adjunto-oportunidad" title="Subir adjunto">
                    <i class="mdi mdi-upload"></i>
                </button>
            </div>
            <div class="col-12">
                <input type="text" class="form-control form-control-sm" id="proyAdjDescripcion" maxlength="2000" placeholder="Descripcion breve del respaldo" />
            </div>
        </form>
        <div id="proyAdjuntosOportunidadLista" class="mt-3">
            <div class="text-muted small">Cargando adjuntos...</div>
        </div>
    </div>`;
}

function proyCargarAdjuntosOportunidad() {
    const cont = document.getElementById('proyAdjuntosOportunidadLista');
    if (!cont) return;
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    const expedienteId = flujo?.expedienteComercialId || 0;
    const oportunidadId = flujo?.oportunidadId || 0;

    fetchGetJsonSinLoading(`Proyectos/AdjuntosOportunidad?expedienteComercialId=${encodeURIComponent(expedienteId)}&oportunidadId=${encodeURIComponent(oportunidadId)}`, function (data) {
        proyRenderAdjuntosLista(Array.isArray(data) ? data : []);
    }, function () {
        cont.innerHTML = '<div class="alert alert-light border text-danger mb-0">No se pudieron cargar los adjuntos.</div>';
    });
}

function proyRenderAdjuntosLista(adjuntos) {
    const cont = document.getElementById('proyAdjuntosOportunidadLista');
    if (!cont) return;

    if (!adjuntos.length) {
        cont.innerHTML = '<div class="alert alert-light border mb-0">Sin adjuntos registrados para este expediente.</div>';
        return;
    }

    cont.innerHTML = `<div class="table-responsive">
        <table class="table table-sm align-middle mb-0">
            <thead><tr><th>Archivo</th><th>Tipo</th><th>Visibilidad</th><th>Subido por</th><th>Fecha</th><th class="text-end">Acciones</th></tr></thead>
            <tbody>${adjuntos.map(function (a) {
                const id = proyRead(a, 'Id');
                const url = typeof construirUrl === 'function'
                    ? construirUrl(`Proyectos/DescargarAdjuntoOportunidad?adjuntoId=${encodeURIComponent(id)}`)
                    : `Proyectos/DescargarAdjuntoOportunidad?adjuntoId=${encodeURIComponent(id)}`;
                return `<tr>
                    <td>
                        <a href="${proyAttr(url)}" class="fw-semibold text-decoration-none">${proyEsc(proyRead(a, 'Titulo') || proyRead(a, 'NombreOriginal'))}</a>
                        <div class="small text-muted">${proyEsc(proyRead(a, 'NombreOriginal'))} · ${proyEsc(proyBytes(proyRead(a, 'TamanoBytes')))}</div>
                    </td>
                    <td>${proyEsc(proyRead(a, 'TipoAdjunto'))}</td>
                    <td>${proyEsc(proyRead(a, 'Visibilidad'))}</td>
                    <td>${proyEsc(proyRead(a, 'SubidoPor') || '-')}</td>
                    <td>${proyEsc(proyFecha(proyRead(a, 'FechaCreacion')))}</td>
                    <td class="text-end">
                        <button type="button" class="btn btn-sm btn-outline-danger" data-action="eliminar-adjunto-oportunidad" data-adjunto-id="${proyAttr(id)}" title="Eliminar adjunto">
                            <i class="mdi mdi-trash-can-outline"></i>
                        </button>
                    </td>
                </tr>`;
            }).join('')}</tbody>
        </table>
    </div>`;
}

function proySubirAdjuntoOportunidad() {
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    const archivo = document.getElementById('proyAdjArchivo')?.files?.[0];
    if (!flujo || (!flujo.expedienteComercialId && !flujo.oportunidadId)) { proyToastError('Seleccione un expediente.'); return; }
    if (!archivo) { proyToastError('Debe seleccionar un archivo.'); return; }

    const formData = new FormData();
    formData.append('expedienteComercialId', flujo.expedienteComercialId || 0);
    formData.append('oportunidadId', flujo.oportunidadId || 0);
    formData.append('archivo', archivo);
    formData.append('tipoAdjunto', proyGet('proyAdjTipo') || 'Documento');
    formData.append('titulo', (proyGet('proyAdjTitulo') || '').trim());
    formData.append('descripcion', (proyGet('proyAdjDescripcion') || '').trim());
    formData.append('visibilidad', proyGet('proyAdjVisibilidad') || 'Interno');
    formData.append('bEsPrincipal', 'false');

    fetchPostFormJsonSinLoading('Proyectos/SubirAdjuntoOportunidad', formData, function (resp) {
        if (!resp || !resp.success) {
            proyToastError(resp?.message || 'No se pudo subir el adjunto.');
            return;
        }

        proyToastOk('Adjunto subido');
        proySet('proyAdjTitulo', '');
        proySet('proyAdjDescripcion', '');
        const file = document.getElementById('proyAdjArchivo');
        if (file) file.value = '';
        proyCargarAdjuntosOportunidad();
    });
}

function proyEliminarAdjuntoOportunidad(adjuntoId) {
    const ejecutar = function () {
        fetchPostJsonSinLoading('Proyectos/EliminarAdjuntoOportunidad', { adjuntoId: Number(adjuntoId || 0) }, function (resp) {
            if (!resp || !resp.success) {
                proyToastError(resp?.message || 'No se pudo eliminar el adjunto.');
                return;
            }

            const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
            proyToastOk('Adjunto eliminado');
            if (flujo?.expedienteComercialId || flujo?.oportunidadId) proyCargarAdjuntosOportunidad();
        });
    };

    if (typeof confirmar === 'function') {
        confirmar('El adjunto se ocultara del flujo, pero el archivo fisico queda para purga futura.', 'Eliminar adjunto', ejecutar);
    } else {
        ejecutar();
    }
}

function proyRenderPasos(pasos) {
    if (!Array.isArray(pasos) || pasos.length === 0) {
        return '<div class="alert alert-light border mb-0">Sin pasos configurados. Si no hay plantilla, la BL puede aprobar la oportunidad directamente.</div>';
    }

    return `<div class="table-responsive">
        <table class="table table-sm table-hover align-middle">
            <thead><tr><th>Orden</th><th>Departamento</th><th>Rol</th><th>Estado</th><th>Aprobador</th><th>Fecha</th><th>Comentario</th></tr></thead>
            <tbody>${pasos.map(function (p) {
                return `<tr>
                    <td>${proyEsc(proyRead(p, 'Orden'))}</td>
                    <td>${proyEsc(proyRead(p, 'Departamento'))}</td>
                    <td>${proyEsc(proyRead(p, 'RolRequerido') || '-')}</td>
                    <td>${proyEsc(proyRead(p, 'Estado'))}</td>
                    <td>${proyEsc(proyRead(p, 'Aprobador') || '-')}</td>
                    <td>${proyEsc(proyFecha(proyRead(p, 'FechaAccion')))}</td>
                    <td>${proyEsc(proyRead(p, 'Comentario') || '-')}</td>
                </tr>`;
            }).join('')}</tbody>
        </table>
    </div>`;
}

function proyCargarCatalogos(callback) {
    fetchGetJsonSinLoading('Proyectos/Catalogos', function (resp) {
        proyCatalogos = {
            clientes: resp?.clientes || resp?.Clientes || [],
            origenes: resp?.origenes || resp?.Origenes || [],
            departamentos: resp?.departamentos || resp?.Departamentos || [],
            usuarios: resp?.usuarios || resp?.Usuarios || []
        };
        proyPoblarCatalogos();
        if (typeof callback === 'function') callback(proyCatalogos);
    });
}

function proyPoblarCatalogos() {
    const cliente = document.getElementById('proyPropuestaClienteId');
    if (cliente) {
        cliente.innerHTML = '<option value="">Seleccione cliente</option>' + proyCatalogos.clientes.map(function (c) {
            return `<option value="${proyAttr(c.id || c.Id)}">${proyEsc(c.nombre || c.Nombre || '')}</option>`;
        }).join('');
    }

    const clienteDirecto = document.getElementById('proyDirectoClienteId');
    if (clienteDirecto) {
        clienteDirecto.innerHTML = '<option value="">Seleccione cliente</option>' + proyCatalogos.clientes.map(function (c) {
            return `<option value="${proyAttr(c.id || c.Id)}">${proyEsc(c.nombre || c.Nombre || '')}</option>`;
        }).join('');
    }

    const origen = document.getElementById('proyPropuestaOrigenId');
    if (origen) {
        origen.innerHTML = '<option value="">Seleccione origen</option>' + proyCatalogos.origenes.map(function (o) {
            return `<option value="${proyAttr(o.id || o.Id)}">${proyEsc(o.nombre || o.Nombre || '')}</option>`;
        }).join('');
    }

    const departamento = document.getElementById('proyPropuestaDepartamentoId');
    if (departamento) {
        departamento.innerHTML = '<option value="">Usar ruta configurada</option>' + proyCatalogos.departamentos.map(function (d) {
            const id = d.id || d.Id || 0;
            const nombre = d.nombre || d.Nombre || '';
            const jefe = d.jefeDepartamento || d.JefeDepartamento || '';
            return `<option value="${proyAttr(id)}">${proyEsc(nombre)}${jefe ? ' - jefe: ' + proyEsc(jefe) : ''}</option>`;
        }).join('');
    }
}

function proyLeerSwalValor(id) {
    const el = document.getElementById(id);
    return el ? el.value.trim() : '';
}

function proyMostrarFormularioRapido(titulo, html, validar, guardar) {
    if (typeof Swal === 'undefined') {
        proyToastError('No se pudo abrir el formulario rapido.');
        return;
    }

    Swal.fire({
        title: titulo,
        html,
        focusConfirm: false,
        showCancelButton: true,
        confirmButtonText: 'Guardar',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#2c5282',
        width: 560,
        didOpen: function () {
            const first = Swal.getPopup()?.querySelector('input, select, textarea');
            if (first) first.focus();
        },
        preConfirm: function () {
            const payload = validar();
            if (!payload) return false;
            return payload;
        }
    }).then(function (result) {
        if (result.isConfirmed && result.value) guardar(result.value);
    });
}

function proySeleccionarCatalogoDespuesDeGuardar(tipo, id) {
    proyCargarCatalogos(function () {
        const selectId = {
            cliente: 'proyPropuestaClienteId',
            origen: 'proyPropuestaOrigenId',
            departamento: 'proyPropuestaDepartamentoId'
        }[tipo];
        if (selectId) proySet(selectId, String(id || ''));
    });
}

function proyNuevoClienteRapido() {
    proyMostrarFormularioRapido(
        'Nuevo cliente',
        `<div class="text-start">
            <label class="form-label">RUT</label>
            <input type="text" class="form-control mb-3" id="proyQuickClienteRut" maxlength="20" placeholder="76.123.456-7" />
            <label class="form-label">Razon social</label>
            <input type="text" class="form-control mb-3" id="proyQuickClienteRazon" maxlength="200" />
            <label class="form-label">Nombre fantasia</label>
            <input type="text" class="form-control" id="proyQuickClienteFantasia" maxlength="200" />
        </div>`,
        function () {
            const rut = proyLeerSwalValor('proyQuickClienteRut');
            const razonSocial = proyLeerSwalValor('proyQuickClienteRazon');
            if (!rut) { Swal.showValidationMessage('Debe ingresar el RUT.'); return null; }
            if (!razonSocial) { Swal.showValidationMessage('Debe ingresar la razon social.'); return null; }
            return {
                idCliente: 0,
                rut,
                razonSocial,
                nombreFantasia: proyLeerSwalValor('proyQuickClienteFantasia') || null,
                giro: null,
                tipoCliente: 'Empresa',
                segmentoComercial: null,
                telefono: null,
                email: null,
                sitioWeb: null,
                contacto: null,
                notas: null
            };
        },
        function (payload) {
            fetchPostJsonSinLoading('Cliente/Guardar', payload, function (resp) {
                if (!resp || !resp.success) {
                    proyToastError(resp?.message || 'No se pudo guardar el cliente.');
                    return;
                }

                proySeleccionarCatalogoDespuesDeGuardar('cliente', resp.id || resp.Id);
                proyToastOk('Cliente agregado');
            });
        }
    );
}

function proyNuevoOrigenRapido() {
    proyMostrarFormularioRapido(
        'Nuevo origen',
        `<div class="text-start">
            <label class="form-label">Nombre</label>
            <input type="text" class="form-control mb-3" id="proyQuickOrigenNombre" maxlength="120" />
            <label class="form-label">Descripcion</label>
            <textarea class="form-control" id="proyQuickOrigenDescripcion" rows="3"></textarea>
        </div>`,
        function () {
            const nombre = proyLeerSwalValor('proyQuickOrigenNombre');
            if (!nombre) { Swal.showValidationMessage('Debe ingresar el nombre.'); return null; }
            return {
                idOrigen: 0,
                nombre,
                descripcion: proyLeerSwalValor('proyQuickOrigenDescripcion') || null
            };
        },
        function (payload) {
            fetchPostJsonSinLoading('OrigenOportunidad/Guardar', payload, function (resp) {
                if (!resp || !resp.success) {
                    proyToastError(resp?.message || 'No se pudo guardar el origen.');
                    return;
                }

                proySeleccionarCatalogoDespuesDeGuardar('origen', resp.id || resp.Id);
                proyToastOk('Origen agregado');
            });
        }
    );
}

function proyNuevoDepartamentoRapido() {
    proyMostrarFormularioRapido(
        'Nuevo departamento',
        `<div class="text-start">
            <label class="form-label">Nombre</label>
            <input type="text" class="form-control mb-3" id="proyQuickDepartamentoNombre" maxlength="140" />
            <label class="form-label">Codigo</label>
            <input type="text" class="form-control mb-3" id="proyQuickDepartamentoCodigo" maxlength="40" />
            <label class="form-label">Descripcion</label>
            <textarea class="form-control" id="proyQuickDepartamentoDescripcion" rows="3"></textarea>
        </div>`,
        function () {
            const nombre = proyLeerSwalValor('proyQuickDepartamentoNombre');
            if (!nombre) { Swal.showValidationMessage('Debe ingresar el nombre.'); return null; }
            return {
                idDepartamento: 0,
                codigo: proyLeerSwalValor('proyQuickDepartamentoCodigo'),
                nombre,
                descripcion: proyLeerSwalValor('proyQuickDepartamentoDescripcion') || null,
                jefeDepartamentoId: null
            };
        },
        function (payload) {
            fetchPostJsonSinLoading('Departamento/Guardar', payload, function (resp) {
                if (!resp || !resp.success) {
                    proyToastError(resp?.message || 'No se pudo guardar el departamento.');
                    return;
                }

                proySeleccionarCatalogoDespuesDeGuardar('departamento', resp.id || resp.Id);
                proyToastOk('Departamento agregado');
            });
        }
    );
}

function proyListar(seleccionarFlujoId) {
    fetchGetJsonSinLoading('Proyectos/Listar', function (data) {
        proyFlujos = Array.isArray(data) ? data.map(proyNormalizeFlujo) : [];
        proyRenderTabla();

        const id = seleccionarFlujoId || proyFlujoActivo || (proyFlujos[0] ? proyFlujos[0].flujoId : null);
        if (id) {
            proySeleccionarFlujo(id);
        } else {
            proyRenderFases([]);
            proyRenderDetalleVacio();
        }
    }, function () {
        const body = document.getElementById('tablaProyectosBody');
        if (body) body.innerHTML = '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar la lista de expedientes.</td></tr>';
    });
}

function proySeleccionarFlujo(flujoId) {
    const flujo = proyFlujos.find(function (f) { return f.flujoId === flujoId; });
    if (!flujo) return;

    proyFlujoActivo = flujoId;
    proyFaseActiva = proyTipoDesdeFase(flujo.faseActual);
    proyRenderTabla();
    proyCargarFasesYDetalle();
}

function proyTipoDesdeFase(fase) {
    if (fase === 'Expediente') return 'Expediente';
    if (fase === 'Aprobacion oportunidad') return 'Aprobacion';
    if (fase === 'Aceptacion cliente') return 'Aceptacion';
    if (fase === 'Proyecto / OT') return 'Planificacion';
    if (fase === 'Planificacion / OT') return 'Planificacion';
    if (fase === 'Cotizacion') return 'Cotizacion';
    if (fase === 'Cobranza') return 'Cobranza';
    return 'Oportunidad';
}

function proyCargarFasesYDetalle() {
    if (!proyFlujoActivo) return;
    fetchGetJsonSinLoading(`Proyectos/Fases?flujoId=${encodeURIComponent(proyFlujoActivo)}`, function (fases) {
        proyRenderFases(Array.isArray(fases) ? fases : []);
        proyCargarDetalle();
    });
}

function proyCargarDetalle() {
    if (!proyFlujoActivo || !proyFaseActiva) return;
    fetchGetJsonSinLoading(
        `Proyectos/DetalleFase?flujoId=${encodeURIComponent(proyFlujoActivo)}&tipo=${encodeURIComponent(proyFaseActiva)}`,
        function (resp) {
            proyRenderDetalle(proyFaseActiva, resp);
        },
        function () {
            const panel = document.getElementById('panelDetalleFaseProyecto');
            if (panel) panel.innerHTML = '<div class="alert alert-danger mb-0">No se pudo cargar el detalle de la fase.</div>';
        }
    );
}

function proyCrearOportunidad() {
    const payload = {
        titulo: (proyGet('proyPropuestaTitulo') || '').trim(),
        clienteId: Number(proyGet('proyPropuestaClienteId') || 0),
        origenOportunidadId: Number(proyGet('proyPropuestaOrigenId') || 0),
        departamentoId: Number(proyGet('proyPropuestaDepartamentoId') || 0) || null,
        montoEstimadoCliente: Number(proyGet('proyPropuestaMonto') || 0) || null,
        costoEstimadoInterno: Number(proyGet('proyPropuestaCosto') || 0) || null,
        plazoRespuesta: proyGet('proyPropuestaPlazoRespuesta') || null,
        fechaEstimadaInicio: proyGet('proyPropuestaFechaInicio') || null,
        fechaEstimadaEntrega: proyGet('proyPropuestaFechaEntrega') || null,
        codigoReferencia: (proyGet('proyPropuestaCodigoReferencia') || '').trim() || null,
        origenDetalle: (proyGet('proyPropuestaOrigenDetalle') || '').trim() || null,
        descripcion: (proyGet('proyPropuestaDescripcion') || '').trim() || null
    };

    if (!payload.titulo) { proyToastError('Debe ingresar el titulo.'); return; }
    if (!payload.clienteId) { proyToastError('Debe seleccionar un cliente.'); return; }
    if (!payload.origenOportunidadId) { proyToastError('Debe seleccionar el origen.'); return; }

    fetchPostJsonSinLoading('Proyectos/IniciarConOportunidad', payload, function (resp) {
        if (!resp || !resp.success) {
            proyToastError(resp?.message || 'No se pudo crear la oportunidad.');
            return;
        }

        const flujoId = resp?.flujoId || resp?.FlujoId || `EXP-${resp?.expedienteId || resp?.ExpedienteId || resp?.id || resp?.Id}`;
        proyToastOk('Expediente enviado a aprobacion');
        proyModalPropuesta?.hide();
        proyLimpiarModalOportunidad();
        proyListar(flujoId);
    });
}

function proyCrearCotizacionDirecta() {
    const payload = {
        titulo: (proyGet('proyDirectoTitulo') || '').trim(),
        clienteId: Number(proyGet('proyDirectoClienteId') || 0),
        validezDias: Number(proyGet('proyDirectoValidez') || 15),
        totalEstimado: Number(proyGet('proyDirectoMonto') || 0) || 0,
        formaPago: (proyGet('proyDirectoFormaPago') || '').trim() || null,
        descripcion: (proyGet('proyDirectoDescripcion') || '').trim() || null
    };

    if (!payload.titulo) { proyToastError('Debe ingresar el titulo.'); return; }
    if (!payload.clienteId) { proyToastError('Debe seleccionar un cliente.'); return; }
    if (payload.validezDias <= 0) { proyToastError('La validez debe ser mayor a cero.'); return; }
    if (payload.totalEstimado < 0) { proyToastError('El total estimado no puede ser negativo.'); return; }

    fetchPostJsonSinLoading('Proyectos/IniciarConCotizacionDirecta', payload, function (resp) {
        if (!resp || !resp.success) {
            proyToastError(resp?.message || 'No se pudo crear la cotizacion directa.');
            return;
        }

        const flujoId = resp?.flujoId || resp?.FlujoId || `EXP-${resp?.expedienteId || resp?.ExpedienteId || resp?.id || resp?.Id}`;
        proyToastOk('Expediente con cotizacion directa creado');
        proyModalDirecto?.hide();
        proyLimpiarModalDirecto();
        proyListar(flujoId);
    });
}

function proyAccionOportunidad(action) {
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    if (!flujo || !flujo.oportunidadId) {
        proyToastError('Seleccione una oportunidad.');
        return;
    }

    const endpoints = {
        'enviar-aprobacion-oportunidad': 'Proyectos/EnviarAprobacionOportunidad',
        'aprobar-oportunidad': 'Proyectos/AprobarOportunidad',
        'rechazar-oportunidad': 'Proyectos/RechazarOportunidad',
        'crear-cotizacion-oportunidad': 'Proyectos/CrearCotizacionDesdeOportunidad'
    };
    const url = endpoints[action];
    if (!url) return;

    const payload = { oportunidadId: flujo.oportunidadId, comentario: null };
    fetchPostJsonSinLoading(url, payload, function (resp) {
        if (!resp || !resp.success) {
            proyToastError(resp?.message || 'No se pudo ejecutar la accion.');
            return;
        }

        proyToastOk('Accion ejecutada');
        proyListar(proyFlujoActivo);
    });
}

function proyAccionCotizacion(action) {
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    if (!flujo || !flujo.cotizacionId) {
        proyToastError('Seleccione un expediente con cotizacion.');
        return;
    }

    const endpoints = {
        'enviar-evaluacion-cotizacion': 'Cotizacion/EnviarAEvaluacion',
        'aprobar-interna-cotizacion': 'Cotizacion/AprobarInterna',
        'rechazar-interna-cotizacion': 'Cotizacion/RechazarInterna',
        'enviar-cliente-cotizacion': 'Cotizacion/EnviarCliente'
    };
    const url = endpoints[action];
    if (!url) return;

    const payload = { idCotizacion: flujo.cotizacionId, comentario: null };

    if (action === 'rechazar-interna-cotizacion') {
        const ejecutar = function () {
            fetchPostJsonSinLoading(url, payload, function (resp) {
                if (!resp || !resp.success) {
                    proyToastError(resp?.message || 'No se pudo ejecutar la accion.');
                    return;
                }
                proyToastOk('Cotizacion devuelta a Borrador');
                proyListar(proyFlujoActivo);
            });
        };
        if (typeof confirmar === 'function') {
            confirmar('La cotizacion volvera a estado Borrador para ser corregida.', 'Rechazar cotizacion', ejecutar);
        } else {
            ejecutar();
        }
        return;
    }

    fetchPostJsonSinLoading(url, payload, function (resp) {
        if (!resp || !resp.success) {
            proyToastError(resp?.message || 'No se pudo ejecutar la accion.');
            return;
        }
        proyToastOk('Accion ejecutada');
        proyListar(proyFlujoActivo);
    });
}

function proyRegistrarRespuestaCliente(aceptada) {
    const flujo = proyFlujos.find(function (f) { return f.flujoId === proyFlujoActivo; });
    if (!flujo || !flujo.cotizacionId) {
        proyToastError('Seleccione un expediente con cotizacion.');
        return;
    }

    if (aceptada) {
        var usuarios = proyCatalogos.usuarios || [];
        var optionsHtml = usuarios.map(function (u) {
            var id = u.id || u.Id || 0;
            var nombre = u.nombreCompleto || u.NombreCompleto || '';
            return '<option value="' + proyAttr(id) + '">' + proyEsc(nombre) + '</option>';
        }).join('');

        Swal.fire({
            title: 'Confirmar adjudicacion',
            html: '<div class="text-start"><label class="form-label">Jefe de Proyecto</label><select class="form-select" id="swalJefeProyecto">' + optionsHtml + '</select></div>',
            focusConfirm: false,
            showCancelButton: true,
            confirmButtonText: 'Adjudicar y crear proyecto',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2c5282',
            preConfirm: function () {
                var select = document.getElementById('swalJefeProyecto');
                var jefeId = Number(select ? select.value : 0);
                if (jefeId <= 0) {
                    Swal.showValidationMessage('Debe seleccionar un jefe de proyecto.');
                    return false;
                }
                return { jefeProyectoId: jefeId };
            }
        }).then(function (result) {
            if (result.isConfirmed && result.value) {
                var payload = { cotizacionId: flujo.cotizacionId, aceptada: true, jefeProyectoId: result.value.jefeProyectoId };
                fetchPostJsonSinLoading('Proyectos/RegistrarRespuestaCliente', payload, function (resp) {
                    if (!resp || !resp.success) {
                        proyToastError(resp?.message || 'No se pudo adjudicar.');
                        return;
                    }
                    proyToastOk('Cotizacion adjudicada y proyecto creado');
                    proyListar(proyFlujoActivo);
                });
            }
        });
    } else {
        var ejecutar = function () {
            var payload = { cotizacionId: flujo.cotizacionId, aceptada: false, jefeProyectoId: 0 };
            fetchPostJsonSinLoading('Proyectos/RegistrarRespuestaCliente', payload, function (resp) {
                if (!resp || !resp.success) {
                    proyToastError(resp?.message || 'No se pudo registrar el rechazo.');
                    return;
                }
                proyToastOk('Cotizacion marcada como Perdida');
                proyListar(proyFlujoActivo);
            });
        };

        if (typeof confirmar === 'function') {
            confirmar('La cotizacion quedara en estado Perdida.', 'Rechazar cotizacion', ejecutar);
        } else {
            ejecutar();
        }
    }
}

function proyLimpiarModalOportunidad() {
    ['proyPropuestaTitulo', 'proyPropuestaMonto', 'proyPropuestaCosto', 'proyPropuestaPlazoRespuesta',
        'proyPropuestaFechaInicio', 'proyPropuestaFechaEntrega', 'proyPropuestaCodigoReferencia',
        'proyPropuestaOrigenDetalle', 'proyPropuestaDescripcion'].forEach(function (id) { proySet(id, ''); });
    proySet('proyPropuestaClienteId', '');
    proySet('proyPropuestaOrigenId', '');
    proySet('proyPropuestaDepartamentoId', '');
}

function proyLimpiarModalDirecto() {
    ['proyDirectoTitulo', 'proyDirectoMonto', 'proyDirectoFormaPago', 'proyDirectoDescripcion'].forEach(function (id) { proySet(id, ''); });
    proySet('proyDirectoClienteId', '');
    proySet('proyDirectoValidez', '15');
}

function inicializarProyectos() {
    const page = document.getElementById('proyectoPage');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    const modalEl = document.getElementById('modalProyPropuesta');
    proyModalPropuesta = modalEl && typeof bootstrap !== 'undefined' ? new bootstrap.Modal(modalEl) : null;
    const modalDirectoEl = document.getElementById('modalProyDirecto');
    proyModalDirecto = modalDirectoEl && typeof bootstrap !== 'undefined' ? new bootstrap.Modal(modalDirectoEl) : null;

    document.getElementById('btnProyIniciarPropuesta')?.addEventListener('click', function () {
        proyPoblarCatalogos();
        proyModalPropuesta?.show();
    });

    document.getElementById('btnProyIniciarDirecto')?.addEventListener('click', function () {
        proyPoblarCatalogos();
        proyModalDirecto?.show();
    });

    document.getElementById('btnProyCrearPropuesta')?.addEventListener('click', proyCrearOportunidad);
    document.getElementById('btnProyCrearDirecto')?.addEventListener('click', proyCrearCotizacionDirecta);
    document.getElementById('btnProyNuevoClienteRapido')?.addEventListener('click', proyNuevoClienteRapido);
    document.getElementById('btnProyNuevoOrigenRapido')?.addEventListener('click', proyNuevoOrigenRapido);
    document.getElementById('btnProyNuevoDepartamentoRapido')?.addEventListener('click', proyNuevoDepartamentoRapido);

    document.getElementById('tablaProyectosBody')?.addEventListener('click', function (ev) {
        const row = ev.target.closest('tr[data-flujo-id]');
        if (row) proySeleccionarFlujo(row.getAttribute('data-flujo-id'));
    });

    document.getElementById('listaFasesProyecto')?.addEventListener('click', function (ev) {
        const item = ev.target.closest('[data-fase]');
        if (!item || item.disabled) return;
        proyFaseActiva = item.getAttribute('data-fase');
        proyCargarFasesYDetalle();
    });

    document.getElementById('panelDetalleFaseProyecto')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('[data-action]');
        if (!btn) return;

        const action = btn.getAttribute('data-action');
        if (action === 'subir-adjunto-oportunidad') {
            proySubirAdjuntoOportunidad();
            return;
        }

        if (action === 'eliminar-adjunto-oportunidad') {
            proyEliminarAdjuntoOportunidad(btn.getAttribute('data-adjunto-id'));
            return;
        }

        if (action.indexOf('cotizacion') >= 0) {
            proyAccionCotizacion(action);
            return;
        }

        if (action === 'cliente-acepto') {
            proyRegistrarRespuestaCliente(true);
            return;
        }

        if (action === 'cliente-rechazo') {
            proyRegistrarRespuestaCliente(false);
            return;
        }

        proyAccionOportunidad(action);
    });

    proyCargarCatalogos();
    proyListar();
}

window.inicializarProyectos = inicializarProyectos;
