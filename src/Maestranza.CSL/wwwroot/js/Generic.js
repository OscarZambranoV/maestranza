/**
 * ========================================
 * GENERIC.JS — Maestranza (port ColegioControl)
 * Fetch (construirUrl + CSRF), combos, DataTables, utilidades CRUD.
 * Las pantallas específicas solo mapean datos y llaman llenarCombo / fetch* / generarTabla.
 * ========================================
 */

var dataTableInstance = null;
var CSRF_COOKIE_NAME = 'XSRF-TOKEN';
var CSRF_HEADER_NAME = 'X-CSRF-TOKEN';
var comboAutocompleteRegistry = {};

function redirigirALoginPorSesion() {
    window.location.href = construirUrl('Auth/Login');
}

function manejarRespuestaNoAutorizada(response) {
    if (!response) {
        return false;
    }

    if (response.status === 401 || response.status === 440) {
        redirigirALoginPorSesion();
        return true;
    }

    return false;
}

function obtenerCookie(nombre) {
    const cookie = document.cookie
        .split(';')
        .map((row) => row.trim())
        .find((row) => row.startsWith(`${nombre}=`));

    if (!cookie) {
        return '';
    }

    return decodeURIComponent(cookie.substring(nombre.length + 1));
}

function obtenerHeadersConCsrf(headersBase = {}) {
    const token = obtenerCookie(CSRF_COOKIE_NAME);
    if (!token) {
        return headersBase;
    }

    return {
        ...headersBase,
        [CSRF_HEADER_NAME]: token
    };
}

function get(id) {
    const el = document.getElementById(id);
    return el ? el.value : '';
}

function getN(name) {
    const el = document.getElementsByName(name)[0];
    return el ? el.value : '';
}

function set(id, valor) {
    const el = document.getElementById(id);
    if (el) el.value = valor;
}

function setN(name, valor, idFormulario) {
    let el;
    if (idFormulario) {
        el = document.querySelector(`#${idFormulario} [name='${name}']`);
    } else {
        el = document.getElementsByName(name)[0];
    }
    if (el) el.value = valor;
}

function setHTML(id, html) {
    const el = document.getElementById(id);
    if (el) el.innerHTML = html;
}

function escapeHtmlGeneric(value) {
    const div = document.createElement('div');
    div.textContent = value ?? '';
    return div.innerHTML;
}

function escapeAttrGeneric(value) {
    return escapeHtmlGeneric(value).replace(/"/g, '&quot;').replace(/'/g, '&#39;');
}

function obtenerConfiguracionDataTables(opciones = {}) {
    const configDefecto = {
        language: {
            decimal: ',',
            thousands: '.',
            search: 'Buscar:',
            searchPlaceholder: 'Buscar en la tabla...',
            lengthMenu: 'Mostrar _MENU_ registros',
            info: 'Mostrando _START_ a _END_ de _TOTAL_ registros',
            infoEmpty: 'Mostrando 0 a 0 de 0 registros',
            infoFiltered: '(filtrado de _MAX_ registros totales)',
            loadingRecords: 'Cargando...',
            processing: 'Procesando...',
            zeroRecords: 'No se encontraron registros',
            emptyTable: 'No hay datos disponibles en la tabla',
            paginate: {
                first: 'Primero',
                previous: 'Anterior',
                next: 'Siguiente',
                last: 'Ultimo'
            },
            aria: {
                sortAscending: ': activar para ordenar ascendente',
                sortDescending: ': activar para ordenar descendente'
            }
        },
        pageLength: 10,
        lengthMenu: [[10, 25, 50, 100, -1], [10, 25, 50, 100, 'Todos']],
        dom: '<"row"<"col-sm-12 col-md-6"l><"col-sm-12 col-md-6"f>>rtip',
        order: [[0, 'asc']],
        columnDefs: [
            {
                targets: -1,
                orderable: false,
                searchable: false
            }
        ]
    };

    return { ...configDefecto, ...opciones };
}

function destruirDataTable() {
    if (dataTableInstance) {
        try {
            dataTableInstance.destroy();
            dataTableInstance = null;
        } catch (e) {
            console.warn('Error al destruir DataTable:', e);
        }
    }
}

async function fetchGetJson(url, callback) {
    try {
        mostrarLoading(true);
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Accept': 'application/json'
            })
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const contentType = response.headers.get('content-type') || '';
        if (!response.ok) {
            const mensaje = contentType.includes('application/json')
                ? (await response.json())?.message
                : await response.text();
            if (response.status === 401) {
                redirigirALoginPorSesion();
                return;
            }
            const detalle = mensaje || response.statusText || 'Respuesta no valida del servidor';
            throw new Error(`(${response.status}) ${detalle}`);
        }
        if (!contentType.includes('application/json')) {
            const texto = await response.text();
            throw new Error(texto || 'Respuesta no es JSON');
        }
        const data = await response.json();
        callback(data);
    } catch (error) {
        console.error('Error en fetchGetJson:', error);
        mostrarError(error?.message || 'Error al obtener datos del servidor');
    } finally {
        mostrarLoading(false);
    }
}

async function fetchGetJsonSinLoading(url, callback, onError) {
    try {
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Accept': 'application/json',
                'X-Requested-With': 'XMLHttpRequest'
            })
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        if (!response.ok) {
            if (response.status === 401) {
                redirigirALoginPorSesion();
                return;
            }
            const contentTypeError = response.headers.get('content-type') || '';
            const bodyTextError = await response.text();
            const error = new Error(extraerMensajeErrorRespuesta(bodyTextError, contentTypeError, response.status));
            error.status = response.status;
            throw error;
        }
        const contentType = response.headers.get('content-type') || '';
        if (!contentType.includes('application/json')) {
            const error = new Error('Respuesta no es JSON');
            error.status = response.status;
            throw error;
        }
        const data = await response.json();
        callback(data);
    } catch (error) {
        console.error('Error en fetchGetJsonSinLoading:', error);
        if (typeof onError === 'function') {
            onError(error);
        } else {
            mostrarError(error?.message || 'Error al obtener datos del servidor');
        }
    }
}

async function fetchGetText(url, callback) {
    try {
        mostrarLoading(true);
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, { credentials: 'same-origin' });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const data = await response.text();
        callback(data);
    } catch (error) {
        console.error('Error en fetchGetText:', error);
        mostrarError('Error al obtener datos del servidor');
    } finally {
        mostrarLoading(false);
    }
}

async function fetchPostText(url, formData, callback) {
    try {
        mostrarLoading(true);
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            method: 'POST',
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf(),
            body: formData
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const data = await response.text();
        if (!response.ok) {
            const detalle = data || response.statusText || 'Respuesta no valida del servidor';
            throw new Error(`(${response.status}) ${detalle}`);
        }
        callback(data);
    } catch (error) {
        console.error('Error en fetchPostText:', error);
        mostrarError(error?.message || 'Error al enviar datos al servidor');
    } finally {
        mostrarLoading(false);
    }
}

async function fetchPostFormJsonSinLoading(url, formData, callback, onError, onFinally) {
    try {
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            method: 'POST',
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Accept': 'application/json'
            }),
            body: formData
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const contentType = response.headers.get('content-type') || '';
        const bodyText = await response.text();
        let data = null;
        if (contentType.includes('application/json') && bodyText) {
            try {
                data = JSON.parse(bodyText);
            } catch {
                data = null;
            }
        }

        if (!response.ok) {
            const error = new Error(extraerMensajeErrorRespuesta(bodyText, contentType, response.status));
            error.status = response.status;
            throw error;
        }

        if (callback) callback(data || { success: false });
    } catch (e) {
        console.error('Error en fetchPostFormJsonSinLoading:', e);
        if (typeof onError === 'function') {
            onError(e);
        } else {
            mostrarError(e?.message || 'Error al enviar datos');
        }
        if (callback) callback({ success: false, message: e?.message || 'Error al enviar datos' });
    } finally {
        if (typeof onFinally === 'function') {
            onFinally();
        }
    }
}

async function fetchPostJson(url, datos, callback, onFinally) {
    try {
        mostrarLoading(true);
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            method: 'POST',
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Content-Type': 'application/json',
                'Accept': 'application/json'
            }),
            body: JSON.stringify(datos)
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const contentType = response.headers.get('content-type') || '';
        const bodyText = await response.text();
        if (!response.ok) {
            const mensaje = extraerMensajeErrorRespuesta(bodyText, contentType, response.status);
            throw new Error(mensaje);
        }
        if (!contentType.includes('application/json')) {
            throw new Error(bodyText || 'Respuesta no es JSON');
        }
        let data;
        try {
            data = JSON.parse(bodyText);
        } catch (e) {
            throw new Error(bodyText || 'Respuesta no es JSON valido');
        }
        if (callback) {
            callback(data);
        }
    } catch (error) {
        console.error('Error en fetchPostJson:', error);
        const msg = error?.message || '';
        const failureMessage = msg || 'Error al enviar datos al servidor';
        if (typeof callback === 'function') {
            callback({ success: false, message: failureMessage });
        } else {
            const esErrorRed = /failed to fetch|network error|networkrequestfailed/i.test(msg);
            mostrarError(failureMessage, esErrorRed ? 'Error' : 'No se puede completar la accion');
        }
    } finally {
        if (typeof onFinally === 'function') {
            onFinally();
        }
        mostrarLoading(false);
    }
}

async function fetchPostJsonSinLoading(url, datos, callback, onError, onFinally) {
    try {
        const urlCompleta = construirUrl(url);
        const response = await fetch(urlCompleta, {
            method: 'POST',
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Content-Type': 'application/json',
                'Accept': 'application/json'
            }),
            body: JSON.stringify(datos)
        });
        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }
        const contentType = response.headers.get('content-type') || '';
        const bodyText = await response.text();
        let data = null;
        if (contentType.includes('application/json') && bodyText) {
            try {
                data = JSON.parse(bodyText);
            } catch {
                data = null;
            }
        }

        if (!response.ok) {
            const msg =
                (data && (data.message || data.title || data.detail)) ||
                bodyText ||
                `Error (${response.status})`;
            throw new Error(typeof msg === 'string' ? msg : 'Error del servidor');
        }

        if (callback) callback(data);
    } catch (e) {
        console.error('Error en fetchPostJsonSinLoading:', e);
        if (typeof onError === 'function') {
            onError(e);
        } else {
            mostrarError(e?.message || 'Error al enviar datos');
        }
        if (callback) callback({ success: false });
    } finally {
        if (typeof onFinally === 'function') {
            onFinally();
        }
    }
}

function extraerMensajeErrorRespuesta(bodyText, contentType, status) {
    if (!bodyText) return `Error del servidor (${status})`;
    if (contentType.includes('application/json')) {
        try {
            const j = JSON.parse(bodyText);
            if (j.message || j.error || j.detail) {
                return (j.message || j.error || j.detail).toString().trim();
            }
            // BadRequest(ModelState) retorna { "Campo": ["error1", ...] }
            // o ProblemDetails con { "errors": { "Campo": ["error1", ...] } }
            var errores = extraerErroresModelState(j.errors || j);
            if (errores) return errores;
            return bodyText.length > 200 ? bodyText.substring(0, 200) + '...' : bodyText;
        } catch (e) {
            return bodyText.length > 200 ? bodyText.substring(0, 200) + '...' : bodyText;
        }
    }
    if (bodyText.startsWith('<')) {
        return `Error del servidor (${status}). Revise la consola para mas detalles.`;
    }
    return bodyText.length > 300 ? bodyText.substring(0, 300) + '...' : bodyText;
}

function extraerErroresModelState(obj) {
    if (!obj || typeof obj !== 'object' || Array.isArray(obj)) return null;
    var mensajes = [];
    for (var campo in obj) {
        if (!Object.prototype.hasOwnProperty.call(obj, campo)) continue;
        var val = obj[campo];
        if (Array.isArray(val)) {
            for (var i = 0; i < val.length; i++) {
                if (typeof val[i] === 'string' && val[i].trim()) {
                    mensajes.push(val[i].trim());
                }
            }
        }
    }
    return mensajes.length > 0 ? mensajes.join('. ') : null;
}

function construirUrl(url) {
    const hdf = document.getElementById('hdfOculto');
    let raiz = hdf ? hdf.value : '';

    raiz = raiz.replace(/^\/+|\/+$/g, '');
    url = url.replace(/^\/+/, '');

    const base = `${window.location.protocol}//${window.location.host}`;

    if (raiz) {
        return `${base}/${raiz}/${url}`;
    }
    return `${base}/${url}`;
}

function mzBuildUrl(path) {
    return construirUrl(path);
}

function mzHeadersCsrf(headersBase) {
    return obtenerHeadersConCsrf(headersBase || {});
}

function mostrarLoading(mostrar) {
    const loading = document.getElementById('divLoading');
    if (loading) {
        if (mostrar) {
            loading.classList.add('show');
            loading.style.display = 'flex';
        } else {
            loading.classList.remove('show');
            loading.style.display = 'none';
        }
    }
}

function recuperarGenerico(url, idFormulario, callback) {
    fetchGetJson(url, function (data) {
        const elementos = document.querySelectorAll(`#${idFormulario} [name]`);

        elementos.forEach(function (elemento) {
            const nombre = elemento.name;
            const valor = data[nombre];

            if (valor !== undefined && valor !== null) {
                if (elemento.tagName === 'INPUT' || elemento.tagName === 'TEXTAREA' || elemento.tagName === 'SELECT') {
                    elemento.value = valor;
                }
            }
        });

        if (callback) callback(data);
    });
}

function limpiarFormulario(idFormulario) {
    const formulario = document.getElementById(idFormulario);
    const elementos = formulario
        ? formulario.querySelectorAll('input, select, textarea')
        : document.querySelectorAll(`#${idFormulario} [name]`);

    elementos.forEach(function (elemento) {
        if (elemento.tagName === 'SELECT') {
            elemento.selectedIndex = 0;
        } else if (elemento.tagName === 'INPUT') {
            if (elemento.type === 'checkbox' || elemento.type === 'radio') {
                elemento.checked = false;
            } else {
                elemento.value = '';
            }
        } else if (elemento.tagName === 'TEXTAREA') {
            elemento.value = '';
        }
    });
}

function registrarResetModal(idModal, idFormulario, resetCallback) {
    const modalEl = document.getElementById(idModal);
    if (!modalEl) {
        return;
    }

    modalEl.addEventListener('hidden.bs.modal', function () {
        if (idFormulario) {
            limpiarFormulario(idFormulario);
        }
        if (resetCallback) {
            resetCallback();
        }
    });
}

function LimpiarDatos(idFormulario) {
    limpiarFormulario(idFormulario);
}

function validarRequerido(valor) {
    return valor !== null && valor !== undefined && valor.trim() !== '';
}

function validarEmail(email) {
    if (!email) return true;
    const regex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return regex.test(email);
}

function validarSoloNumeros(valor) {
    if (!valor) return true;
    return /^[0-9]+$/.test(valor);
}

function normalizarTelefono(valor) {
    if (!valor) return '';
    return valor.toString().trim().replace(/\s+/g, ' ');
}

function validarTelefono(telefono, maxLength = 20) {
    if (!telefono) return true;

    const valor = normalizarTelefono(telefono);
    if (!valor || valor.length > maxLength) {
        return false;
    }

    if (!/^\+?\s*\d[\d\s]*$/.test(valor)) {
        return false;
    }

    const cantidadDigitos = (valor.match(/\d/g) || []).length;
    return cantidadDigitos >= 8 && cantidadDigitos <= 15;
}

function mensajeTelefonoInvalido(etiqueta = 'telefono') {
    return `El ${etiqueta} es invalido. Use solo numeros, espacios y un '+' inicial opcional.`;
}

function sanitizarTelefono(valor) {
    if (!valor) return '';

    const sinCaracteresInvalidos = valor.toString().replace(/[^\d+\s]/g, '');
    const sinEspaciosIniciales = sinCaracteresInvalidos.replace(/^\s+/, '');
    const tieneMas = sinEspaciosIniciales.startsWith('+');
    const resto = sinEspaciosIniciales.replace(/\+/g, '');
    return `${tieneMas ? '+' : ''}${resto}`.replace(/\s+/g, ' ');
}

function configurarInputTelefono(idInput, maxLength = 20) {
    const input = document.getElementById(idInput);
    if (!input) {
        return;
    }

    input.setAttribute('inputmode', 'tel');
    input.setAttribute('autocomplete', 'tel');
    if (!input.getAttribute('placeholder')) {
        input.setAttribute('placeholder', '+56912345678');
    }
    if (!input.getAttribute('maxlength')) {
        input.setAttribute('maxlength', String(maxLength));
    }

    input.addEventListener('input', function () {
        const sanitizado = sanitizarTelefono(input.value);
        if (sanitizado !== input.value) {
            input.value = sanitizado;
        }
    });
}

function validarRut(rut) {
    if (!rut) return false;
    rut = rut.replace(/\./g, '').replace(/ /g, '').trim().toUpperCase();

    if (rut.length < 9) return false;
    if (!rut.includes('-')) return false;

    const partes = rut.split('-');
    if (partes.length !== 2) return false;
    if (!/^[0-9]+$/.test(partes[0])) return false;
    if (partes[1].length !== 1) return false;

    const dv = partes[1];
    return /^[0-9K]$/.test(dv);
}

function esErrorDeDesarrollo(mensaje) {
    if (!mensaje) return false;

    const palabrasClaveIgnorar = [
        'transport', 'negotiate', 'signalr', 'websocket', 'polling',
        'serversentevents', 'connection', 'hub', '_framework',
        'aspnetcore-browser-refresh', 'blazor',
        'no se pudo inicializar ningun transporte', 'could not initialize'
    ];

    const mensajeLower = mensaje.toLowerCase();
    return palabrasClaveIgnorar.some(palabra =>
        mensajeLower.includes(palabra.toLowerCase())
    );
}

function mostrarError(mensaje, titulo = 'Error') {
    if (esErrorDeDesarrollo(mensaje)) {
        console.warn('[DEV] Error de desarrollo ignorado:', mensaje);
        return;
    }

    if (typeof Swal === 'undefined') {
        console.error(`[${titulo}] ${mensaje}`);
        alert(`${titulo}: ${mensaje}`);
        return;
    }

    Swal.fire({
        icon: 'error',
        title: titulo,
        text: mensaje,
        confirmButtonColor: '#2c5282'
    });
}

function Error(mensaje, titulo) {
    mostrarError(mensaje, titulo);
}

/** Usar en callbacks de Eliminar: muestra el mensaje del servidor (por ej. "no se puede eliminar porque esta asociado a...") */
function mostrarErrorEliminacion(resp, mensajePorDefecto) {
    const texto = (resp && (resp.message || resp.error)) ? (resp.message || resp.error) : (mensajePorDefecto || 'No se pudo eliminar.');
    mostrarError(texto, 'No se puede eliminar');
}

function mostrarExito(mensaje = 'Operacion realizada correctamente') {
    Swal.fire({
        position: 'top-end',
        icon: 'success',
        title: mensaje,
        showConfirmButton: false,
        timer: 1500,
        toast: true
    });
}

function Correcto(mensaje) {
    mostrarExito(mensaje);
}

function Exito(mensaje) {
    mostrarExito(mensaje);
}

function confirmar(mensaje, titulo = 'Confirmar', callback) {
    Swal.fire({
        title: titulo,
        html: mensaje,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#2c5282',
        cancelButtonColor: '#e74c3c',
        confirmButtonText: 'Si, confirmar',
        cancelButtonText: 'Cancelar'
    }).then((result) => {
        if (result.isConfirmed && callback) {
            callback();
        }
    });
}

function Confirmacion(mensaje, titulo, callback) {
    confirmar(mensaje, titulo, callback);
}

function formatearMoneda(valor) {
    if (!valor && valor !== 0) return '<span class="text-muted">-</span>';

    const numero = parseFloat(valor);
    if (isNaN(numero)) return valor;

    return '$' + numero.toLocaleString('es-CL');
}

function formatearFecha(valor) {
    if (!valor) return '<span class="text-muted">-</span>';

    try {
        const fecha = new Date(valor);
        if (isNaN(fecha.getTime())) return valor;

        return fecha.toLocaleDateString('es-CL', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric'
        });
    } catch (e) {
        return valor;
    }
}

function pintar(objConfig, objBusqueda) {
    if (!objConfig.id) objConfig.id = 'divTabla';
    if (objConfig.editar === undefined) objConfig.editar = false;
    if (objConfig.eliminar === undefined) objConfig.eliminar = false;

    fetchGetJson(objConfig.url, function (datos) {
        generarTabla({
            datos: datos,
            cabeceras: objConfig.cabeceras,
            propiedades: objConfig.propiedades,
            propiedadId: objConfig.propiedadId,
            editar: objConfig.editar,
            eliminar: objConfig.eliminar,
            idContenedor: objConfig.id
        });
    });
}

function llenarCombo(datos, idSelect, propValor, propTexto, textoPrimerOpcion = '--Seleccione--', valorPrimerOpcion = '') {
    let html = `<option value="${escapeAttrGeneric(valorPrimerOpcion)}">${escapeHtmlGeneric(textoPrimerOpcion)}</option>`;

    if (datos && datos.length > 0) {
        datos.forEach(item => {
            html += `<option value="${escapeAttrGeneric(item[propValor])}">${escapeHtmlGeneric(item[propTexto])}</option>`;
        });
    }

    setHTML(idSelect, html);
}

function llenarComboDesdeUrl(url, idSelect, propValor, propTexto, textoPrimerOpcion = '--Seleccione--', callback) {
    fetchGetJson(url, function (datos) {
        llenarCombo(datos, idSelect, propValor, propTexto, textoPrimerOpcion);
        if (callback) callback(datos);
    });
}

/**
 * Tras `llenarCombo`, selecciona el primer value que coincide (sin distinguir mayúsculas).
 * Si ninguno coincide y `elegirPrimeraSiNoHay`, usa la primera opción con value definido.
 * @returns {string} value seleccionado
 */
function seleccionarComboPreferido(idSelect, valoresPreferidos, elegirPrimeraSiNoHay) {
    elegirPrimeraSiNoHay = elegirPrimeraSiNoHay !== false;
    const sel = document.getElementById(idSelect);
    if (!sel || sel.tagName !== 'SELECT') {
        return '';
    }

    const prefs = Array.isArray(valoresPreferidos)
        ? valoresPreferidos.filter((x) => x !== undefined && x !== null && String(x).trim() !== '')
        : [];

    let i; let j; let pref; let buscado; let opt; let valNorm;
    for (i = 0; i < prefs.length; i++) {
        pref = String(prefs[i]).trim();
        buscado = pref.toLowerCase();
        for (j = 0; j < sel.options.length; j++) {
            opt = sel.options[j];
            if (!opt.value) {
                continue;
            }
            valNorm = opt.value.trim().toLowerCase();
            if (valNorm === buscado) {
                sel.value = opt.value;
                return opt.value;
            }
        }
    }

    if (elegirPrimeraSiNoHay) {
        for (j = 0; j < sel.options.length; j++) {
            opt = sel.options[j];
            if (opt.value) {
                sel.value = opt.value;
                return opt.value;
            }
        }
    }

    return '';
}

function normalizarTextoComboAutocomplete(value) {
    return (value || '')
        .toString()
        .trim()
        .toLowerCase()
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '');
}

function _cerrarTodosLosDropdownsCombo(exceptKey) {
    Object.keys(comboAutocompleteRegistry).forEach(function (k) {
        if (k === exceptKey) return;
        const cfg = comboAutocompleteRegistry[k];
        if (cfg && cfg._dropdownEl) {
            cfg._dropdownEl.style.display = 'none';
        }
    });
}

function _renderDropdownCombo(key) {
    const cfg = comboAutocompleteRegistry[key];
    if (!cfg || !cfg._dropdownEl) return;

    const textInput = document.getElementById(cfg.inputId);
    const texto = (textInput ? textInput.value : '').trim();
    const clave = normalizarTextoComboAutocomplete(texto);

    const items = (cfg.data || []).filter(function (item) {
        if (!clave) return true;
        return normalizarTextoComboAutocomplete(item[cfg.textProp] || '').includes(clave);
    });

    if (items.length === 0) {
        cfg._dropdownEl.style.display = 'none';
        return;
    }

    cfg._dropdownEl.innerHTML = items.map(function (item) {
        const label = escapeHtmlGeneric(item[cfg.textProp] || '');
        const val = escapeAttrGeneric(String(item[cfg.valueProp] || ''));
        return `<div class="combo-autocomplete-item" data-value="${val}" data-text="${escapeAttrGeneric(item[cfg.textProp] || '')}">${label}</div>`;
    }).join('');

    // Posicionar debajo del input
    const rect = textInput.getBoundingClientRect();
    const scrollTop = window.pageYOffset || document.documentElement.scrollTop;
    const scrollLeft = window.pageXOffset || document.documentElement.scrollLeft;
    cfg._dropdownEl.style.top = (rect.bottom + scrollTop) + 'px';
    cfg._dropdownEl.style.left = (rect.left + scrollLeft) + 'px';
    cfg._dropdownEl.style.width = rect.width + 'px';
    cfg._dropdownEl.style.display = 'block';

    // Eventos de cada item
    cfg._dropdownEl.querySelectorAll('.combo-autocomplete-item').forEach(function (el) {
        el.addEventListener('mousedown', function (e) {
            e.preventDefault();
            const selectedText = el.getAttribute('data-text');
            const selectedVal = el.getAttribute('data-value');
            const hiddenInput = document.getElementById(cfg.hiddenInputId);
            const inp = document.getElementById(cfg.inputId);
            if (inp) inp.value = selectedText;
            if (hiddenInput) hiddenInput.value = selectedVal;
            cfg._dropdownEl.style.display = 'none';
        });
    });
}

function registrarComboAutocomplete(config) {
    const key = config?.key || config?.inputId;
    if (!key) {
        return null;
    }

    const hiddenInput = document.getElementById(config.hiddenInputId);
    const textInput = document.getElementById(config.inputId);
    const datalist = document.getElementById(config.datalistId);
    if (!hiddenInput || !textInput || !datalist) {
        return null;
    }

    // Desconectar el datalist nativo del navegador para evitar el doble dropdown
    textInput.removeAttribute('list');

    // Crear dropdown custom
    const dropdownEl = document.createElement('div');
    dropdownEl.className = 'combo-autocomplete-dropdown';
    dropdownEl.style.cssText = 'display:none;position:absolute;z-index:9999;background:#fff;border:1px solid #ced4da;border-radius:0.375rem;max-height:220px;overflow-y:auto;box-shadow:0 4px 12px rgba(0,0,0,.15);';
    document.body.appendChild(dropdownEl);

    comboAutocompleteRegistry[key] = {
        key,
        hiddenInputId: config.hiddenInputId,
        inputId: config.inputId,
        datalistId: config.datalistId,
        valueProp: config.valueProp || 'id',
        textProp: config.textProp || 'nombre',
        autoPickFirstMatchOnCommit: config.autoPickFirstMatchOnCommit === true,
        nextFocusId: config.nextFocusId || '',
        data: [],
        _dropdownEl: dropdownEl
    };

    textInput.addEventListener('focus', function () {
        _cerrarTodosLosDropdownsCombo(key);
        _renderDropdownCombo(key);
    });

    textInput.addEventListener('click', function () {
        _cerrarTodosLosDropdownsCombo(key);
        _renderDropdownCombo(key);
    });

    textInput.addEventListener('input', function () {
        resolverComboAutocomplete(key, false);
        _renderDropdownCombo(key);
    });
    textInput.addEventListener('change', function () {
        resolverComboAutocomplete(key, true);
    });
    textInput.addEventListener('blur', function () {
        setTimeout(function () {
            if (comboAutocompleteRegistry[key] && comboAutocompleteRegistry[key]._dropdownEl) {
                comboAutocompleteRegistry[key]._dropdownEl.style.display = 'none';
            }
            resolverComboAutocomplete(key, true);
        }, 150);
    });

    textInput.addEventListener('keydown', function (event) {
        if (event.key !== 'Enter') {
            return;
        }

        event.preventDefault();
        const selectedId = resolverComboAutocomplete(key, true);
        if (comboAutocompleteRegistry[key] && comboAutocompleteRegistry[key]._dropdownEl) {
            comboAutocompleteRegistry[key]._dropdownEl.style.display = 'none';
        }

        if (selectedId > 0 && comboAutocompleteRegistry[key]?.nextFocusId) {
            const nextInput = document.getElementById(comboAutocompleteRegistry[key].nextFocusId);
            if (nextInput && !nextInput.disabled) {
                nextInput.focus();
            }
        }
    });

    // Cerrar dropdown al hacer clic fuera
    document.addEventListener('click', function (e) {
        const cfg = comboAutocompleteRegistry[key];
        if (!cfg || !cfg._dropdownEl) return;
        const inp = document.getElementById(cfg.inputId);
        if (inp && (inp === e.target || cfg._dropdownEl.contains(e.target))) return;
        cfg._dropdownEl.style.display = 'none';
    }, true);

    return key;
}

function actualizarDatosComboAutocomplete(key, data) {
    const cfg = comboAutocompleteRegistry[key];
    if (!cfg) {
        return;
    }

    const datalist = document.getElementById(cfg.datalistId);
    if (!datalist) {
        return;
    }

    cfg.data = Array.isArray(data) ? data : [];
    datalist.innerHTML = cfg.data
        .map(item => `<option value="${escapeAttrGeneric(item[cfg.textProp] || '')}"></option>`)
        .join('');
}

function setComboAutocompleteById(key, selectedId) {
    const cfg = comboAutocompleteRegistry[key];
    if (!cfg) {
        return;
    }

    const hiddenInput = document.getElementById(cfg.hiddenInputId);
    const textInput = document.getElementById(cfg.inputId);
    if (!hiddenInput || !textInput) {
        return;
    }

    const id = Number(selectedId || 0);
    if (!id) {
        hiddenInput.value = '0';
        textInput.value = '';
        return;
    }

    const item = (cfg.data || []).find(x => Number(x[cfg.valueProp] || 0) === id);
    hiddenInput.value = String(id);
    textInput.value = item ? (item[cfg.textProp] || '') : '';
}

function resolverComboAutocomplete(key, commitUniqueMatch) {
    const cfg = comboAutocompleteRegistry[key];
    if (!cfg) {
        return 0;
    }

    const hiddenInput = document.getElementById(cfg.hiddenInputId);
    const textInput = document.getElementById(cfg.inputId);
    if (!hiddenInput || !textInput) {
        return 0;
    }

    const texto = textInput.value || '';
    const clave = normalizarTextoComboAutocomplete(texto);
    if (!clave) {
        hiddenInput.value = '0';
        return 0;
    }

    const exacto = (cfg.data || []).find(item => normalizarTextoComboAutocomplete(item[cfg.textProp]) === clave);
    if (exacto) {
        const idExacto = Number(exacto[cfg.valueProp] || 0);
        hiddenInput.value = String(idExacto);
        return idExacto;
    }

    const parciales = (cfg.data || []).filter(item =>
        normalizarTextoComboAutocomplete(item[cfg.textProp]).includes(clave)
    );

    if (commitUniqueMatch && parciales.length === 1) {
        const unico = parciales[0];
        const idUnico = Number(unico[cfg.valueProp] || 0);
        hiddenInput.value = String(idUnico);
        textInput.value = unico[cfg.textProp] || texto;
        return idUnico;
    }

    if (commitUniqueMatch && cfg.autoPickFirstMatchOnCommit && parciales.length > 0) {
        const primero = parciales[0];
        const idPrimero = Number(primero[cfg.valueProp] || 0);
        hiddenInput.value = String(idPrimero);
        textInput.value = primero[cfg.textProp] || texto;
        return idPrimero;
    }

    hiddenInput.value = '0';
    return 0;
}

function generarTabla(config) {
    const {
        datos,
        cabeceras,
        propiedades,
        propiedadId,
        ver = false,
        verSiempreHabilitado = false,
        textoBotonVer = '',
        iconoBotonVer = 'bi-eye',
        propiedadArchivoVer = 'rutaArchivo',
        descargar = false,
        propiedadArchivoDescargar = 'rutaArchivo',
        editar = false,
        eliminar = false,
        idContenedor,
        usarDataTable = true,
        opcionesDataTable = {}
    } = config;

    const contenedor = idContenedor ? document.getElementById(idContenedor) : null;
    const emptyStateOriginal = contenedor ? contenedor.querySelector('#emptyState') : null;
    const emptyStateHtml = emptyStateOriginal ? emptyStateOriginal.outerHTML : '';

    if (usarDataTable) {
        destruirDataTable();
    }

    if (!datos || datos.length === 0) {
        if (idContenedor) {
            setHTML(idContenedor, emptyStateHtml || '');
        }

        const emptyState = document.getElementById('emptyState');
        if (emptyState) {
            emptyState.style.display = 'block';
        }

        const contadorSinDatos = document.getElementById('contadorResultados');
        if (contadorSinDatos) {
            contadorSinDatos.textContent = '0 registros';
        }

        return '';
    }

    const idTabla = 'tabla_' + idContenedor.replace('div', '');

    let html = `<table id="${idTabla}" class="table table-hover table-striped w-100">`;

    html += '<thead><tr>';
    cabeceras.forEach(cab => {
        html += `<th>${escapeHtmlGeneric(cab)}</th>`;
    });
    if (ver || descargar || editar || eliminar) {
        html += '<th class="text-center">Acciones</th>';
    }
    html += '</tr></thead>';

    html += '<tbody>';
    datos.forEach((fila) => {
        const idNumerico = Number(fila[propiedadId]);
        const idSeguro = Number.isFinite(idNumerico) ? idNumerico : 0;
        html += '<tr>';

        propiedades.forEach(prop => {
            let valor = fila[prop];
            let valorHtml;

            if (valor === null || valor === undefined) {
                valorHtml = '<span class="text-muted">-</span>';
            } else if (prop.toLowerCase().includes('monto') || prop.toLowerCase().includes('precio')) {
                const valorMoneda = formatearMoneda(valor);
                valorHtml = valorMoneda === '<span class="text-muted">-</span>'
                    ? valorMoneda
                    : escapeHtmlGeneric(valorMoneda);
            } else if (prop.toLowerCase().includes('fecha')) {
                const valorFecha = formatearFecha(valor);
                valorHtml = valorFecha === '<span class="text-muted">-</span>'
                    ? valorFecha
                    : escapeHtmlGeneric(valorFecha);
            } else if (prop.toLowerCase().includes('correo') || prop.toLowerCase().includes('email')) {
                valorHtml = valor
                    ? `<a href="mailto:${escapeAttrGeneric(valor)}" class="text-decoration-none">${escapeHtmlGeneric(valor)}</a>`
                    : '<span class="text-muted">-</span>';
            } else if (prop.toLowerCase().includes('telefono') || prop.toLowerCase().includes('fono')) {
                valorHtml = valor
                    ? `<a href="tel:${escapeAttrGeneric(valor)}" class="text-decoration-none">${escapeHtmlGeneric(valor)}</a>`
                    : '<span class="text-muted">-</span>';
            } else {
                valorHtml = escapeHtmlGeneric(valor);
            }

            html += `<td>${valorHtml}</td>`;
        });

        if (ver || descargar || editar || eliminar) {
            html += '<td><div class="action-buttons">';

            if (ver) {
                let disabled = '';
                let titulo = textoBotonVer || 'Ver';
                
                if (!verSiempreHabilitado) {
                    const tieneArchivo = fila[propiedadArchivoVer] && fila[propiedadArchivoVer] !== '';
                    disabled = tieneArchivo ? '' : 'disabled';
                    titulo = tieneArchivo ? (textoBotonVer || 'Ver archivo') : 'Sin archivo';
                }
                
                html += `<button class="btn-action btn-view" onclick="Ver(${idSeguro})" title="${escapeAttrGeneric(titulo)}" ${disabled}>
                    <i class="bi ${iconoBotonVer}"></i>
                </button>`;
            }

            if (descargar) {
                const tieneArchivo = fila[propiedadArchivoDescargar] && fila[propiedadArchivoDescargar] !== '';
                const disabled = tieneArchivo ? '' : 'disabled';
                const titulo = tieneArchivo ? 'Descargar archivo' : 'Sin archivo';
                html += `<button class="btn-action btn-view" onclick="Descargar(${idSeguro})" title="${escapeAttrGeneric(titulo)}" ${disabled}>
                    <i class="bi bi-download"></i>
                </button>`;
            }

            if (editar) {
                html += `<button class="btn-action btn-edit" onclick="Editar(${idSeguro})" title="Editar">
                    <i class="bi bi-pencil"></i>
                </button>`;
            }

            if (eliminar) {
                html += `<button class="btn-action btn-delete" onclick="Eliminar(${idSeguro})" title="Eliminar">
                    <i class="bi bi-trash"></i>
                </button>`;
            }

            html += '</div></td>';
        }

        html += '</tr>';
    });
    html += '</tbody></table>';

    if (idContenedor) {
        const htmlFinal = emptyStateHtml ? `${emptyStateHtml}${html}` : html;
        setHTML(idContenedor, htmlFinal);
    }

    const emptyState = document.getElementById('emptyState');
    if (emptyState) {
        emptyState.style.display = 'none';
    }

    if (usarDataTable && typeof $.fn.DataTable !== 'undefined') {
        setTimeout(() => {
            try {
                const configDataTable = obtenerConfiguracionDataTables(opcionesDataTable);
                dataTableInstance = $(`#${idTabla}`).DataTable(configDataTable);
            } catch (e) {
                console.error('Error al inicializar DataTable:', e);
            }
        }, 100);
    }

    const contador = document.getElementById('contadorResultados');
    if (contador) {
        contador.textContent = `${datos.length} registro${datos.length !== 1 ? 's' : ''}`;
    }

    return html;
}
