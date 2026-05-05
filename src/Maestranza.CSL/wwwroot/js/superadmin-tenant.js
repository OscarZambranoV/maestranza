(() => {
  const csrfCookieName = 'XSRF-TOKEN';
  const csrfHeaderName = 'X-CSRF-TOKEN';

  function buildUrl(path) {
    const hdf = document.getElementById('hdfOculto');
    let raiz = hdf ? hdf.value : '';
    raiz = raiz.replace(/^\/+|\/+$/g, '');
    path = path.replace(/^\/+/, '');
    const base = `${window.location.protocol}//${window.location.host}`;
    return raiz ? `${base}/${raiz}/${path}` : `${base}/${path}`;
  }

  function obtenerCookie(nombre) {
    const cookie = document.cookie.split(';').map((row) => row.trim()).find((row) => row.startsWith(`${nombre}=`));
    if (!cookie) return '';
    return decodeURIComponent(cookie.substring(nombre.length + 1));
  }

  function headersCsrf(extra = {}) {
    const token = obtenerCookie(csrfCookieName);
    if (!token) return extra;
    return { ...extra, [csrfHeaderName]: token };
  }

  async function cargarEmpresas() {
    const body = document.getElementById('tablaEmpresasBody');
    if (!body) return;
    try {
      const r = await fetch(buildUrl('SuperAdmin/ListarTenants'), {
        credentials: 'same-origin',
        headers: headersCsrf({ Accept: 'application/json' }),
      });
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      const data = await r.json();
      if (!Array.isArray(data) || data.length === 0) {
        body.innerHTML = '<tr><td colspan="5" class="text-muted px-3 py-4">Sin empresas o listado vacío.</td></tr>';
        return;
      }
      body.innerHTML = data.map((row) =>
        `<tr><td>${row.idEmpresa ?? ''}</td><td>${esc(row.codigo)}</td><td>${esc(row.nombre)}</td><td>${esc(row.nombrePlan)}</td><td>${esc(row.estadoSuscripcion)}</td></tr>`
      ).join('');
    } catch {
      body.innerHTML = '<tr><td colspan="5" class="text-danger px-3 py-4">No se pudo cargar el listado.</td></tr>';
    }
  }

  function esc(s) {
    if (s == null || s === undefined) return '';
    return String(s)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');
  }

  function clearAlerts() {
    document.getElementById('crearEmpresaAlert')?.classList.add('d-none');
    document.getElementById('crearEmpresaOk')?.classList.add('d-none');
  }

  function showAlert(id, msg) {
    const el = document.getElementById(id);
    if (!el) return;
    el.textContent = msg;
    el.classList.remove('d-none');
  }

  document.addEventListener('DOMContentLoaded', () => {
    cargarEmpresas();
    document.getElementById('btnRefrescarEmpresas')?.addEventListener('click', cargarEmpresas);

    const form = document.getElementById('frmCrearEmpresa');
    const btn = document.getElementById('btnCrearEmpresa');
    form?.addEventListener('submit', async (e) => {
      e.preventDefault();
      clearAlerts();

      const payload = {
        codigo: document.getElementById('empCodigo')?.value.trim() ?? '',
        razonSocial: document.getElementById('empRazon')?.value.trim() ?? '',
        nombreFantasia: document.getElementById('empFantasia')?.value.trim() || null,
        rut: document.getElementById('empRut')?.value.trim() || null,
        digitoVerificador: document.getElementById('empDv')?.value.trim() || null,
        emailContacto: document.getElementById('empMail')?.value.trim() || null,
        telefono: document.getElementById('empTel')?.value.trim() || null,
        planNombre: document.getElementById('empPlan')?.value.trim() || 'Standard',
        adminNombre: document.getElementById('admNombre')?.value.trim() ?? '',
        adminApellido: document.getElementById('admApellido')?.value.trim() || null,
        adminEmail: document.getElementById('admMail')?.value.trim() ?? '',
        adminTelefono: document.getElementById('admTel')?.value.trim() || null,
        adminRut: document.getElementById('admRut')?.value.trim() || null,
        adminPassword: document.getElementById('admPwd')?.value ?? '',
      };

      if (btn) {
        btn.disabled = true;
        btn.textContent = 'Creando…';
      }

      try {
        const r = await fetch(buildUrl('SuperAdmin/CrearTenant'), {
          method: 'POST',
          credentials: 'same-origin',
          headers: headersCsrf({
            Accept: 'application/json',
            'Content-Type': 'application/json',
          }),
          body: JSON.stringify(payload),
        });
        const json = await r.json().catch(() => ({}));

        if (!r.ok || !json.success) {
          showAlert('crearEmpresaAlert', json.message || 'No se pudo crear la empresa.');
          return;
        }

        showAlert('crearEmpresaOk', json.message || 'Creado correctamente.');
        form.reset();
        document.getElementById('empPlan').value = 'Standard';
        await cargarEmpresas();
      } catch {
        showAlert('crearEmpresaAlert', 'Error de red o del servidor.');
      } finally {
        if (btn) {
          btn.disabled = false;
          btn.textContent = 'Crear empresa y administrador';
        }
      }
    });
  });
})();
