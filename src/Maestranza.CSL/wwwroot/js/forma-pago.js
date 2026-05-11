'use strict';

var modalFormaPago = null;

var TIPOS_FORMA_PAGO = {
    'Contado': 'Contado',
    'Credito': 'Cr\u00e9dito',
    'Anticipo': 'Anticipo',
    'ContraEntrega': 'Contra Entrega',
    'Mixta': 'Mixta',
    'Otro': 'Otro'
};

function normalizarFormaPago(raw) {
    var r = raw || {};
    return {
        idFormaPago: Number(r.idFormaPago || r.IdFormaPago || 0),
        codigo: r.codigo || r.Codigo || '',
        nombre: r.nombre || r.Nombre || '',
        descripcion: r.descripcion || r.Descripcion || '',
        tipo: r.tipo || r.Tipo || '',
        diasVencimiento: r.diasVencimiento != null ? Number(r.diasVencimiento || r.DiasVencimiento || 0) : null,
        porcentajeAnticipo: r.porcentajeAnticipo != null ? Number(r.porcentajeAnticipo || r.PorcentajeAnticipo || 0) : null,
        numeroCuotas: r.numeroCuotas != null ? Number(r.numeroCuotas || r.NumeroCuotas || 0) : null,
        intervaloDiasCuotas: r.intervaloDiasCuotas != null ? Number(r.intervaloDiasCuotas || r.IntervaloDiasCuotas || 0) : null,
        textoPlantilla: r.textoPlantilla || r.TextoPlantilla || '',
        orden: Number(r.orden || r.Orden || 0),
        esFormaSistema: Number(r.esFormaSistema || r.EsFormaSistema || 0) === 1,
        habilitado: Number(r.habilitado || r.Habilitado || 1) === 1
    };
}

function listarFormasPago() {
    fetchGetJsonSinLoading(
        'FormaPago/Listar',
        function (datos) {
            var lista = Array.isArray(datos) ? datos.map(normalizarFormaPago) : [];
            pintarTablaFormasPago(lista);
        },
        function () {
            var body = document.getElementById('tablaFormasPagoBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="9" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaFormasPago(datos) {
    var body = document.getElementById('tablaFormasPagoBody');
    var badge = document.getElementById('badgeConteoFormasPago');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="9" class="text-muted text-center py-3">Sin formas de pago registradas</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (d) {
            var codigoHtml = '<code>' + escapeHtmlGeneric(d.codigo) + '</code>';
            var tipoLabel = TIPOS_FORMA_PAGO[d.tipo] || escapeHtmlGeneric(d.tipo);
            var vencCell = d.diasVencimiento != null ? d.diasVencimiento + ' d\u00edas' : '-';
            var anticipoCell = d.porcentajeAnticipo != null ? d.porcentajeAnticipo + '%' : '-';
            var cuotasCell = d.numeroCuotas != null ? d.numeroCuotas : '-';
            var sistemaBadge = d.esFormaSistema
                ? '<span class="badge bg-info">S\u00ed</span>'
                : '<span class="badge bg-secondary">No</span>';

            return '<tr>' +
                '<td>' + codigoHtml + '</td>' +
                '<td>' + escapeHtmlGeneric(d.nombre) + '</td>' +
                '<td>' + tipoLabel + '</td>' +
                '<td class="text-center">' + vencCell + '</td>' +
                '<td class="text-center">' + anticipoCell + '</td>' +
                '<td class="text-center">' + cuotasCell + '</td>' +
                '<td class="text-center">' + d.orden + '</td>' +
                '<td class="text-center">' + sistemaBadge + '</td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + d.idFormaPago + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + d.idFormaPago + '"' + (d.esFormaSistema ? ' disabled title="Forma de pago del sistema, no se puede eliminar"' : '') + '>Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevaFormaPago() {
    set('idFormaPago', '0');
    set('esFormaSistema', '0');
    set('codigoFormaPago', '');
    set('nombreFormaPago', '');
    set('descripcionFormaPago', '');
    set('tipoFormaPago', '');
    set('diasVencimientoFormaPago', '');
    set('porcentajeAnticipoFormaPago', '');
    set('numeroCuotasFormaPago', '');
    set('intervaloDiasCuotasFormaPago', '');
    set('textoPlantillaFormaPago', '');
    set('ordenFormaPago', '0');

    var codigoInput = document.getElementById('codigoFormaPago');
    if (codigoInput) {
        codigoInput.removeAttribute('readonly');
        codigoInput.classList.remove('bg-light');
    }

    var t = document.getElementById('modalFormaPagoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-cash-multiple me-2"></i>Nueva forma de pago';
    }
}

function abrirNuevaFormaPago() {
    prepararNuevaFormaPago();
    modalFormaPago?.show();
}

function cargarFormaPagoEnFormulario(data) {
    var d = normalizarFormaPago(data);
    set('idFormaPago', String(d.idFormaPago));
    set('esFormaSistema', d.esFormaSistema ? '1' : '0');
    set('codigoFormaPago', d.codigo);
    set('nombreFormaPago', d.nombre);
    set('descripcionFormaPago', d.descripcion || '');
    set('tipoFormaPago', d.tipo);
    set('diasVencimientoFormaPago', d.diasVencimiento != null ? String(d.diasVencimiento) : '');
    set('porcentajeAnticipoFormaPago', d.porcentajeAnticipo != null ? String(d.porcentajeAnticipo) : '');
    set('numeroCuotasFormaPago', d.numeroCuotas != null ? String(d.numeroCuotas) : '');
    set('intervaloDiasCuotasFormaPago', d.intervaloDiasCuotas != null ? String(d.intervaloDiasCuotas) : '');
    set('textoPlantillaFormaPago', d.textoPlantilla || '');
    set('ordenFormaPago', String(d.orden));

    var codigoInput = document.getElementById('codigoFormaPago');
    if (codigoInput) {
        codigoInput.setAttribute('readonly', 'readonly');
        codigoInput.classList.add('bg-light');
    }

    var t = document.getElementById('modalFormaPagoLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-cash-multiple me-2"></i>Editar forma de pago';
    }
}

function editarFormaPago(id) {
    fetchGetJsonSinLoading(
        'FormaPago/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarFormaPagoEnFormulario(data);
            modalFormaPago?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('La forma de pago no existe o fue inhabilitada.');
                return;
            }
            mostrarError('No se pudo cargar la forma de pago.');
        }
    );
}

function guardarFormaPago() {
    var idFormaPago = parseInt(get('idFormaPago') || '0', 10);
    var codigo = (get('codigoFormaPago') || '').trim();
    var nombre = (get('nombreFormaPago') || '').trim();
    var tipo = (get('tipoFormaPago') || '').trim();
    var orden = parseInt(get('ordenFormaPago') || '0', 10);

    if (!codigo && idFormaPago <= 0) {
        mostrarError('Debe ingresar el c\u00f3digo de la forma de pago');
        return;
    }

    if (!nombre) {
        mostrarError('Debe ingresar el nombre de la forma de pago');
        return;
    }

    if (!tipo) {
        mostrarError('Debe seleccionar el tipo de forma de pago');
        return;
    }

    var diasVencimientoRaw = get('diasVencimientoFormaPago');
    var porcentajeAnticipoRaw = get('porcentajeAnticipoFormaPago');
    var numeroCuotasRaw = get('numeroCuotasFormaPago');
    var intervaloDiasCuotasRaw = get('intervaloDiasCuotasFormaPago');

    var payload = {
        idFormaPago: idFormaPago,
        codigo: codigo,
        nombre: nombre,
        descripcion: (get('descripcionFormaPago') || '').trim() || null,
        tipo: tipo,
        diasVencimiento: diasVencimientoRaw !== '' ? parseInt(diasVencimientoRaw, 10) : null,
        porcentajeAnticipo: porcentajeAnticipoRaw !== '' ? parseFloat(porcentajeAnticipoRaw) : null,
        numeroCuotas: numeroCuotasRaw !== '' ? parseInt(numeroCuotasRaw, 10) : null,
        intervaloDiasCuotas: intervaloDiasCuotasRaw !== '' ? parseInt(intervaloDiasCuotasRaw, 10) : null,
        textoPlantilla: (get('textoPlantillaFormaPago') || '').trim() || null,
        orden: isNaN(orden) ? 0 : orden
    };

    fetchPostJsonSinLoading('FormaPago/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Forma de pago guardada');
            modalFormaPago?.hide();
            listarFormasPago();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar la forma de pago');
        }
    });
}

function eliminarFormaPago(id) {
    confirmar(
        'Se inhabilitar\u00e1 la forma de pago. Las cotizaciones que la usen conservar\u00e1n el registro.',
        'Eliminar forma de pago',
        function () {
            fetchPostJsonSinLoading('FormaPago/Eliminar', { idFormaPago: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Forma de pago eliminada');
                    listarFormasPago();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar la forma de pago', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarFormaPago() {
    var page = document.getElementById('formaPagoPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalFormaPago = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalFormaPago') : null;

    document.getElementById('btnNuevaFormaPago')?.addEventListener('click', abrirNuevaFormaPago);
    document.getElementById('btnGuardarFormaPago')?.addEventListener('click', guardarFormaPago);
    document.getElementById('tablaFormasPagoBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarFormaPago(id);
        } else if (action === 'eliminar') {
            eliminarFormaPago(id);
        }
    });

    listarFormasPago();
}