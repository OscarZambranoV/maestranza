'use strict';

let modalRol = null;
let modalPermisosRol = null;
let rolesCache = [];
let tablaRolesDt = null;
let rolPermisosActual = null;

function normalizarRol(raw) {
    var r = raw || {};
    return {
        idRol: Number(r.idRol || r.IdRol || 0),
        codigo: r.codigo || r.Codigo || '',
        nombre: r.nombre || r.Nombre || '',
        descripcion: r.descripcion || r.Descripcion || '',
        esAdminTenant: Number(r.esAdminTenant || r.EsAdminTenant || 0),
        esRolSistema: Number(r.esRolSistema || r.EsRolSistema || 0),
        activo: Number(r.activo || r.Activo || 0),
        totalPermisos: Number(r.totalPermisos || r.TotalPermisos || 0),
        totalScopeOwn: Number(r.totalScopeOwn || r.TotalScopeOwn || 0),
        totalScopeDepartment: Number(r.totalScopeDepartment || r.TotalScopeDepartment || 0),
        totalScopeTenant: Number(r.totalScopeTenant || r.TotalScopeTenant || 0)
    };
}

function normalizarPermiso(raw) {
    var p = raw || {};
    return {
        idPermiso: Number(p.idPermiso || p.IdPermiso || 0),
        codigo: p.codigo || p.Codigo || '',
        recurso: p.recurso || p.Recurso || '',
        accion: p.accion || p.Accion || '',
        descripcion: p.descripcion || p.Descripcion || '',
        asignado: Number(p.asignado || p.Asignado || 0),
        scope: normalizarScope(p.scope || p.Scope || 'tenant')
    };
}

function normalizarScope(scope) {
    scope = (scope || '').toString().trim().toLowerCase();
    return ['own', 'department', 'tenant'].includes(scope) ? scope : 'tenant';
}

function etiquetaScope(scope) {
    scope = normalizarScope(scope);
    if (scope === 'own') return 'Propio';
    if (scope === 'department') return 'Departamento';
    return 'Empresa';
}

function destruirTablaRoles() {
    if (tablaRolesDt && window.jQuery && $.fn.DataTable && $.fn.DataTable.isDataTable('#tablaRoles')) {
        tablaRolesDt.destroy();
    }
    tablaRolesDt = null;
}

function listarRoles() {
    fetchGetJsonSinLoading(
        'Rol/Listar',
        function (datos) {
            rolesCache = Array.isArray(datos) ? datos.map(normalizarRol) : [];
            pintarTablaRoles(rolesCache);
        },
        function () {
            destruirTablaRoles();
            var body = document.getElementById('tablaRolesBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="6" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function obtenerBadgeTipoRol(rol) {
    if (rol.esRolSistema === 1) {
        return '<span class="badge bg-info text-dark">Sistema</span>';
    }
    if (rol.esAdminTenant === 1) {
        return '<span class="badge bg-primary">Administrador</span>';
    }
    return '<span class="badge bg-secondary">Operativo</span>';
}

function pintarTablaRoles(datos) {
    destruirTablaRoles();

    var body = document.getElementById('tablaRolesBody');
    var badge = document.getElementById('badgeConteoRoles');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Sin roles registrados</td></tr>';
        return;
    }

    body.innerHTML = datos.map(function (rol) {
        var id = rol.idRol;
        var codigoHtml = rol.codigo ? '<code>' + escapeHtmlGeneric(rol.codigo) + '</code>' : '<span class="text-muted">-</span>';
        var descripcionHtml = rol.descripcion ? escapeHtmlGeneric(rol.descripcion) : '<span class="text-muted">-</span>';
        var permisosHtml = '<span class="badge bg-light text-dark border">' + rol.totalPermisos + '</span>';
        var disabledSistema = rol.esRolSistema === 1 ? ' disabled' : '';
        var tituloEditar = rol.esRolSistema === 1 ? 'Rol de sistema' : 'Editar';
        var tituloEliminar = rol.esRolSistema === 1 || rol.esAdminTenant === 1 ? 'No eliminable' : 'Eliminar';
        var disabledEliminar = rol.esRolSistema === 1 || rol.esAdminTenant === 1 ? ' disabled' : '';

        return '<tr>' +
            '<td>' + codigoHtml + '</td>' +
            '<td>' + escapeHtmlGeneric(rol.nombre) + '</td>' +
            '<td><small>' + descripcionHtml + '</small></td>' +
            '<td>' + obtenerBadgeTipoRol(rol) + '</td>' +
            '<td class="text-center">' + permisosHtml + '</td>' +
            '<td class="text-end text-nowrap">' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-action="permisos" data-id="' + id + '" title="Permisos">' +
                    '<i class="mdi mdi-shield-check"></i>' +
                '</button>' +
                '<button type="button" class="btn btn-sm btn-outline-primary ms-1" data-action="editar" data-id="' + id + '" title="' + escapeAttrGeneric(tituloEditar) + '"' + disabledSistema + '>' +
                    '<i class="mdi mdi-pencil"></i>' +
                '</button>' +
                '<button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="' + id + '" title="' + escapeAttrGeneric(tituloEliminar) + '"' + disabledEliminar + '>' +
                    '<i class="mdi mdi-delete"></i>' +
                '</button>' +
            '</td>' +
        '</tr>';
    }).join('');

    if (window.jQuery && $.fn.DataTable) {
        tablaRolesDt = $('#tablaRoles').DataTable(obtenerConfiguracionDataTables({
            order: [[1, 'asc']],
            columnDefs: [
                { targets: 5, orderable: false, searchable: false },
                { targets: 4, className: 'text-center' }
            ]
        }));
    }
}

function prepararNuevoRol() {
    set('idRol', '0');
    set('codigoRol', '');
    set('nombreRol', '');
    set('descripcionRol', '');
    var chk = document.getElementById('esAdminTenantRol');
    if (chk) chk.checked = false;

    var title = document.getElementById('modalRolLabel');
    if (title) {
        title.innerHTML = '<i class="mdi mdi-shield-account me-2"></i>Nuevo rol';
    }
}

function abrirNuevoRol() {
    prepararNuevoRol();
    modalRol?.show();
}

function cargarRolEnFormulario(data) {
    var rol = normalizarRol(data);
    set('idRol', String(rol.idRol));
    set('codigoRol', rol.codigo);
    set('nombreRol', rol.nombre);
    set('descripcionRol', rol.descripcion || '');
    var chk = document.getElementById('esAdminTenantRol');
    if (chk) chk.checked = rol.esAdminTenant === 1;

    var title = document.getElementById('modalRolLabel');
    if (title) {
        title.innerHTML = '<i class="mdi mdi-shield-account me-2"></i>Editar rol';
    }
}

function editarRol(id) {
    fetchGetJsonSinLoading(
        'Rol/Obtener?id=' + encodeURIComponent(id),
        function (data) {
            if (!data) return;
            var rol = normalizarRol(data);
            if (rol.esRolSistema === 1) {
                mostrarError('No se puede editar directamente un rol de sistema.');
                return;
            }
            cargarRolEnFormulario(rol);
            modalRol?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El rol no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el rol.');
        }
    );
}

function guardarRol() {
    var idRol = parseInt(get('idRol') || '0', 10);
    var nombre = (get('nombreRol') || '').trim();

    if (!nombre) {
        mostrarError('Debe ingresar el nombre del rol.');
        return;
    }

    var btn = document.getElementById('btnGuardarRol');
    if (btn) {
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Guardando...';
    }

    var payload = {
        idRol: idRol,
        codigo: (get('codigoRol') || '').trim() || null,
        nombre: nombre,
        descripcion: (get('descripcionRol') || '').trim() || null,
        esAdminTenant: document.getElementById('esAdminTenantRol')?.checked ? 1 : 0,
        activo: 1
    };

    fetchPostJsonSinLoading(
        'Rol/Guardar',
        payload,
        function (resp) {
            if (resp && resp.success) {
                mostrarExito('Rol guardado');
                modalRol?.hide();
                listarRoles();
            } else if (resp) {
                mostrarError(resp.message || 'No se pudo guardar el rol.');
            }
        },
        null,
        function () {
            if (btn) {
                btn.disabled = false;
                btn.innerHTML = '<i class="mdi mdi-check"></i> Guardar';
            }
        }
    );
}

function eliminarRol(id) {
    var rol = rolesCache.find(function (x) { return x.idRol === id; });
    if (!rol) {
        mostrarError('No se encontro el rol.');
        return;
    }

    if (rol.esRolSistema === 1 || rol.esAdminTenant === 1) {
        mostrarError('No se puede eliminar este rol.');
        return;
    }

    confirmar(
        'Se inhabilitara el rol. No podras eliminarlo si tiene usuarios asignados.',
        'Eliminar rol',
        function () {
            fetchPostJsonSinLoading('Rol/Eliminar', { idRol: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Rol eliminado');
                    listarRoles();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el rol.', 'No se puede eliminar');
                }
            });
        }
    );
}

function abrirPermisosRol(id) {
    var rol = rolesCache.find(function (x) { return x.idRol === id; }) || null;
    rolPermisosActual = rol;
    set('permisoRolId', String(id));

    var title = document.getElementById('modalPermisosRolLabel');
    if (title) {
        var nombre = rol ? rol.nombre : 'Rol';
        title.innerHTML = '<i class="mdi mdi-shield-check me-2"></i>Permisos: ' + escapeHtmlGeneric(nombre);
    }

    var btnGuardar = document.getElementById('btnGuardarPermisosRol');
    if (btnGuardar) {
        btnGuardar.disabled = rol && rol.esRolSistema === 1;
        btnGuardar.title = rol && rol.esRolSistema === 1 ? 'Rol de sistema' : '';
    }

    var body = document.getElementById('tablaPermisosRolBody');
    if (body) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Cargando...</td></tr>';
    }

    fetchGetJsonSinLoading(
        'Rol/Permisos?idRol=' + encodeURIComponent(id),
        function (datos) {
            var permisos = Array.isArray(datos) ? datos.map(normalizarPermiso) : [];
            pintarPermisosRol(permisos);
            modalPermisosRol?.show();
        },
        function () {
            mostrarError('No se pudieron cargar los permisos del rol.');
        }
    );
}

function pintarPermisosRol(permisos) {
    var body = document.getElementById('tablaPermisosRolBody');
    var badge = document.getElementById('badgePermisosRol');
    if (badge) badge.textContent = String((permisos || []).length) + ' permisos';
    if (!body) return;

    if (!permisos || permisos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Sin permisos disponibles</td></tr>';
        return;
    }

    body.innerHTML = permisos.map(function (permiso) {
        var asignado = permiso.asignado === 1;
        var disabledScope = asignado ? '' : ' disabled';
        return '<tr data-id-permiso="' + permiso.idPermiso + '">' +
            '<td>' + escapeHtmlGeneric(permiso.recurso || '-') + '</td>' +
            '<td><code>' + escapeHtmlGeneric(permiso.codigo || '-') + '</code></td>' +
            '<td>' + escapeHtmlGeneric(permiso.accion || '-') + '</td>' +
            '<td><small>' + escapeHtmlGeneric(permiso.descripcion || '-') + '</small></td>' +
            '<td>' +
                '<select class="form-select form-select-sm permiso-scope"' + disabledScope + '>' +
                    '<option value="own"' + (permiso.scope === 'own' ? ' selected' : '') + '>' + etiquetaScope('own') + '</option>' +
                    '<option value="department"' + (permiso.scope === 'department' ? ' selected' : '') + '>' + etiquetaScope('department') + '</option>' +
                    '<option value="tenant"' + (permiso.scope === 'tenant' ? ' selected' : '') + '>' + etiquetaScope('tenant') + '</option>' +
                '</select>' +
            '</td>' +
            '<td class="text-center">' +
                '<input type="checkbox" class="form-check-input permiso-asignado"' + (asignado ? ' checked' : '') + ' />' +
            '</td>' +
        '</tr>';
    }).join('');
}

function actualizarScopesPermisos() {
    document.querySelectorAll('#tablaPermisosRolBody tr[data-id-permiso]').forEach(function (row) {
        var chk = row.querySelector('.permiso-asignado');
        var scope = row.querySelector('.permiso-scope');
        if (scope) {
            scope.disabled = !(chk && chk.checked);
        }
    });
}

function marcarPermisos(valor) {
    document.querySelectorAll('#tablaPermisosRolBody .permiso-asignado').forEach(function (chk) {
        chk.checked = valor;
    });
    actualizarScopesPermisos();
}

function guardarPermisosRol() {
    var idRol = parseInt(get('permisoRolId') || '0', 10);
    if (!idRol) {
        mostrarError('Rol invalido.');
        return;
    }

    if (rolPermisosActual && rolPermisosActual.esRolSistema === 1) {
        mostrarError('No se pueden modificar permisos de un rol de sistema.');
        return;
    }

    var permisos = Array.from(document.querySelectorAll('#tablaPermisosRolBody tr[data-id-permiso]')).map(function (row) {
        var idPermiso = parseInt(row.getAttribute('data-id-permiso') || '0', 10);
        var chk = row.querySelector('.permiso-asignado');
        var scope = row.querySelector('.permiso-scope');
        return {
            idPermiso: idPermiso,
            asignado: chk && chk.checked ? 1 : 0,
            scope: normalizarScope(scope ? scope.value : 'tenant')
        };
    });

    var btn = document.getElementById('btnGuardarPermisosRol');
    if (btn) {
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Guardando...';
    }

    fetchPostJsonSinLoading(
        'Rol/GuardarPermisos',
        { idRol: idRol, permisos: permisos },
        function (resp) {
            if (resp && resp.success) {
                mostrarExito('Permisos guardados');
                modalPermisosRol?.hide();
                listarRoles();
            } else if (resp) {
                mostrarError(resp.message || 'No se pudieron guardar los permisos.');
            }
        },
        null,
        function () {
            if (btn) {
                btn.disabled = false;
                btn.innerHTML = '<i class="mdi mdi-check"></i> Guardar permisos';
            }
        }
    );
}

function inicializarRol() {
    var page = document.getElementById('rolPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalRol = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalRol') : null;
    modalPermisosRol = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalPermisosRol') : null;

    document.getElementById('btnNuevoRol')?.addEventListener('click', abrirNuevoRol);
    document.getElementById('btnGuardarRol')?.addEventListener('click', guardarRol);
    document.getElementById('btnGuardarPermisosRol')?.addEventListener('click', guardarPermisosRol);
    document.getElementById('btnMarcarPermisos')?.addEventListener('click', function () { marcarPermisos(true); });
    document.getElementById('btnDesmarcarPermisos')?.addEventListener('click', function () { marcarPermisos(false); });

    document.getElementById('tablaRolesBody')?.addEventListener('click', function (ev) {
        var btn = ev.target.closest('button[data-action]');
        if (!btn || btn.disabled) return;

        var action = btn.getAttribute('data-action');
        var id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarRol(id);
        } else if (action === 'eliminar') {
            eliminarRol(id);
        } else if (action === 'permisos') {
            abrirPermisosRol(id);
        }
    });

    document.getElementById('tablaPermisosRolBody')?.addEventListener('change', function (ev) {
        if (ev.target && ev.target.classList.contains('permiso-asignado')) {
            actualizarScopesPermisos();
        }
    });

    listarRoles();
}
