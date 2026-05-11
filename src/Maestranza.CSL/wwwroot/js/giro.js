'use strict';

let modalGiro = null;
let listaGirosCache = [];

function normalizarGiro(raw) {
    const r = raw || {};
    return {
        idGiro: Number(r.idGiro || r.IdGiro || 0),
        nombre: r.nombre || r.Nombre || '',
        codigo: r.codigo || r.Codigo || '',
        descripcion: r.descripcion || r.Descripcion || '',
        orden: Number(r.orden ?? r.Orden ?? 0),
        esFavorito: Boolean(r.esFavorito ?? r.EsFavorito ?? false),
        ordenFavorito: Number(r.ordenFavorito ?? r.OrdenFavorito ?? 0)
    };
}

function listarGiros() {
    fetchGetJsonSinLoading(
        'Giro/Listar',
        function (datos) {
            listaGirosCache = Array.isArray(datos) ? datos.map(normalizarGiro) : [];
            pintarTablaGiros(listaGirosCache);
        },
        function () {
            const body = document.getElementById('tablaGirosBody');
            if (body) {
                body.innerHTML = '<tr><td colspan="6" class="text-danger text-center py-3">No se pudo cargar el listado</td></tr>';
            }
        }
    );
}

function pintarTablaGiros(datos) {
    const body = document.getElementById('tablaGirosBody');
    const badge = document.getElementById('badgeConteoGiros');
    if (badge) badge.textContent = String((datos || []).length);
    if (!body) return;

    if (!datos || datos.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-3">Sin giros registrados</td></tr>';
        return;
    }

    body.innerHTML = datos
        .map(function (g) {
            return `<tr>
                <td class="text-center">
                    <button type="button" class="btn btn-sm ${g.esFavorito ? 'btn-warning' : 'btn-outline-secondary'}"
                        data-action="favorito" data-id="${g.idGiro}" data-favorito="${g.esFavorito ? '1' : '0'}"
                        title="${g.esFavorito ? 'Quitar de favoritos' : 'Marcar como favorito'}">
                        <i class="mdi ${g.esFavorito ? 'mdi-star' : 'mdi-star-outline'}"></i>
                    </button>
                </td>
                <td>${escapeHtmlGeneric(g.nombre)}</td>
                <td>${escapeHtmlGeneric(g.codigo || '')}</td>
                <td>${escapeHtmlGeneric(g.descripcion || '')}</td>
                <td class="text-end">
                    ${g.esFavorito ? `<span class="badge bg-warning text-dark me-1">Fav. ${escapeHtmlGeneric(String(g.ordenFavorito || 0))}</span>` : ''}
                    ${escapeHtmlGeneric(String(g.orden || 0))}
                </td>
                <td class="text-end text-nowrap">
                    <button type="button" class="btn btn-sm btn-outline-primary" data-action="editar" data-id="${g.idGiro}">
                        Editar</button>
                    <button type="button" class="btn btn-sm btn-outline-danger ms-1" data-action="eliminar" data-id="${g.idGiro}">
                        Eliminar</button>
                </td>
            </tr>`;
        })
        .join('');
}

function prepararNuevoGiro() {
    set('idGiro', '0');
    set('nombreGiro', '');
    set('codigoGiro', '');
    set('descripcionGiro', '');
    set('ordenGiro', '0');
    set('ordenFavoritoGiro', '0');
    const chk = document.getElementById('esFavoritoGiro');
    if (chk) chk.checked = false;

    const t = document.getElementById('modalGiroLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-briefcase-search me-2"></i>Nuevo giro';
    }
}

function abrirNuevoGiro() {
    prepararNuevoGiro();
    modalGiro?.show();
}

function cargarGiroEnFormulario(data) {
    const g = normalizarGiro(data);
    set('idGiro', String(g.idGiro));
    set('nombreGiro', g.nombre);
    set('codigoGiro', g.codigo || '');
    set('descripcionGiro', g.descripcion || '');
    set('ordenGiro', String(g.orden || 0));
    set('ordenFavoritoGiro', String(g.ordenFavorito || 0));
    const chk = document.getElementById('esFavoritoGiro');
    if (chk) chk.checked = g.esFavorito;

    const t = document.getElementById('modalGiroLabel');
    if (t) {
        t.innerHTML = '<i class="mdi mdi-briefcase-search me-2"></i>Editar giro';
    }
}

function editarGiro(id) {
    fetchGetJsonSinLoading(
        `Giro/Obtener?id=${encodeURIComponent(id)}`,
        function (data) {
            if (!data) return;
            cargarGiroEnFormulario(data);
            modalGiro?.show();
        },
        function (error) {
            if (error?.status === 404) {
                mostrarError('El giro no existe o fue inhabilitado.');
                return;
            }
            mostrarError('No se pudo cargar el giro.');
        }
    );
}

function guardarGiro() {
    const nombre = (get('nombreGiro') || '').trim();
    if (!nombre) {
        mostrarError('Debe ingresar el nombre del giro');
        return;
    }

    const orden = Number(get('ordenGiro') || 0);
    if (!Number.isFinite(orden) || orden < 0) {
        mostrarError('El orden debe ser un numero mayor o igual a cero');
        return;
    }

    const esFavorito = document.getElementById('esFavoritoGiro')?.checked === true;
    const ordenFavorito = Number(get('ordenFavoritoGiro') || 0);
    if (!Number.isFinite(ordenFavorito) || ordenFavorito < 0) {
        mostrarError('El orden favorito debe ser un numero mayor o igual a cero');
        return;
    }

    const payload = {
        idGiro: parseInt(get('idGiro') || '0', 10),
        nombre,
        codigo: (get('codigoGiro') || '').trim() || null,
        descripcion: (get('descripcionGiro') || '').trim() || null,
        orden,
        esFavorito,
        ordenFavorito: esFavorito ? ordenFavorito : 0
    };

    fetchPostJsonSinLoading('Giro/Guardar', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito('Giro guardado');
            modalGiro?.hide();
            listarGiros();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo guardar el giro');
        }
    });
}

function eliminarGiro(id) {
    confirmar(
        'Se inhabilitara el giro. No podras eliminarlo si esta usado por proveedores.',
        'Eliminar giro',
        function () {
            fetchPostJsonSinLoading('Giro/Eliminar', { idGiro: id }, function (resp) {
                if (resp && resp.success) {
                    mostrarExito('Giro eliminado');
                    listarGiros();
                } else if (resp) {
                    mostrarError(resp.message || 'No se pudo eliminar el giro', 'No se puede eliminar');
                }
            });
        }
    );
}

function cambiarFavoritoGiro(id, esFavoritoActual) {
    const giro = listaGirosCache.find(function (x) { return x.idGiro === id; });
    const marcar = !esFavoritoActual;
    const payload = {
        idGiro: id,
        esFavorito: marcar,
        ordenFavorito: marcar ? Number(giro?.ordenFavorito || 0) : 0
    };

    fetchPostJsonSinLoading('Giro/CambiarFavorito', payload, function (resp) {
        if (resp && resp.success) {
            mostrarExito(marcar ? 'Giro marcado como favorito' : 'Giro quitado de favoritos');
            listarGiros();
        } else if (resp) {
            mostrarError(resp.message || 'No se pudo actualizar el favorito');
        }
    });
}

function inicializarGiro() {
    const page = document.getElementById('giroPage');
    if (!page || page.dataset.initialized === 'true') {
        return;
    }

    page.dataset.initialized = 'true';
    modalGiro = typeof bootstrap !== 'undefined' ? new bootstrap.Modal('#modalGiro') : null;

    document.getElementById('btnNuevoGiro')?.addEventListener('click', abrirNuevoGiro);
    document.getElementById('btnGuardarGiro')?.addEventListener('click', guardarGiro);
    document.getElementById('tablaGirosBody')?.addEventListener('click', function (ev) {
        const btn = ev.target.closest('button[data-action]');
        if (!btn) return;

        const action = btn.getAttribute('data-action');
        const id = parseInt(btn.getAttribute('data-id') || '0', 10);
        if (!id) return;

        if (action === 'editar') {
            editarGiro(id);
        } else if (action === 'eliminar') {
            eliminarGiro(id);
        } else if (action === 'favorito') {
            cambiarFavoritoGiro(id, btn.getAttribute('data-favorito') === '1');
        }
    });

    listarGiros();
}
