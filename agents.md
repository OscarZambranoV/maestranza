# Agent brief — Maestranza Composer (proyecto verde)

Documento de contexto para agentes de IA y desarrolladores: **qué construir**, **de dónde sacar la lógica** y **reglas no negociables**.

---

## Misión

Construir un proyecto **desde cero** en este workspace, combinando:

| Origen | Qué reutilizar como patrón |
|--------|----------------------------|
| `C:\Users\Oscar\Desktop\ColegioControl` | Flujo frontend tipo **Generic.js**: URLs con raíz opcional, `fetch` JSON con credenciales y CSRF, mensajes de error unificados, modales + formularios, listados con **DataTables**, confirmaciones y toasts con **SweetAlert**, convención de endpoints CRUD (`Listar`, `Obtener`, `Guardar`, `Eliminar`). |
| `C:\Users\Oscar\Desktop\MaestranzaBeta` | **DAL con Dapper + Npgsql**, `IDbSession` / transacciones, repositorios por agregado, servicios en BL, auditoría donde aplique (`IAuditWriter`), estructura por capas (`DAL` / `BL` / `CSL` o equivalente). |

La **fuente de verdad del modelo de datos de este repo** es:

- `sql/schema.sql` (dump / esquema actual de `bdFast`).

Para **negocio y reglas funcionales ya acordadas** (suscripción/pagos por tenant, estados Activa/Pausada/Suspendida/Cancelada, bloqueo de acceso cuando no pagan, cupos por plan, pagos recurrentes): consultar **`propuestabd.md`** en la raíz del workspace y alinear comportamiento cuando el esquema en `schema.sql` lo soporte.

Los repositorios de MaestranzaBeta pueden servir de **plantilla de consultas SQL y capas**, pero **las tablas y columnas deben cuadrar con `schema.sql`**. Si hay divergencia (p. ej. nombres PascalCase vs snake_case), prevalece **`sql/schema.sql`** y se ajusta el código o se documenta la migración pendiente.

---

## Base de datos

### PostgreSQL: identificadores (evitar errores 42P01 y columnas inexistentes)

En este proyecto la BD típica es **EF Core / PascalCase**: tablas y columnas aparecen como **`public."Usuario"`**, **`"Id"`**, **`"NombreCompleto"`**, etc., con **comillas dobles**. Eso **no** es lo mismo que `public.usuario` o `usuario` sin comillas (PostgreSQL lo traduce a minúsculas y **es otro objeto**).

Reglas obligatorias al escribir SQL en Dapper:

1. **Fuente de verdad**: antes de `FROM`, `JOIN`, `INSERT`, `UPDATE`, abrir **`sql/schema.sql`** (o `\d "Tabla"` en psql) y copiar los nombres **exactamente** como están definidos, **incluidas comillas** si el DDL las usa (`"Usuario"`, `"Tenant"`, `"UsuarioRol"`, …).
2. **No asumir snake_case**: `usuario`, `id_usuario`, `password_hash`, `empresa`, `usuario_empresa`, etc., **solo si** aparecen así en `schema.sql`. Pegar código de MaestranzaBeta sin contrastar **`schema.sql`** ha provocado errores como *«no existe la relación public.usuario»* cuando la tabla real era **`public."Usuario"`**.
3. **`Dapper.DefaultTypeMap.MatchNamesWithUnderscores`** solo ayuda a mapear **filas resultado** cuando las columnas devueltas están en snake_case; **no** sustituye nombres correctos en el texto SQL contra el servidor.
4. Tras cambiar repositorios o copiar queries de otro repo, **`dotnet build` no detecta errores SQL**: validar ejecutando la app contra la BD o, como mínimo, contrastando cada tabla/columna con el DDL del repo.

### Caso verificado: desalineación esquema ↔ consulta (no “falta de datos”)

En **Pagos empresa**, el endpoint que alimenta la tabla (`PagoEmpresa/Listar`) llegó a responder **500** con `PostgresException 42703` (*no existe la columna `t.TipoPagoDefault`* — y análogas `DiaPagoDefault`, `MesPagoDefault`). Eso se verificó en escenarios **con datos** (p. ej. `Tenant`, `SuscripcionTenant` y `PagoSuscripcion` existentes): el fallo **no** era por ausencia de planes, sino porque el SQL en DAL referenciaba columnas que **no existen** en el `Tenant` real del Composer según **`sql/schema.sql`** (consulta copiada o extendida sin contrastar DDL).

**Conclusión de trabajo**: es un problema de **disciplina** (contrastar cada tabla/columna con `sql/schema.sql` o con el DDL aplicado en la BD) antes de asumir el modelo de Beta u otro dump. Si hace falta persistir tipo/día/mes de cobro por tenant en esa tabla, el cambio debe ser DDL explícito; en este repo hay un script opcional documentado **`sql/tenant_pago_calendario.sql`** para esas columnas. El código DAL puede comprobar si existen y ramificar para no romper entornos sin esa migración.

**Síntoma en frontend**: el texto genérico *«Error al obtener datos del servidor»* (por ejemplo en `Maestranza.CSL`/JS del módulo, p. ej. `pago-empresa.js` cuando el `fetch` intenta parsear respuesta como JSON) suele aparecer porque un **500** devuelve HTML o texto, no JSON válido. Ese mensaje **no** indica la causa raíz; hay que revisar logs del servidor y la excepción SQL.

Si se incorpora otro modelo de BD (todo snake_case), debe **reflejarse en `schema.sql`** y/o documentarse aquí para no mezclar convenciones en el mismo entorno sin aviso explícito.

- **Consultar** antes de tocar datos: `sql/schema.sql`.
- **Cambios estructurados** (DDL, índices, seeds controlados): crear archivos nuevos bajo `sql/` con **numeración y nombre descriptivo**, por ejemplo:

  - `sql/01-empresa-indices.sql`
  - `sql/02-agregar-columna-xyz.sql`

  Cada archivo debe ser **idempotente cuando sea razonable**, o incluir comentario claro de orden de ejecución y riesgos. No aplicar cambios a la BD real sin acuerdo con el equipo; el archivo es el entregable reproducible.

---

## Frontend

**Stack acordado (Maestranza.CSL):** aplicación **Razor (.cshtml) + Bootstrap 5** (CSS/utilidades/componentes como modales/tooltips donde aplique), **jQuery**, **JavaScript en módulos por pantalla** bajo `wwwroot/js/` y **`Generic.js`** como capa única para utilidades compartidas.

### Patrones obligatorios

- **`Generic.js`**: construcción de URL (`construirUrl` / `hdfOculto`), `fetch` GET/POST con credenciales, **headers CSRF**, manejo de **401 / redirección a login**, extracción de errores coherente con el backend, **`mostrarError` / confirmaciones / éxito** con **SweetAlert** donde ya se use ese patrón.
- **Nuevos módulos JS**: sin duplicar URL/CSRF/escape/HTML; llamar helpers de `Generic.js` ya expuestos (p. ej. `fetchPostJson`, `fetchPostJsonSinLoading`, `escapeHtmlGeneric`, `llenarCombo`, etc.).
- **DataTables**: integración actual **Bootstrap 5** (CSS/JS locales en `wwwroot/lib/datatables`).
- **Dependencias frontend**: sirven desde **`wwwroot/lib/`** (archivos en el repo). No **CDN** ni **npm** nuevo salvo pedido explícito del solicitante por nombre.

### Generic.js como capa unica

Todo modulo JS bajo `src/Maestranza.CSL/wwwroot/js/` debe usar `Generic.js` como unica capa para comunicacion HTTP, CSRF, URLs, errores, confirmaciones, toasts y DataTables.

Reglas obligatorias:

- No usar `fetch(...)`, `$.ajax`, `XMLHttpRequest` ni parsing manual de respuestas fuera de `Generic.js`.
- Para GET JSON usar `fetchGetJson` o `fetchGetJsonSinLoading`.
- Para POST JSON usar `fetchPostJson` o `fetchPostJsonSinLoading`.
- Para POST con `FormData` y respuesta JSON usar `fetchPostFormJsonSinLoading`.
- No duplicar headers CSRF ni construir manualmente URLs para llamadas HTTP; eso debe hacerlo el helper generico.
- Usar `mostrarError`, `mostrarExito` y `confirmar` en vez de `Swal.fire` directo, salvo modales SweetAlert complejos con formulario embebido.
- Para DataTables, usar `obtenerConfiguracionDataTables(...)`; no definir idioma/paginacion manual en cada pantalla.
- Antes de cerrar un cambio frontend, ejecutar:
  `Select-String -Path src\Maestranza.CSL\wwwroot\js\*.js -Pattern 'fetch\(|XMLHttpRequest|\$\.ajax'`
  El unico archivo con `fetch(` debe ser `Generic.js`.

Motivo: ya se detecto codigo disperso en modulos JS con `fetch` directo, headers CSRF repetidos, manejo de errores inconsistente y DataTables configurado manualmente. Eso rompe la logica correlativa del frontend y dificulta diagnosticar errores 401/500.

### Librerías JavaScript permitidas (por defecto)

Solo las que el proyecto ya use o las que el solicitante autorice **nombrándolas**:

- **Bootstrap** 5.x, **jQuery**, **DataTables**, **SweetAlert** (serie 11 / v2 compat según archivo del proyecto).

**No instalar paquetes npm, tooling de bundler SPA ni otros frameworks frontend sin autorización explícita.** Si algo es necesario, proponerlo en texto y esperar confirmación.

### Opcional / futuro

**Vue.js** u otro SPA **no forma parte del stack estándar** de este workspace hasta nueva decisión documentada aquí y en Cursor Rules; si cambia la dirección técnica, actualizar esta sección y las reglas del proyecto antes de refactorizar pantallas.

---

## Backend

- Acceso datos: **Dapper**, conexión PostgreSQL (**Npgsql**), patrones de sesión/transacción y repositorios alineados a **MaestranzaBeta** / **ColegioControl**. **El SQL debe seguir los identificadores de `sql/schema.sql`** (PascalCase entre comillas donde aplique); véase la sección anterior.
- Respuestas JSON coherentes con lo que espera el patrón CRUD del frontend (p. ej. `{ success, message, id }` en guardados, donde corresponda).

---

## Disciplina de trabajo

1. Cambios **acotados** al pedido; no refactor masivo ni archivos irrelevantes.
2. Respetar `sql/schema.sql` y los scripts numerados en `sql/` para evolucionar el esquema; **antes de SQL nuevo o copiado de Beta**, contrastar tabla/columna en `schema.sql` (véase «PostgreSQL: identificadores» y **«Caso verificado: desalineación esquema ↔ consulta»** arriba — un 42703 puede persistir con datos válidos si el SQL asume columnas inexistentes).
3. Respuestas y comentarios al usuario preferentemente en **español**.
4. Citar código existente con el formato de citas del IDE cuando ayude (`startLine:endLine:path`).

---

## Rutas absolutas de referencia (solo lectura / inspiración)

- ColegioControl: `C:\Users\Oscar\Desktop\ColegioControl` (ej. `CSL\wwwroot\js\Generic.js`, módulos `*.js` por entidad).
- MaestranzaBeta: `C:\Users\Oscar\Desktop\MaestranzaBeta` (ej. `DAL\Repositories`, `DAL\Infrastructure`).

Actualizar este `agent.md` cuando cambien restricciones de librerías, decisión SPA vs servidor (hoy **server-rendered Razor + Bootstrap**), o convenciones de rutas/API. Las reglas persistentes para el agente viven también en `.cursor/rules/*.mdc` (ver proyecto).
