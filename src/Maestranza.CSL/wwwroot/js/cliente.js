'use strict';

let modalCliente = null;
let listaClientesCache = [];
/** @type {Array<{ nombreRegion: string, comunas: string[] }>|null} */
let chileRegionesComunasCache = null;

/** @type {Array<{
 *   tempId: string,
 *   idDireccion: number,
 *   idCliente: number,
 *   tipoDireccion: string,
 *   calle: string,
 *   numero: string,
 *   departamento: string,
 *   region: string,
 *   comuna: string,
 *   pais: string,
 *   notas: string,
 *   _marcadaEliminar?: boolean
 * }>} */
let direccionesDraft = [];
let mzDirSeq = 0;

function asegurarCatalogoGeoChile(okCallback) {
    if (Array.isArray(chileRegionesComunasCache)) {
        okCallback(chileRegionesComunasCache);
        return;
    }

    fetch(mzBuildUrl('Geo/ChileRegiones'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({ Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) {
                throw new Error('__sesionAuth');
            }
            if (!r.ok) {
                throw new Error('HTTP ' + r.status);
            }
            return r.json();
        })
        .then(function (data) {
            chileRegionesComunasCache = Array.isArray(data) ? data : [];
            okCallback(chileRegionesComunasCache);
        })
        .catch(function (e) {
            if (e && e.message === '__sesionAuth') {
                return;
            }
            mostrarError('No se pudo cargar el catálogo de regiones y comunas.');
            chileRegionesComunasCache = [];
            okCallback([]);
        });
}

function nuevoTempIdDir() {
    mzDirSeq += 1;
    return `d${mzDirSeq}`;
}

function htmlOpcionesTipoDireccion(valorActual) {
    const tipos = [
        ['Facturacion', 'Facturación'],
        ['Despacho', 'Despacho'],
        ['Obra', 'Obra'],
        ['CasaMatriz', 'Casa matriz'],
        ['Otra', 'Otra']
    ];
    return tipos
        .map(function (t) {
            const sel = t[0] === valorActual ? ' selected' : '';
            return `<option value="${escapeAttrGeneric(t[0])}"${sel}>${escapeHtmlGeneric(t[1])}</option>`;
        })
        .join('');
}

function htmlOpcionesRegion(regionActual) {
    const actual = (regionActual || '').trim();
    let html = '<option value="">— Región —</option>';
    let existeCat = false;
    (chileRegionesComunasCache || []).forEach(function (r) {
        const nombre = (r.nombreRegion || '').trim();
        if (actual && nombre === actual) existeCat = true;
        const sel = nombre === actual ? ' selected' : '';
        html += `<option value="${escapeAttrGeneric(nombre)}"${sel}>${escapeHtmlGeneric(nombre)}</option>`;
    });
    if (actual && !existeCat) {
        html += `<option value="${escapeAttrGeneric(actual)}" selected>${escapeHtmlGeneric(actual + ' (no catálogo)')}</option>`;
    }
    return html;
}

function htmlOpcionesComuna(regionNombre, comunaActual) {
    const reg = (regionNombre || '').trim();
    const comActual = (comunaActual || '').trim();
    let html = '<option value="">— Comuna —</option>';
    if (!reg) {
        return html;
    }

    const list = chileRegionesComunasCache || [];
    const regionObj = list.find(function (x) {
        return ((x.nombreRegion || '').trim()) === reg;
    });
    let existeCat = false;
    if (regionObj && Array.isArray(regionObj.comunas)) {
        regionObj.comunas.forEach(function (c) {
            if (comActual && c === comActual) existeCat = true;
            const sel = c === comActual ? ' selected' : '';
            html += `<option value="${escapeAttrGeneric(c)}"${sel}>${escapeHtmlGeneric(c)}</option>`;
        });
    }
    if (comActual && !existeCat) {
        html += `<option value="${escapeAttrGeneric(comActual)}" selected>${escapeHtmlGeneric(comActual + ' (no catálogo)')}</option>`;
    }
    return html;
}

function direccionesApiADraft(lista) {
    return (lista || []).map(function (d) {
        return {
            tempId: nuevoTempIdDir(),
            idDireccion: Number(d.idDireccion || 0),
            idCliente: Number(d.idCliente || 0),
            tipoDireccion: d.tipoDireccion || 'CasaMatriz',
            calle: d.calle || '',
            numero: d.numero || '',
            departamento: d.departamento || '',
            region: d.region || '',
            comuna: d.comuna || '',
            pais: d.pais || 'Chile',
            notas: d.notas || '',
            _marcadaEliminar: false
        };
    });
}

function draftVisibles() {
    return direccionesDraft.filter(function (d) {
        return !d._marcadaEliminar;
    });
}

function sincronizarDraftDesdeDom() {
    const filas = document.querySelectorAll('#listaDireccionesClienteDraft .dir-fila-draft');
    filas.forEach(function (el) {
        const tid = el.getAttribute('data-temp-dir');
        const obj = direccionesDraft.find(function (d) {
            return String(d.tempId) === tid;
        });
        if (!obj || obj._marcadaEliminar) {
            return;
        }

        const q = function (sel) {
            const n = el.querySelector(sel);
            return n ? n.value : '';
        };

        obj.tipoDireccion = q('.dir-tipo') || 'CasaMatriz';
        obj.calle = q('.dir-calle');
        obj.numero = q('.dir-numero');
        obj.departamento = q('.dir-depto');
        obj.region = q('.dir-region');
        obj.comuna = q('.dir-comuna');
        obj.pais = q('.dir-pais') || 'Chile';
        obj.notas = q('.dir-notas');
    });
}

function renderDireccionesEnModal() {
    const cont = document.getElementById('listaDireccionesClienteDraft');
    if (!cont) return;

    const vis = draftVisibles();
    if (vis.length === 0) {
        cont.innerHTML =
            '<p class="text-muted small mb-0" id="msgVacioDireccionesCliente">Sin direcciones. Use &quot;Agregar dirección&quot; aquí abajo (complete primero RUT, tipo y razón social).</p>';
        return;
    }

    cont.innerHTML = vis
        .map(function (row, idx) {
            const marcarPrincipal = idx === 0;
            const tituloPrin = marcarPrincipal
                ? '<span class="badge bg-primary ms-2">Principal (1.ª al guardar)</span>'
                : '';
            return `<div class="dir-fila-draft border rounded p-2 mb-2 bg-white" data-temp-dir="${escapeAttrGeneric(row.tempId)}" data-id-direccion="${row.idDireccion}">
                <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-2">
                    <span class="small fw-semibold text-muted">Dirección ${idx + 1}${tituloPrin}</span>
                    <button type="button" class="btn btn-sm btn-outline-danger dir-btn-quitar" data-temp-dir="${escapeAttrGeneric(row.tempId)}">
                        <i class="mdi mdi-close"></i> Quitar
                    </button>
                </div>
                <div class="row g-2">
                    <div class="col-md-6 col-lg-4">
                        <label class="form-label small mb-0">Tipo</label>
                        <select class="form-select form-select-sm dir-tipo">${htmlOpcionesTipoDireccion(row.tipoDireccion)}</select>
                    </div>
                    <div class="col-md-6 col-lg-8">
                        <label class="form-label small mb-0">Región</label>
                        <select class="form-select form-select-sm dir-region">${htmlOpcionesRegion(row.region)}</select>
                    </div>
                    <div class="col-lg-6 col-md-6">
                        <label class="form-label small mb-0">Comuna</label>
                        <select class="form-select form-select-sm dir-comuna">${htmlOpcionesComuna(row.region, row.comuna)}</select>
                    </div>
                    <div class="col-lg-6 col-md-6">
                        <label class="form-label small mb-0">Calle</label>
                        <input type="text" class="form-control form-control-sm dir-calle" maxlength="180" value="${escapeAttrGeneric(row.calle)}" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label small mb-0">Número</label>
                        <input type="text" class="form-control form-control-sm dir-numero" maxlength="40" value="${escapeAttrGeneric(row.numero)}" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label small mb-0">Depto</label>
                        <input type="text" class="form-control form-control-sm dir-depto" maxlength="80" value="${escapeAttrGeneric(row.departamento)}" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label small mb-0">País</label>
                        <input type="text" class="form-control form-control-sm dir-pais" maxlength="80" value="${escapeAttrGeneric(row.pais || 'Chile')}" />
                    </div>
                    <div class="col-12">
                        <label class="form-label small mb-0">Notas dirección</label>
                        <textarea class="form-control form-control-sm dir-notas" rows="2" maxlength="4000">${escapeHtmlGeneric(row.notas)}</textarea>
                    </div>
                </div>
            </div>`;
        })
        .join('');
}

function mzCabeceraClienteListaParaDirecciones() {
    const rutNorm = mzNormalizarRutChileno(get('rutCliente'));
    const rz = (get('razonSocialCliente') || '').trim();
    const tipo = (get('tipoCliente') || '').trim();
    const rutTieneCuerpoYDv = /^(\d{1,8})-[\dK]$/i.test(rutNorm);
    return rutTieneCuerpoYDv && rz.length > 0 && tipo.length > 0;
}

/** Textos para el usuario si aún no se puede agregar direcciones (cabecera). */
function detalleMotivoBloqueCabeceraDirecciones() {
    const partes = [];
    const rutRaw = get('rutCliente');
    const rutNorm = mzNormalizarRutChileno(rutRaw);

    const tipoOk = !!(get('tipoCliente') || '').trim();
    if (!tipoOk) {
        partes.push('Seleccione el tipo de cliente.');
    }

    if (!rutNorm) {
        partes.push('Ingrese un RUT.');
    } else if (!/^(\d{1,8})-[\dK]$/i.test(rutNorm)) {
        partes.push('Revise el formato del RUT: debe incluir cuerpo y dígito verificador.');
    }

    if (!((get('razonSocialCliente') || '').trim().length > 0)) {
        partes.push('La razón social es obligatoria.');
    }

    return partes.filter(Boolean).join(' · ');
}

function actualizarBloqueDireccionesCliente() {
    const ok = mzCabeceraClienteListaParaDirecciones();
    const btn = document.getElementById('btnAgregarDireccionCliente');
    if (btn) {
        btn.disabled = !ok;
    }

    const bloque = document.getElementById('bloqueFormularioDireccionesCliente');
    if (bloque) {
        bloque.classList.toggle('opacity-50', !ok);
        bloque.title = ok ? '' : 'Complete tipo, razón social y un RUT con cuerpo y dígito verificador.';
    }

    const aviso = document.getElementById('avisoDireccionesRequisitoCabecera');
    if (aviso) {
        aviso.classList.toggle('d-none', ok);
        if (!ok) {
            aviso.textContent = detalleMotivoBloqueCabeceraDirecciones() || 'Complete los datos del cliente antes de agregar direcciones.';
        }
    }
}

function mzProgramarActualizarBloqueDireccionesCliente() {
    if (typeof requestAnimationFrame !== 'undefined') {
        requestAnimationFrame(function () {
            actualizarBloqueDireccionesCliente();
        });
    } else {
        setTimeout(actualizarBloqueDireccionesCliente, 0);
    }
}

function agregarFilaDireccionCliente() {
    if (!mzCabeceraClienteListaParaDirecciones()) {
        mostrarError(
            detalleMotivoBloqueCabeceraDirecciones() ||
                'Complete tipo, RUT con cuerpo y dígito verificador, y razón social antes de agregar direcciones.'
        );
        return;
    }

    asegurarCatalogoGeoChile(function () {
        direccionesDraft.push({
            tempId: nuevoTempIdDir(),
            idDireccion: 0,
            idCliente: parseInt(get('idCliente') || '0', 10),
            tipoDireccion: 'CasaMatriz',
            calle: '',
            numero: '',
            departamento: '',
            region: '',
            comuna: '',
            pais: 'Chile',
            notas: '',
            _marcadaEliminar: false
        });
        renderDireccionesEnModal();
    });
}

function quitarFilaDireccionCliente(tempId) {
    const row = direccionesDraft.find(function (d) {
        return String(d.tempId) === String(tempId);
    });
    if (!row) {
        return;
    }

    if (row.idDireccion > 0) {
        row._marcadaEliminar = true;
    } else {
        direccionesDraft = direccionesDraft.filter(function (d) {
            return String(d.tempId) !== String(tempId);
        });
    }
    renderDireccionesEnModal();
}

function mzNormalizarRutChileno(rut) {
    const limpio = (rut || '').toString().replace(/[^0-9kK]/g, '').toUpperCase();
    if (limpio.length < 2) {
        return '';
    }

    const cuerpo = limpio.slice(0, -1);
    const dv = limpio.slice(-1);
    return `${cuerpo}-${dv}`;
}

function mzFormatearRutChileno(rut) {
    const normalizado = mzNormalizarRutChileno(rut);
    const match = normalizado.match(/^(\d+)-([\dK])$/);
    if (!match) {
        return (rut || '').toString().trim();
    }

    const cuerpoConPuntos = match[1].replace(/\B(?=(\d{3})+(?!\d))/g, '.');
    return `${cuerpoConPuntos}-${match[2]}`;
}

function mzCalcularDvRut(cuerpo) {
    let suma = 0;
    let multiplicador = 2;

    for (let i = cuerpo.length - 1; i >= 0; i -= 1) {
        suma += parseInt(cuerpo.charAt(i), 10) * multiplicador;
        multiplicador = multiplicador === 7 ? 2 : multiplicador + 1;
    }

    const resultado = 11 - (suma % 11);
    if (resultado === 11) {
        return '0';
    }
    if (resultado === 10) {
        return 'K';
    }
    return resultado.toString();
}

function mzEsRutChilenoValido(rut) {
    const normalizado = mzNormalizarRutChileno(rut);
    const match = normalizado.match(/^(\d{1,8})-([\dK])$/);
    if (!match) {
        return false;
    }

    const cuerpo = match[1];
    const dv = match[2];
    return mzCalcularDvRut(cuerpo) === dv;
}

function formatoTipoClienteEtiqueta(tipo) {
    const map = {
        Empresa: 'Empresa',
        PersonaNatural: 'Persona natural',
        Estado: 'Estado',
        Otro: 'Otro'
    };
    return map[tipo] || tipo || '';
}

function listarClientes() {
    fetch(mzBuildUrl('Cliente/Listar'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({ Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (datos) {
            listaClientesCache = Array.isArray(datos) ? datos : [];
            pintarTablaClientes(listaClientesCache);
        })
        .catch(function () {
            const body = document.getElementById('tablaClientesBody');
            if (body) {
                body.innerHTML =
                    '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        });
}

function pintarTablaClientes(datos) {
    const body = document.getElementById('tablaClientesBody');
    const badge = document.getElementById('badgeConteoClientes');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin clientes registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (p) {
            const id = Number(p.idCliente || 0);
            return `<tr>
                <td>${escapeHtmlGeneric(p.rut || '')}</td>
                <td>${escapeHtmlGeneric(p.razonSocial || '')}</td>
                <td>${escapeHtmlGeneric(p.nombreFantasia || '')}</td>
                <td>${escapeHtmlGeneric(p.telefono || '')}</td>
                <td>${escapeHtmlGeneric(p.email || '')}</td>
                <td>${escapeHtmlGeneric(formatoTipoClienteEtiqueta(p.tipoCliente))}</td>
                <td class="text-end text-nowrap">
                    <button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="${id}">
                        Editar</button>
                    <button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="${id}">
                        Eliminar</button>
                </td>
            </tr>`;
        })
        .join('');
}

function prepararNuevoCliente() {
    set('idCliente', '0');
    set('rutCliente', '');
    set('tipoCliente', 'Empresa');
    set('razonSocialCliente', '');
    set('nombreFantasiaCliente', '');
    set('giroCliente', '');
    set('segmentoCliente', '');
    set('telefonoCliente', '');
    set('emailCliente', '');
    set('sitioWebCliente', '');
    set('contactoCliente', '');
    set('notasCliente', '');
    direccionesDraft = [];
    mzDirSeq = 0;

    renderDireccionesEnModal();
    actualizarBloqueDireccionesCliente();

    const t = document.getElementById('modalClienteLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-office-building me-2"></i>Nuevo cliente';
    }
}

function abrirNuevoCliente() {
    prepararNuevoCliente();
    modalCliente?.show();
}

function cargarClienteEnFormulario(data) {
    set('idCliente', String(data.idCliente || 0));
    set('rutCliente', data.rut || '');
    set('tipoCliente', data.tipoCliente || 'Empresa');
    set('razonSocialCliente', data.razonSocial || '');
    set('nombreFantasiaCliente', data.nombreFantasia || '');
    set('giroCliente', data.giro || '');
    set('segmentoCliente', data.segmentoComercial || '');
    set('telefonoCliente', data.telefono || '');
    set('emailCliente', data.email || '');
    set('sitioWebCliente', data.sitioWeb || '');
    set('contactoCliente', data.contacto || '');
    set('notasCliente', data.notas || '');

    direccionesDraft = direccionesApiADraft(data.direcciones || []);
    renderDireccionesEnModal();
    actualizarBloqueDireccionesCliente();

    const t = document.getElementById('modalClienteLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-office-building me-2"></i>Editar cliente';
    }
}

function editarCliente(id) {
    fetch(mzBuildUrl(`Cliente/Obtener?id=${encodeURIComponent(id)}`), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({ Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            if (!data || !data.idCliente) {
                mostrarError('No se encontro el cliente.');
                return;
            }
            cargarClienteEnFormulario(data);
            modalCliente?.show();
        })
        .catch(function () {
            mostrarError('No se pudo cargar el cliente.');
        });
}

function recargarClienteAbierto(idCliente) {
    fetch(mzBuildUrl(`Cliente/Obtener?id=${encodeURIComponent(idCliente)}`), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({ Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            if (data && data.idCliente) {
                cargarClienteEnFormulario(data);
            }
        })
        .catch(function () {
            /* silencioso */
        });
}

function ejecutarEliminacionesDireccionesSecuencial(idCliente, ids, indice, onTerminoOk, onErrorMsg) {
    if (indice >= ids.length) {
        onTerminoOk();
        return;
    }

    fetchPostJsonSinLoading(
        'Cliente/EliminarDireccion',
        { idDireccion: ids[indice], idCliente: idCliente },
        function (resp) {
            if (!resp || !resp.success) {
                onErrorMsg(resp?.message || 'No se pudo eliminar una dirección');
                return;
            }
            ejecutarEliminacionesDireccionesSecuencial(idCliente, ids, indice + 1, onTerminoOk, onErrorMsg);
        }
    );
}

function ejecutarGuardadoDireccionesSecuencial(idCliente, filas, indice, onTerminoOk, onErrorMsg) {
    if (indice >= filas.length) {
        onTerminoOk();
        return;
    }

    const row = filas[indice];
    const calleTrim = (row.calle || '').trim();

    const payload = {
        idDireccion: row.idDireccion || 0,
        idCliente: idCliente,
        tipoDireccion: row.tipoDireccion || 'CasaMatriz',
        calle: calleTrim.length ? calleTrim : null,
        numero: (row.numero || '').trim() || null,
        departamento: (row.departamento || '').trim() || null,
        region: (row.region || '').trim() || null,
        comuna: (row.comuna || '').trim() || null,
        pais: (row.pais || '').trim() || 'Chile',
        notas: (row.notas || '').trim() || null
    };

    fetchPostJsonSinLoading('Cliente/GuardarDireccion', payload, function (resp) {
        if (!resp || !resp.success) {
            onErrorMsg(resp?.message || 'No se pudo guardar una dirección');
            return;
        }
        ejecutarGuardadoDireccionesSecuencial(idCliente, filas, indice + 1, onTerminoOk, onErrorMsg);
    });
}

function guardarCliente() {
    const rutIngresado = get('rutCliente');
    const payload = {
        idCliente: parseInt(get('idCliente') || '0', 10),
        rut: mzNormalizarRutChileno(rutIngresado),
        razonSocial: get('razonSocialCliente'),
        nombreFantasia: get('nombreFantasiaCliente') || null,
        giro: get('giroCliente') || null,
        tipoCliente: get('tipoCliente') || 'Empresa',
        segmentoComercial: get('segmentoCliente') || null,
        telefono: get('telefonoCliente') || null,
        email: get('emailCliente') || null,
        sitioWeb: get('sitioWebCliente') || null,
        contacto: get('contactoCliente') || null,
        notas: get('notasCliente') || null
    };

    if (!payload.rut) {
        mostrarError('Debe ingresar el RUT');
        return;
    }
    if (!mzEsRutChilenoValido(payload.rut)) {
        mostrarError('RUT invalido. Verifique formato y digito verificador');
        return;
    }
    if (!(payload.razonSocial || '').trim()) {
        mostrarError('Debe ingresar la razon social');
        return;
    }

    const contactoTrim = (payload.contacto || '').trim();
    const contactoNorm = contactoTrim.replace(/[\s+\-()]/g, '');
    if (contactoTrim && /^\d+$/.test(contactoNorm)) {
        mostrarError('La persona de contacto debe ser un nombre, no solo numeros');
        return;
    }

    sincronizarDraftDesdeDom();
    const vis = draftVisibles();
    let iInvalida = -1;
    vis.forEach(function (d, idx) {
        const c = (d.calle || '').trim();
        if (!c.length) {
            if (iInvalida < 0) iInvalida = idx + 1;
        }
    });
    if (iInvalida >= 0) {
        mostrarError(
            `En la dirección ${iInvalida} indique la calle (puede eliminar filas vacías con Quitar).`
        );
        return;
    }

    const btn = document.getElementById('btnGuardarCliente');
    if (btn) {
        btn.disabled = true;
    }

    set('rutCliente', mzFormatearRutChileno(rutIngresado));

    const idsEliminar = direccionesDraft
        .filter(function (d) {
            return d._marcadaEliminar && d.idDireccion > 0;
        })
        .map(function (d) {
            return d.idDireccion;
        });

    fetchPostJsonSinLoading('Cliente/Guardar', payload, function (resp) {
        if (!resp || !resp.success) {
            if (btn) btn.disabled = false;
            if (resp) {
                mostrarError(resp.message || 'No se pudo guardar el cliente');
            }
            return;
        }

        const eraNuevo = payload.idCliente <= 0;
        const idCliente = eraNuevo && resp.id ? Number(resp.id) : payload.idCliente;
        set('idCliente', String(idCliente));

        ejecutarEliminacionesDireccionesSecuencial(
            idCliente,
            idsEliminar,
            0,
            function () {
                ejecutarGuardadoDireccionesSecuencial(idCliente, vis, 0, function terminoTodo() {
                    if (btn) btn.disabled = false;
                    mostrarExito('Cliente y direcciones guardados');
                    recargarClienteAbierto(idCliente);
                    listarClientes();
                }, function mensajeFalloDir(msg) {
                    if (btn) btn.disabled = false;
                    mostrarError(msg || 'Fallo el guardado de direcciones');
                    recargarClienteAbierto(idCliente);
                    listarClientes();
                });
            },
            function mensajeFalloDel(msgE) {
                if (btn) btn.disabled = false;
                mostrarError(msgE || 'Fallo la eliminación de una dirección');
                recargarClienteAbierto(idCliente);
                listarClientes();
            }
        );
    });
}

function eliminarCliente(id) {
    confirmar(
        'Esta seguro que desea deshabilitar este cliente en el sistema?',
        'Confirmar',
        function () {
            fetchPostJsonSinLoading('Cliente/Eliminar', { idCliente: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Cliente eliminado');
                    listarClientes();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el cliente', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarCliente() {
    const page = document.getElementById('clientePage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }
    page.dataset.initialized = 'true';

    modalCliente = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalCliente') : null;

    const modalClienteEl = document.getElementById('modalCliente');
    if (modalClienteEl) {
        modalClienteEl.addEventListener('show.bs.modal', function () {
            asegurarCatalogoGeoChile(function () {
                renderDireccionesEnModal();
            });
        });

        modalClienteEl.addEventListener('shown.bs.modal', function () {
            actualizarBloqueDireccionesCliente();
        });

        ['input', 'change', 'keyup', 'paste'].forEach(function (nombreEvt) {
            modalClienteEl.addEventListener(nombreEvt, function evCabeceraDireccionCliente(ev) {
                const tgt = ev.target;
                const idTarget = tgt && tgt.id ? String(tgt.id) : '';
                if (['rutCliente', 'razonSocialCliente', 'tipoCliente'].indexOf(idTarget) < 0) {
                    return;
                }
                mzProgramarActualizarBloqueDireccionesCliente();
            });
        });
    }

    document.getElementById('listaDireccionesClienteDraft')?.addEventListener('click', function (ev) {
        const bt = ev.target.closest('.dir-btn-quitar');
        if (!bt) return;
        ev.preventDefault();
        const td = bt.getAttribute('data-temp-dir');
        if (td) quitarFilaDireccionCliente(td);
    });

    document.getElementById('listaDireccionesClienteDraft')?.addEventListener('change', function (ev) {
        const sel = ev.target.closest('.dir-region');
        if (!sel) return;
        const fila = ev.target.closest('.dir-fila-draft');
        if (!fila) return;
        const r = sel.value || '';
        const comSel = fila.querySelector('.dir-comuna');
        if (!comSel) return;
        comSel.innerHTML = htmlOpcionesComuna(r, '');
    });

    document.getElementById('btnNuevoCliente')?.addEventListener('click', abrirNuevoCliente);

    document.getElementById('btnGuardarCliente')?.addEventListener('click', guardarCliente);

    document.getElementById('btnAgregarDireccionCliente')?.addEventListener('click', agregarFilaDireccionCliente);

    document.getElementById('rutCliente')?.addEventListener('blur', function () {
        set('rutCliente', mzFormatearRutChileno(get('rutCliente')));
        actualizarBloqueDireccionesCliente();
    });

    document.getElementById('razonSocialCliente')?.addEventListener('blur', function () {
        actualizarBloqueDireccionesCliente();
    });

    document.getElementById('tipoCliente')?.addEventListener('blur', function () {
        actualizarBloqueDireccionesCliente();
    });

    document.getElementById('tablaClientesBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;
        if (action === 'editar') {
            editarCliente(id);
        } else if (action === 'eliminar') {
            eliminarCliente(id);
        }
    });

    renderDireccionesEnModal();
    actualizarBloqueDireccionesCliente();

    listarClientes();
}
