(() => {
  /** Cache local; el fetch y armado de combos usan `Generic.js`. */
  let planesCatalogoCache = [];

  function formatoMontoClSuper(v) {
    const n = Number(v);
    if (!Number.isFinite(n)) return '-';
    try {
      return n.toLocaleString('es-CL', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
    } catch {
      return String(n);
    }
  }

  function textoCupoLista(row) {
    const raw = row.limiteUsuarios ?? row.LimiteUsuarios;
    if (raw === null || raw === undefined || raw === '') return '—';
    const n = Number(raw);
    if (!Number.isFinite(n)) return '—';
    return String(n);
  }

  function textoUsoUsuarios(row) {
    const u = Number(row.usuariosHabilitadosTenant ?? row.UsuariosHabilitadosTenant ?? 0);
    if (!Number.isFinite(u)) return '-';
    return String(u);
  }

  function pintarTablaEmpresas(data) {
    const body = document.getElementById('tablaEmpresasBody');
    if (!body) return;
    if (!Array.isArray(data) || data.length === 0) {
      body.innerHTML =
        '<tr><td colspan="8" class="text-muted px-3 py-4">Sin empresas o listado vacío.</td></tr>';
      return;
    }
    body.innerHTML = data
      .map(
        (row) =>
          `<tr><td>${row.idEmpresa ?? ''}</td><td>${escapeHtmlGeneric(row.codigo)}</td><td>${escapeHtmlGeneric(
            row.nombre
          )}</td><td>${escapeHtmlGeneric(row.nombrePlan)}</td><td class="text-end">${escapeHtmlGeneric(
            formatoMontoClSuper(row.montoMensualSuscripcion ?? row.MontoMensualSuscripcion)
          )}</td><td class="text-end">${escapeHtmlGeneric(textoCupoLista(row))}</td><td class="text-end">${escapeHtmlGeneric(
            textoUsoUsuarios(row)
          )}</td><td>${escapeHtmlGeneric(row.estadoSuscripcion)}</td></tr>`
      )
      .join('');
  }

  function cargarEmpresas() {
    const body = document.getElementById('tablaEmpresasBody');
    if (!body) return;

    fetchGetJsonSinLoading(
      'SuperAdmin/ListarTenants',
      function (data) {
        pintarTablaEmpresas(Array.isArray(data) ? data : []);
      },
      function () {
        body.innerHTML =
          '<tr><td colspan="8" class="text-danger px-3 py-4">No se pudo cargar el listado.</td></tr>';
      }
    );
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

  function normalizarPlanCatalogo(raw) {
    const r = raw || {};
    const limRaw = r.limiteUsuariosReferencia ?? r.LimiteUsuariosReferencia;
    let limiteUsuariosReferencia = null;
    if (limRaw !== undefined && limRaw !== null && limRaw !== '') {
      const n = Number(limRaw);
      limiteUsuariosReferencia = Number.isFinite(n) ? n : null;
    }
    return {
      plan: String(r.plan ?? r.Plan ?? '').trim(),
      titulo: String(r.titulo ?? r.Titulo ?? '').trim(),
      montoMensualReferencia: Number(r.montoMensualReferencia ?? r.MontoMensualReferencia ?? 0),
      limiteUsuariosReferencia,
      activo: Number(r.activo ?? r.Activo ?? 1),
      orden: Number(r.orden ?? r.Orden ?? 0),
    };
  }

  function etiquetaPlanEnCombo(p) {
    const nombre = p.titulo || p.plan || '—';
    const montoTxt = formatoMontoClSuper(p.montoMensualReferencia);
    const cupoTxt =
      p.limiteUsuariosReferencia !== null && p.limiteUsuariosReferencia !== undefined
        ? `cupo ${p.limiteUsuariosReferencia}`
        : 'sin tope ref.';
    return `${nombre} — ${montoTxt} CLP — ${cupoTxt}`;
  }

  /** Mapea datos de negocio → `llenarCombo` / `seleccionarComboPreferido` (Generic.js). */
  function llenarSelectPlanEmpresa(textoPlanPreferido) {
    const select = document.getElementById('empPlan');
    if (!select || select.tagName !== 'SELECT') {
      return;
    }

    const activos = planesCatalogoCache
      .map(normalizarPlanCatalogo)
      .filter((p) => p.plan.length > 0 && p.activo === 1)
      .sort((a, b) => a.orden - b.orden || a.plan.localeCompare(b.plan, 'es'));

    if (activos.length === 0) {
      llenarCombo([], 'empPlan', '_v', '_t', 'No hay planes en catálogo', '');
      return;
    }

    const filas = activos.map((p) => ({
      valorPlan: p.plan,
      textoOpcion: etiquetaPlanEnCombo(p),
    }));

    llenarCombo(filas, 'empPlan', 'valorPlan', 'textoOpcion', 'Seleccione un plan', '');

    const pref = (textoPlanPreferido || '').trim();
    const candidatos = [];
    if (pref) candidatos.push(pref);
    candidatos.push('Standard');
    seleccionarComboPreferido('empPlan', candidatos, true);
  }

  function listarPlanesCatalogo() {
    fetchGetJsonSinLoading(
      'PlanAdmin/Listar',
      function (datos) {
        planesCatalogoCache = Array.isArray(datos) ? datos : [];
        llenarSelectPlanEmpresa('Standard');
        aplicarReferenciasPlanSeleccionado();
      },
      function () {
        planesCatalogoCache = [];
        llenarCombo([], 'empPlan', '_v', '_t', 'No se pudieron cargar los planes', '');
      }
    );
  }

  function aplicarReferenciasPlanSeleccionado() {
    const select = document.getElementById('empPlan');
    if (!select || select.tagName !== 'SELECT') {
      return;
    }
    const texto = select.value.trim();
    if (!texto) {
      return;
    }
    const raw = planesCatalogoCache.find(
      (x) => String(x.plan ?? x.Plan ?? '').trim().toLowerCase() === texto.toLowerCase()
    );
    if (!raw) {
      return;
    }
    const p = normalizarPlanCatalogo(raw);
    const mEl = document.getElementById('empMontoMensual');
    const cEl = document.getElementById('empLimiteUsuarios');
    if (mEl && !String(mEl.value || '').trim()) {
      mEl.value = String(Number.isFinite(p.montoMensualReferencia) ? p.montoMensualReferencia : 0);
    }
    if (cEl && !String(cEl.value || '').trim() && p.limiteUsuariosReferencia != null) {
      cEl.value = String(p.limiteUsuariosReferencia);
    }
  }

  document.addEventListener('DOMContentLoaded', () => {
    listarPlanesCatalogo();
    cargarEmpresas();

    document.getElementById('btnRefrescarEmpresas')?.addEventListener('click', cargarEmpresas);
    document.getElementById('empPlan')?.addEventListener('change', aplicarReferenciasPlanSeleccionado);

    const form = document.getElementById('frmCrearEmpresa');
    const btn = document.getElementById('btnCrearEmpresa');
    form?.addEventListener('submit', async (e) => {
      e.preventDefault();
      clearAlerts();

      const montoTxt = document.getElementById('empMontoMensual')?.value.trim() ?? '';
      let montoMensualSuscripcion = null;
      if (montoTxt !== '') {
        const mNum = Number(montoTxt.replace(',', '.'));
        if (!Number.isFinite(mNum) || mNum < 0) {
          showAlert('crearEmpresaAlert', 'El monto mensual no es válido.');
          return;
        }
        montoMensualSuscripcion = mNum;
      }

      const cupoTxt = document.getElementById('empLimiteUsuarios')?.value.trim() ?? '';
      let limiteUsuariosSuscripcion = null;
      if (cupoTxt !== '') {
        const cNum = parseInt(cupoTxt, 10);
        if (!Number.isFinite(cNum) || cNum < 1) {
          showAlert('crearEmpresaAlert', 'El cupo de usuarios debe ser un entero mayor o igual a 1.');
          return;
        }
        limiteUsuariosSuscripcion = cNum;
      }

      const planNombre = document.getElementById('empPlan')?.value.trim() ?? '';
      if (!planNombre) {
        showAlert('crearEmpresaAlert', 'Seleccione un plan de suscripción.');
        return;
      }

      const payload = {
        codigo: document.getElementById('empCodigo')?.value.trim() ?? '',
        razonSocial: document.getElementById('empRazon')?.value.trim() ?? '',
        nombreFantasia: document.getElementById('empFantasia')?.value.trim() || null,
        rut: document.getElementById('empRut')?.value.trim() || null,
        digitoVerificador: document.getElementById('empDv')?.value.trim() || null,
        emailContacto: document.getElementById('empMail')?.value.trim() || null,
        telefono: document.getElementById('empTel')?.value.trim() || null,
        planNombre,
        montoMensualSuscripcion,
        limiteUsuariosSuscripcion,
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
        const r = await fetch(construirUrl('SuperAdmin/CrearTenant'), {
          method: 'POST',
          credentials: 'same-origin',
          headers: obtenerHeadersConCsrf({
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
        llenarSelectPlanEmpresa('Standard');
        const elM = document.getElementById('empMontoMensual');
        if (elM) elM.value = '';
        const elC = document.getElementById('empLimiteUsuarios');
        if (elC) elC.value = '';
        aplicarReferenciasPlanSeleccionado();
        cargarEmpresas();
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
