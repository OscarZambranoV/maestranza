'use strict';

const MZ_CSRF_COOKIE = 'XSRF-TOKEN';
const MZ_CSRF_HEADER = 'X-CSRF-TOKEN';

function mzBuildUrl(path) {
    const hdf = document.getElementById('hdfOculto');
    let raiz = hdf ? hdf.value : '';
    raiz = raiz.replace(/^\/+|\/+$/g, '');
    path = String(path || '').replace(/^\/+/, '');
    const base = `${window.location.protocol}//${window.location.host}`;
    return raiz ? `${base}/${raiz}/${path}` : `${base}/${path}`;
}

function mzHeadersCsrf(extra = {}) {
    const cookie = document.cookie
        .split(';')
        .map((row) => row.trim())
        .find((row) => row.startsWith(`${MZ_CSRF_COOKIE}=`));
    const token = cookie ? decodeURIComponent(cookie.substring(MZ_CSRF_COOKIE.length + 1)) : '';
    if (!token) return extra;
    return { ...extra, [MZ_CSRF_HEADER]: token };
}

function manejarRespuestaNoAutorizada(response) {
    if (!response) return false;
    if (response.status === 401 || response.status === 440) {
        window.location.href = mzBuildUrl('Auth/Login');
        return true;
    }
    return false;
}

function escapeHtmlProveedor(value) {
    const div = document.createElement('div');
    div.textContent = value ?? '';
    return div.innerHTML;
}

function mostrarError(mensaje, titulo = 'Error') {
    if (typeof Swal !== 'undefined') {
        Swal.fire({ icon: 'error', title: titulo, text: mensaje, confirmButtonColor: '#2c5282' });
    } else {
        alert(`${titulo}: ${mensaje}`);
    }
}

function mostrarExito(mensaje) {
    if (typeof Swal !== 'undefined') {
        Swal.fire({
            position: 'top-end',
            icon: 'success',
            title: mensaje || 'Listo',
            showConfirmButton: false,
            timer: 1800
        });
    }
}

function confirmar(mensaje, titulo, callback) {
    if (typeof Swal === 'undefined') {
        if (confirm(mensaje)) callback?.();
        return;
    }
    Swal.fire({
        title,
        text: mensaje,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#2c5282',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'Confirmar',
        cancelButtonText: 'Cancelar'
    }).then(function (r) {
        if (r.isConfirmed && callback) callback();
    });
}

async function fetchPostJson(url, datos, callback) {
    try {
        const response = await fetch(mzBuildUrl(url), {
            method: 'POST',
            credentials: 'same-origin',
            headers: mzHeadersCsrf({
                'Content-Type': 'application/json',
                Accept: 'application/json'
            }),
            body: JSON.stringify(datos)
        });
        if (manejarRespuestaNoAutorizada(response)) return;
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
                (data && (data.message || data.title)) ||
                bodyText ||
                `Error (${response.status})`;
            throw new Error(typeof msg === 'string' ? msg : 'Error del servidor');
        }

        if (callback) callback(data);
    } catch (e) {
        console.error(e);
        mostrarError(e?.message || 'Error al enviar datos');
        if (callback) callback({ success: false });
    }
}

function get(id) {
    const el = document.getElementById(id);
    return el ? el.value : '';
}

function set(id, v) {
    const el = document.getElementById(id);
    if (el) el.value = v ?? '';
}

let modalProveedor = null;
let listaProveedoresCache = [];

function normalizarRutChileno(rut) {
    const limpio = (rut || '').toString().replace(/[^0-9kK]/g, '').toUpperCase();
    if (limpio.length < 2) {
        return '';
    }

    const cuerpo = limpio.slice(0, -1);
    const dv = limpio.slice(-1);
    return `${cuerpo}-${dv}`;
}

function formatearRutChileno(rut) {
    const normalizado = normalizarRutChileno(rut);
    const match = normalizado.match(/^(\d+)-([\dK])$/);
    if (!match) {
        return (rut || '').toString().trim();
    }

    const cuerpoConPuntos = match[1].replace(/\B(?=(\d{3})+(?!\d))/g, '.');
    return `${cuerpoConPuntos}-${match[2]}`;
}

function calcularDigitoVerificadorRut(cuerpo) {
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

function esRutChilenoValido(rut) {
    const normalizado = normalizarRutChileno(rut);
    const match = normalizado.match(/^(\d{1,8})-([\dK])$/);
    if (!match) {
        return false;
    }

    const cuerpo = match[1];
    const dv = match[2];
    return calcularDigitoVerificadorRut(cuerpo) === dv;
}

function listarProveedores() {
    fetch(mzBuildUrl('Proveedor/Listar'), {
        credentials: 'same-origin',
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (datos) {
            listaProveedoresCache = Array.isArray(datos) ? datos : [];
            pintarTablaProveedores(listaProveedoresCache);
        })
        .catch(function () {
            const body = document.getElementById('tablaProveedoresBody');
            if (body) {
                body.innerHTML =
                    '<tr><td colspan="7" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        });
}

function pintarTablaProveedores(datos) {
    const body = document.getElementById('tablaProveedoresBody');
    const badge = document.getElementById('badgeConteoProveedores');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="7" class="text-muted text-center py-3">Sin proveedores registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (p) {
            const id = Number(p.idProveedor || 0);
            return `<tr>
                <td>${escapeHtmlProveedor(p.rut || '')}</td>
                <td>${escapeHtmlProveedor(p.razonSocial || '')}</td>
                <td>${escapeHtmlProveedor(p.nombreFantasia || '')}</td>
                <td>${escapeHtmlProveedor(p.telefono || '')}</td>
                <td>${escapeHtmlProveedor(p.email || '')}</td>
                <td>${escapeHtmlProveedor(p.tipoProveedor || '')}</td>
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

function prepararNuevoProveedor() {
    set('idProveedor', '0');
    set('rutProveedor', '');
    set('tipoProveedor', 'Materiales');
    set('razonSocialProveedor', '');
    set('nombreFantasiaProveedor', '');
    set('giroProveedor', '');
    set('telefonoProveedor', '');
    set('emailProveedor', '');
    set('sitioWebProveedor', '');
    set('dominioProveedor', '');
    set('direccionProveedor', '');
    set('contactoProveedor', '');
    set('notasProveedor', '');

    const t = document.getElementById('modalProveedorLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-truck me-2"></i>Nuevo proveedor';
    }
}

function abrirNuevoProveedor() {
    prepararNuevoProveedor();
    modalProveedor?.show();
}

function cargarProveedorEnFormulario(data) {
    set('idProveedor', String(data.idProveedor || 0));
    set('rutProveedor', data.rut || '');
    set('tipoProveedor', data.tipoProveedor || 'Materiales');
    set('razonSocialProveedor', data.razonSocial || '');
    set('nombreFantasiaProveedor', data.nombreFantasia || '');
    set('giroProveedor', data.giro || '');
    set('telefonoProveedor', data.telefono || '');
    set('emailProveedor', data.email || '');
    set('sitioWebProveedor', data.sitioWeb || '');
    set('dominioProveedor', data.dominio || '');
    set('direccionProveedor', data.direccion || '');
    set('contactoProveedor', data.contacto || '');
    set('notasProveedor', data.notas || '');

    const t = document.getElementById('modalProveedorLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-truck me-2"></i>Editar proveedor';
    }
}

function editarProveedor(id) {
    fetch(mzBuildUrl(`Proveedor/Obtener?id=${encodeURIComponent(id)}`), {
        credentials: 'same-origin',
        headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) return null;
            return r.json();
        })
        .then(function (data) {
            if (!data || !data.idProveedor) {
                mostrarError('No se encontro el proveedor.');
                return;
            }
            cargarProveedorEnFormulario(data);
            modalProveedor?.show();
        })
        .catch(function () {
            mostrarError('No se pudo cargar el proveedor.');
        });
}

function guardarProveedor() {
    const rutIngresado = get('rutProveedor');
    const payload = {
        idProveedor: parseInt(get('idProveedor') || '0', 10),
        rut: normalizarRutChileno(rutIngresado),
        razonSocial: get('razonSocialProveedor'),
        nombreFantasia: get('nombreFantasiaProveedor') || null,
        giro: get('giroProveedor') || null,
        tipoProveedor: get('tipoProveedor') || 'Materiales',
        telefono: get('telefonoProveedor') || null,
        email: get('emailProveedor') || null,
        sitioWeb: get('sitioWebProveedor') || null,
        dominio: get('dominioProveedor') || null,
        direccion: get('direccionProveedor') || null,
        contacto: get('contactoProveedor') || null,
        notas: get('notasProveedor') || null
    };

    if (!payload.rut) {
        mostrarError('Debe ingresar el RUT');
        return;
    }
    if (!esRutChilenoValido(payload.rut)) {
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

    const btn = document.getElementById('btnGuardarProveedor');
    if (btn) {
        btn.disabled = true;
    }

    set('rutProveedor', formatearRutChileno(rutIngresado));

    fetchPostJson('Proveedor/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Proveedor guardado');
            modalProveedor?.hide();
            listarProveedores();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el proveedor');
        }
        if (btn) {
            btn.disabled = false;
        }
    });

}

function eliminarProveedor(id) {
    confirmar(
        'Esta seguro que desea deshabilitar este proveedor en el sistema?',
        'Confirmar',
        function () {
            fetchPostJson('Proveedor/Eliminar', { idProveedor: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Proveedor eliminado');
                    listarProveedores();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el proveedor', 'No se puede eliminar');
                }
            });
        }
    );
}

function inicializarProveedor() {
    const page = document.getElementById('proveedorPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }
    page.dataset.initialized = 'true';

    modalProveedor = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalProveedor') : null;

    document.getElementById('btnNuevoProveedor')?.addEventListener('click', abrirNuevoProveedor);

    document.getElementById('btnGuardarProveedor')?.addEventListener('click', guardarProveedor);

    document.getElementById('rutProveedor')?.addEventListener('blur', function () {
        set('rutProveedor', formatearRutChileno(get('rutProveedor')));
    });

    document.getElementById('tablaProveedoresBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;
        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;
        if (action === 'editar') {
            editarProveedor(id);
        } else if (action === 'eliminar') {
            eliminarProveedor(id);
        }
    });

    listarProveedores();
}
