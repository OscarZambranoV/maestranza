(() => {
  document.addEventListener('DOMContentLoaded', async () => {
    const empresaId = document.getElementById('empresaActualId')?.value;
    if (!empresaId) {
      return;
    }

    const targets = Array.from(document.querySelectorAll('[data-module-code]'));
    if (targets.length === 0) {
      return;
    }

    function buildUrl(path) {
      const hdf = document.getElementById('hdfOculto');
      let raiz = hdf ? hdf.value : '';
      raiz = raiz.replace(/^\/+|\/+$/g, '');
      path = path.replace(/^\/+/, '');
      const base = `${window.location.protocol}//${window.location.host}`;
      return raiz ? `${base}/${raiz}/${path}` : `${base}/${path}`;
    }

    try {
      const response = await fetch(buildUrl('Auth/Menu'), {
        credentials: 'same-origin',
        headers: {
          Accept: 'application/json',
          'X-Requested-With': 'XMLHttpRequest',
        },
      });

      if (!response.ok) {
        return;
      }

      const menu = await response.json();
      const visibles = new Set(
        (Array.isArray(menu) ? menu : [])
          .filter((item) => Number(item.puedeVer || 0) === 1)
          .map((item) => String(item.codigo || '').toUpperCase())
      );

      targets.forEach((target) => {
        const code = String(target.getAttribute('data-module-code') || '').toUpperCase();
        if (visibles.has(code)) {
          target.classList.remove('d-none');
        } else {
          target.classList.add('d-none');
        }
      });
    } catch {
      // Permanece comportamiento por defecto
    }
  });
})();
