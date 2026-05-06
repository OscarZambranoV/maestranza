(() => {
  const btnCambiar = document.getElementById('btnCambiarEmpresa');
  const container = document.getElementById('empresaSwitcherContainer');
  const modalEl = document.getElementById('modalEmpresaSwitcher');
  const tbody = document.getElementById('empresaSwitcherBody');
  const btnCerrar = document.getElementById('btnCerrarModalEmpresa');
  const nombreActual = document.getElementById('empresaActualNombre');
  const idActual = document.getElementById('empresaActualId');

  if (!modalEl || !tbody) {
    return;
  }

  if (!idActual?.value) {
    return;
  }

  let empresasCache = [];

  const resolveLogoUrl = (url) => {
    if (!url) {
      return '';
    }
    if (/^https?:\/\//i.test(url)) {
      return url;
    }
    return construirUrl(String(url).replace(/^\/+/, ''));
  };

  const openModal = () => {
    if (typeof modalEl.showModal === 'function') {
      modalEl.showModal();
    }
  };

  const closeModal = () => {
    if (typeof modalEl.close === 'function') {
      modalEl.close();
    }
  };

  const cargarEmpresas = async () => {
    try {
      const response = await fetch(construirUrl('Auth/Empresas'), {
        credentials: 'same-origin',
        headers: obtenerHeadersConCsrf({
          Accept: 'application/json',
          'X-Requested-With': 'XMLHttpRequest',
        }),
      });
      if (manejarRespuestaNoAutorizada(response)) {
        return;
      }
      if (!response.ok) {
        return;
      }
      const data = await response.json();
      empresasCache = data || [];

      if (empresasCache.length <= 1) {
        if (container) {
          container.classList.add('d-none');
        }
        if (nombreActual && empresasCache.length === 1) {
          nombreActual.textContent = empresasCache[0].nombre || 'Empresa';
        }
        return;
      }

      if (container) {
        container.classList.remove('d-none');
      }
      if (nombreActual) {
        const actual = empresasCache.find((c) => String(c.idEmpresa) === String(idActual?.value || ''));
        nombreActual.textContent = actual?.nombre || 'Empresa';
      }

      renderTabla();
    } catch {
      // ignora
    }
  };

  const renderTabla = () => {
    tbody.innerHTML = empresasCache
      .map(
        (c) => `
        <tr>
          <td>${c.logoUrl ? `<img src="${escapeAttrGeneric(resolveLogoUrl(c.logoUrl))}" alt="Logo" class="empresa-switcher-logo" />` : '<span class="empresa-switcher-logo-placeholder"><i class="mdi mdi-office-building"></i></span>'}</td>
          <td>${escapeHtmlGeneric(c.codigo || '')}</td>
          <td>${escapeHtmlGeneric(c.nombre || '')}</td>
          <td class="text-end">
            <button type="button" class="btn btn-primary btn-sm" data-id="${escapeAttrGeneric(String(c.idEmpresa))}">Entrar</button>
          </td>
        </tr>`
      )
      .join('');
  };

  const seleccionarEmpresa = async (id) => {
    const empresa = empresasCache.find((c) => String(c.idEmpresa) === String(id));
    if (!empresa) {
      return;
    }

    const payload = {
      idEmpresa: empresa.idEmpresa,
      nombre: empresa.nombre,
    };

    const response = await fetch(construirUrl('Auth/SeleccionarEmpresa'), {
      method: 'POST',
      headers: obtenerHeadersConCsrf({
        'Content-Type': 'application/json',
        Accept: 'application/json',
        'X-Requested-With': 'XMLHttpRequest',
      }),
      credentials: 'same-origin',
      body: JSON.stringify(payload),
    });

    if (manejarRespuestaNoAutorizada(response)) {
      return;
    }

    const result = await response.json().catch(() => null);
    if (!response.ok || !result?.success) {
      if (typeof Swal !== 'undefined') {
        Swal.fire({
          icon: 'error',
          title: 'Error',
          text: result?.message || 'No se pudo cambiar a la empresa seleccionada.',
        });
      }
      return;
    }

    window.location.href = construirUrl('Home/Index');
  };

  if (btnCambiar) {
    btnCambiar.addEventListener('click', async () => {
      await cargarEmpresas();
      openModal();
    });
  }

  if (btnCerrar) {
    btnCerrar.addEventListener('click', () => closeModal());
  }

  modalEl.addEventListener('click', (ev) => {
    const r = modalEl.getBoundingClientRect();
    if (ev.clientX < r.left || ev.clientX > r.right || ev.clientY < r.top || ev.clientY > r.bottom) {
      closeModal();
    }
  });

  tbody.addEventListener('click', (event) => {
    const target = event.target;
    if (!(target instanceof HTMLElement)) {
      return;
    }
    const button = target.closest('button[data-id]');
    if (!button) {
      return;
    }
    seleccionarEmpresa(button.dataset.id);
  });

  cargarEmpresas();
})();
