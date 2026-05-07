'use strict';

const GPT_FASES = [
    { tipo: 'Oportunidad', etiqueta: '1. Oportunidad', icono: 'mdi-file-document-outline' },
    { tipo: 'Aprobacion', etiqueta: '2. Aprobacion oportunidad', icono: 'mdi-check-decagram-outline' },
    { tipo: 'Cotizacion', etiqueta: '3. Cotizacion', icono: 'mdi-clipboard-text-outline' },
    { tipo: 'Aceptacion', etiqueta: '4. Aceptacion cliente', icono: 'mdi-account-check-outline' },
    { tipo: 'Planificacion', etiqueta: '5. Planificacion / OT', icono: 'mdi-sitemap-outline' }
];

const GPT_TABS = {
    Cotizacion: ['resumen', 'lineas', 'aprobacion', 'versiones', 'adjuntos'],
    Planificacion: ['proyecto', 'tareas', 'odt', 'bitacora', 'calidad', 'despacho', 'facturacion', 'adjuntos']
};

const GPT_TAB_LABELS = {
    resumen: 'Resumen',
    lineas: 'Lineas',
    aprobacion: 'Aprobacion interna',
    versiones: 'Versiones',
    adjuntos: 'Adjuntos',
    proyecto: 'Proyecto',
    tareas: 'Tareas',
    odt: 'ODT',
    bitacora: 'Bitacora',
    calidad: 'Calidad',
    despacho: 'Despacho',
    facturacion: 'Facturacion'
};

let gptFlujos = [
    {
        id: 'flujo-1',
        codigo: 'PRY-2026-0001',
        titulo: 'Mantencion linea sur',
        cliente: 'Faenas del Norte',
        origen: 'Oportunidad',
        faseActual: 'Cotizacion',
        fechaInicio: '02/05/2026',
        monto: 45458000,
        conPropuesta: true,
        oportunidad: {
            codigo: 'OP-2026-0001',
            estado: 'Aprobada',
            origen: 'Licitacion',
            montoEstimado: 45000000,
            costoEstimado: 35200000,
            responsable: 'M. Soto',
            fecha: '02/05/2026',
            plazoRespuesta: '07/05/2026'
        },
        aprobacionOportunidad: {
            estado: 'Aprobado',
            aprobador: 'J. Gonzalez',
            fecha: '03/05/2026',
            comentario: 'Avanzar, margen esperado sobre umbral minimo.'
        },
        cotizacion: {
            codigo: 'COT-2026-0005-V1',
            origen: 'Oportunidad',
            estado: 'Enviada',
            version: 1,
            fechaEmision: '04/05/2026',
            fechaVencimiento: '19/05/2026',
            formaPago: '50% anticipo, 50% contra entrega',
            subtotal: 38200000,
            iva: 7258000,
            total: 45458000,
            aprobacionInterna: {
                estado: 'Aprobada',
                aprobador: 'Encargado proyectos',
                fecha: '04/05/2026',
                comentario: 'Cotizacion revisada y autorizada para envio.'
            },
            lineas: [
                { tipo: 'Material', descripcion: 'Planchas y perfiles acero A36', cantidad: 1, unidad: 'GL', unitario: 18200000, subtotal: 18200000 },
                { tipo: 'ManoObra', descripcion: 'Fabricacion, soldadura y montaje', cantidad: 240, unidad: 'HR', unitario: 65000, subtotal: 15600000 },
                { tipo: 'Indirecto', descripcion: 'Logistica y consumibles menores', cantidad: 1, unidad: 'GL', unitario: 4400000, subtotal: 4400000 }
            ],
            versiones: [
                { codigo: 'COT-2026-0005-V1', estado: 'Enviada', motivo: 'Version inicial' }
            ],
            adjuntos: [
                { tipo: 'Plano', titulo: 'Plano preliminar estructura sur.pdf', visibilidad: 'Proyecto' },
                { tipo: 'Documento', titulo: 'Alcance tecnico.pdf', visibilidad: 'Cliente' }
            ]
        },
        aceptacion: {
            estado: 'Pendiente',
            fecha: '',
            contacto: 'Patricio Rojas',
            comentario: 'Cotizacion enviada al cliente.'
        },
        proyecto: null
    },
    {
        id: 'flujo-2',
        codigo: 'COT-2026-0012-V1',
        titulo: 'Servicio correctivo bomba RA-02',
        cliente: 'Minera Atacama',
        origen: 'Directa',
        faseActual: 'Cotizacion',
        fechaInicio: '01/05/2026',
        monto: 4879000,
        conPropuesta: false,
        oportunidad: null,
        aprobacionOportunidad: null,
        cotizacion: {
            codigo: 'COT-2026-0012-V1',
            origen: 'Directa',
            estado: 'Borrador',
            version: 1,
            fechaEmision: '01/05/2026',
            fechaVencimiento: '16/05/2026',
            formaPago: 'Pago unico a 30 dias',
            subtotal: 4100000,
            iva: 779000,
            total: 4879000,
            aprobacionInterna: {
                estado: 'Pendiente',
                aprobador: 'Encargado proyectos',
                fecha: '',
                comentario: 'Toda cotizacion directa tambien requiere aprobacion interna antes de enviarse.'
            },
            lineas: [
                { tipo: 'ManoObra', descripcion: 'Diagnostico, desmontaje y reparacion', cantidad: 38, unidad: 'HR', unitario: 65000, subtotal: 2470000 },
                { tipo: 'Consumible', descripcion: 'Sellos, grasas y consumibles', cantidad: 1, unidad: 'GL', unitario: 980000, subtotal: 980000 },
                { tipo: 'Indirecto', descripcion: 'Traslado y coordinacion', cantidad: 1, unidad: 'GL', unitario: 650000, subtotal: 650000 }
            ],
            versiones: [
                { codigo: 'COT-2026-0012-V1', estado: 'Borrador', motivo: 'Version directa inicial' }
            ],
            adjuntos: []
        },
        aceptacion: {
            estado: 'No enviada',
            fecha: '',
            contacto: '',
            comentario: 'Pendiente aprobacion interna.'
        },
        proyecto: null
    },
    {
        id: 'flujo-3',
        codigo: 'PRY-2026-0004',
        titulo: 'Fabricacion tolva de descarga',
        cliente: 'SIDER Corp',
        origen: 'Oportunidad',
        faseActual: 'Planificacion / OT',
        fechaInicio: '15/04/2026',
        monto: 38199000,
        conPropuesta: true,
        oportunidad: {
            codigo: 'OP-2026-0003',
            estado: 'Ganada',
            origen: 'Visita',
            montoEstimado: 40000000,
            costoEstimado: 29800000,
            responsable: 'R. Diaz',
            fecha: '15/04/2026',
            plazoRespuesta: '20/04/2026'
        },
        aprobacionOportunidad: {
            estado: 'Aprobado',
            aprobador: 'J. Gonzalez',
            fecha: '16/04/2026',
            comentario: 'Cliente recurrente, capacidad disponible en taller.'
        },
        cotizacion: {
            codigo: 'COT-2026-0003-V2',
            origen: 'Oportunidad',
            estado: 'Adjudicada',
            version: 2,
            fechaEmision: '17/04/2026',
            fechaVencimiento: '02/05/2026',
            formaPago: '30% anticipo, 70% contra despacho final',
            subtotal: 32100000,
            iva: 6099000,
            total: 38199000,
            aprobacionInterna: {
                estado: 'Aprobada',
                aprobador: 'Encargado proyectos',
                fecha: '17/04/2026',
                comentario: 'Version 2 aprobada para cliente.'
            },
            lineas: [
                { tipo: 'Material', descripcion: 'Acero carbono y refuerzos', cantidad: 1, unidad: 'GL', unitario: 14800000, subtotal: 14800000 },
                { tipo: 'ManoObra', descripcion: 'Fabricacion tolva y soldadura', cantidad: 210, unidad: 'HR', unitario: 65000, subtotal: 13650000 },
                { tipo: 'Subcontrato', descripcion: 'Pintura industrial', cantidad: 1, unidad: 'GL', unitario: 3650000, subtotal: 3650000 }
            ],
            versiones: [
                { codigo: 'COT-2026-0003-V1', estado: 'Actualizada', motivo: 'Ajuste de alcance solicitado por cliente' },
                { codigo: 'COT-2026-0003-V2', estado: 'Adjudicada', motivo: 'Version aceptada' }
            ],
            adjuntos: [
                { tipo: 'Acta', titulo: 'Aceptacion cliente firmada.pdf', visibilidad: 'Proyecto' }
            ]
        },
        aceptacion: {
            estado: 'Aceptada',
            fecha: '20/04/2026',
            contacto: 'Carolina Vidal',
            comentario: 'Cliente acepta V2 y solicita planificacion.'
        },
        proyecto: {
            codigo: 'PRY-2026-0004',
            estado: 'En ejecucion',
            jefe: 'R. Diaz',
            inicioPlan: '20/04/2026',
            terminoPlan: '15/06/2026',
            inicioReal: '22/04/2026',
            terminoReal: '',
            montoAdjudicado: 38199000,
            moneda: 'CLP',
            estadoPagoCliente: 'PagadoParcial',
            montoCobrado: 11430000,
            tareas: [
                { codigo: 'T-001', nombre: 'Fabricacion estructura', estado: 'EnCurso', responsable: 'R. Diaz', avance: 70, horas: 180 },
                { codigo: 'T-002', nombre: 'Pintura y terminaciones', estado: 'Pendiente', responsable: 'L. Fuentes', avance: 0, horas: 60 }
            ],
            odts: [
                { codigo: 'ODT-2026-0011', tarea: 'T-001', titulo: 'Corte y armado base', estado: 'Completada', prioridad: 'Normal', responsable: 'P. Salinas', inicio: '22/04/2026', termino: '28/04/2026', horas: 48 },
                { codigo: 'ODT-2026-0012', tarea: 'T-001', titulo: 'Soldadura cuerpo tolva', estado: 'En curso', prioridad: 'Alta', responsable: 'A. Rivas', inicio: '29/04/2026', termino: '08/05/2026', horas: 96 }
            ],
            bitacora: [
                { fecha: '04/05/2026', tipo: 'AVANCE', titulo: 'Soldadura cuerpo 55%', visibilidad: 'Proyecto' },
                { fecha: '05/05/2026', tipo: 'INCIDENTE', titulo: 'Atraso proveedor pintura', visibilidad: 'Proyecto' }
            ],
            calidad: [
                { codigo: 'CC-2026-0002', tipo: 'Soldadura', estado: 'Cerrado', resultado: 'ConObservaciones', libera: false },
                { codigo: 'CC-2026-0003', tipo: 'Final', estado: 'Borrador', resultado: 'Pendiente', libera: false }
            ],
            despachos: [
                { codigo: 'DSP-2026-0001', tipo: 'Parcial', estado: 'Recibido', fecha: '02/05/2026', destino: 'Planta SIDER norte' }
            ],
            facturas: [
                { codigo: 'FC-2026-0001', tipo: 'Anticipo', estadoPago: 'Pagado', monto: 11430000 }
            ],
            adjuntos: [
                { tipo: 'Plano', titulo: 'Plano fabricacion final.pdf', visibilidad: 'Proyecto' },
                { tipo: 'Foto', titulo: 'Avance soldadura 2026-05-04.jpg', visibilidad: 'Proyecto' }
            ]
        }
    }
];

let gptFlujoSeleccionadoId = null;
let gptFaseActiva = null;
let gptTabActiva = {
    Cotizacion: 'resumen',
    Planificacion: 'proyecto'
};

function gptEsc(valor) {
    if (typeof escapeHtmlGeneric === 'function') {
        return escapeHtmlGeneric(String(valor ?? ''));
    }

    const div = document.createElement('div');
    div.textContent = valor == null ? '' : String(valor);
    return div.innerHTML;
}

function gptAttr(valor) {
    if (typeof escapeAttrGeneric === 'function') {
        return escapeAttrGeneric(String(valor ?? ''));
    }

    return gptEsc(valor).replace(/"/g, '&quot;');
}

function gptMoney(valor) {
    const n = Number(valor || 0);
    return n.toLocaleString('es-CL', {
        style: 'currency',
        currency: 'CLP',
        maximumFractionDigits: 0
    });
}

function gptDateToday() {
    return new Date().toLocaleDateString('es-CL', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

function gptGetValue(id) {
    const el = document.getElementById(id);
    return el ? el.value : '';
}

function gptSetValue(id, valor) {
    const el = document.getElementById(id);
    if (el) el.value = valor;
}

function gptToastOk(mensaje) {
    if (typeof mostrarExito === 'function') {
        mostrarExito(mensaje);
        return;
    }
    console.info(mensaje);
}

function gptToastError(mensaje) {
    if (typeof mostrarError === 'function') {
        mostrarError(mensaje);
        return;
    }
    alert(mensaje);
}

function gptFind(id) {
    return gptFlujos.find(function (f) { return f.id === id; });
}

function gptBadgeEstado(estado) {
    switch (estado) {
        case 'completada':
            return '<span class="badge bg-success gpt-status-badge">OK</span>';
        case 'curso':
            return '<span class="badge bg-warning text-dark gpt-status-badge">Curso</span>';
        case 'no_aplica':
            return '<span class="badge bg-dark gpt-status-badge">N/A</span>';
        default:
            return '<span class="badge bg-secondary gpt-status-badge">Pend.</span>';
    }
}

function gptFaseActualTipo(flujo) {
    if (!flujo) return 'Cotizacion';
    if (flujo.faseActual === 'Oportunidad') return 'Oportunidad';
    if (flujo.faseActual === 'Aprobacion') return 'Aprobacion';
    if (flujo.faseActual === 'Aceptacion cliente') return 'Aceptacion';
    if (flujo.faseActual === 'Planificacion / OT') return 'Planificacion';
    return 'Cotizacion';
}

function gptObtenerFases(flujo) {
    const cot = flujo.cotizacion || {};
    const pry = flujo.proyecto;
    const cotAdjudicada = cot.estado === 'Adjudicada';
    const cotEnviada = cot.estado === 'Enviada';

    return GPT_FASES.map(function (fase) {
        if (fase.tipo === 'Oportunidad' && !flujo.conPropuesta) {
            return { ...fase, estado: 'no_aplica', resumen: 'Cotizacion directa' };
        }

        if (fase.tipo === 'Aprobacion' && !flujo.conPropuesta) {
            return { ...fase, estado: 'no_aplica', resumen: 'Cotizacion directa' };
        }

        if (fase.tipo === 'Oportunidad') {
            const op = flujo.oportunidad || {};
            const estado = ['Aprobada', 'Ganada', 'Enviada'].indexOf(op.estado) >= 0 ? 'completada' : 'curso';
            return { ...fase, estado: estado, resumen: `${op.codigo || '-'} - ${op.estado || 'Borrador'}` };
        }

        if (fase.tipo === 'Aprobacion') {
            const ap = flujo.aprobacionOportunidad || {};
            if (!ap.estado) return { ...fase, estado: 'pendiente', resumen: 'Pendiente go/no-go' };
            return {
                ...fase,
                estado: ap.estado === 'Aprobado' ? 'completada' : 'curso',
                resumen: `${ap.estado} - ${ap.fecha || 'sin fecha'}`
            };
        }

        if (fase.tipo === 'Cotizacion') {
            return {
                ...fase,
                estado: cotAdjudicada ? 'completada' : 'curso',
                resumen: `${cot.codigo || '-'} - ${cot.estado || 'Borrador'}`
            };
        }

        if (fase.tipo === 'Aceptacion') {
            if (cotAdjudicada) {
                return { ...fase, estado: 'completada', resumen: flujo.aceptacion?.estado || 'Aceptada' };
            }
            if (cotEnviada) {
                return { ...fase, estado: 'curso', resumen: 'Esperando respuesta cliente' };
            }
            return { ...fase, estado: 'pendiente', resumen: 'Pendiente envio al cliente' };
        }

        if (fase.tipo === 'Planificacion') {
            if (pry) {
                return { ...fase, estado: 'curso', resumen: `${pry.codigo} - ${pry.estado}` };
            }
            if (cotAdjudicada) {
                return { ...fase, estado: 'curso', resumen: 'Proyecto pendiente de crear' };
            }
            return { ...fase, estado: 'pendiente', resumen: 'Requiere cotizacion adjudicada' };
        }

        return { ...fase, estado: 'pendiente', resumen: 'Pendiente' };
    });
}

function gptRenderTabla() {
    const body = document.getElementById('tablaProyectoGpt55Body');
    if (!body) return;

    if (window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaProyectoGpt55')) {
        $('#tablaProyectoGpt55').DataTable().destroy();
    }

    body.innerHTML = gptFlujos.map(function (f) {
        const active = f.id === gptFlujoSeleccionadoId ? 'table-primary' : '';
        return `<tr class="${active}" data-flujo-id="${gptAttr(f.id)}">
            <td class="text-nowrap">${gptEsc(f.codigo)}</td>
            <td>${gptEsc(f.titulo)}</td>
            <td>${gptEsc(f.cliente)}</td>
            <td><span class="badge ${f.conPropuesta ? 'bg-info text-dark' : 'bg-light text-dark border'}">${gptEsc(f.origen)}</span></td>
            <td>${gptEsc(f.faseActual)}</td>
            <td class="text-nowrap">${gptEsc(f.fechaInicio)}</td>
            <td class="text-end text-nowrap">${gptEsc(gptMoney(f.monto))}</td>
        </tr>`;
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        const configBase = typeof obtenerConfiguracionDataTables === 'function'
            ? obtenerConfiguracionDataTables({
                pageLength: 5,
                lengthChange: false,
                order: [[5, 'desc']],
                columnDefs: [{ targets: 6, className: 'text-end' }]
            })
            : { pageLength: 5, lengthChange: false, order: [[5, 'desc']] };
        $('#tablaProyectoGpt55').DataTable(configBase);
    }
}

function gptRenderFases(flujo) {
    const cont = document.getElementById('listaFasesGpt55');
    if (!cont) return;

    if (!flujo) {
        cont.innerHTML = '<div class="text-muted small py-3">Seleccione un flujo.</div>';
        return;
    }

    const fases = gptObtenerFases(flujo);
    cont.innerHTML = '<div class="list-group list-group-flush border-0">' + fases.map(function (fase) {
        const active = fase.tipo === gptFaseActiva ? ' active border-start border-4 border-primary rounded-0' : ' list-group-item-action';
        const noAplica = fase.estado === 'no_aplica' ? ' opacity-50' : '';
        return `<button type="button" class="list-group-item border-0 border-bottom${active}${noAplica} py-2" data-fase="${gptAttr(fase.tipo)}">
            <div class="d-flex align-items-center justify-content-between mb-1">
                <div class="fw-semibold small"><i class="mdi ${gptAttr(fase.icono)} me-1"></i>${gptEsc(fase.etiqueta)}</div>
                ${gptBadgeEstado(fase.estado)}
            </div>
            <div class="text-muted" style="font-size: 0.8rem;">${gptEsc(fase.resumen)}</div>
        </button>`;
    }).join('') + '</div>';
}

function gptRenderKpis(items) {
    return `<div class="row g-3 mb-3">${items.map(function (i) {
        return `<div class="col-sm-6 col-md-3">
            <div class="card h-100 border-light shadow-sm">
                <div class="card-body p-2 text-center">
                    <div class="text-uppercase text-muted fw-semibold mb-1" style="font-size: 0.7rem;">${gptEsc(i.label)}</div>
                    <div class="fw-bold text-dark fs-6">${gptEsc(i.value)}</div>
                </div>
            </div>
        </div>`;
    }).join('')}</div>`;
}

function gptRenderHeader(titulo, subtitulo, accionesHtml) {
    return `<div class="d-flex flex-wrap align-items-start justify-content-between gap-3 border-bottom pb-3 mb-3">
        <div>
            <h2 class="h5 mb-1 text-primary"><i class="mdi mdi-rhombus-medium me-1"></i>${gptEsc(titulo)}</h2>
            <p class="text-muted small mb-0">${gptEsc(subtitulo || '')}</p>
        </div>
        <div class="d-flex flex-wrap gap-2 justify-content-end">${accionesHtml || ''}</div>
    </div>`;
}

function gptRenderKeyValue(obj) {
    return `<div class="row g-2">${Object.keys(obj).map(function (k) {
        return `<div class="col-md-6 col-xl-4">
            <div class="border rounded p-2 h-100">
                <div class="small text-muted fw-semibold">${gptEsc(k)}</div>
                <div>${gptEsc(obj[k] || '-')}</div>
            </div>
        </div>`;
    }).join('')}</div>`;
}

function gptRenderTabs(fase, active) {
    const tabs = GPT_TABS[fase] || [];
    if (!tabs.length) return '';

    return `<ul class="nav nav-tabs mb-3" role="tablist">${tabs.map(function (tab) {
        const isActive = tab === active ? ' active' : '';
        return `<li class="nav-item" role="presentation">
            <button type="button" class="nav-link${isActive}" data-tab="${gptAttr(tab)}">${gptEsc(GPT_TAB_LABELS[tab] || tab)}</button>
        </li>`;
    }).join('')}</ul>`;
}

function gptRenderOportunidad(flujo) {
    if (!flujo.conPropuesta) {
        return gptRenderHeader('Oportunidad', 'No aplica para cotizaciones directas') +
            '<div class="alert alert-secondary mb-0">Este flujo nacio como cotizacion directa. Las fases de oportunidad y aprobacion de oportunidad quedan marcadas como No aplica.</div>';
    }

    const op = flujo.oportunidad || {};
    return gptRenderHeader('Oportunidad', op.codigo || '') +
        gptRenderKpis([
            { label: 'Estado', value: op.estado || 'Borrador' },
            { label: 'Origen', value: op.origen || '-' },
            { label: 'Monto estimado', value: gptMoney(op.montoEstimado) },
            { label: 'Responsable', value: op.responsable || '-' }
        ]) +
        gptRenderKeyValue({
            Titulo: flujo.titulo,
            Cliente: flujo.cliente,
            'Costo estimado': gptMoney(op.costoEstimado),
            'Plazo respuesta': op.plazoRespuesta,
            'Fecha ingreso': op.fecha,
            'Adjuntos': 'Planos y documentos via Adjunto'
        });
}

function gptRenderAprobacion(flujo) {
    if (!flujo.conPropuesta) {
        return gptRenderHeader('Aprobacion oportunidad', 'No aplica para cotizaciones directas') +
            '<div class="alert alert-secondary mb-0">La cotizacion directa salta el go/no-go de oportunidad, pero mantiene aprobacion interna dentro de Cotizacion.</div>';
    }

    const ap = flujo.aprobacionOportunidad || {};
    return gptRenderHeader('Aprobacion oportunidad', 'Go/no-go antes de invertir tiempo en cotizar') +
        gptRenderKpis([
            { label: 'Estado flujo', value: ap.estado || 'Pendiente' },
            { label: 'Aprobador', value: ap.aprobador || '-' },
            { label: 'Fecha', value: ap.fecha || '-' },
            { label: 'Siguiente', value: 'Cotizacion' }
        ]) +
        `<div class="border rounded p-3">
            <div class="small text-muted fw-semibold mb-1">Comentario</div>
            <p class="mb-0">${gptEsc(ap.comentario || 'Sin comentario registrado.')}</p>
        </div>`;
}

function gptRenderCotizacion(flujo) {
    const cot = flujo.cotizacion || {};
    const active = gptTabActiva.Cotizacion || 'resumen';
    let acciones = '';

    if (cot.aprobacionInterna?.estado !== 'Aprobada') {
        acciones += '<button type="button" class="btn btn-sm btn-outline-primary" data-action="aprobar-cotizacion"><i class="mdi mdi-check-decagram-outline"></i> Aprobar interna</button>';
    }
    if (cot.estado !== 'Adjudicada') {
        acciones += '<button type="button" class="btn btn-sm btn-success" data-action="adjudicar-cotizacion"><i class="mdi mdi-account-check-outline"></i> Adjudicar</button>';
    }
    if (cot.estado === 'Adjudicada' && !flujo.proyecto) {
        acciones += '<button type="button" class="btn btn-sm btn-primary" data-action="crear-proyecto"><i class="mdi mdi-sitemap-outline"></i> Crear proyecto</button>';
    }

    return gptRenderHeader('Cotizacion', `${cot.codigo || '-'} - ${cot.estado || 'Borrador'}`, acciones) +
        gptRenderTabs('Cotizacion', active) +
        gptRenderCotizacionTab(flujo, active);
}

function gptRenderCotizacionTab(flujo, tab) {
    const cot = flujo.cotizacion || {};
    if (tab === 'lineas') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="agregar-linea"><i class="mdi mdi-plus"></i> Linea demo</button>
        </div>
        <div class="table-responsive">
            <table class="table table-sm table-hover align-middle">
                <thead><tr><th>Tipo</th><th>Descripcion</th><th class="text-end">Cant.</th><th>UM</th><th class="text-end">Unitario</th><th class="text-end">Subtotal</th></tr></thead>
                <tbody>${(cot.lineas || []).map(function (l) {
                    return `<tr>
                        <td>${gptEsc(l.tipo)}</td>
                        <td>${gptEsc(l.descripcion)}</td>
                        <td class="text-end">${gptEsc(l.cantidad)}</td>
                        <td>${gptEsc(l.unidad)}</td>
                        <td class="text-end">${gptEsc(gptMoney(l.unitario))}</td>
                        <td class="text-end">${gptEsc(gptMoney(l.subtotal))}</td>
                    </tr>`;
                }).join('')}</tbody>
            </table>
        </div>
        <div class="alert alert-info small mb-0">Maquina no es tipo de linea cotizable; se controla despues en ODT/MachineBooking.</div>`;
    }

    if (tab === 'aprobacion') {
        const ap = cot.aprobacionInterna || {};
        return gptRenderKeyValue({
            Estado: ap.estado || 'Pendiente',
            Aprobador: ap.aprobador || 'Encargado proyectos',
            Fecha: ap.fecha || '-',
            Comentario: ap.comentario || 'Pendiente revision interna.',
            Regla: 'Obligatoria para origen Oportunidad y Directa',
            'Estado envio': cot.estado === 'Borrador' ? 'No enviada' : cot.estado
        });
    }

    if (tab === 'versiones') {
        return `<div class="table-responsive">
            <table class="table table-sm table-hover">
                <thead><tr><th>Codigo</th><th>Estado</th><th>Motivo</th></tr></thead>
                <tbody>${(cot.versiones || []).map(function (v) {
                    return `<tr><td>${gptEsc(v.codigo)}</td><td>${gptEsc(v.estado)}</td><td>${gptEsc(v.motivo)}</td></tr>`;
                }).join('')}</tbody>
            </table>
        </div>
        <div class="alert alert-light border small mb-0">Cuando el cliente pide cambios, se crea una nueva version y la anterior pasa a Actualizada.</div>`;
    }

    if (tab === 'adjuntos') {
        return gptRenderAdjuntos(cot.adjuntos || [], 'Cotizacion');
    }

    return gptRenderKpis([
        { label: 'Origen', value: cot.origen || '-' },
        { label: 'Version', value: `V${cot.version || 1}` },
        { label: 'Subtotal', value: gptMoney(cot.subtotal) },
        { label: 'Total IVA inc.', value: gptMoney(cot.total) }
    ]) + gptRenderKeyValue({
        Estado: cot.estado || 'Borrador',
        'Fecha emision': cot.fechaEmision || '-',
        'Fecha vencimiento': cot.fechaVencimiento || '-',
        IVA: gptMoney(cot.iva),
        'Forma pago': cot.formaPago || '-',
        'Cliente': flujo.cliente
    });
}

function gptRenderAceptacion(flujo) {
    const ac = flujo.aceptacion || {};
    const cot = flujo.cotizacion || {};
    return gptRenderHeader('Aceptacion cliente', cot.estado === 'Adjudicada' ? 'Cliente acepta la cotizacion' : 'Esperando respuesta del cliente') +
        gptRenderKpis([
            { label: 'Cotizacion', value: cot.codigo || '-' },
            { label: 'Estado cotizacion', value: cot.estado || '-' },
            { label: 'Respuesta', value: ac.estado || 'Pendiente' },
            { label: 'Fecha', value: ac.fecha || '-' }
        ]) +
        gptRenderKeyValue({
            Contacto: ac.contacto || '-',
            Comentario: ac.comentario || '-',
            'Regla': 'Adjudicada habilita crear proyecto manualmente',
            'Monto aceptado': cot.estado === 'Adjudicada' ? gptMoney(cot.total) : '-'
        });
}

function gptRenderPlanificacion(flujo) {
    const active = gptTabActiva.Planificacion || 'proyecto';
    let acciones = '';
    if (!flujo.proyecto && flujo.cotizacion?.estado === 'Adjudicada') {
        acciones += '<button type="button" class="btn btn-sm btn-primary" data-action="crear-proyecto"><i class="mdi mdi-sitemap-outline"></i> Crear proyecto</button>';
    }

    return gptRenderHeader('Planificacion / OT', flujo.proyecto ? `${flujo.proyecto.codigo} - ${flujo.proyecto.estado}` : 'Proyecto aun no creado', acciones) +
        gptRenderTabs('Planificacion', active) +
        gptRenderPlanificacionTab(flujo, active);
}

function gptRenderPlanificacionTab(flujo, tab) {
    const p = flujo.proyecto;
    if (!p) {
        return '<div class="alert alert-warning mb-0">La planificacion se habilita cuando la cotizacion esta Adjudicada y el jefe crea manualmente el proyecto.</div>';
    }

    if (tab === 'tareas') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="agregar-tarea"><i class="mdi mdi-plus"></i> Tarea demo</button>
        </div>${gptRenderTablaTareas(p.tareas || [])}`;
    }

    if (tab === 'odt') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="agregar-odt"><i class="mdi mdi-plus"></i> ODT demo</button>
        </div>${gptRenderTablaOdt(p.odts || [])}`;
    }

    if (tab === 'bitacora') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="agregar-bitacora"><i class="mdi mdi-plus"></i> Entrada demo</button>
        </div>${gptRenderTablaSimple(['Fecha', 'Tipo', 'Titulo', 'Visibilidad'], (p.bitacora || []).map(function (b) {
            return [b.fecha, b.tipo, b.titulo, b.visibilidad];
        }))}<div class="alert alert-light border small mb-0">La bitacora es append-only; correcciones viejas se registran como nuevas entradas.</div>`;
    }

    if (tab === 'calidad') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-success" data-action="calidad-libera"><i class="mdi mdi-check-circle-outline"></i> Cerrar control liberador</button>
        </div>${gptRenderTablaSimple(['Codigo', 'Tipo', 'Estado', 'Resultado', 'Libera despacho'], (p.calidad || []).map(function (c) {
            return [c.codigo, c.tipo, c.estado, c.resultado, c.libera ? 'Si' : 'No'];
        }))}<div class="alert alert-info small mb-0">El despacho final requiere un ControlCalidad cerrado y liberador.</div>`;
    }

    if (tab === 'despacho') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-success" data-action="despacho-recibido"><i class="mdi mdi-truck-check-outline"></i> Recibir despacho final</button>
        </div>${gptRenderTablaSimple(['Codigo', 'Tipo', 'Estado', 'Fecha', 'Destino'], (p.despachos || []).map(function (d) {
            return [d.codigo, d.tipo, d.estado, d.fecha, d.destino];
        }))}<div class="alert alert-light border small mb-0">El despacho no genera stock ni factura; si el final queda Recibido, el proyecto pasa a En revision.</div>`;
    }

    if (tab === 'facturacion') {
        return `<div class="d-flex justify-content-end mb-2">
            <button type="button" class="btn btn-sm btn-outline-primary" data-action="registrar-pago"><i class="mdi mdi-cash-check"></i> Pago demo</button>
        </div>${gptRenderKpis([
            { label: 'Estado pago', value: p.estadoPagoCliente || 'Pendiente' },
            { label: 'Monto cobrado', value: gptMoney(p.montoCobrado) },
            { label: 'Monto adjudicado', value: gptMoney(p.montoAdjudicado) },
            { label: 'SII', value: 'Fuera de alcance' }
        ])}${gptRenderTablaSimple(['Codigo', 'Tipo', 'Estado pago', 'Monto'], (p.facturas || []).map(function (f) {
            return [f.codigo, f.tipo, f.estadoPago, gptMoney(f.monto)];
        }))}`;
    }

    if (tab === 'adjuntos') {
        return gptRenderAdjuntos(p.adjuntos || [], 'Proyecto');
    }

    return gptRenderKpis([
        { label: 'Estado', value: p.estado },
        { label: 'Jefe proyecto', value: p.jefe },
        { label: 'Monto adjudicado', value: gptMoney(p.montoAdjudicado) },
        { label: 'Pago cliente', value: p.estadoPagoCliente || 'Pendiente' }
    ]) + gptRenderKeyValue({
        Codigo: p.codigo,
        Nombre: flujo.titulo,
        Cliente: flujo.cliente,
        'Inicio planificado': p.inicioPlan,
        'Termino planificado': p.terminoPlan,
        'Inicio real': p.inicioReal || '-',
        'Termino real': p.terminoReal || '-',
        'Regla': 'Proyecto nace manualmente desde cotizacion adjudicada'
    });
}

function gptRenderTablaTareas(tareas) {
    return `<div class="table-responsive">
        <table class="table table-sm table-hover align-middle">
            <thead><tr><th>Codigo</th><th>Nombre</th><th>Estado</th><th>Responsable</th><th class="text-end">Avance</th><th class="text-end">Horas est.</th></tr></thead>
            <tbody>${tareas.map(function (t) {
                return `<tr>
                    <td>${gptEsc(t.codigo)}</td>
                    <td>${gptEsc(t.nombre)}</td>
                    <td>${gptEsc(t.estado)}</td>
                    <td>${gptEsc(t.responsable)}</td>
                    <td class="text-end">${gptEsc(t.avance)}%</td>
                    <td class="text-end">${gptEsc(t.horas)}</td>
                </tr>`;
            }).join('')}</tbody>
        </table>
    </div>`;
}

function gptRenderTablaOdt(odts) {
    return `<div class="table-responsive">
        <table class="table table-sm table-hover align-middle">
            <thead><tr><th>Codigo</th><th>Tarea</th><th>Titulo</th><th>Estado</th><th>Prioridad</th><th>Responsable</th><th class="text-end">Horas</th></tr></thead>
            <tbody>${odts.map(function (o) {
                return `<tr>
                    <td>${gptEsc(o.codigo)}</td>
                    <td>${gptEsc(o.tarea)}</td>
                    <td>${gptEsc(o.titulo)}</td>
                    <td>${gptEsc(o.estado)}</td>
                    <td>${gptEsc(o.prioridad)}</td>
                    <td>${gptEsc(o.responsable)}</td>
                    <td class="text-end">${gptEsc(o.horas)}</td>
                </tr>`;
            }).join('')}</tbody>
        </table>
    </div>
    <div class="alert alert-light border small mb-0">Cada ODT cuelga de una tarea y puede alimentar un Kanban personal por asignacion.</div>`;
}

function gptRenderTablaSimple(headers, rows) {
    if (!rows.length) {
        return '<div class="text-muted text-center border rounded py-4 mb-2">Sin registros demo.</div>';
    }

    return `<div class="table-responsive">
        <table class="table table-sm table-hover align-middle">
            <thead><tr>${headers.map(function (h) { return `<th>${gptEsc(h)}</th>`; }).join('')}</tr></thead>
            <tbody>${rows.map(function (row) {
                return `<tr>${row.map(function (cell) { return `<td>${gptEsc(cell)}</td>`; }).join('')}</tr>`;
            }).join('')}</tbody>
        </table>
    </div>`;
}

function gptRenderAdjuntos(adjuntos, entidad) {
    return `<div class="d-flex justify-content-end mb-2">
        <button type="button" class="btn btn-sm btn-outline-primary" data-action="agregar-adjunto"><i class="mdi mdi-paperclip"></i> Adjunto demo</button>
    </div>
    ${gptRenderTablaSimple(['Tipo', 'Titulo', 'Visibilidad'], adjuntos.map(function (a) {
        return [a.tipo, a.titulo, a.visibilidad];
    }))}
    <div class="alert alert-light border small mb-0">${gptEsc(entidad)} usa Adjunto por EntidadTabla + EntidadId; el binario no vive en BD.</div>`;
}

function gptRenderDetalle() {
    const panel = document.getElementById('panelDetalleFaseGpt55');
    const flujo = gptFind(gptFlujoSeleccionadoId);
    if (!panel) return;

    if (!flujo) {
        panel.innerHTML = '<div class="gpt-empty-state"><div><i class="mdi mdi-cursor-default-click-outline fs-1 d-block mb-2"></i><span>Seleccione un flujo para revisar sus fases.</span></div></div>';
        return;
    }

    if (gptFaseActiva === 'Oportunidad') panel.innerHTML = gptRenderOportunidad(flujo);
    else if (gptFaseActiva === 'Aprobacion') panel.innerHTML = gptRenderAprobacion(flujo);
    else if (gptFaseActiva === 'Aceptacion') panel.innerHTML = gptRenderAceptacion(flujo);
    else if (gptFaseActiva === 'Planificacion') panel.innerHTML = gptRenderPlanificacion(flujo);
    else panel.innerHTML = gptRenderCotizacion(flujo);
}

function gptSeleccionarFlujo(id) {
    const flujo = gptFind(id);
    if (!flujo) return;

    gptFlujoSeleccionadoId = id;
    gptFaseActiva = gptFaseActualTipo(flujo);
    gptRenderTabla();
    gptRenderFases(flujo);
    gptRenderDetalle();
}

function gptSeleccionarFase(tipo) {
    const flujo = gptFind(gptFlujoSeleccionadoId);
    if (!flujo) return;

    gptFaseActiva = tipo || 'Cotizacion';
    gptRenderFases(flujo);
    gptRenderDetalle();
}

function gptSeleccionarTab(tab) {
    if (gptFaseActiva === 'Planificacion') {
        gptTabActiva.Planificacion = tab;
    } else {
        gptTabActiva.Cotizacion = tab;
    }
    gptRenderDetalle();
}

function gptCerrarModal(id) {
    const el = document.getElementById(id);
    if (!el || typeof bootstrap === 'undefined') return;
    const inst = bootstrap.Modal.getInstance(el) || new bootstrap.Modal(el);
    inst.hide();
}

function gptCrearDesdePropuesta() {
    const titulo = (gptGetValue('gptPropuestaTitulo') || '').trim();
    const cliente = (gptGetValue('gptPropuestaCliente') || '').trim();
    if (!titulo) { gptToastError('Ingrese el titulo.'); return; }
    if (!cliente) { gptToastError('Ingrese el cliente.'); return; }

    const monto = Number(gptGetValue('gptPropuestaMonto') || 0);
    const seq = gptFlujos.length + 1;
    const id = `flujo-${Date.now()}`;
    const fecha = gptDateToday();
    const codigoOp = `OP-DEMO-${String(seq).padStart(4, '0')}`;

    gptFlujos.unshift({
        id: id,
        codigo: codigoOp,
        titulo: titulo,
        cliente: cliente,
        origen: 'Oportunidad',
        faseActual: 'Oportunidad',
        fechaInicio: fecha,
        monto: monto,
        conPropuesta: true,
        oportunidad: {
            codigo: codigoOp,
            estado: 'Borrador',
            origen: gptGetValue('gptPropuestaOrigen') || 'Licitacion',
            montoEstimado: monto,
            costoEstimado: Math.round(monto * 0.72),
            responsable: gptGetValue('gptPropuestaResponsable') || 'Comercial Demo',
            fecha: fecha,
            plazoRespuesta: '-'
        },
        aprobacionOportunidad: null,
        cotizacion: gptNuevaCotizacionBase('Oportunidad', titulo, monto),
        aceptacion: { estado: 'Pendiente', fecha: '', contacto: '', comentario: 'Pendiente cotizacion.' },
        proyecto: null
    });

    gptSetValue('gptPropuestaTitulo', '');
    gptSetValue('gptPropuestaCliente', '');
    gptCerrarModal('modalGptPropuesta');
    gptSeleccionarFlujo(id);
    gptToastOk('Flujo con propuesta creado solo en la vista.');
}

function gptCrearDirecto() {
    const titulo = (gptGetValue('gptDirectoTitulo') || '').trim();
    const cliente = (gptGetValue('gptDirectoCliente') || '').trim();
    if (!titulo) { gptToastError('Ingrese el titulo.'); return; }
    if (!cliente) { gptToastError('Ingrese el cliente.'); return; }

    const monto = Number(gptGetValue('gptDirectoMonto') || 0);
    const seq = gptFlujos.length + 1;
    const id = `flujo-${Date.now()}`;
    const fecha = gptDateToday();
    const cotCodigo = `COT-DEMO-${String(seq).padStart(4, '0')}-V1`;
    const cot = gptNuevaCotizacionBase('Directa', titulo, monto);
    cot.codigo = cotCodigo;
    cot.formaPago = gptGetValue('gptDirectoFormaPago') || 'Pago a 30 dias';
    cot.fechaEmision = fecha;
    cot.fechaVencimiento = '-';

    gptFlujos.unshift({
        id: id,
        codigo: cotCodigo,
        titulo: titulo,
        cliente: cliente,
        origen: 'Directa',
        faseActual: 'Cotizacion',
        fechaInicio: fecha,
        monto: monto,
        conPropuesta: false,
        oportunidad: null,
        aprobacionOportunidad: null,
        cotizacion: cot,
        aceptacion: { estado: 'No enviada', fecha: '', contacto: '', comentario: 'Pendiente aprobacion interna.' },
        proyecto: null
    });

    gptSetValue('gptDirectoTitulo', '');
    gptSetValue('gptDirectoCliente', '');
    gptCerrarModal('modalGptDirecto');
    gptSeleccionarFlujo(id);
    gptToastOk('Cotizacion directa creada solo en la vista.');
}

function gptNuevaCotizacionBase(origen, titulo, total) {
    const subtotal = Math.round(Number(total || 0) / 1.19);
    const iva = Number(total || 0) - subtotal;
    return {
        codigo: 'COT-DEMO-PEND-V1',
        origen: origen,
        estado: 'Borrador',
        version: 1,
        fechaEmision: '-',
        fechaVencimiento: '-',
        formaPago: 'Por definir',
        subtotal: subtotal,
        iva: iva,
        total: Number(total || 0),
        aprobacionInterna: {
            estado: 'Pendiente',
            aprobador: 'Encargado proyectos',
            fecha: '',
            comentario: 'Toda cotizacion requiere aprobacion interna antes de enviarse.'
        },
        lineas: [
            { tipo: 'Indirecto', descripcion: titulo, cantidad: 1, unidad: 'GL', unitario: subtotal, subtotal: subtotal }
        ],
        versiones: [
            { codigo: 'COT-DEMO-PEND-V1', estado: 'Borrador', motivo: 'Version inicial demo' }
        ],
        adjuntos: []
    };
}

function gptEjecutarAccion(action) {
    const flujo = gptFind(gptFlujoSeleccionadoId);
    if (!flujo) return;

    switch (action) {
        case 'aprobar-cotizacion':
            flujo.cotizacion.aprobacionInterna = {
                estado: 'Aprobada',
                aprobador: 'Encargado proyectos',
                fecha: gptDateToday(),
                comentario: 'Aprobacion interna registrada en mock.'
            };
            flujo.cotizacion.estado = 'Enviada';
            flujo.aceptacion.estado = 'Pendiente';
            flujo.aceptacion.comentario = 'Cotizacion enviada al cliente.';
            flujo.faseActual = 'Aceptacion cliente';
            gptFaseActiva = 'Cotizacion';
            gptToastOk('Cotizacion aprobada y enviada en la maqueta.');
            break;
        case 'adjudicar-cotizacion':
            if (flujo.cotizacion.aprobacionInterna?.estado !== 'Aprobada') {
                gptToastError('Primero apruebe internamente la cotizacion.');
                return;
            }
            flujo.cotizacion.estado = 'Adjudicada';
            flujo.aceptacion = {
                estado: 'Aceptada',
                fecha: gptDateToday(),
                contacto: 'Contacto cliente demo',
                comentario: 'Cliente acepta la cotizacion.'
            };
            flujo.faseActual = 'Planificacion / OT';
            flujo.codigo = flujo.proyecto?.codigo || flujo.cotizacion.codigo;
            gptFaseActiva = 'Planificacion';
            gptToastOk('Cotizacion adjudicada en la maqueta.');
            break;
        case 'crear-proyecto':
            gptCrearProyectoDesdeCotizacion(flujo);
            break;
        case 'agregar-linea':
            gptAgregarLinea(flujo);
            break;
        case 'agregar-tarea':
            gptAgregarTarea(flujo);
            break;
        case 'agregar-odt':
            gptAgregarOdt(flujo);
            break;
        case 'agregar-bitacora':
            gptAgregarBitacora(flujo);
            break;
        case 'calidad-libera':
            gptCerrarCalidadLiberadora(flujo);
            break;
        case 'despacho-recibido':
            gptRecibirDespachoFinal(flujo);
            break;
        case 'registrar-pago':
            gptRegistrarPago(flujo);
            break;
        case 'agregar-adjunto':
            gptAgregarAdjunto(flujo);
            break;
        default:
            return;
    }

    gptRenderTabla();
    gptRenderFases(flujo);
    gptRenderDetalle();
}

function gptCrearProyectoDesdeCotizacion(flujo) {
    if (flujo.cotizacion?.estado !== 'Adjudicada') {
        gptToastError('El proyecto nace desde una cotizacion adjudicada.');
        return;
    }
    if (flujo.proyecto) {
        gptToastError('Este flujo ya tiene proyecto.');
        return;
    }

    const seq = gptFlujos.filter(function (f) { return !!f.proyecto; }).length + 5;
    const codigo = `PRY-2026-${String(seq).padStart(4, '0')}`;
    flujo.proyecto = {
        codigo: codigo,
        estado: 'Planificado',
        jefe: 'Jefe proyecto demo',
        inicioPlan: gptDateToday(),
        terminoPlan: '-',
        inicioReal: '',
        terminoReal: '',
        montoAdjudicado: flujo.cotizacion.total,
        moneda: 'CLP',
        estadoPagoCliente: 'Pendiente',
        montoCobrado: 0,
        tareas: [],
        odts: [],
        bitacora: [],
        calidad: [],
        despachos: [],
        facturas: [],
        adjuntos: []
    };
    flujo.codigo = codigo;
    flujo.faseActual = 'Planificacion / OT';
    gptFaseActiva = 'Planificacion';
    gptTabActiva.Planificacion = 'proyecto';
    gptToastOk('Proyecto creado manualmente en la maqueta.');
}

function gptAgregarLinea(flujo) {
    const cot = flujo.cotizacion;
    const nro = (cot.lineas || []).length + 1;
    const subtotal = 1250000 + nro * 150000;
    cot.lineas.push({
        tipo: 'Material',
        descripcion: `Linea demo ${nro}`,
        cantidad: 1,
        unidad: 'GL',
        unitario: subtotal,
        subtotal: subtotal
    });
    cot.subtotal += subtotal;
    cot.iva = Math.round(cot.subtotal * 0.19);
    cot.total = cot.subtotal + cot.iva;
    flujo.monto = cot.total;
    gptToastOk('Linea agregada solo en memoria.');
}

function gptAgregarTarea(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }

    const nro = flujo.proyecto.tareas.length + 1;
    flujo.proyecto.tareas.push({
        codigo: `T-${String(nro).padStart(3, '0')}`,
        nombre: `Tarea demo ${nro}`,
        estado: 'Pendiente',
        responsable: flujo.proyecto.jefe,
        avance: 0,
        horas: 24
    });
    gptTabActiva.Planificacion = 'tareas';
    gptToastOk('Tarea demo agregada.');
}

function gptAgregarOdt(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }
    if (!flujo.proyecto.tareas.length) {
        gptAgregarTarea(flujo);
    }

    const nro = flujo.proyecto.odts.length + 1;
    const tarea = flujo.proyecto.tareas[0];
    flujo.proyecto.odts.push({
        codigo: `ODT-DEMO-${String(nro).padStart(3, '0')}`,
        tarea: tarea.codigo,
        titulo: `ODT demo ${nro}`,
        estado: 'Pendiente',
        prioridad: 'Normal',
        responsable: 'Operario demo',
        inicio: '-',
        termino: '-',
        horas: 8
    });
    gptTabActiva.Planificacion = 'odt';
    gptToastOk('ODT demo agregada.');
}

function gptAgregarBitacora(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }

    flujo.proyecto.bitacora.unshift({
        fecha: gptDateToday(),
        tipo: 'AVANCE',
        titulo: 'Entrada demo de avance',
        visibilidad: 'Proyecto'
    });
    gptTabActiva.Planificacion = 'bitacora';
    gptToastOk('Entrada de bitacora agregada.');
}

function gptCerrarCalidadLiberadora(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }

    const nro = flujo.proyecto.calidad.length + 1;
    flujo.proyecto.calidad.push({
        codigo: `CC-DEMO-${String(nro).padStart(3, '0')}`,
        tipo: 'Final',
        estado: 'Cerrado',
        resultado: 'Conforme',
        libera: true
    });
    gptTabActiva.Planificacion = 'calidad';
    gptToastOk('Control de calidad liberador cerrado.');
}

function gptRecibirDespachoFinal(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }

    const libera = flujo.proyecto.calidad.some(function (c) {
        return c.estado === 'Cerrado' && c.libera;
    });
    if (!libera) {
        gptToastError('El despacho final requiere control de calidad liberador.');
        return;
    }

    const nro = flujo.proyecto.despachos.length + 1;
    flujo.proyecto.despachos.push({
        codigo: `DSP-DEMO-${String(nro).padStart(3, '0')}`,
        tipo: 'Final',
        estado: 'Recibido',
        fecha: gptDateToday(),
        destino: flujo.cliente
    });
    flujo.proyecto.estado = 'En revision';
    gptTabActiva.Planificacion = 'despacho';
    gptToastOk('Despacho final recibido; proyecto queda En revision.');
}

function gptRegistrarPago(flujo) {
    if (!flujo.proyecto) {
        gptToastError('Primero cree el proyecto.');
        return;
    }

    const saldo = Math.max(0, flujo.proyecto.montoAdjudicado - flujo.proyecto.montoCobrado);
    const abono = Math.min(saldo, Math.round(flujo.proyecto.montoAdjudicado * 0.3));
    if (abono <= 0) {
        gptToastError('El proyecto ya esta pagado en la maqueta.');
        return;
    }

    const nro = flujo.proyecto.facturas.length + 1;
    flujo.proyecto.facturas.push({
        codigo: `FC-DEMO-${String(nro).padStart(3, '0')}`,
        tipo: nro === 1 ? 'Anticipo' : 'Parcial',
        estadoPago: 'Pagado',
        monto: abono
    });
    flujo.proyecto.montoCobrado += abono;
    flujo.proyecto.estadoPagoCliente = flujo.proyecto.montoCobrado >= flujo.proyecto.montoAdjudicado ? 'Pagado' : 'PagadoParcial';
    gptTabActiva.Planificacion = 'facturacion';
    gptToastOk('Pago demo registrado en FacturaCliente.');
}

function gptAgregarAdjunto(flujo) {
    const destino = gptFaseActiva === 'Planificacion' ? flujo.proyecto : flujo.cotizacion;
    if (!destino) {
        gptToastError('No hay entidad disponible para adjuntar.');
        return;
    }

    destino.adjuntos = destino.adjuntos || [];
    destino.adjuntos.push({
        tipo: 'Documento',
        titulo: `Adjunto demo ${destino.adjuntos.length + 1}.pdf`,
        visibilidad: 'Proyecto'
    });
    gptToastOk('Adjunto demo agregado.');
}

function inicializarProyectoGpt55() {
    const page = document.getElementById('proyectoGpt55Page');
    if (!page || page.dataset.initialized === 'true') return;
    page.dataset.initialized = 'true';

    document.getElementById('btnGptIniciarPropuesta')?.addEventListener('click', function () {
        const el = document.getElementById('modalGptPropuesta');
        if (el && typeof bootstrap !== 'undefined') new bootstrap.Modal(el).show();
    });

    document.getElementById('btnGptIniciarDirecto')?.addEventListener('click', function () {
        const el = document.getElementById('modalGptDirecto');
        if (el && typeof bootstrap !== 'undefined') new bootstrap.Modal(el).show();
    });

    document.getElementById('btnGptCrearPropuesta')?.addEventListener('click', gptCrearDesdePropuesta);
    document.getElementById('btnGptCrearDirecto')?.addEventListener('click', gptCrearDirecto);

    document.getElementById('tablaProyectoGpt55Body')?.addEventListener('click', function (ev) {
        const row = ev.target.closest('tr[data-flujo-id]');
        if (!row) return;
        gptSeleccionarFlujo(row.getAttribute('data-flujo-id'));
    });

    document.getElementById('listaFasesGpt55')?.addEventListener('click', function (ev) {
        const item = ev.target.closest('[data-fase]');
        if (!item) return;
        gptSeleccionarFase(item.getAttribute('data-fase'));
    });

    document.getElementById('panelDetalleFaseGpt55')?.addEventListener('click', function (ev) {
        const tab = ev.target.closest('[data-tab]');
        if (tab) {
            gptSeleccionarTab(tab.getAttribute('data-tab'));
            return;
        }

        const action = ev.target.closest('[data-action]');
        if (action) {
            gptEjecutarAccion(action.getAttribute('data-action'));
        }
    });

    gptRenderTabla();
    if (gptFlujos.length) {
        gptSeleccionarFlujo(gptFlujos[0].id);
    }
}

window.inicializarProyectoGpt55 = inicializarProyectoGpt55;
