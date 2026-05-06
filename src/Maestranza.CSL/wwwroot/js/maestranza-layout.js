(() => {
  document.addEventListener('DOMContentLoaded', () => {
    const opciones = { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' };
    const fecha = new Date().toLocaleDateString('es-CL', opciones);
    const elFecha = document.getElementById('fechaActual');
    if (elFecha) {
      elFecha.textContent = fecha.charAt(0).toUpperCase() + fecha.slice(1);
    }

    const btnToggle = document.getElementById('btnToggleSidebar');
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    if (btnToggle && sidebar && overlay) {
      btnToggle.addEventListener('click', () => {
        sidebar.classList.toggle('show');
        overlay.classList.toggle('show');
      });
      overlay.addEventListener('click', () => {
        sidebar.classList.remove('show');
        overlay.classList.remove('show');
      });
    }

    const logoutLink = document.getElementById('logoutLink');
    if (logoutLink) {
      logoutLink.addEventListener('click', async (e) => {
        e.preventDefault();
        await fetch(construirUrl('Auth/Logout'), {
          method: 'POST',
          credentials: 'same-origin',
          headers: obtenerHeadersConCsrf({
            Accept: 'application/json',
          }),
        });
        window.location.href = construirUrl('Auth/Login');
      });
    }
  });
})();

// Acordeón lateral (misma lógica que MaestranzaBeta/site.js, sin navegación parcial)
(() => {
  const accordions = document.querySelectorAll('.nav-accordion');
  if (accordions.length === 0) {
    return;
  }

  const closeAllAccordions = () => {
    accordions.forEach((acc) => {
      acc.classList.remove('expanded');
      const content = acc.querySelector('.nav-accordion-content');
      if (content) {
        content.style.maxHeight = '0px';
      }
    });
  };

  const openAccordion = (accordion) => {
    const content = accordion.querySelector('.nav-accordion-content');
    if (content) {
      accordion.classList.add('expanded');
      content.style.maxHeight = `${content.scrollHeight}px`;
    }
  };

  const toggleAccordion = (accordion) => {
    const isExpanded = accordion.classList.contains('expanded');
    closeAllAccordions();
    if (!isExpanded) {
      openAccordion(accordion);
    }
  };

  accordions.forEach((accordion) => {
    const toggle = accordion.querySelector('.nav-accordion-toggle');
    if (toggle) {
      toggle.addEventListener('click', (e) => {
        e.preventDefault();
        toggleAccordion(accordion);
      });
    }
  });

  const activeItem = document.querySelector('.nav-item.active');
  if (activeItem) {
    const group = activeItem.getAttribute('data-group');
    if (group) {
      const activeAccordion = document.querySelector(`.nav-accordion[data-accordion="${group}"]`);
      if (activeAccordion) {
        openAccordion(activeAccordion);
      }
    }
  }

  const sidebarNav = document.querySelector('.sidebar-nav');
  if (sidebarNav && sidebarNav.classList.contains('no-transition-init')) {
    setTimeout(() => {
      sidebarNav.classList.remove('no-transition-init');
      document.querySelectorAll('.nav-accordion-content').forEach((content) => {
        if (content.style.maxHeight === '2000px') {
          content.style.maxHeight = `${content.scrollHeight}px`;
        }
      });
    }, 150);
  }

  let resizeTimeout;
  window.addEventListener('resize', () => {
    clearTimeout(resizeTimeout);
    resizeTimeout = setTimeout(() => {
      accordions.forEach((accordion) => {
        if (accordion.classList.contains('expanded')) {
          const content = accordion.querySelector('.nav-accordion-content');
          if (content) {
            content.style.maxHeight = `${content.scrollHeight}px`;
          }
        }
      });
    }, 250);
  });
})();
