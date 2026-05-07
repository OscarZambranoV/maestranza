'use strict';

var modalUsuario = null;
var deptosDisponibles = [];
var rolesDisponibles = [];
var deptosAsignados = [];
var rolesAsignados = [];

function normalizarUsuario(raw) {
    var r = raw || {};
    return {
        idUsuario: Number(r.idUsuario || r.IdUsuario || 0),
        tenantId: r.tenantId || r.TenantId || null,
        email: r.email || r.Email || '',
        nombreCompleto: r.nombreCompleto || r.NombreCompleto || '',
        rut: r.rut || r.Rut || '',
        cargo: r.cargo || r.Cargo || '',
        telefono: r.telefono || r.Telefono || '',
        celular: r.celular || r.Celular || '',
        esSuperAdmin: Number(r.esSuperAdmin || r.EsSuperAdmin || 0),
        estadoUsuario: r.estadoUsuario || r.EstadoUsuario || 'Activo',
        debeCambiarPassword: Number(r.debeCambiarPassword || r.DebeCambiarPassword || 0),
        ultimoAcceso: r.ultimoAcceso || r.UltimoAcceso || null,
        departamentosNombres: r.departamentosNombres || r.DepartamentosNombres || '',
        rolesNombres: r.rolesNombres || r.RolesNombres || ''
    };
}

function badgeEstado(estado) {
    var map = {
        Activo: 'bg-success',
        Invitado: 'bg-info',
        Bloqueado: 'bg-warning',
        Suspendido: 'bg-danger'
    };
    var cls = map[estado] || 'bg-secondary';
    return '<span class="badge ' + cls + '">' + escapeHtmlGeneric(estado) + '</span>';
}

function formatoFecha(f) {
    if (!f) return '<span class="text-muted">Nunca</span>';
    try {
        var d = new Date(f);
        if (isNaN(d.getTime())) return '<span class="text-muted">-</span>';
        var dia = String(d.getDate()).padStart(2, '0');
        var mes = String(d.getMonth() + 1).padStart(2, '0');
        var anio = d.getFullYear();
        var hr = String(d.getHours()).padStart(2, '0');
        var mn = String(d.getMinutes()).padStart(2, '0');
        return dia + '/' + mes + '/' + anio + ' ' + hr + ':' + mn;
    } catch (_) {
        return '<span class="text-muted">-</span>';
    }
}

function listarUsuarios() {
    fetchGetJsonSinLoading(
        'Usuario/Listar',
        function (datos) {
            var lista = Array.isArray(datos) ? datos.map(normalizarUsuario) : [];
            pintarTablaUsuarios(lista);
        },
        function () {
            var body = document.getElementById('tablaUsuariosBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="8" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaUsuarios(datos) {
    var body = document.getElementById('tablaUsuariosBody');
    var badge = document.getElementById('badgeConteoUsuarios');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="8" class="text-muted text-center py-3">Sin usuarios registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (u) {
            var deptoHtml = u.departamentosNombres ? escapeHtmlGeneric(u.departamentosNombres) : '<span class="text-muted">-</span>';
            if (deptoHtml.length > 40) deptoHtml = deptoHtml.substring(0, 37) + '...';
            var rolesHtml = u.rolesNombres ? escapeHtmlGeneric(u.rolesNombres) : '<span class="text-muted">-</span>';
            if (rolesHtml.length > 50) rolesHtml = rolesHtml.substring(0, 47) + '...';
            var claveHtml = u.debeCambiarPassword ? ' <i class="mdi mdi-key-variant text-warning" title="Debe cambiar clave"></i>' : '';

            return '<tr>' +
                '<td>' + escapeHtmlGeneric(u.nombreCompleto) + claveHtml + '</td>' +
                '<td><small>' + escapeHtmlGeneric(u.email) + '</small></td>' +
                '<td>' + (u.cargo ? escapeHtmlGeneric(u.cargo) : '<span class="text-muted">-</span>') + '</td>' +
                '<td>' + deptoHtml + '</td>' +
                '<td><small>' + rolesHtml + '</small></td>' +
                '<td>' + badgeEstado(u.estadoUsuario) + '</td>' +
                '<td><small>' + formatoFecha(u.ultimoAcceso) + '</small></td>' +
                '<td class="text-end text-nowrap">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="' + u.idUsuario + '">Editar</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-warning ms-1" data-action="reiniciar" data-id="' + u.idUsuario + '" title="Reiniciar clave">Clave</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + u.idUsuario + '">Eliminar</button>' +
                '</td>' +
            '</tr>';
        })
        .join('');
}

function prepararNuevoUsuario() {
    set('idUsuario', '0');
    set('nombreCompleto', '');
    set('emailUsuario', '');
    set('rutUsuario', '');
    set('cargoUsuario', '');
    set('telefonoUsuario', '');
    set('celularUsuario', '');
    set('passwordUsuario', '');
    document.getElementById('estadoUsuario').value = 'Activo';
    document.getElementById('campoPassword').style.display = '';

    deptosAsignados = [];
    rolesAsignados = [];
    pintarCheckDeptos();
    pintarCheckRoles();

    var t = document.getElementById('modalUsuarioLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-account-plus me-2"></i>Nuevo usuario';
}

function abrirNuevoUsuario() {
    prepararNuevoUsuario();
    modalUsuario?.show();
}

function cargarUsuarioEnFormulario(data) {
    var d = normalizarUsuario(data);
    set('idUsuario', String(d.idUsuario));
    set('nombreCompleto', d.nombreCompleto);
    set('emailUsuario', d.email);
    set('rutUsuario', d.rut || '');
    set('cargoUsuario', d.cargo || '');
    set('telefonoUsuario', d.telefono || '');
    set('celularUsuario', d.celular || '');
    document.getElementById('estadoUsuario').value = d.estadoUsuario;
    set('passwordUsuario', '');
    document.getElementById('campoPassword').style.display = 'none';

    deptosAsignados = (data.departamentos || []).map(function (dep) {
        return {
            idDepartamento: dep.idDepartamento || dep.IdDepartamento || 0,
            nombre: dep.nombre || dep.Nombre || '',
            esPrincipal: dep.esPrincipal || dep.EsPrincipal || 0
        };
    });
    rolesAsignados = (data.roles || []).map(function (rol) {
        return {
            idRol: rol.idRol || rol.IdRol || 0,
            nombre: rol.nombre || rol.Nombre || ''
        };
    });

    pintarCheckDeptos();
    pintarCheckRoles();

    var t = document.getElementById('modalUsuarioLabel');
    if (t) t.innerHTML = '<i class="mdi mdi-account-edit me-2"></i>Editar usuario';
}

function editarUsuario(id) {
    fetchGetJsonSinLoading(
        'Usuario/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            cargarUsuarioEnFormulario(data);
            modalUsuario?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El usuario no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el usuario.');
        }
    );
}

function guardarUsuario() {
    var idUsuario = parseInt(get('idUsuario') || '0', 10);
    var email = (get('emailUsuario') || '').trim();
    var nombre = (get('nombreCompleto') || '').trim();

    if (!email) {
        mostrarError('Debe ingresar el email del usuario');
        return;
    }

    if (!nombre) {
        mostrarError('Debe ingresar el nombre completo del usuario');
        return;
    }

    var payload = {
        idUsuario: idUsuario,
        email: email,
        nombreCompleto: nombre,
        rut: (get('rutUsuario') || '').trim() || null,
        cargo: (get('cargoUsuario') || '').trim() || null,
        telefono: (get('telefonoUsuario') || '').trim() || null,
        celular: (get('celularUsuario') || '').trim() || null,
        password: (get('passwordUsuario') || '').trim() || null,
        estadoUsuario: document.getElementById('estadoUsuario').value,
        esSuperAdmin: 0,
        idiomaPreferido: 'es-CL',
        zonaHoraria: 'America/Santiago'
    };

    fetchPostJsonSinLoading('Usuario/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            var id = resp.id || idUsuario;
            guardarAsociaciones(id, function () {
                mostrarExito('Usuario guardado');
                modalUsuario?.hide();
                listarUsuarios();
            });
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el usuario');
        }
    });
}

function guardarAsociaciones(idUsuario, callback) {
    var deptos = leerDeptosSeleccionados();
    var roles = leerRolesSeleccionados();

    var deptosPayload = {
        idUsuario: idUsuario,
        departamentos: deptos
    };

    var rolesPayload = {
        idUsuario: idUsuario,
        roles: roles.map(function (id) { return { rolId: id }; })
    };

    fetchPostJsonSinLoading('Usuario/GuardarDepartamentos', deptosPayload, function () {
        fetchPostJsonSinLoading('Usuario/GuardarRoles', rolesPayload, function () {
            if (callback) callback();
        });
    });
}

function eliminarUsuario(id) {
    confirmar(
        'Se inhabilitara el usuario. Perdera sus asignaciones de departamento y rol.',
        'Eliminar usuario',
        function () {
            fetchPostJsonSinLoading('Usuario/Eliminar', { idUsuario: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Usuario eliminado');
                    listarUsuarios();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el usuario', 'No se puede eliminar');
                }
            });
        }
    );
}

function reiniciarPassword(id) {
    confirmar(
        'Se reiniciara la clave del usuario a su email. Debera cambiarla al ingresar.',
        'Reiniciar contrasena',
        function () {
            fetchPostJsonSinLoading('Usuario/ReiniciarPassword', { idUsuario: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Clave reiniciada al email del usuario');
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo reiniciar la clave');
                }
            });
        }
    );
}

function cargarDeptosDisponibles() {
    fetchGetJsonSinLoading(
        'Usuario/DepartamentosDisponibles',
        function (datos) {
            deptosDisponibles = Array.isArray(datos) ? datos : [];
            pintarCheckDeptos();
        },
        function () {
            deptosDisponibles = [];
            pintarCheckDeptos();
        }
    );
}

function cargarRolesDisponibles() {
    fetchGetJsonSinLoading(
        'Usuario/RolesDisponibles',
        function (datos) {
            rolesDisponibles = Array.isArray(datos) ? datos : [];
            pintarCheckRoles();
        },
        function () {
            rolesDisponibles = [];
            pintarCheckRoles();
        }
    );
}

function pintarCheckDeptos() {
    var cont = document.getElementById('contenedorDeptos');
    if (!cont) return;

    if (deptosDisponibles.length === 0) {
        cont.innerHTML = '<p class="text-muted small">No hay departamentos disponibles.</p>';
        return;
    }

    var html = '<div class="row g-2">';
    deptosDisponibles.forEach(function (d) {
        var idDep = d.idDepartamento || d.IdDepartamento || 0;
        var nombre = d.nombre || d.Nombre || '';
        var asignado = deptosAsignados.some(function (a) { return a.idDepartamento === idDep; });
        var principal = deptosAsignados.find(function (a) { return a.idDepartamento === idDep && a.esPrincipal === 1; });

        html += '<div class="col-md-6">';
        html += '<div class="form-check">';
        html += '<input class="form-check-input depto-check" type="checkbox" value="' + idDep + '" id="dep_' + idDep + '" ' + (asignado ? 'checked' : '') + ' />';
        html += '<label class="form-check-label" for="dep_' + idDep + '">' + escapeHtmlGeneric(nombre) + '</label>';
        html += ' <input type="radio" name="deptoPrincipal" value="' + idDep + '" class="form-check-input ms-2 depto-principal" ' + (principal ? 'checked' : '') + ' title="Principal" />';
        html += '<small class="text-muted ms-1">Principal</small>';
        html += '</div></div>';
    });
    html += '</div>';
    cont.innerHTML = html;
}

function pintarCheckRoles() {
    var cont = document.getElementById('contenedorRoles');
    if (!cont) return;

    if (rolesDisponibles.length === 0) {
        cont.innerHTML = '<p class="text-muted small">No hay roles disponibles.</p>';
        return;
    }

    var html = '<div class="row g-2">';
    rolesDisponibles.forEach(function (r) {
        var idRol = r.idRol || r.IdRol || 0;
        var nombre = r.nombre || r.Nombre || '';
        var esAdmin = (r.esAdminTenant || r.EsAdminTenant || 0) === 1;
        var asignado = rolesAsignados.some(function (a) { return a.idRol === idRol; });

        html += '<div class="col-md-6">';
        html += '<div class="form-check">';
        html += '<input class="form-check-input rol-check" type="checkbox" value="' + idRol + '" id="rol_' + idRol + '" ' + (asignado ? 'checked' : '') + ' />';
        html += '<label class="form-check-label" for="rol_' + idRol + '">' + escapeHtmlGeneric(nombre);
        if (esAdmin) html += ' <span class="badge bg-warning text-dark ms-1">Admin</span>';
        html += '</label>';
        html += '</div></div>';
    });
    html += '</div>';
    cont.innerHTML = html;
}

function leerDeptosSeleccionados() {
    var items = [];
    var principalRadio = document.querySelector('input.depto-principal:checked');
    var principalId = principalRadio ? parseInt(principalRadio.value, 10) : 0;

    document.querySelectorAll('.depto-check:checked').forEach(function (chk) {
        var depId = parseInt(chk.value, 10);
        items.push({ departamentoId: depId, bEsPrincipal: depId === principalId ? 1 : 0 });
    });
    return items;
}

function leerRolesSeleccionados() {
    var items = [];
    document.querySelectorAll('.rol-check:checked').forEach(function (chk) {
        items.push({ rolId: parseInt(chk.value, 10) });
    });
    return items;
}

function inicializarUsuario() {
    var page = document.getElementById('usuarioPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalUsuario = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalUsuario') : null;

    document.getElementById('btnNuevoUsuario')?.addEventListener('click', abrirNuevoUsuario);
    document.getElementById('btnGuardarUsuario')?.addEventListener('click', guardarUsuario);
    document.getElementById('tablaUsuariosBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarUsuario(id);
        } else if (action === 'eliminar') {
            eliminarUsuario(id);
        } else if (action === 'reiniciar') {
            reiniciarPassword(id);
        }
    });

    cargarDeptosDisponibles();
    cargarRolesDisponibles();
    listarUsuarios();
}
