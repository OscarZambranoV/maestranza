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

    fetchGetJsonSinLoading(
      'Auth/Menu',
      function (menu) {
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
      },
      function () {
        // Permanece comportamiento por defecto
      }
    );
  });
})();
