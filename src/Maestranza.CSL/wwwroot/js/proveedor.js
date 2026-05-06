'use strict';

let modalProveedor = null;
let listaProveedoresCache = [];
let listaGirosProveedorCache = [];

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
    fetchGetJsonSinLoading(
        'Proveedor/Listar',
        function (datos) {
            listaProveedoresCache = Array.isArray(datos) ? datos : [];
            pintarTablaProveedores(listaProveedoresCache);
        },
        function () {
            const body = document.getElementById('tablaProveedoresBody');
            if (body) {
                body.innerHTML =
                    '<tr><td colspan="8" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function cargarGirosProveedor(callback) {
    fetchGetJsonSinLoading(
        'Giro/Listar',
        function (datos) {
            listaGirosProveedorCache = Array.isArray(datos) ? datos : [];
            pintarSelectGirosProveedor();
            if (typeof callback === 'function') callback();
        },
        function () {
            listaGirosProveedorCache = [];
            pintarSelectGirosProveedor();
        }
    );
}

function pintarSelectGirosProveedor(valorSeleccionado) {
    const sel = document.getElementById('giroProveedor');
    if (!sel) return;

    const actual = valorSeleccionado !== undefined ? String(valorSeleccionado || '') : sel.value;
    const opciones = ['<option value="">-- Seleccione giro --</option>'];
    listaGirosProveedorCache.forEach(function (g) {
        const id = Number(g.idGiro || g.IdGiro || 0);
        const nombre = g.nombre || g.Nombre || '';
        if (id > 0 && nombre) {
            opciones.push(`<option value="${id}">${escapeHtmlGeneric(nombre)}</option>`);
        }
    });

    sel.innerHTML = opciones.join('');
    sel.value = actual;
}

function pintarTablaProveedores(datos) {
    const body = document.getElementById('tablaProveedoresBody');
    const badge = document.getElementById('badgeConteoProveedores');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="8" class="text-muted text-center py-3">Sin proveedores registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (p) {
            const id = Number(p.idProveedor || 0);
            return `<tr>
                <td>${escapeHtmlGeneric(p.rut || '')}</td>
                <td>${escapeHtmlGeneric(p.razonSocial || '')}</td>
                <td>${escapeHtmlGeneric(p.nombreFantasia || '')}</td>
                <td>${escapeHtmlGeneric(p.giro || '')}</td>
                <td>${escapeHtmlGeneric(p.telefono || '')}</td>
                <td>${escapeHtmlGeneric(p.email || '')}</td>
                <td>${escapeHtmlGeneric(p.tipoProveedor || '')}</td>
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
    pintarSelectGirosProveedor('');
    set('telefonoProveedor', '');
    set('emailProveedor', '');
    set('sitioWebProveedor', '');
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
    pintarSelectGirosProveedor(data.giroId || '');
    set('telefonoProveedor', data.telefono || '');
    set('emailProveedor', data.email || '');
    set('sitioWebProveedor', data.sitioWeb || '');
    set('direccionProveedor', data.direccion || '');
    set('contactoProveedor', data.contacto || '');
    set('notasProveedor', data.notas || '');

    const t = document.getElementById('modalProveedorLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-truck me-2"></i>Editar proveedor';
    }
}

function editarProveedor(id) {
    fetchGetJsonSinLoading(
        `Proveedor/Obtener?id=${encodeURIComponent(id)}`,
        function (data) {
            if (!data || !data.idProveedor) {
                mostrarError('No se encontro el proveedor.');
                return;
            }
            cargarProveedorEnFormulario(data);
            modalProveedor?.show();
        },
        function () {
            mostrarError('No se pudo cargar el proveedor.');
        }
    );
}

function guardarProveedor() {
    const rutIngresado = get('rutProveedor');
    const payload = {
        idProveedor: parseInt(get('idProveedor') || '0', 10),
        rut: normalizarRutChileno(rutIngresado),
        razonSocial: get('razonSocialProveedor'),
        nombreFantasia: get('nombreFantasiaProveedor') || null,
        giroId: parseInt(get('giroProveedor') || '0', 10) || null,
        tipoProveedor: get('tipoProveedor') || 'Materiales',
        telefono: get('telefonoProveedor') || null,
        email: get('emailProveedor') || null,
        sitioWeb: get('sitioWebProveedor') || null,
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

    if (!payload.giroId) {
        mostrarError('Debe seleccionar el giro');
        return;
    }

    if (!(payload.telefono || '').trim()) {
        mostrarError('Debe ingresar el telefono');
        return;
    }

    if (!(payload.email || '').trim()) {
        mostrarError('Debe ingresar el email');
        return;
    }

    if (!(payload.direccion || '').trim()) {
        mostrarError('Debe ingresar la direccion');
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

    fetchPostJsonSinLoading('Proveedor/Guardar', payload, function (resp) {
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
            fetchPostJsonSinLoading('Proveedor/Eliminar', { idProveedor: id }, function (resp) {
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

    cargarGirosProveedor();
    listarProveedores();
}
