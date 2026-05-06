(() => {
  const postJson = async (pathRelativo, payload) => {
    const response = await fetch(construirUrl(pathRelativo), {
      method: 'POST',
      credentials: 'same-origin',
      headers: obtenerHeadersConCsrf({
        'Content-Type': 'application/json',
        Accept: 'application/json'
      }),
      body: JSON.stringify(payload)
    });

    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('application/json')) {
      const json = await response.json();
      return { ok: response.ok, json };
    }

    return { ok: response.ok, json: null };
  };

  const clearBox = (box) => {
    if (!box) {
      return;
    }
    box.classList.add('d-none');
    box.textContent = '';
  };

  const showBox = (box, message) => {
    if (!box) {
      return;
    }
    box.textContent = message;
    box.classList.remove('d-none');
  };

  const loginForm = document.getElementById('loginForm');
  if (loginForm) {
    const alertBox = document.getElementById('loginAlert');
    const selector = document.getElementById('empresaSelector');
    const select = document.getElementById('empresaSelect');
    const btn = document.getElementById('empresaBtn');
    const emailInput = document.getElementById('email');
    const passwordInput = document.getElementById('password');

    const llenarSelectorEmpresa = (empresas) => {
      if (!select) return false;
      const lista = Array.isArray(empresas) ? empresas : [];
      select.innerHTML = '';

      lista.forEach((c) => {
        const option = document.createElement('option');
        option.value = c.idEmpresa;
        const estado = c.estadoSuscripcion ? ` (${c.estadoSuscripcion})` : '';
        option.textContent = `${c.nombre}${estado}`;
        option.dataset.nombre = c.nombre;
        option.dataset.puedeOperar = String(c.puedeOperar || 0);
        option.dataset.motivoBloqueo = c.motivoBloqueo || '';
        option.disabled = Number(c.puedeOperar || 0) !== 1;
        select.appendChild(option);
      });

      const primerHabilitado = Array.from(select.options).find((option) => !option.disabled && option.value);
      if (primerHabilitado) {
        select.value = primerHabilitado.value;
      }

      const habilitados = lista.filter((c) => Number(c.puedeOperar || 0) === 1);
      if (habilitados.length === 0) {
        const primerMotivo = lista.find((c) => c.motivoBloqueo)?.motivoBloqueo;
        showBox(
          alertBox,
          primerMotivo || 'Tus empresas asignadas no tienen acceso operativo. Contacta al super administrador.'
        );
        return false;
      }

      selector?.classList.remove('d-none');
      return true;
    };

    const autoSeleccionarEmpresaSesionAbierta = async () => {
      const flag = document.getElementById('mzLoginAutoSelectEmpresa');
      if (!flag || flag.value !== '1') {
        return;
      }

      loginForm.classList.add('d-none');

      clearBox(alertBox);
      try {
        const response = await fetch(construirUrl('Auth/Empresas'), {
          credentials: 'same-origin',
          headers: obtenerHeadersConCsrf({ Accept: 'application/json' })
        });

        if (!response.ok) {
          loginForm.classList.remove('d-none');
          if (response.status === 401 || response.status === 403) {
            showBox(alertBox, 'Sesión expirada o no válida. Ingresa de nuevo con correo y contraseña.');
          } else {
            showBox(alertBox, 'No se pudieron cargar tus empresas.');
          }
          return;
        }

        let empresas;
        try {
          empresas = await response.json();
        } catch {
          loginForm.classList.remove('d-none');
          showBox(alertBox, 'Respuesta del servidor incorrecta.');
          return;
        }

        if (!llenarSelectorEmpresa(empresas)) {
          loginForm.classList.remove('d-none');
        }
      } catch {
        loginForm.classList.remove('d-none');
        showBox(alertBox, 'Error de red al obtener empresas.');
      }
    };

    autoSeleccionarEmpresaSesionAbierta();

    document.querySelectorAll('[data-login-email][data-login-password]').forEach((quickLogin) => {
      quickLogin.addEventListener('click', () => {
        clearBox(alertBox);
        selector?.classList.add('d-none');

        if (emailInput) {
          emailInput.value = quickLogin.dataset.loginEmail || '';
          emailInput.dispatchEvent(new Event('input', { bubbles: true }));
          emailInput.dispatchEvent(new Event('change', { bubbles: true }));
        }

        if (passwordInput) {
          passwordInput.value = quickLogin.dataset.loginPassword || '';
          passwordInput.dispatchEvent(new Event('input', { bubbles: true }));
          passwordInput.dispatchEvent(new Event('change', { bubbles: true }));
        }

        passwordInput?.focus();
      });
    });

    loginForm.addEventListener('submit', async (e) => {
      e.preventDefault();
      clearBox(alertBox);
      selector?.classList.add('d-none');

      const payload = {
        email: emailInput?.value.trim() || '',
        password: passwordInput?.value || ''
      };

      const { ok, json } = await postJson('Auth/Login', payload);

      if (!ok || !json || !json.success) {
        showBox(alertBox, json?.message || 'No se pudo autenticar.');
        return;
      }

      const data = json.data;
      if (json.isSuperAdmin) {
        window.location.href = construirUrl('SuperAdmin/Index');
        return;
      }

      if (json.autoSeleccion) {
        window.location.href = construirUrl('Home/Index');
        return;
      }

      if (!data.empresas || data.empresas.length === 0) {
        showBox(alertBox, 'Tu usuario no tiene empresas activas asignadas. Contacta al super administrador.');
        return;
      }

      if (!llenarSelectorEmpresa(data.empresas)) {
        return;
      }
    });

    btn?.addEventListener('click', async () => {
      const selected = select?.options[select.selectedIndex];
      if (!selected) {
        showBox(alertBox, 'Selecciona una empresa.');
        return;
      }

      if (selected.disabled || selected.dataset.puedeOperar !== '1') {
        showBox(alertBox, selected.dataset.motivoBloqueo || 'La empresa seleccionada no tiene acceso operativo.');
        return;
      }

      const payload = {
        idEmpresa: Number(selected.value),
        nombre: selected.dataset.nombre || selected.textContent
      };

      const { ok, json } = await postJson('Auth/SeleccionarEmpresa', payload);
      if (!ok || !json?.success) {
        showBox(alertBox, json?.message || 'No se pudo seleccionar la empresa.');
        return;
      }

      window.location.href = construirUrl('Home/Index');
    });
  }

  const recoveryForm = document.getElementById('recoveryForm');
  if (recoveryForm) {
    const alertBox = document.getElementById('recoveryAlert');
    const okBox = document.getElementById('recoveryOk');
    const btn = document.getElementById('btnRecoverySubmit');

    recoveryForm.addEventListener('submit', async (e) => {
      e.preventDefault();
      clearBox(alertBox);
      clearBox(okBox);

      const email = document.getElementById('recoveryEmail')?.value.trim() || '';
      if (!email) {
        showBox(alertBox, 'Debe ingresar un email.');
        return;
      }

      if (btn) {
        btn.disabled = true;
        btn.textContent = 'Enviando...';
      }

      try {
        const { json } = await postJson('Auth/SolicitarRecuperacion', { email });
        showBox(okBox, json?.message || 'Si el correo existe, recibirás instrucciones para restablecer tu contraseña.');
      } catch {
        showBox(okBox, 'Si el correo existe, recibirás instrucciones para restablecer tu contraseña.');
      } finally {
        if (btn) {
          btn.disabled = false;
          btn.textContent = 'Enviar enlace';
        }
      }
    });
  }

  const resetForm = document.getElementById('resetForm');
  if (resetForm) {
    const alertBox = document.getElementById('resetAlert');
    const okBox = document.getElementById('resetOk');
    const btn = document.getElementById('btnResetSubmit');

    resetForm.addEventListener('submit', async (e) => {
      e.preventDefault();
      clearBox(alertBox);
      clearBox(okBox);

      const token = document.getElementById('resetToken')?.value || '';
      const password = document.getElementById('resetPassword')?.value || '';
      const confirm = document.getElementById('resetPasswordConfirm')?.value || '';

      if (!token) {
        showBox(alertBox, 'Token inválido. Solicita un nuevo enlace.');
        return;
      }

      if (!password) {
        showBox(alertBox, 'Debe ingresar una contraseña.');
        return;
      }

      if (password !== confirm) {
        showBox(alertBox, 'Las contraseñas no coinciden.');
        return;
      }

      if (btn) {
        btn.disabled = true;
        btn.textContent = 'Restableciendo...';
      }

      const { ok, json } = await postJson('Auth/Restablecer', { token, password });

      if (!ok || !json || !json.success) {
        showBox(alertBox, json?.message || 'No se pudo restablecer la contraseña.');
        if (btn) {
          btn.disabled = false;
          btn.textContent = 'Restablecer';
        }
        return;
      }

      showBox(okBox, 'Contraseña restablecida. Serás redirigido al login...');
      window.setTimeout(() => {
        window.location.href = construirUrl('Auth/Login');
      }, 1200);
    });
  }
})();

