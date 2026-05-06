'use strict';

let filtroTenantPanel = 'TODOS';
let empresasPanelCache = [];
let adminsEmpresaCache = [];

function normalizarEmpresaPanel(raw) {
    const r = raw || {};
    return {
        idEmpresa: Number(r.idEmpresa ?? r.IdEmpresa ?? 0),
        codigo: r.codigo ?? r.Codigo ?? '',
        rut: r.rut ?? r.Rut ?? '',
        nombre: r.nombre ?? r.Nombre ?? '',
        telefono: r.telefono ?? r.Telefono ?? '',
        email: r.email ?? r.Email ?? '',
        logoUrl: r.logoUrl ?? r.LogoUrl ?? '',
        nombrePlan: r.nombrePlan ?? r.NombrePlan ?? '',
        estadoSuscripcion: r.estadoSuscripcion ?? r.EstadoSuscripcion ?? '',
        puedeOperar: Number(r.puedeOperar ?? r.PuedeOperar ?? 0),
        motivoBloqueo: r.motivoBloqueo ?? r.MotivoBloqueo ?? '',
        montoMensualSuscripcion: Number(r.montoMensualSuscripcion ?? r.MontoMensualSuscripcion ?? 0),
        limiteUsuarios: (function () {
            const v = r.limiteUsuarios ?? r.LimiteUsuarios;
            if (v === undefined || v === null || v === '') {
                return null;
            }
            const n = Number(v);
            return Number.isFinite(n) ? n : null;
        })(),
        usuariosHabilitadosTenant: Number(r.usuariosHabilitadosTenant ?? r.UsuariosHabilitadosTenant ?? 0),
        activo: Number(r.activo ?? r.Activo ?? 1)
    };
}

function normalizarAdminEmpresaPanel(raw) {
    const r = raw || {};
    return {
        idEmpresa: Number(r.idEmpresa ?? r.IdEmpresa ?? 0),
        nombreEmpresa: r.nombreEmpresa ?? r.NombreEmpresa ?? '',
        idUsuario: Number(r.idUsuario ?? r.IdUsuario ?? 0),
        rut: r.rut ?? r.Rut ?? '',
        nombre: r.nombre ?? r.Nombre ?? '',
        apellido: r.apellido ?? r.Apellido ?? '',
        email: r.email ?? r.Email ?? '',
        telefono: r.telefono ?? r.Telefono ?? ''
    };
}

function resolverUrlLogoPanel(url) {
    if (!url) {
        return '';
    }
    const s = String(url);
    if (/^https?:\/\//i.test(s)) {
        return s;
    }
    return construirUrl(s.replace(/^\/+/, ''));
}

function construirLogoMiniaturaPanel(logoUrl) {
    const resolved = resolverUrlLogoPanel(logoUrl || '');
    if (!resolved) {
        return '<span class="text-muted">-</span>';
    }
    return `<img src="${escapeAttrGeneric(resolved)}" alt="Logo empresa" style="width: 42px; height: 42px; object-fit: contain; border-radius: 8px; border: 1px solid #dce1e6; background: #fff; padding: 2px;" />`;
}

function normalizarEstadoSuscripcionPanel(s) {
    return String(s || '').trim().toUpperCase();
}

function construirBadgeSuscripcionPanel(emp) {
    const estado = normalizarEstadoSuscripcionPanel(emp.estadoSuscripcion);
    const plan = escapeHtmlGeneric(emp.nombrePlan || '');
    const detallePlan = plan ? `<small class="d-block text-muted">${plan}</small>` : '';
    if (estado === 'PAUSADA') {
        return `<span class="badge bg-info text-dark">Pausada</span>${detallePlan}`;
    }
    if (estado === 'SUSPENDIDA') {
        return `<span class="badge bg-warning text-dark">Suspendida</span>${detallePlan}`;
    }
    if (Number(emp.puedeOperar) === 1) {
        return `<span class="badge bg-success">Operativa</span>${detallePlan}`;
    }
    if (!estado) {
        return `<span class="badge bg-secondary">Sin plan</span>`;
    }
    return `<span class="badge bg-secondary">${escapeHtmlGeneric(estado)}</span>${detallePlan}`;
}

function textoContactoPanel(emp) {
    const partes = [];
    if (emp.email) {
        partes.push(`<span class="d-block">${escapeHtmlGeneric(emp.email)}</span>`);
    }
    if (emp.telefono) {
        partes.push(`<span class="small text-muted">${escapeHtmlGeneric(emp.telefono)}</span>`);
    }
    return partes.length ? partes.join('') : '<span class="text-muted">-</span>';
}

function textoUsoUsuarioPanel(emp) {
    const uso = emp.usuariosHabilitadosTenant;
    const lim = emp.limiteUsuarios;
    if (lim === null || lim === undefined) {
        return `${uso}`;
    }
    return `${uso} / ${lim}`;
}

function badgeCatalogoTenantPanel(activo) {
    if (Number(activo) === 1) {
        return '<span class="badge bg-primary">Activo</span>';
    }
    return '<span class="badge bg-secondary">Suspendido</span>';
}

function construirBotonesSuscripcionEmpresaPanel(emp) {
    const est = normalizarEstadoSuscripcionPanel(emp.estadoSuscripcion);
    if (Number(emp.activo) !== 1) {
        return '<span class="text-muted small">Catálogo inactivo</span>';
    }
    if (est === 'CANCELADA') {
        return '<span class="text-muted small">Cancelada — no usar desde UI estándar</span>';
    }
    const nombreEsc = escapeAttrGeneric(String(emp.nombre || '').slice(0, 200));
    const id = emp.idEmpresa;

    const btnActivar =
        `<button type="button" class="btn btn-sm btn-outline-success mb-1" data-empresa-accion-panel="estadoSuscripcion"` +
        ` data-id-empresa="${id}" data-nombre-empresa="${nombreEsc}" data-estado-target="Activa"` +
        ` title="Reanudar (Estado Activa)"><i class="mdi mdi-play"></i> Reanudar</button>`;

    if (est === 'ACTIVA' && Number(emp.puedeOperar) === 1) {
        return (
            `<div class="btn-group-vertical btn-group-sm align-items-start" role="group">` +
            `<button type="button" class="btn btn-sm btn-outline-warning mb-1" data-empresa-accion-panel="estadoSuscripcion"` +
            ` data-id-empresa="${id}" data-nombre-empresa="${nombreEsc}" data-estado-target="Pausada"` +
            ` title="Pausa voluntaria / periodo de gracia"><i class="mdi mdi-pause"></i> Pausar</button>` +
            `<button type="button" class="btn btn-sm btn-outline-danger" data-empresa-accion-panel="estadoSuscripcion"` +
            ` data-id-empresa="${id}" data-nombre-empresa="${nombreEsc}" data-estado-target="Suspendida"` +
            ` title="Incumplimiento de pago u otro incumplimiento"><i class="mdi mdi-cancel"></i> Suspender (pago)</button>` +
            `</div>`
        );
    }

    return `<div>${btnActivar}<div class="small text-muted mt-1">Suscripción sin acceso operativo o pausada: reactivar cuando corresponda.</div></div>`;
}

function empresaPanelTituloEstado(estadoCodigo) {
    const map = {
        Activa: 'Reanudar suscripción',
        Pausada: 'Pausar suscripción',
        Suspendida: 'Suspender suscripción por pago/incumplimiento'
    };
    return map[estadoCodigo] || 'Actualizar estado de suscripción';
}

function empresaPanelAbrirModalCambiarSuscripcion(btn) {
    const modalEl = document.getElementById('empresaPanelModalSuscripcion');
    if (!modalEl || typeof bootstrap === 'undefined') {
        mostrarError('Modal no disponible. Recarga la página.');
        return;
    }

    const estadoTarget = btn.getAttribute('data-estado-target') || '';
    const idEmpresa = Number(btn.getAttribute('data-id-empresa') || 0);
    const nombreEmpresa = btn.getAttribute('data-nombre-empresa') || '';
    if (!estadoTarget || idEmpresa < 1) {
        mostrarError('Datos de operación incompletos.');
        return;
    }

    modalEl.dataset.pendingEmpresaId = String(idEmpresa);
    modalEl.dataset.pendingEstado = estadoTarget;
    modalEl.dataset.pendingNombreEmpresa = nombreEmpresa;

    const titEstado = document.getElementById('empresaPanelSuscripcionTituloEstado');
    if (titEstado) titEstado.textContent = empresaPanelTituloEstado(estadoTarget);
    const sub = document.getElementById('empresaPanelSuscripcionSubtitulo');
    if (sub) sub.textContent = nombreEmpresa;
    const motivoEl = document.getElementById('empresaPanelSuscripcionMotivo');
    if (motivoEl) motivoEl.value = '';

    const requiereMotivo = estadoTarget !== 'Activa';
    const hint = document.getElementById('empresaPanelSuscripcionMotivoHint');
    if (hint) {
        hint.textContent = requiereMotivo
            ? 'Obligatorio para pausar o suspender (se guarda en MotivoPausa).'
            : 'Opcional al reactivar.';
    }

    const inst = bootstrap.Modal.getOrCreateInstance(modalEl);
    inst.show();
}

async function empresaPanelConfirmarEstadoSuscripcion() {
    const modalEl = document.getElementById('empresaPanelModalSuscripcion');
    if (!modalEl) return;

    const idEmpresa = Number(modalEl.dataset.pendingEmpresaId || 0);
    const estado = modalEl.dataset.pendingEstado || '';
    const nombreEmpresa = modalEl.dataset.pendingNombreEmpresa || '';
    const motivo = document.getElementById('empresaPanelSuscripcionMotivo')?.value?.trim() || '';

    if (idEmpresa < 1 || !estado) {
        mostrarError('Operación inválida.');
        return;
    }

    if (estado !== 'Activa' && motivo.length < 3) {
        mostrarError('Indica un motivo (mínimo 3 caracteres) para pausar o suspender.');
        return;
    }

    const btnEj = document.getElementById('empresaPanelSuscripcionEjecutar');
    if (btnEj) btnEj.disabled = true;

    try {
        const response = await fetch(mzBuildUrl('Empresa/CambiarEstadoSuscripcion'), {
            method: 'POST',
            credentials: 'same-origin',
            headers: obtenerHeadersConCsrf({
                'Content-Type': 'application/json',
                Accept: 'application/json'
            }),
            body: JSON.stringify({
                idEmpresa: idEmpresa,
                estado: estado,
                motivo: motivo.length > 0 ? motivo : null
            })
        });

        if (manejarRespuestaNoAutorizada(response)) {
            return;
        }

        let json = null;
        const ct = response.headers.get('content-type') || '';
        if (ct.includes('application/json')) {
            try {
                json = await response.json();
            } catch {
                json = null;
            }
        }

        if (!response.ok || (json && json.success === false)) {
            let msg =
                (json && typeof json.message === 'string' && json.message) ||
                (json && typeof json.title === 'string' && json.title) ||
                (json && typeof json.detail === 'string' && json.detail);
            mostrarError(msg || 'No se aplicó el cambio.');
            return;
        }

        mostrarExito(`Estado de suscripción actualizado para ${nombreEmpresa || String(idEmpresa)}.`);
        const inst = bootstrap.Modal?.getInstance?.(modalEl);
        inst?.hide();
        recargarVistaEmpresaPanel();
    } catch (_err) {
        mostrarError('Error de comunicación al actualizar suscripción.');
    } finally {
        if (btnEj) btnEj.disabled = false;
    }
}

function filtrarEmpresasPanelCache(arr) {
    const base = Array.isArray(arr) ? arr : [];
    if (filtroTenantPanel === 'ACTIVO') {
        return base.filter(function (e) {
            return Number(e.activo) === 1;
        });
    }
    if (filtroTenantPanel === 'SUSPENDIDO') {
        return base.filter(function (e) {
            return Number(e.activo) === 0;
        });
    }
    return base;
}

function pintarTablaEmpresasPanel(datosFiltrados) {
    const tbody = document.getElementById('tbodyEmpresasPanel');
    const badge = document.getElementById('badgeConteoEmpresasPanel');
    if (badge) {
        badge.textContent = datosFiltrados.length;
    }
    if (!tbody) {
        return;
    }

    if ($.fn.DataTable.isDataTable('#tablaEmpresasPanel')) {
        $('#tablaEmpresasPanel').DataTable().destroy();
    }

    tbody.innerHTML = datosFiltrados
        .map(function (emp) {
            const bloque =
                emp.motivoBloqueo && Number(emp.puedeOperar) !== 1
                    ? `<small class="text-danger d-block">${escapeHtmlGeneric(emp.motivoBloqueo)}</small>`
                    : '';
            return `
                <tr>
                    <td class="align-middle">${construirLogoMiniaturaPanel(emp.logoUrl)}</td>
                    <td>${escapeHtmlGeneric(emp.rut || '-')}</td>
                    <td><span class="fw-semibold">${escapeHtmlGeneric(emp.nombre)}</span>${bloque}</td>
                    <td><code class="small">${escapeHtmlGeneric(emp.codigo || '')}</code></td>
                    <td>${textoContactoPanel(emp)}</td>
                    <td>${construirBadgeSuscripcionPanel(emp)}</td>
                    <td class="text-end">${escapeHtmlGeneric(textoUsoUsuarioPanel(emp))}</td>
                    <td>${badgeCatalogoTenantPanel(emp.activo)}</td>
                    <td class="align-top">${construirBotonesSuscripcionEmpresaPanel(emp)}</td>
                </tr>`;
        })
        .join('');

    $('#tablaEmpresasPanel').DataTable(obtenerConfiguracionDataTables({
        order: [[2, 'asc']],
        columnDefs: [{ orderable: false, targets: [0, 8] }],
        pageLength: 25
    }));
}

function pintarTablaAdminsEmpresa(datos) {
    const tbody = document.getElementById('tbodyAdminsEmpresa');
    if (!tbody) {
        return;
    }

    if ($.fn.DataTable.isDataTable('#tablaAdminsEmpresa')) {
        $('#tablaAdminsEmpresa').DataTable().destroy();
    }

    const lista = Array.isArray(datos) ? datos : [];
    tbody.innerHTML = lista
        .map(function (raw) {
            const a = normalizarAdminEmpresaPanel(raw);
            const nombreComp = [a.nombre, a.apellido].filter(Boolean).join(' ').trim();
            return `
                <tr>
                    <td>${escapeHtmlGeneric(a.nombreEmpresa)}</td>
                    <td>${escapeHtmlGeneric(nombreComp || '-')}</td>
                    <td>${escapeHtmlGeneric(a.email)}</td>
                    <td>${escapeHtmlGeneric(a.telefono || '-')}</td>
                    <td>${escapeHtmlGeneric(a.rut || '-')}</td>
                </tr>`;
        })
        .join('');

    $('#tablaAdminsEmpresa').DataTable(obtenerConfiguracionDataTables({
        order: [[0, 'asc']],
        pageLength: 25
    }));
}

function recargarVistaEmpresaPanel() {
    fetch(mzBuildUrl('Empresa/Listar'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({
            Accept: 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) {
                return null;
            }
            return r.json();
        })
        .then(function (datos) {
            empresasPanelCache = Array.isArray(datos) ? datos.map(normalizarEmpresaPanel) : [];
            pintarTablaEmpresasPanel(filtrarEmpresasPanelCache(empresasPanelCache));
        })
        .catch(function () {
            mostrarError('No se pudo cargar el listado de empresas.');
            empresasPanelCache = [];
            pintarTablaEmpresasPanel([]);
        });

    fetch(mzBuildUrl('Empresa/ListarAdministradores'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({
            Accept: 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        })
    })
        .then(function (r) {
            if (manejarRespuestaNoAutorizada(r)) {
                return null;
            }
            return r.json();
        })
        .then(function (datos) {
            adminsEmpresaCache = Array.isArray(datos) ? datos : [];
            pintarTablaAdminsEmpresa(adminsEmpresaCache);
        })
        .catch(function () {
            pintarTablaAdminsEmpresa([]);
        });
}

function actualizarBotonesFiltroTenantPanel() {
    document.querySelectorAll('.empresa-filtro-tenant').forEach(function (btn) {
        const act = (btn.dataset.filtroTenant || 'TODOS') === filtroTenantPanel;
        btn.classList.toggle('btn-primary', act);
        btn.classList.toggle('btn-outline-secondary', !act);
    });
}

function inicializarEmpresaPanel() {
    const page = document.getElementById('empresaPanelPage');
    if (!page) {
        return;
    }

    document.getElementById('btnRefrescarEmpresaPanel')?.addEventListener('click', recargarVistaEmpresaPanel);

    page.addEventListener('click', function (ev) {
        const btn = ev.target.closest('[data-empresa-accion-panel="estadoSuscripcion"]');
        if (!btn) return;
        ev.preventDefault();
        empresaPanelAbrirModalCambiarSuscripcion(btn);
    });

    document.getElementById('empresaPanelSuscripcionEjecutar')?.addEventListener('click', function () {
        empresaPanelConfirmarEstadoSuscripcion();
    });

    document.querySelectorAll('.empresa-filtro-tenant').forEach(function (btn) {
        btn.addEventListener('click', function () {
            filtroTenantPanel = btn.dataset.filtroTenant || 'TODOS';
            actualizarBotonesFiltroTenantPanel();
            pintarTablaEmpresasPanel(filtrarEmpresasPanelCache(empresasPanelCache));
        });
    });

    actualizarBotonesFiltroTenantPanel();
    recargarVistaEmpresaPanel();
}
