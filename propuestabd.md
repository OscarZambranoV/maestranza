# Propuesta de Base de Datos — Documento vivo

> **Propósito**: trackear la propuesta de tablas acordadas paso a paso entre
> el dueño y el agente. Aún **no se ha escrito SQL definitivo derivado de
> este documento**. Con el bloque 27 cerrado, el modelado base queda cerrado
> (bloques 1–19 y 21–27 ✅; bloque 20 ⏸ diferido) y recién con autorización
> explícita se generarán los scripts en `db/`.
>
> **Convenciones implícitas en toda tabla del dominio** (ver `AGENT.md §4`):
> `Id`, `TenantId`, `bHabilitado` (1/0), `FechaCreacion`, `UsuarioCreacion`,
> `FechaModificacion`, `UsuarioModificacion`. Las excepciones se marcan con ⚑.
>
> **Convención de booleanos**: toda columna booleana en BD lleva prefijo `b`
> minúscula seguido del nombre lógico en PascalCase
> (`bHabilitado`, `bEsPrincipal`, `bEsRolSistema`, `bEsAdicion`, etc.).

---

## Leyenda de estados
- ✅ **Cerrada** — campos acordados, no se toca hasta autorización SQL.
- 🔄 **En discusión** — tabla en curso de definición.
- ⏳ **Pendiente** — todavía no se aborda.
- ⏸ **Diferida** — decisión consciente de no modelarla por ahora; queda como
  opción futura si el cliente final la pide.
- ⚑ **Excepción** — tabla global o append-only (no usa todas las columnas estándar).

---

## Roadmap de tablas (orden de revisión)

| # | Tabla / Grupo | Estado |
|---|---|---|
| 1 | `Cliente`, `DireccionCliente`, `ContactoCliente` | ✅ |
| 2 | `Proveedor`, `Giro`, `DireccionProveedor`, `ContactoProveedor` | ✅ |
| 3 | `SuscripcionTenant`, `PagoSuscripcion`, `PlanSuscripcion` y permisos opcionales por plan (Super Admin) | ✅ |
| 4 | Campos de pago en `Proyecto` (admin del tenant) | ✅ |
| 5 | `Usuario`, `Departamento`, `UsuarioDepartamento` | ✅ |
| 6 | `Tenant`, `DireccionTenant` | ✅ |
| 7 | `Permiso`, `Rol`, `RolPermiso`, `UsuarioRol` (RBAC) | ✅ |
| 8 | `UnidadMedida` | ✅ |
| 8b | `FormaPago` (CRUD implementado) | ✅ |
| 9 | `CategoriaMaterial`, `Material`, `MaterialProveedor` | ✅ |
| 10 | `CategoriaManoObra`, `RecargoCategoriaManoObra`, `UsuarioCategoriaManoObra` | ✅ |
| 11 | `Oportunidad`, `OrigenOportunidad`, `MotivoCierreOportunidad`, `EtapaAprobacionPlantilla`, `FlujoAprobacionOportunidad`, `PasoFlujoAprobacion`, `Feriado` | ✅ |
| 12 | `Cotizacion`, `LineaCotizacion` | ✅ |
| 13 | `Proyecto`, `EstadoProyecto`, `TareaProyecto`, `OrdenTrabajo`, `EstadoOrdenTrabajo`, `OrdenTrabajoAsignacion`, `BitacoraProyecto`, `TipoEntradaBitacora` | ✅ |
| 14 | `ChangeOrder`, `LineaChangeOrder` | ✅ |
| 15 | `ReferenciaPresupuesto` (clave) | ✅ |
| 16 | `Bodega`, `ItemInventario`, `MovimientoStock`, `TomaInventario`, `DetalleTomaInventario` | ✅ |
| 17 | `CategoriaActivo`, `EstadoActivo`, `Activo`, `DepreciacionEntry`, `MantenimientoLog` | ✅ |
| 18 | `HorarioTurno`, `ActivoHorarioTurno`, `MachineBooking`, `MachineUsage` | ✅ |
| 19 | `EstadoOrdenCompra`, `OrdenCompra`, `LineaOrdenCompra`, `RecepcionOrdenCompra`, `DetalleRecepcionOrdenCompra` | ✅ |
| 20 | `ParteHoras` | ⏸ |
| 21 | `ValeBodega`, `DetalleValeBodega` | ✅ |
| 22 | `FacturaSubcontrato` | ✅ |
| 23 | `ControlCalidad` | ✅ |
| 24 | `Despacho` | ✅ |
| 25 | `FacturaCliente` | ✅ |
| 26 | `Adjunto` | ✅ |
| 27 | `AuditLog` ⚑ | ✅ |

---

## 1. Cliente y relacionadas ✅

### `Cliente`
- `Rut`, `DigitoVerificador`
- `RazonSocial`, `NombreFantasia`
- `Giro`
- `TipoCliente` (`Empresa` / `PersonaNatural` / `Estado` / `Otro`)
- `SegmentoComercial` (libre)
- `Email` (corporativo)
- `Telefono`
- `SitioWeb` (opcional; URL completa o dominio corporativo — **único campo** para presencia web)
- `Notas` (sin línea «Dirección:» desde la UI modular; texto libre y/o contacto mediante plantilla legacy `Contacto:` / notas cuando aplique BL)

**Descartados**: `LimiteCredito`, `DiasPago` (los lleva contabilidad aparte).

### `DireccionCliente` (N por cliente)
- `ClienteId`
- `TipoDireccion` (`Facturacion` / `Despacho` / `Obra` / `CasaMatriz` / `Otra`)
- `Calle`, `Numero`, `Departamento`
- `Region`, `Comuna` *(varchar; **no** son tablas de BD, vienen de constantes del proyecto)*
- `Pais` (default `'Chile'`)
- `bEsPrincipal` (1/0)
- `Notas`

> **UI Composer (Clientes)** admite varias direcciones por cliente; región y comuna se capturan como **texto** (varchar), coherente con este bloque. Las direcciones se persisten sólo en `DireccionCliente`, no como línea "Dirección:" en las notas del cliente.

### `ContactoCliente` (N por cliente)
- `ClienteId`
- `NombreCompleto`, `Cargo`
- `Email`, `Telefono`, `Celular`
- `bEsPrincipal` (1/0)
- `Notas`

---

## 2. Proveedor y relacionadas ✅

### `Proveedor`
- `Rut`, `DigitoVerificador`
- `RazonSocial`, `NombreFantasia`
- `GiroId` (FK a `Giro`; el texto legacy `Giro` queda temporalmente solo para migración/compatibilidad)
- `TipoProveedor` (`Materiales` / `Subcontrato` / `Servicios` / `Mixto`)
- `Email`, `Telefono`
- `SitioWeb` (opcional; URL o dominio — **único campo** para presencia web)
- `Notas`

### `Giro` (catálogo por tenant)
Catálogo de giros comerciales/económicos usado por proveedores. Permite normalizar el giro para filtros, reportes y futuras integraciones sin depender de texto libre en `Proveedor`.

- `TenantId`
- `Nombre`
- `Codigo` (opcional)
- `Descripcion`
- `Orden`
- `bHabilitado` (1/0)

> Restricción: `Nombre` único por tenant entre giros habilitados.
> Migración inicial: crear registros desde los valores distintos existentes en `Proveedor.Giro` por tenant y poblar `Proveedor.GiroId`. La columna texto `Proveedor.Giro` se mantiene transitoriamente hasta que reportes/consultas legacy dejen de requerirla.

### `DireccionProveedor` (N por proveedor)
- `ProveedorId`
- `TipoDireccion` (`Facturacion` / `Despacho` / `Bodega` / `CasaMatriz` / `Otra`)
- `Calle`, `Numero`, `Departamento`
- `Region`, `Comuna`, `Pais`
- `bEsPrincipal` (1/0)
- `Notas`

### `ContactoProveedor` (N por proveedor)
- `ProveedorId`
- `NombreCompleto`, `Cargo`
- `Email`, `Telefono`, `Celular`
- `bEsPrincipal` (1/0)
- `Notas`

---

## 3. Suscripción y pagos de plataforma (Super Admin) ✅

> Estas tablas son **globales** (sin `TenantId` propio): viven en el ámbito
> del Super Admin para administrar la facturación de la plataforma a cada
> empresa.

> **Cupo de usuarios/trabajadores y precio (carga en servidor)**  
> Los planes comerciales se definen principalmente por el **límite contractual
> de usuarios/trabajadores**: base 50, 100, 150 y los tramos que el Super Admin
> vaya creando desde el CRUD. El **`MontoMensual`** puede diferir entre tenants
> según ese cupo y el precio pactado. La BL valida contra el cupo al habilitar
> nuevos usuarios del tenant salvo política especial acordada por Super Admin.

### `SuscripcionTenant` ⚑ (global, apunta al `Tenant`)
- `TenantId` (FK al tenant)
- `PlanSuscripcionId` (FK nullable a `PlanSuscripcion`; referencia al SKU comercial usado como base al crear/actualizar la suscripción. Nullable por compatibilidad/migraciones; cuando venga informado, `SuscripcionTenant.Plan` queda como snapshot textual/backcompat del plan pactado)
- `Plan` (snapshot textual del plan/cupo contratado, ej. `BASE_50`, `BASE_100`, `BASE_150`; alineado con el valor comercial registrado en el catálogo `PlanSuscripcion` cuando se use ese catálogo en la aplicación)
- `LimiteUsuarios` (INTEGER nullable; máximo de **usuarios de ese tenant habilitados** que pueden tener acceso operativo; cuenta filas `Usuario` del tenant con `bHabilitado = 1` y contexto válido para login estándar, excluyendo Super Admin. **`NULL`** = sin tope contractual acordado en BD, uso típico de contratos Enterprise o migraciones; el Super Admin negocia el precio vía `MontoMensual` y vigilancia manual si aplica)
- `MontoMensual` (debe poder reflejar el precio pactado por plan + cupo; dos empresas con el mismo `Plan` pueden pagar montos distintos si tienen cupos de usuarios diferentes)
- `Moneda` (default `'CLP'`)
- `FechaInicio`, `FechaFin` (NULL si vigente)
- `DiaCobro` (1–28)
- `Estado` (`Activa` / `Pausada` / `Suspendida` / `Cancelada`)
- `FechaPausa` (NULL salvo cuando se pausa)
- `MotivoPausa` (libre)
- `PausadoPor` (UsuarioId del Super Admin que pausó)
- `FechaReanudacion`
- `Notas`

> **Estados explicados**:
> - `Activa`: en uso normal.
> - `Pausada`: detención voluntaria/operativa por el Super Admin (ej: cliente
>   en vacaciones, periodo de gracia). Usuarios del tenant que intenten
>   ingresar verán el mensaje:
>   *"Servicio pausado, póngase en contacto con nubihost.cl"*.
> - `Suspendida`: detenida por incumplimiento (ej: pagos vencidos). Mismo
>   bloqueo de acceso que `Pausada`, con mensaje equivalente.
> - `Cancelada`: terminada definitivamente.

> **Lógica de bloqueo en login** (BL, no toca esquema):
> Al autenticarse un usuario, la BL revisa el `Estado` de la suscripción
> de su tenant. Si está en `Pausada`, `Suspendida` o `Cancelada`, no se
> emite JWT y se devuelve un código de error con el mensaje configurado.
> Excepción: el Super Admin nunca queda bloqueado.

> **Cupo de usuarios** (BL, no obliga nueva tabla):
> Si `LimiteUsuarios` **no es** `NULL` y ya se alcanzó el máximo de usuarios
> habilitados del tenant conforme al criterio acordado arriba, no se permite
> **habilitar** otro usuario (alta nueva o rehabilitación) hasta aumentar cupo y
> ajustar `MontoMensual`/`Notas`, o crear excepción documentada solo con rol Super Admin si el producto lo permite.

### `PagoSuscripcion` ⚑ (global)
- `TenantId`
- `SuscripcionTenantId`
- `PeriodoAnio`, `PeriodoMes` (1–12)
- `MontoFacturado` (puede diferir del `MontoMensual` si el Super Admin lo ajusta)
- `Estado` (`Pendiente` / `Pagado` / `Vencido` / `Anulado`)
- `FechaVencimiento`
- `FechaPago` (NULL si no se pagó)
- `MetodoPago` (libre: Transferencia / Cheque / Efectivo / Otro)
- `Referencia` (n° transferencia, n° cheque, etc.)
- `Notas`

> **Lógica operativa** (BL, no toca esquema):
> - Tarea programada el día 1 de cada mes: para cada `SuscripcionTenant`
>   en estado `Activa`, crear un `PagoSuscripcion` `Pendiente` con monto =
>   `MontoMensual` y `FechaVencimiento` = `DiaCobro` del mes.
> - Cuando llega el pago, el Super Admin lo marca `Pagado` con fecha y
>   referencia.
> - Si vence sin pago, se actualiza a `Vencido`. Política de cuántos
>   vencidos consecutivos disparan `Suspendida` se define más adelante.

### `PlanSuscripcion` ⚑ (catálogo global editable, Super Admin)
> Tabla **sin `TenantId`**: define los tramos comerciales ofrecidos según
> cantidad de usuarios/trabajadores incluidos. El Super Admin administra este
> catálogo desde un CRUD: puede crear planes base 50, 100, 150, 200, etc.,
> editar título, descripción, monto de referencia, orden y habilitación. El
> texto almacenado en `SuscripcionTenant.Plan` queda como snapshot para
> historial/backcompat y debe coincidir con la convención operativa del catálogo
> cuando se cree o actualice una suscripción.
- `Plan` (texto corto único entre habilitados; es el mismo identificador lógico
  que figura en `SuscripcionTenant.Plan`, ej. `BASE_50`, `BASE_100`, `BASE_150`)
- `Titulo` (etiqueta para listados/UI; puede repetir `Plan` o ampliarlo)
- `Descripcion` (opcional)
- `MontoMensualReferencia` (referencia orientativa para nuevas suscripciones;
  la suscripción vigente sigue usando `SuscripcionTenant.MontoMensual`; el precio
  final por empresa puede ajustarse antes de contratar)
- `LimiteUsuariosReferencia` (INTEGER nullable; cupo típico asociado a ese SKU en
  el catálogo, ej. 50 / 100 / 150; se copia como valor **inicial** a
  `SuscripcionTenant.LimiteUsuarios` en el alta estándar, rectificable por el Super Admin
  antes de firmar cobro; **`NULL`** = el catálogo no fija cupo por defecto y se define solo en cada `SuscripcionTenant`)
- `Orden` (orden de presentación en listados)
>
> Regla de producto: si el plan se diferencia por cupo, el código `Plan` también
> debe diferenciarlo (`BASE_50`, `BASE_100`, `BASE_150`, …). El CRUD no debe crear
> dos planes habilitados con el mismo `Plan`.
>
> Columnas estándar del dominio: `bHabilitado`, `FechaCreacion`, `UsuarioCreacion`,
> `FechaModificacion`, `UsuarioModificacion`.

### `PlanSuscripcionPermiso` ⚑ (opcional/futuro, catálogo global)
Tabla puente global para definir permisos/módulos por plan solo si más adelante
se decide vender planes con capacidades funcionales distintas. Con la decisión
actual, los planes se diferencian por **límite de usuarios/trabajadores**, por
lo que el alta estándar de empresa puede sembrar el mismo set funcional base
para todos los planes habilitados y controlar únicamente el cupo por
`SuscripcionTenant.LimiteUsuarios`.

- `PlanSuscripcionId` (FK a `PlanSuscripcion`)
- `PermisoId` (FK a `Permiso`)
- `Scope` (`own` / `department` / `tenant`; alcance máximo permitido por el plan para ese permiso)

> Restricción: combinación única `(PlanSuscripcionId, PermisoId, Scope)` entre
> habilitados.
>
> Uso futuro: si el negocio activa planes por capacidades, al crear una empresa
> desde Super Admin la BL podrá tomar el `PlanSuscripcionId`, leer
> `PlanSuscripcionPermiso` y usarlo como catálogo permitido para sembrar
> `RolPermiso`. Mientras los planes sean solo por cupo, esta tabla puede quedar
> vacía.
>
> Si `PlanSuscripcionId` está NULL por migración legacy, la BL puede caer a una
> política compatible: resolver por `SuscripcionTenant.Plan` o permitir el set
> completo hasta que el Super Admin regularice la suscripción.

---

## 4. Estado de pago del proyecto (admin del tenant) ✅

> Es la información interna del tenant: cuando un proyecto se cierra,
> administración marca si el cliente final pagó. Decidido **no crear tabla
> aparte** por ahora; se agregan campos directamente al `Proyecto`.
> Desde el bloque 25 (`FacturaCliente`), estos campos se consideran
> **resumen consolidado**: si existen facturas de cliente, la fuente primaria
> del pago vive en `FacturaCliente` y la BL recalcula el resumen del proyecto.
> Si un proyecto no tiene facturas todavía, administración puede mantener esta
> marca operativa simple directamente.

### Campos a agregar a `Proyecto` (cuando llegue su turno)
- `EstadoPagoCliente` (`Pendiente` / `PagadoParcial` / `Pagado` / `NoCobrado`)
- `FechaPagoCliente` (NULL si no se ha cobrado)
- `MontoCobrado` (NUMERIC; admite abonos parciales)
- `NotasPago` (libre)

> Solo es modificable cuando el proyecto está en estado `Cerrado` o
> `EnRevision`. La acción "marcar pagado" requiere permiso (a definir
> cuando se cierre el RBAC) y queda en `AuditLog`.

---

## 5. Usuario y Departamento ✅

### `Departamento`
- `Nombre`
- `Codigo` (libre, ej: `COM`, `PROD`, `BOD`)
- `Descripcion`
- `JefeDepartamentoId` (opcional, FK a `Usuario`)

> Restricción: `Nombre` único por tenant entre los habilitados.
> Estructura plana (sin sub-departamentos por ahora).

### `Usuario` ⚑ (`TenantId` nullable; NULL = Super Admin)
- `TenantId`
- `Email`
- `NombreCompleto`
- `Rut` (opcional)
- `Cargo` (título visible)
- `Telefono`, `Celular`
- `FotoUrl` (opcional)
- `IdiomaPreferido` (default `'es-CL'`)
- `ZonaHoraria` (default `'America/Santiago'`)

Seguridad y autenticación:
- `PasswordHash`
- `PasswordCambiadoEn`
- `bDebeCambiarPassword` (1/0)
- `IntentosFallidos` (contador)
- `BloqueadoHasta` (timestamp)
- `TokenInvitacion`, `TokenInvitacionExpira` (preparados para flujo futuro de activación por mail)
- `UltimoAcceso`, `UltimaIp`
- `bEsSuperAdmin` (1/0)

Estado:
- `EstadoUsuario` (`Invitado` / `Activo` / `Bloqueado` / `Suspendido`)

> **Únicos**: `Email` único por tenant; `Rut` único por tenant cuando exista.

> **Política de bloqueo**: 5 intentos fallidos consecutivos ⇒ `Bloqueado` por 15 minutos (auto-desbloqueo).

> **Modo desarrollo (actual)**: al crear un usuario el admin pone `Email` + clave inicial = el mismo email; queda `EstadoUsuario = 'Activo'` y `bDebeCambiarPassword = 1` para forzar cambio en primer login. **No** se envía mail.

> **Modo producción (futuro, ya soportado por el esquema)**: usuario nuevo ⇒ `EstadoUsuario = 'Invitado'`, se genera `TokenInvitacion` con expiración, se envía mail con link de activación. No requiere cambios de BD para activarlo.

> **2FA**: fuera de alcance por ahora.

### `UsuarioDepartamento` (N:N)
- `UsuarioId`
- `DepartamentoId`
- `bEsPrincipal` (1/0; un usuario puede tener varios departamentos pero uno marcado como principal)

> Restricción: combinación única `(UsuarioId, DepartamentoId)` entre los habilitados.

---

## 7. RBAC: Permiso, Rol, RolPermiso, UsuarioRol ✅

### `Permiso` ⚑ (catálogo global, sin `TenantId`)
- `Codigo` (único, ej: `cotizacion.view`)
- `Recurso` (ej: `cotizacion`)
- `Accion` (ej: `view`, `create`, `edit`, `approve`, `close`, `export`, `audit`)
- `Descripcion`

> Sembrado por el sistema. Solo el Super Admin puede agregar nuevos.

### `Rol` (por tenant, editable por el admin del tenant)
- `Nombre`
- `Codigo` (libre, ej: `JEFE_TALLER`)
- `Descripcion`
- `bEsAdminTenant` (1/0; admin total del tenant)
- `bEsRolSistema` (1/0; marca los roles seedeados automáticamente al crear el tenant)

> Restricción: `Nombre` único por tenant entre los habilitados.
> El admin del tenant tiene una vista para editar permisos y scopes de cada rol.

> **Roles base (seed automático al crear un tenant nuevo)**:
> - `AdminTenant` — admin total de la empresa (`bEsAdminTenant = 1`).
> - `Comercial` — oportunidades, cotizaciones (scope propio/departamento).
> - `JefeTaller` — proyectos, tareas, partes de horas, máquinas.
> - `Operario` — fichaje de horas y uso de máquina sobre tareas asignadas.
> - `Comprador` — órdenes de compra y proveedores.
> - `Bodeguero` — inventario, recepción de OC, vales de bodega.
> - `Contador` — vista de reportes financieros, marca pagos.
>
> Cada uno se siembra con un set de permisos por defecto sensato; el admin
> del tenant puede agregarles o quitarles permisos.

> **Edición / borrado**:
> - Los roles del sistema (`bEsRolSistema = 1`) son **editables** por el admin
>   del tenant (puede ajustar permisos, scopes, nombre y descripción).
> - **No son borrables** desde la UI para evitar dejar usuarios sin rol o
>   bloquear flujos básicos. Si el tenant no quiere usar uno, lo deshabilita
>   vía `bHabilitado = 0` (borrado lógico estándar) y deja de aparecer en los
>   selectores.
> - Los roles creados por el tenant (`bEsRolSistema = 0`) sí pueden borrarse
>   lógicamente sin restricciones.

### `RolPermiso`
- `RolId`
- `PermisoId`
- `Scope` (`own` / `department` / `tenant`) — corresponde a *propios / departamento / todos* en la UI.

> Restricción: combinación única `(RolId, PermisoId, Scope)` entre los habilitados.
> Un rol puede tener el mismo permiso con varios scopes; aplica el más amplio.

### `UsuarioRol` (N:N)
- `UsuarioId`
- `RolId`

> Restricción: combinación única `(UsuarioId, RolId)` entre los habilitados.

---

## 6. Tenant y DireccionTenant ✅

### `Tenant` ⚑ (global, sin `TenantId`)
Identidad:
- `RazonSocial`
- `NombreFantasia`
- `Rut`, `DigitoVerificador`
- `Giro`
- `Slug` (único; referencia interna por ahora; podría usarse a futuro como subdominio)
- `LogoUrl` (opcional)

Contacto comercial principal:
- `EmailContacto`
- `Telefono`
- `SitioWeb` (opcional; URL o dominio corporativo — **único campo** para presencia web del tenant)

Contacto técnico (responsable interno del sistema):
- `ContactoTecnicoNombre`
- `ContactoTecnicoEmail`
- `ContactoTecnicoTelefono`

Defaults heredables a usuarios:
- `IdiomaDefault` (default `'es-CL'`)
- `ZonaHorariaDefault` (default `'America/Santiago'`)

Metadata:
- `FechaActivacion`
- `Notas` (libre, visible solo al Super Admin)

> El plan, monto, estado activo/pausado y fechas de cobro **no** viven aquí:
> están en `SuscripcionTenant` (separado para mantener historial si cambian).
> No se incluyen colores corporativos por ahora: el sistema usa una paleta
> única para todos los tenants.

### `DireccionTenant` ⚑ (N por tenant; global, apunta al `Tenant`)
Una empresa puede tener una casa matriz que factura, sucursales y
direcciones de despacho/ODT diferentes.

- `TenantId`
- `TipoDireccion` (`Facturacion` / `CasaMatriz` / `Sucursal` / `ODT` / `Otra`)
- `Calle`, `Numero`, `Departamento`
- `Region`, `Comuna` *(varchar; constantes del proyecto, no tablas BD)*
- `Pais` (default `'Chile'`)
- `bEsPrincipal` (1/0; solo una principal por tenant)
- `Notas`

---

## 8. UnidadMedida ✅

### `UnidadMedida`
- `Codigo` (corto, estándar internacional/Chile, **no editable** una vez creado)
- `Nombre` (editable: `Kilogramo`, `Metro`, etc.)
- `Tipo` (`Peso` / `Longitud` / `Area` / `Volumen` / `Tiempo` / `Cantidad` / `Otro`)
- `Decimales` (entero, default `2`; cuántos decimales muestra la UI)

> **Restricción**: `Codigo` único por tenant entre los habilitados (mayusc.).
> El admin del tenant puede crear nuevas unidades si lo necesita; el sistema
> nunca permite editar el `Codigo` para no romper referencias en cotizaciones.

> **Seed automático al crear un tenant** (siguiendo nomenclatura estándar):
> | Código | Nombre | Tipo | Decimales |
> |---|---|---|---|
> | `UN` | Unidad | Cantidad | 0 |
> | `KG` | Kilogramo | Peso | 2 |
> | `TON` | Tonelada | Peso | 3 |
> | `M` | Metro | Longitud | 2 |
> | `M2` | Metro cuadrado | Area | 2 |
> | `M3` | Metro cúbico | Volumen | 3 |
> | `LT` | Litro | Volumen | 2 |
> | `HR` | Hora | Tiempo | 2 |
> | `DIA` | Día | Tiempo | 2 |
> | `GL` | Global / Suma alzada | Cantidad | 0 |

---

## 11. Oportunidad de Negocio + Flujo de Aprobación + Feriados ✅

> **Concepto**: la `Oportunidad` es la etapa **anterior a la cotización
> formal**. Es el momento en que el comercial le dice al jefe "¿vale la pena
> cotizar este trabajo o no?". El flujo de aprobación interno es el go/no-go
> que valida si la maestranza invertirá tiempo en armar una cotización
> detallada (siguiente bloque).

### `Oportunidad`
Identidad:
- `Codigo` (correlativo `OP-YYYY-####`, reinicia por año)
- `Titulo` (renombrado desde `Nombre`)
- `Descripcion` (libre)
- `ClienteId` (FK **obligatoria**)
- `ContactoClienteId` (FK opcional; precarga desde el contacto principal del cliente, editable)
- `TelefonoContacto` (snapshot, editable; precarga desde el contacto)
- `CodigoReferencia` (libre; útil para número de licitación, OC del cliente, referencia interna, etc.)

Origen y responsable:
- `OrigenOportunidadId` (FK a `OrigenOportunidad`)
- `OrigenDetalle` (libre)
- `DepartamentoId` (FK opcional)
- `ResponsableId` (FK al usuario comercial)

Económico (visible al revisor para dimensionar el negocio antes de cotizar):
- `MontoEstimadoCliente` (NUMERIC; valor del trabajo / licitación)
- `CostoEstimadoInterno` (NUMERIC; costo aproximado para nosotros)
- `MargenEstimado` (NUMERIC; calculado por la BL = `MontoEstimadoCliente − CostoEstimadoInterno`)
- `MargenPorcentaje` (NUMERIC; calculado por la BL)
- `Moneda` (default `'CLP'`)

Plazos:
- `PlazoRespuesta` (DATE; fecha límite de respuesta interna)
- `PlazoEjecucionDiasHabiles` (entero)
- `FechaEstimadaInicio` (DATE)
- `FechaEstimadaEntrega` (DATE; calculada por la BL = `FechaEstimadaInicio + PlazoEjecucionDiasHabiles` saltando feriados)

Estado y cierre:
- `Estado` (`Borrador` / `EnFlujoAprobacion` / `Aprobada` / `Enviada` / `Ganada` / `Perdida` / `Descartada`)
- `MotivoCierreId` (FK a `MotivoCierreOportunidad`, obligatorio en estados de cierre)
- `ComentarioCierre` (libre)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - Solo se puede pasar a `Enviada` si existe `FlujoAprobacionOportunidad`
>   en estado `Aprobado` para esta `Oportunidad`. La BL bloquea la
>   transición.
> - `MotivoCierreId` obligatorio si `Estado` ∈ `{Ganada, Perdida, Descartada}`.
>
> **Adjuntos**: múltiples archivos (PNG, PDF, futuros DWG/CAD) vía tabla
> genérica `Adjunto` (bloque 26) con `EntidadTabla = 'Oportunidad'`.

### `OrigenOportunidad` (catálogo editable por tenant)
- `Nombre` (`Licitación`, `Correo`, `Teléfono`, `Web`, `Referido`, `Visita`...)
- `Descripcion` (libre)

> **Seed inicial**: Licitación, Correo, Teléfono, Web, Referido, Visita.

### `MotivoCierreOportunidad` (catálogo editable por tenant)
- `Nombre`
- `Tipo` (`CierreExitoso` / `CierreFallido`)
- `Descripcion`

> **Seed inicial**:
> - `Adjudicada y firmada` (CierreExitoso)
> - `Cliente desistió` (CierreFallido)
> - `Cliente eligió otra opción` (CierreFallido)
> - `Precio alto` (CierreFallido)
> - `Plazo corto` (CierreFallido)
> - `No calificamos` (CierreFallido)
> - `Decisión interna no avanzar` (CierreFallido)

### `EtapaAprobacionPlantilla` (plantilla única del tenant)
Define en qué orden y por qué departamentos pasa una oportunidad para ser
aprobada antes de poder enviarla. **Una sola plantilla activa por tenant**
(filas en orden); el admin del tenant la edita.

- `Orden` (entero; 1, 2, 3...)
- `DepartamentoId` (FK; qué departamento aprueba)
- `RolRequeridoId` (FK opcional; rol específico dentro del depto)
- `bEsObligatoria` (1/0; si se puede saltar)
- `PlazoMaxHoras` (entero opcional; SLA suave)

> **Restricción**: `Orden` único por tenant entre habilitadas.

### `FlujoAprobacionOportunidad` (instancia por oportunidad)
Se crea cuando la `Oportunidad` pasa de `Borrador` a `EnFlujoAprobacion`.

- `OportunidadId`
- `EstadoFlujo` (`EnCurso` / `Aprobado` / `Rechazado` / `Cancelado`)
- `EtapaActualOrden` (entero)
- `IniciadoPor` (UsuarioId)
- `FechaInicio`
- `FechaCierre` (NULL hasta cerrarse)
- `ResultadoComentario` (libre)

### `PasoFlujoAprobacion` (historial real, N por instancia)
Una fila por cada paso de la plantilla copiado a la instancia, más su
estado real.

- `FlujoAprobacionOportunidadId`
- `Orden`
- `DepartamentoId`
- `RolRequeridoId` (FK opcional)
- `Estado` (`Pendiente` / `Aprobado` / `Rechazado` / `Saltado`)
- `AprobadorId` (UsuarioId; NULL hasta que alguien actúe)
- `FechaAccion`
- `Comentario` (libre)

> Cualquier `Rechazado` cierra el flujo como `Rechazado` y devuelve la
> oportunidad a `Borrador`.

### `Feriado` (por tenant; configurable)
El admin del tenant define los feriados que aplican a su empresa para el
cálculo de días hábiles.

- `Fecha` (DATE)
- `Nombre` (libre, ej: "Año nuevo", "Día del trabajador")
- `bEsRecurrenteAnual` (1/0; si se repite cada año automáticamente)

> **Restricción**: `Fecha` única por tenant entre habilitados (a menos que
> sea recurrente, en cuyo caso la BL valida por `(MMDD)`).
>
> **Seed inicial**: feriados legales de Chile del año en curso, marcados
> recurrentes los que aplican (1 ene, 1 mayo, 18 sep, 19 sep, 25 dic, etc.).

---

## 10. CategoriaManoObra y relacionadas ✅

### `CategoriaManoObra`
Define las categorías de mano de obra y cómo se paga la base de cada una.

- `Nombre` (`Soldador 3G`, `Tornero`, `Pailero`, `Nochero`, `Auxiliar Aseo`...)
- `Codigo` (libre, ej: `SOLD-3G`, `NOCH`)
- `Descripcion` (libre)
- `ModoPago` (`Hora` / `Faena` / `Mensual` / `Mixto`)
- `TarifaBase` (NUMERIC; significado depende del `ModoPago`: monto por hora, por faena o sueldo mensual)
- `Moneda` (default `'CLP'`; admite `'USD'` u otras)

> El sistema usa `ModoPago` para interpretar el cálculo cuando se imputa
> mano de obra real al proyecto.

> **Seed automático al crear un tenant** (editable / inhabilitable):
> - Maestro Soldador
> - Soldador 3G
> - Soldador 6G
> - Tornero
> - Fresador
> - Pailero
> - Armador
> - Ayudante
> - Pintor
> - Nochero
> - Auxiliar de Aseo

### `RecargoCategoriaManoObra` (N por categoría)
La categoría puede tener cualquier cantidad de recargos configurables, en
vez de campos fijos. Cada uno con su nombre, valor y descripción libre.

- `CategoriaManoObraId`
- `Nombre` (libre, ej: "Recargo nocturno", "Hora extra 50%", "Festivo", "Turno B")
- `Porcentaje` (NUMERIC; ej: `0.50` = 50% sobre la tarifa base)
- `Descripcion` (libre, condiciones bajo las que aplica)
- `bEsAutomatico` (1/0; si la BL lo aplica solo según las horas del parte, o
  si requiere marcado manual)

> Restricción: `Nombre` único por categoría entre los habilitados.

### `UsuarioCategoriaManoObra` (N:N)
Un operario puede tener varias categorías (un pailero que también suelda).

- `UsuarioId`
- `CategoriaManoObraId`
- `TarifaOverride` (NUMERIC, opcional; si NULL usa `TarifaBase`. Se interpreta según el `ModoPago` de la categoría)
- `MonedaOverride` (opcional; si NULL hereda de la categoría)
- `bEsPrincipal` (1/0; categoría principal para reportes)
- `bTieneCertificacion` (1/0)
- `DescripcionCertificacion` (libre, opcional; ej: "Soldador calificado AWS D1.1 3G")

> El **certificado en sí** (PDF, imagen) y el **currículum** se suben como
> registros en la tabla genérica `Adjunto` (bloque 26) asociados a la fila
> de `UsuarioCategoriaManoObra` o directo al `Usuario`.

> Restricción: combinación única `(UsuarioId, CategoriaManoObraId)` entre los habilitados.

---

## 9. CategoriaMaterial, Material y MaterialProveedor ✅

### `CategoriaMaterial`
Árbol jerárquico de categorías (cada tenant arma el suyo, no se siembra).

- `Nombre`
- `Codigo` (libre, ej: `ACERO-PLANCHA`)
- `Descripcion`
- `CategoriaPadreId` (NULL si es raíz)

> Restricción: `Nombre` único por tenant dentro del mismo padre, entre los habilitados.

### `Material`
Maestro de SKUs cotizables. Coexisten campos libres y campos estructurados:
el admin completa solo lo que aplique al material.

Identidad:
- `Sku` (único por tenant, mayusc.)
- `Nombre`
- `Descripcion` (libre, especificación general en texto)
- `CategoriaId` (FK opcional)
- `UnidadMedidaId` (FK obligatoria)
- `FotoUrl` (opcional; no prioritario hoy)

Especificaciones técnicas estructuradas (todas opcionales):
- `Norma` (libre, ej: `ASTM A36`, `AISI 304`)
- `Material` (libre, ej: `Acero Carbono`, `Inoxidable`, `Aluminio`)
- `Espesor`, `Largo`, `Ancho`, `Alto`, `Diametro` (NUMERIC)

Comercial:
- `PrecioReferencia` (NUMERIC; actualizado manualmente)
- `MonedaReferencia` (default `'CLP'`)
- `MermaPorcentaje` (default `0`)
- `bEsConsumible` (1/0)
- `bEsInventariable` (1/0; flag opcional, ej: NO para fletes/permisos)

> Restricciones: `Sku` único por tenant entre habilitados.
> Inhabilitar una categoría no inhabilita sus materiales.

### `MaterialProveedor`
N proveedores por material con su precio actual y histórico (Opción B
elegida). Pensado para que el admin pueda "marcar" precios rápidamente,
tipo planilla.

- `MaterialId`
- `ProveedorId`
- `PrecioActual` (NUMERIC)
- `Moneda` (default `'CLP'`)
- `FechaActualizacion` (cuándo se actualizó el `PrecioActual`)
- `CodigoProveedor` (libre; SKU del proveedor para este material)
- `LeadTimeDias` (entero, opcional; días de entrega típicos)
- `bEsPreferido` (1/0; el proveedor por defecto al cotizar)
- `Notas`

> Restricciones: combinación única `(MaterialId, ProveedorId)` entre habilitados.
> Solo un proveedor `bEsPreferido = 1` por material (índice parcial).
>
> El histórico completo de precios queda **fuera de alcance ahora**; cuando lo
> necesitemos creamos `HistorialPrecioProveedor` con `(MaterialProveedorId,
> Fecha, Precio)` append-only.

---

## 12. Cotizacion y LineaCotizacion ✅

> **Concepto**: la `Cotizacion` es la oferta económica formal que se entrega
> al cliente. Puede nacer de **dos orígenes**:
>
> - **`Oportunidad`** — cuando la cotización viene precedida de un go/no-go
>   interno. La oportunidad es la autorización del jefe al comercial para
>   gastar tiempo cotizando: *"ok, dedicale horas; si no lo ganamos, se
>   intentó"*. Es opcional: aplica a licitaciones, leads fríos, casos donde
>   hay que decidir si vale la pena cotizar.
> - **`Directa`** — cuando un cliente trae un requerimiento concreto que
>   se debe cotizar **sí o sí**, sin go/no-go previo (clientes recurrentes,
>   contratos marco, urgencias, recotizaciones).
>
> En ambos casos la cotización **debe pasar por aprobación interna** del
> encargado del área de proyectos antes de enviarse al cliente. La
> diferencia está en si hubo o no oportunidad previa, no en el control de
> calidad de la cotización.
>
> Soporta **versionado**: cuando el cliente pide cambios se crea una
> versión nueva y la anterior pasa a `Actualizada`, manteniendo la
> trazabilidad de la cadena V1 → V2 → V3.
>
> **Inmutabilidad**: si una `Cotizacion` está en `Adjudicada` o
> `Actualizada`, sus líneas son **inmutables** (la BL bloquea edición).

### `Cotizacion` (cabecera)
Identidad y versionado:
- `Codigo` (formato `COT-YYYY-####-V{n}`, reinicia por año)
- `OrigenCotizacion` (`Oportunidad` / `Directa`)
- `OportunidadId` (FK **opcional**; obligatoria solo si `OrigenCotizacion = 'Oportunidad'`)
- `Version` (entero; 1, 2, 3...)
- `bEsBaseline` (1/0; marca la versión base inicial)
- `VersionAnteriorId` (FK opcional a `Cotizacion`; NULL en V1, apunta a la versión previa en V2+)
- `MotivoActualizacion` (TEXT libre; explica por qué se generó esta versión nueva, NULL en V1)

Datos comerciales:
- `Titulo` (libre; suele copiarse del `Titulo` de la `Oportunidad`)
- `Descripcion` (TEXT libre; estilo descripción abierta; aquí el comercial documenta lugar de obra, garantía, alcance, montaje, exclusiones, etc.)
- `FechaEmision` (DATE)
- `ValidezDias` (entero; cuántos días vale la oferta)
- `FechaVencimiento` (DATE; calculada por la BL = `FechaEmision + ValidezDias`)
- `PlazoEjecucionDiasHabiles` (entero)
- `FechaEstimadaInicio`, `FechaEstimadaEntrega` (DATE; calculada por la BL respetando `Feriado`)

Condiciones comerciales:
- `FormaPagoId` (FK nullable a `FormaPago`; condicion comercial pactada)
- `FormaPago` (TEXT snapshot/libre para preservar el texto enviado al cliente)
- `CondicionesComerciales` (TEXT libre)
- `NotasInternas` (TEXT libre; **no** se imprime al cliente)
- `NotasCliente` (TEXT libre; sí se imprime)

### `FormaPago`

Catalogo por tenant para estandarizar condiciones comerciales de cotizaciones y
change orders sin perder el texto historico enviado al cliente.

**CRUD implementado** (bloque 8b del roadmap): repositorio Dapper con guard dinámico
`SoportaTablaAsync` (evita `42P01` si la tabla aún no se migró), servicio BL con
validaciones (Tipo, cuotas, anticipo, código único case-insensitive, bloqueo de
borrado para formas sistema y cotizaciones activas), controller MVC (`FormaPago/
{Index,Listar,Obtener,Guardar,Eliminar}`), vista Razor + Bootstrap + JS usando
`Generic.js`, menú lateral en sección Sistema. Script de migración:
`sql/07-forma-pago.sql`.

- `Codigo` (varchar 40; unico por tenant entre habilitados)
- `Nombre` (varchar 120)
- `Descripcion` (TEXT)
- `Tipo` (`Contado` / `Credito` / `Anticipo` / `ContraEntrega` / `Mixta` / `Otro`)
- `DiasVencimiento` (integer nullable; usado para credito)
- `PorcentajeAnticipo` (numeric 9,4 nullable; 0 a 100)
- `NumeroCuotas` (integer nullable/default 1)
- `IntervaloDiasCuotas` (integer nullable)
- `TextoPlantilla` (TEXT nullable; texto sugerido para el snapshot)
- `Orden`, `bEsFormaSistema`, `bHabilitado` y auditoria

Seeds base por tenant: `CONTADO`, `CREDITO_30`,
`ANTICIPO_50_SALDO_ENTREGA`, `ANTICIPO_30_SALDO_ENTREGA`, `OTRO`.

Cálculos económicos (todos en `Moneda`, default `'CLP'`):
- `Moneda` (default `'CLP'`)
- `SubtotalLineas` (NUMERIC; suma de `LineaCotizacion.Subtotal`)
- `OverheadPorcentaje` (NUMERIC NULL; opcional)
- `MontoOverhead` (NUMERIC NULL; calculado)
- `ImprevistosPorcentaje` (NUMERIC NULL; opcional)
- `MontoImprevistos` (NUMERIC NULL; calculado)
- `MargenPorcentaje` (NUMERIC NULL; opcional)
- `MontoMargen` (NUMERIC NULL; calculado)
- `SubtotalFinal` (NUMERIC; subtotal de líneas + overhead + imprevistos + margen)
- `bEsExentoIVA` (1/0; default 0)
- `TasaIVA` (NUMERIC NULL; snapshot al momento de la cotización; NULL si `bEsExentoIVA = 1`)
- `MontoIVA` (NUMERIC; 0 si exento)
- `TotalConIVA` (NUMERIC; igual a `SubtotalFinal` si exento)

> **⚠️ Pendiente para conversar con el cliente final cuando cerremos más
> frentes**: validar si efectivamente quiere usar `OverheadPorcentaje`,
> `ImprevistosPorcentaje` y `MargenPorcentaje` en la cabecera, o prefiere
> manejarlos solo como líneas `Indirecto`. Por eso quedan **opcionales
> (NULL)** en el esquema; si finalmente no los usa quedan vacíos sin
> impactar nada, y si los usa los llena.

Estado y aprobación:
- `Estado` (`Borrador` / `EnEvaluacion` / `Enviada` / `Adjudicada` / `Perdida` / `Descartada` / `Actualizada`)
- `AprobadorInternoId` (FK a `Usuario`; NULL hasta aprobación)
- `FechaAprobacionInterna`
- `ComentarioAprobacionInterna` (libre)
- `FechaEnvioCliente`
- `EnviadaPorId` (FK a `Usuario`)
- `FechaRespuestaCliente`
- `ContactoClienteRespondioId` (FK opcional a `ContactoCliente`)

> **Estados explicados**:
> - `Borrador`: el comercial la está armando, editable libremente.
> - `EnEvaluacion`: pasó al aprobador interno (aprobación simple, un solo aprobador asignado).
> - `Enviada`: aprobada internamente y entregada al cliente.
> - `Adjudicada`: el cliente la aceptó; dispara la creación del `Proyecto` (bloque 13).
> - `Perdida`: el cliente la rechazó.
> - `Descartada`: anulada internamente sin envío o sin respuesta.
> - `Actualizada`: se generó una versión nueva que la reemplaza; queda como histórico inmutable.

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - Coherencia `OrigenCotizacion` ↔ `OportunidadId`: si `OrigenCotizacion = 'Oportunidad'` ⇒ `OportunidadId IS NOT NULL`; si `OrigenCotizacion = 'Directa'` ⇒ `OportunidadId IS NULL` (BL).
> - **La aprobación interna es obligatoria en ambos orígenes.** Solo se puede pasar a `Enviada` si `AprobadorInternoId` y `FechaAprobacionInterna` están seteados (BL). El encargado del área de proyectos revisa toda cotización antes de que vaya al cliente, exista o no una oportunidad previa.
> - Una vez `Adjudicada` o `Actualizada`, no se pueden modificar sus líneas (BL).
> - Solo una versión activa por **cadena de versionado** puede estar en `Estado IN (Borrador, EnEvaluacion, Enviada)` a la vez (la versión "viva"); las demás deben estar `Adjudicada`, `Perdida`, `Descartada` o `Actualizada`. La cadena se identifica por `OportunidadId` cuando existe; en cotizaciones directas, por la cadena `VersionAnteriorId`.
>
> **Aprobación interna**: se decidió **aprobador único simple** (no se reusa
> el flujo `EtapaAprobacionPlantilla` de la oportunidad). Si en el futuro se
> requiere flujo multi-etapa para cotizaciones, se replica el patrón.
>
> **Adjuntos**: múltiples archivos (planos, anexos técnicos, PDF firmado por
> el cliente) vía tabla genérica `Adjunto` (bloque 26) con
> `EntidadTabla = 'Cotizacion'`.

### `LineaCotizacion`
Unidad mínima del presupuesto. Permite mezclar tipos heterogéneos en la
misma cotización.

Identidad:
- `CotizacionId`
- `Orden` (entero; orden visual)
- `TipoLinea` (`Material` / `ManoObra` / `Subcontrato` / `Consumible` / `Indirecto`)
- `Descripcion` (libre, obligatoria; lo que efectivamente se imprime)

> **Nota**: `Maquina` no es un `TipoLinea` cotizable. Las máquinas son
> recurso interno de la maestranza y no se cobran al cliente como línea
> separada (su costo va implícito en margen / overhead). Si una tarea
> requiere una máquina específica, se documenta en `Descripcion` libre y
> se trackea operacionalmente vía `OrdenTrabajo.MaquinaId` (bloque 13) y
> `MachineBooking` / `MachineUsage` (bloque 18).

Referencias FK opcionales según `TipoLinea` (todas nullables, la BL valida coherencia):
- `MaterialId` (FK; cuando `TipoLinea IN (Material, Consumible)`)
- `CategoriaManoObraId` (FK; cuando `TipoLinea = ManoObra`)
- `ProveedorId` (FK; cuando `TipoLinea IN (Subcontrato, Material)` para snapshot del proveedor previsto)

Cantidad y precio:
- `UnidadMedidaId` (FK obligatoria)
- `Cantidad` (NUMERIC)
- `PrecioUnitario` (NUMERIC)
- `MermaPorcentaje` (NUMERIC; default 0)
- `DescuentoPorcentaje` (NUMERIC; default 0)
- `Subtotal` (NUMERIC; calculado por la BL = `Cantidad × PrecioUnitario × (1 + Merma) × (1 − Descuento)`)
- `Moneda` (hereda de `Cotizacion.Moneda`)

Trazabilidad de la estimación (clave para el bloque 15 `ReferenciaPresupuesto`):
- `EstimadoPorId` (FK a `Usuario`; quién puso el precio)
- `FuentePrecio` (`Catalogo` / `CotizacionProveedor` / `Historico` / `Manual`)
- `FechaEstimacion`
- `Supuestos` (TEXT libre; supuestos bajo los que se estimó)
- `Notas` (TEXT libre)

> **Restricciones**:
> - Combinación única `(CotizacionId, Orden)` entre habilitadas.
> - La BL valida que la FK específica del tipo esté presente cuando aplica
>   (ej: `TipoLinea = Material` exige `MaterialId`); las líneas tipo
>   `Indirecto` no requieren FK específica.
> - Inmutables si la cabecera está en `Adjudicada` o `Actualizada`.

---

## 13. Proyecto, Tareas, Órdenes de Trabajo y Bitácora ✅

> **Concepto**: el `Proyecto` nace cuando una `Cotizacion` pasa a
> `Adjudicada` (creación **manual** con botón, no automática, para que el
> jefe de proyecto pueda ajustar fechas y responsables antes). Es el
> contenedor de la ejecución real.
>
> Estructura jerárquica:
> - `Proyecto` (1) → `TareaProyecto` (N) — fases macro / flujos.
> - `TareaProyecto` (1) → `OrdenTrabajo` (N) — unidades ejecutables (ODT).
> - `OrdenTrabajo` (N) ↔ `Usuario` (N) vía `OrdenTrabajoAsignacion` — los
>   operarios asignados ven las ODTs en su Kanban personal.
>
> Bitácora del proyecto: registro append-only de avances diarios con
> visibilidad configurable (privada / proyecto / cliente).

### `Proyecto`

Identidad y origen:
- `Codigo` (correlativo `PRY-YYYY-####`, reinicia por año)
- `Nombre` (libre)
- `Descripcion` (TEXT libre)
- `CotizacionId` (FK obligatoria a la cotización adjudicada)
- `OportunidadId` (FK **opcional**; copiada de la cotización si esta tuvo origen `Oportunidad`, NULL si la cotización fue `Directa`)
- `ClienteId` (FK obligatoria; copiada de la cotización — y de la oportunidad si existe)
- `ContactoClienteId` (FK opcional)

Responsables:
- `JefeProyectoId` (FK a `Usuario`; **obligatorio** desde la creación)
- `DepartamentoId` (FK; default desde la oportunidad)

Plazos:
- `FechaInicioPlanificada` (DATE)
- `FechaTerminoPlanificada` (DATE)
- `FechaInicioReal` (DATE NULL; se setea al pasar al estado en ejecución)
- `FechaTerminoReal` (DATE NULL; se setea al pasar a un estado final)

Estado:
- `EstadoProyectoId` (FK a `EstadoProyecto`)
- `MotivoPausa` (libre, opcional)
- `MotivoCancelacion` (libre, opcional)

Económico (snapshot al adjudicar):
- `MontoAdjudicado` (NUMERIC; copiado de `Cotizacion.TotalConIVA`)
- `Moneda` (default `'CLP'`)
- `bEsExentoIVA` (1/0)

Estado de pago del cliente (campos pre-acordados en bloque 4):
- `EstadoPagoCliente` (`Pendiente` / `PagadoParcial` / `Pagado` / `NoCobrado`; default `Pendiente`)
- `FechaPagoCliente` (DATE NULL)
- `MontoCobrado` (NUMERIC; default 0; admite abonos parciales)
- `NotasPago` (TEXT libre)

> Normalización: cuando existan `FacturaCliente` habilitadas, estos campos son
> resumen derivado por BL desde esas facturas; no son una segunda fuente
> primaria de pago.

Lugar de ejecución:
- `DireccionClienteId` (FK opcional a `DireccionCliente`)
- `LugarLibre` (TEXT libre, opcional)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - `CotizacionId` único entre habilitados (una cotización adjudicada genera **un solo** proyecto).
> - `EstadoPagoCliente` solo modificable cuando el proyecto está en estado final o de revisión (BL); cambios quedan en `AuditLog`.
> - Cuando el proyecto pasa a un `EstadoProyecto` con `bEsEstadoFinal = 1` y código `CANCELADO`, la BL marca todas las tareas y ODTs no completadas como canceladas con motivo `"Proyecto cancelado"`.
> - Transiciones de estado validadas por la BL.
>
> **Adjuntos**: planos, fotos de avance, actas, vía tabla `Adjunto` con `EntidadTabla = 'Proyecto'`.

### `EstadoProyecto` (catálogo editable por tenant)

- `Codigo` (único por tenant entre habilitados, no editable; ej: `PLANIFICADO`)
- `Nombre` (editable)
- `Orden` (entero; orden visual en Kanban)
- `bEsEstadoSistema` (1/0; los seedeados son editables pero **no borrables**, mismo patrón que `Rol.bEsRolSistema`)
- `bEsEstadoFinal` (1/0; marca estados terminales)
- `Color` (libre, opcional; usado por la vista Kanban)
- `Descripcion` (libre)

> **Seed inicial al crear un tenant**:
> | Código | Nombre | Orden | bEsEstadoFinal | Color sugerido |
> |---|---|---|---|---|
> | `PLANIFICADO` | Planificado | 1 | 0 | gris |
> | `EN_EJECUCION` | En ejecución | 2 | 0 | azul |
> | `PAUSADO` | Pausado | 3 | 0 | amarillo |
> | `EN_REVISION` | En revisión | 4 | 0 | naranja |
> | `CERRADO` | Cerrado | 5 | 1 | verde |
> | `CANCELADO` | Cancelado | 6 | 1 | rojo |

### `TareaProyecto`

Concepto: fase macro o flujo dentro del proyecto. Las tareas **no se
trabajan directamente**; cuelgan ODTs que son las unidades operativas.

- `ProyectoId` (FK obligatoria)
- `Codigo` (libre, opcional; ej: `T-001`, `FAB-ESTRUCTURA`)
- `Nombre` (libre)
- `Descripcion` (TEXT libre)
- `Orden` (entero; orden visual dentro del proyecto)
- `ResponsableId` (FK a `Usuario`; jefe de la tarea, puede ser distinto al jefe del proyecto)
- `DepartamentoId` (FK opcional)
- `FechaInicioPlanificada`, `FechaTerminoPlanificada` (DATE)
- `FechaInicioReal`, `FechaTerminoReal` (DATE NULL)
- `HorasEstimadas` (NUMERIC)
- `HorasReales` (NUMERIC; por ahora campo operativo actualizado por el
  responsable/BL del módulo. Si en el futuro se implementa `ParteHoras`,
  pasará a recalcularse desde partes aprobados)
- `PorcentajeAvance` (NUMERIC 0–100; declarado a mano por el responsable)
- `Estado` (`Pendiente` / `EnCurso` / `Bloqueada` / `Completada` / `Cancelada`)
- `MotivoBloqueo` (libre, NULL salvo en `Bloqueada`)
- `bEsHito` (1/0; marca tareas-hito / entregables intermedios)

> **Restricciones**:
> - Combinación única `(ProyectoId, Codigo)` entre habilitadas cuando `Codigo` no es NULL.
> - `HorasReales` no se edita a mano (BL).
> - No se puede pasar a `Completada` si el proyecto está cancelado o pausado.

### `OrdenTrabajo` (ODT)

Unidad ejecutable real. Hereda contexto de la tarea madre, pero tiene su
propio ciclo de vida y su propio Kanban.

- `Codigo` (correlativo global del tenant `ODT-YYYY-####`)
- `TareaProyectoId` (FK obligatoria)
- `ProyectoId` (FK obligatoria; redundante, indexada para queries del Kanban personal del operario)
- `Titulo` (libre)
- `Descripcion` (TEXT libre)
- `EstadoOrdenTrabajoId` (FK a `EstadoOrdenTrabajo`)
- `Prioridad` (`Baja` / `Normal` / `Alta` / `Urgente`; default `Normal`)
- `FechaInicioPlanificada`, `FechaTerminoPlanificada` (DATE)
- `FechaInicioReal`, `FechaTerminoReal` (DATE NULL)
- `HorasEstimadas` (NUMERIC)
- `HorasReales` (NUMERIC; por ahora campo operativo actualizado por el
  responsable/BL del módulo. Si en el futuro se implementa `ParteHoras`,
  pasará a recalcularse desde partes aprobados)
- `ResponsablePrincipalId` (FK a `Usuario`; el "dueño" de la ODT)
- `MaquinaId` (FK opcional a `Activo`, bloque 17; si la ODT requiere una máquina específica)
- `bEsHito` (1/0)
- `Notas` (TEXT libre)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - El `ResponsablePrincipalId` debe existir también en `OrdenTrabajoAsignacion` con `Rol = 'Principal'` (BL mantiene la consistencia).
> - No se puede pasar a un estado final si su proyecto está cancelado.
>
> **Adjuntos**: planos de detalle, fotos del trabajo, vía tabla `Adjunto` con `EntidadTabla = 'OrdenTrabajo'`.

### `EstadoOrdenTrabajo` (catálogo editable por tenant)

Mismo patrón que `EstadoProyecto`. Permite a cada tenant tener su propio
Kanban de ODTs distinto al de proyectos.

- `Codigo` (único por tenant entre habilitados, no editable)
- `Nombre` (editable)
- `Orden` (entero)
- `bEsEstadoSistema` (1/0)
- `bEsEstadoFinal` (1/0)
- `Color` (libre, opcional)
- `Descripcion` (libre)

> **Seed inicial al crear un tenant**:
> | Código | Nombre | Orden | bEsEstadoFinal | Color sugerido |
> |---|---|---|---|---|
> | `PENDIENTE` | Pendiente | 1 | 0 | gris |
> | `EN_CURSO` | En curso | 2 | 0 | azul |
> | `PAUSADA` | Pausada | 3 | 0 | amarillo |
> | `EN_REVISION` | En revisión | 4 | 0 | naranja |
> | `COMPLETADA` | Completada | 5 | 1 | verde |
> | `CANCELADA` | Cancelada | 6 | 1 | rojo |

### `OrdenTrabajoAsignacion` (N:N operarios asignados a una ODT)

- `OrdenTrabajoId` (FK obligatoria)
- `UsuarioId` (FK obligatoria)
- `Rol` (`Principal` / `Apoyo`)
- `FechaAsignacion`
- `AsignadoPorId` (FK a `Usuario`; quién hizo la asignación)
- `Notas` (libre, opcional)

> **Restricciones**:
> - Combinación única `(OrdenTrabajoId, UsuarioId)` entre habilitadas.
> - Solo un registro con `Rol = 'Principal'` por ODT (índice parcial).
> - El `Principal` debe coincidir con `OrdenTrabajo.ResponsablePrincipalId`.
>
> **Lógica del Kanban personal**: cada operario, al entrar a su perfil, ve
> todas las ODTs donde aparece en `OrdenTrabajoAsignacion` (cualquier rol)
> y cuya `EstadoOrdenTrabajo` no sea final, agrupadas por columna de
> estado.

### `BitacoraProyecto` (registro de avances diarios, append-only)

- `ProyectoId` (FK obligatoria)
- `OrdenTrabajoId` (FK opcional; si la entrada refiere a una ODT específica)
- `TareaProyectoId` (FK opcional; si refiere a una tarea sin ODT específica)
- `ChangeOrderId` (FK opcional; si la entrada refiere a una CO específica — agregada en bloque 14)
- `Fecha` (DATE; el día al que se refiere el avance reportado)
- `AutorId` (FK a `Usuario`; el responsable del avance reportado, puede ser distinto al usuario logueado — ej: un operario que no usa el sistema)
- `RegistradoPorId` (FK a `Usuario`; el usuario logueado que efectivamente cargó la entrada, para auditoría)
- `TipoEntradaBitacoraId` (FK a `TipoEntradaBitacora`)
- `Visibilidad` (`Privada` / `Proyecto` / `Cliente`)
- `Titulo` (libre, opcional)
- `Contenido` (TEXT libre, obligatorio)
- `HorasReportadas` (NUMERIC opcional; informativo; no genera costo real ni
  `ReferenciaPresupuesto`. Si en el futuro se implementa `ParteHoras`, este
  campo seguirá siendo solo bitácora narrativa)
- `bFueEditada` (1/0; flag de edición posterior)
- `FechaUltimaEdicion`
- `EditadaPorId` (FK a `Usuario`)

> **Visibilidad explicada**:
> - `Privada`: solo el `AutorId` (y el `RegistradoPorId` si es distinto) la ven. Bloc de notas personal.
> - `Proyecto`: visible a todos los usuarios con acceso al proyecto.
> - `Cliente`: visible al proyecto **y** marcada como exportable a futuro portal cliente (hoy sin uso, campo preparado).
>
> **Política de edición y borrado** (acordada):
> - **Nunca se elimina**, ni siquiera el mismo día. La BL bloquea el DELETE / borrado lógico para usuarios normales (excepción: Super Admin para corrección de datos).
> - **Editable solo por el `AutorId` el mismo día de creación**. Después es append-only.
> - Cada edición prende `bFueEditada = 1` y registra `FechaUltimaEdicion` + `EditadaPorId`.
> - Para corregir una entrada vieja se crea una **nueva entrada** tipo `Correccion` mencionando la anterior en el `Contenido` (no se modela tabla extra de corrección, simplicidad).
>
> **Frecuencia**: registrar bitácora **es voluntario**. La empresa define
> internamente si exige informe diario; el sistema no fuerza nada en BD.
>
> **Adjuntos**: una entrada puede tener N fotos / archivos vía tabla
> `Adjunto` con `EntidadTabla = 'BitacoraProyecto'` (típicamente fotos del
> avance del día o de incidentes).

### `TipoEntradaBitacora` (catálogo editable por tenant)

- `Codigo` (único por tenant entre habilitados, no editable; ej: `INFORME_DIARIO`)
- `Nombre` (editable)
- `bEsTipoSistema` (1/0; los seedeados editables, no borrables)
- `Descripcion` (libre)

> **Seed inicial al crear un tenant**:
> - `INFORME_DIARIO` — Informe diario
> - `AVANCE` — Avance puntual
> - `INCIDENTE` — Incidente
> - `NOTA_INTERNA` — Nota interna
> - `COMUNICACION_CLIENTE` — Comunicación con el cliente
> - `HITO` — Hito alcanzado
> - `CORRECCION` — Corrección de entrada anterior

---

## 14. ChangeOrder y LineaChangeOrder ✅

> **Concepto**: una `ChangeOrder` (Orden de Cambio, "CO") es una
> modificación formal del alcance de un `Proyecto` ya en ejecución,
> solicitada por el cliente o gatillada internamente por imprevistos en
> obra. Agrega y/o quita trabajo respecto del alcance original
> (la cotización adjudicada), con su propio impacto en monto y plazo, y
> requiere aprobación interna y del cliente antes de ejecutarse.
>
> **¿Por qué tabla aparte y no una nueva versión de la cotización?** La
> `Cotizacion` queda congelada al adjudicarse (genera el proyecto y se
> vuelve **baseline**). Los cambios posteriores son trazables como COs
> independientes, cada una firmable por el cliente, y se acumulan al
> presupuesto original.
>
> **Adiciones y deducciones en una sola CO**: una misma CO puede mezclar
> líneas que **agregan** trabajo (`bEsAdicion = 1`) y líneas que **quitan**
> trabajo (`bEsAdicion = 0`, ej: el cliente pide ahorro, decide no incluir
> el pintado final). El `Subtotal` calculado lleva el signo según el flag,
> y el `TotalConIVA` puede ser negativo (descuento neto al proyecto).
>
> **Trazabilidad financiera (`AGENT.md §4.5`)**: cada `LineaChangeOrder`
> aprobada se vuelve **baseline secundario**. En el bloque 15
> (`ReferenciaPresupuesto`), todo costo real se enlazará a una
> `LineaCotizacion` **o** a una `LineaChangeOrder`. Es la regla de oro del
> proyecto.

### `ChangeOrder` (cabecera)

Identidad y origen:
- `Codigo` (correlativo `CO-YYYY-####` global del tenant, reinicia por año)
- `ProyectoId` (FK obligatoria)
- `Numero` (entero; correlativo dentro del proyecto: 1, 2, 3...; redundante con `Codigo` pero útil para imprimir "CO #3 del proyecto PRY-2026-0042")
- `Titulo` (libre)
- `Descripcion` (TEXT libre; descripción del cambio solicitado)
- `Justificacion` (TEXT libre; por qué se hace, qué motivó la solicitud)
- `OrigenSolicitud` (`Cliente` / `Interno` / `Imprevisto` / `Otro`)
- `SolicitadoPorId` (FK a `Usuario`; quién la registró internamente)
- `ContactoClienteSolicitanteId` (FK opcional a `ContactoCliente`; si vino del cliente)
- `FechaSolicitud` (DATE)

Impacto económico (todos en la `Moneda` del proyecto):
- `Moneda` (default heredado del proyecto)
- `SubtotalLineas` (NUMERIC; suma firmada de líneas, puede ser negativo si las deducciones superan a las adiciones)
- `OverheadPorcentaje`, `MontoOverhead` (NUMERIC NULL; opcionales, mismo patrón que `Cotizacion`)
- `ImprevistosPorcentaje`, `MontoImprevistos` (NUMERIC NULL; opcionales)
- `MargenPorcentaje`, `MontoMargen` (NUMERIC NULL; opcionales)
- `SubtotalFinal` (NUMERIC; calculado, puede ser negativo)
- `bEsExentoIVA` (1/0; hereda del proyecto pero editable por si el cambio puntual tiene tratamiento distinto)
- `TasaIVA` (NUMERIC NULL; snapshot)
- `MontoIVA` (NUMERIC; 0 si exento; puede ser negativo si el subtotal es negativo)
- `TotalConIVA` (NUMERIC; puede ser negativo)

Impacto en plazo:
- `DiasAdicionales` (entero; puede ser negativo si acorta plazo, 0 si no afecta plazo)
- `NuevaFechaTerminoEstimada` (DATE; calculada por la BL = `Proyecto.FechaTerminoPlanificada + DiasAdicionales` saltando `Feriado`)

Estado y aprobación:
- `Estado` (`Borrador` / `EnEvaluacion` / `EnviadaCliente` / `Aprobada` / `Rechazada` / `Anulada`)
- `AprobadorInternoId` (FK a `Usuario`; aprobador único simple)
- `FechaAprobacionInterna`
- `ComentarioAprobacionInterna` (libre)
- `FechaEnvioCliente` (DATE NULL)
- `EnviadaPorId` (FK a `Usuario`)
- `FechaRespuestaCliente` (DATE NULL)
- `ContactoClienteRespondioId` (FK opcional a `ContactoCliente`)
- `ComentarioRespuestaCliente` (libre)

Condiciones:
- `FormaPagoId` (FK nullable a `FormaPago`; default: hereda de la cotizacion/proyecto cuando aplique)
- `FormaPago` (TEXT snapshot/libre; default: hereda del proyecto)
- `CondicionesComerciales` (TEXT libre)
- `NotasInternas` (TEXT libre)
- `NotasCliente` (TEXT libre)

> **Estados explicados**:
> - `Borrador`: en construcción, editable libremente.
> - `EnEvaluacion`: en aprobación interna (aprobador único simple).
> - `EnviadaCliente`: aprobada internamente, enviada al cliente.
> - `Aprobada`: el cliente la aceptó. Líneas inmutables. Habilita ejecutar el cambio.
> - `Rechazada`: el cliente la rechazó.
> - `Anulada`: cancelada internamente sin ejecutar (también se usa cuando el cliente pide ajustes antes de aprobar: se anula y se crea una nueva CO; **no se versionan las COs**).
>
> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - `Numero` único por proyecto entre habilitadas.
> - Solo se puede pasar a `EnviadaCliente` si está aprobada internamente (BL).
> - Una vez `Aprobada`, las líneas son **inmutables** (BL).
> - No se puede crear una CO sobre un proyecto en estado final (`Cerrado` o `Cancelado`).
>
> **Lógica al aprobar una CO** (BL):
> - El campo `Proyecto.MontoAdjudicado` queda **inmutable como snapshot original** (baseline). El monto vivo del proyecto se calcula en reportes como `MontoAdjudicado + Σ(TotalConIVA de COs aprobadas)`.
> - Si `DiasAdicionales != 0`, la BL **propone** actualizar `Proyecto.FechaTerminoPlanificada` con `NuevaFechaTerminoEstimada`. La actualización requiere **confirmación manual** del jefe de proyecto (no automática).
> - La generación de `TareaProyecto` y `OrdenTrabajo` derivadas del cambio es **manual** (el jefe las crea), no automática.
> - La aprobación queda registrada en `AuditLog` (bloque 27).
>
> **Adjuntos**: planos modificados, anexos firmados, fotos de obra que justifican imprevistos, vía `Adjunto` con `EntidadTabla = 'ChangeOrder'`.
>
> **Bitácora**: `BitacoraProyecto.ChangeOrderId` (FK opcional, agregada en este bloque) permite asociar entradas de bitácora a una CO específica para registrar conversaciones con el cliente, decisiones de cambio, etc.

### `LineaChangeOrder`

Misma estructura que `LineaCotizacion`, con dos diferencias clave:
- **Flag `bEsAdicion`** que distingue si la línea agrega o quita trabajo del alcance.
- **Trazabilidad opcional al baseline original** vía `LineaCotizacionOrigenId`.

Identidad:
- `ChangeOrderId` (FK obligatoria)
- `Orden` (entero)
- `TipoLinea` (`Material` / `ManoObra` / `Subcontrato` / `Consumible` / `Indirecto`; mismo enum que `LineaCotizacion`)
- `bEsAdicion` (1/0; `1` agrega trabajo, `0` lo quita / "ahorro de presupuesto")
- `Descripcion` (libre, obligatoria)

> **Nota**: igual que `LineaCotizacion`, `Maquina` no es un `TipoLinea`
> cotizable (las máquinas son recurso interno, no se cobran al cliente).

Referencias FK opcionales según `TipoLinea` (mismas reglas que `LineaCotizacion`):
- `MaterialId` (cuando `TipoLinea IN (Material, Consumible)`)
- `CategoriaManoObraId` (cuando `TipoLinea = ManoObra`)
- `ProveedorId` (cuando `TipoLinea IN (Subcontrato, Material)`)

Cantidad y precio:
- `UnidadMedidaId` (FK obligatoria)
- `Cantidad` (NUMERIC; siempre positiva, el signo del impacto lo da `bEsAdicion`)
- `PrecioUnitario` (NUMERIC)
- `MermaPorcentaje`, `DescuentoPorcentaje` (NUMERIC; default 0)
- `Subtotal` (NUMERIC; calculado por la BL: `(Cantidad × PrecioUnitario × (1 + Merma) × (1 − Descuento)) × (bEsAdicion ? +1 : -1)`)
- `Moneda` (hereda de la cabecera)

Trazabilidad:
- `EstimadoPorId` (FK a `Usuario`)
- `FuentePrecio` (`Catalogo` / `CotizacionProveedor` / `Historico` / `Manual`)
- `FechaEstimacion`
- `Supuestos` (TEXT libre)
- `Notas` (TEXT libre)
- `LineaCotizacionOrigenId` (FK opcional a `LineaCotizacion`; si esta línea modifica/anula una línea del baseline original, queda referenciada para análisis de desviación)

> **Restricciones**:
> - Combinación única `(ChangeOrderId, Orden)` entre habilitadas.
> - La BL valida coherencia FK ↔ `TipoLinea` (igual que `LineaCotizacion`).
> - Inmutables si la CO está `Aprobada` o `Anulada`.

### Ajuste a `BitacoraProyecto` (bloque 13)

Se agrega un campo más a la tabla ya cerrada en el bloque 13:
- `ChangeOrderId` (FK opcional a `ChangeOrder`; permite asociar entradas de bitácora a una CO específica).

---

## 15. ReferenciaPresupuesto ✅

> **Concepto**: pieza central de la trazabilidad financiera (`AGENT.md §4.5`).
> Cada costo real (movimiento de stock, parte de horas si el módulo futuro
> se implementa, línea de OC, factura de subcontrato) **debe** quedar
> enlazado a una línea de presupuesto: `LineaCotizacion` (baseline original)
> o `LineaChangeOrder` aprobada (baseline secundario). Sin esa fila, la
> imputación se rechaza. La BL es la guardiana de la regla.
>
> **Importante para `ValeBodega` (bloque 21)**: el vale es documento
> operativo, no entidad financiera directa. Cuando un vale se despacha,
> genera `MovimientoStock.TipoMovimiento = 'Salida'` con
> `EntidadOrigenTabla = 'ValeBodega'`; la `ReferenciaPresupuesto` se crea
> contra ese `MovimientoStock`, no contra el vale. Esto evita doble conteo.
>
> **Naturaleza**: append-only desde la UI. Para corregir, se anula con
> `bHabilitado = 0` y se inserta una nueva fila correcta. Cada fila guarda
> snapshots del presupuesto y de la imputación real para que el análisis
> de variación sea un `SELECT` directo, sin recalcular.

### `ReferenciaPresupuesto`

Identidad y contexto:
- `ProyectoId` (FK obligatoria; redundante con `LineaCotizacion → Cotizacion`
  y `LineaChangeOrder → ChangeOrder`, pero indispensable para reportes de
  control de gestión por proyecto sin joins en cadena. La BL valida
  coherencia al insertar.)

Lado **presupuesto** (XOR — exactamente uno de los dos):
- `LineaCotizacionId` (FK opcional a `LineaCotizacion`)
- `LineaChangeOrderId` (FK opcional a `LineaChangeOrder`)
- `TipoBaseline` (`Cotizacion` / `ChangeOrder`; redundante con la FK pero
  útil para indexar y filtrar)

> Restricción: exactamente una FK no nula (`LineaCotizacionId XOR
> LineaChangeOrderId`); `CHECK` en BD + validación BL. `TipoBaseline`
> debe ser coherente con la FK presente.

Lado **ejecución** (polimórfico, validado por BL):
- `TipoEjecucion` (`MovimientoStock` / `ParteHoras` reservado futuro /
  `LineaOrdenCompra` /
  `FacturaSubcontrato`; enum hardcoded del sistema, no
  editable por tenant)
- `EntidadEjecucionId` (BIGINT; ID de la fila apuntada según `TipoEjecucion`)

> **Nota**: `MachineUsage` (bloque 18) **no genera `ReferenciaPresupuesto`**
> porque las máquinas no tienen tarifa cobrable; son recurso interno y su
> costo se absorbe en margen / overhead. Lo único que se trackea de un
> uso de máquina contra el presupuesto son los consumibles que ese uso
> dispara (combustible, aceite, etc.), pero esos viajan vía
> `MovimientoStock` o `LineaOrdenCompra`, no vía `MachineUsage`.

> No hay FK real a las tablas de ejecución polimórficas (no se puede en SQL). La BL
> valida que la fila exista, esté habilitada y pertenezca al mismo
> `TenantId` y `ProyectoId`.
>
> **Cardinalidad**: una misma entidad de ejecución puede tener N
> `ReferenciaPresupuesto` apuntando a baselines distintos (ej: una OC de
> acero abastece dos tareas → 2 refs con `CantidadImputada` distinta).
> Por eso `(TipoEjecucion, EntidadEjecucionId)` **no es único**.

Snapshot del presupuesto (al momento de imputar):
- `CantidadPresupuestada` (NUMERIC; copia de `Cantidad` de la línea baseline)
- `PrecioUnitarioPresupuestado` (NUMERIC)
- `SubtotalPresupuestado` (NUMERIC)
- `UnidadMedidaPresupuestoId` (FK a `UnidadMedida`)
- `MonedaPresupuesto`

Snapshot de la imputación real:
- `CantidadImputada` (NUMERIC; cuánto de la entidad de ejecución se carga
  a esta línea baseline; permite repartir un mismo movimiento entre varias
  baselines)
- `PrecioUnitarioReal` (NUMERIC; copia del precio efectivo de la fila de
  ejecución)
- `SubtotalImputado` (NUMERIC; calculado: `CantidadImputada × PrecioUnitarioReal`)
- `UnidadMedidaRealId` (FK a `UnidadMedida`)
- `MonedaReal`
- `TipoCambioAplicado` (NUMERIC; `1` si misma moneda; preparado para
  multi-moneda futura sin migración)

Análisis de variación (snapshot calculado por BL al insertar; descomposición
clásica precio/cantidad de control de gestión):
- `VariacionPrecio` (NUMERIC; `(PrecioReal − PrecioPresupuestado) × CantidadImputada`)
- `VariacionCantidad` (NUMERIC; `(CantidadImputada − CantidadPresupuestadaProporcional) × PrecioPresupuestado`)
- `VariacionTotal` (NUMERIC; `SubtotalImputado − SubtotalPresupuestadoProporcional`)

> **No** se guarda snapshot de consumo acumulado / saldo restante. La BL
> los calcula en vivo cuando los necesita: para validar sobreconsumo al
> imputar, y para el reporte final de sobrantes (devolución a bodega).
> Decisión del dueño: prefiere reportes finales por sobre tracking
> diario por imputación.

Validación de sobreconsumo:
- `bExcedeBaseline` (1/0; flag rápido para reportes y filtros)
- `PoliticaAplicada` (`Estricta` / `Flexible`; snapshot de la política del
  tenant en ese momento)
- `MotivoSobreconsumo` (libre; obligatorio si `bExcedeBaseline = 1` y
  `PoliticaAplicada = 'Flexible'`)
- `AutorizadoPorId` (FK opcional a `Usuario`; quién autorizó el sobreconsumo)

Ajuste reverso (devoluciones / correcciones de consumo):
- `bEsAjusteReverso` (1/0; default 0; marca la fila como un **ajuste que
  resta del consumo neto** del baseline. Se usa cuando un material
  presupuestado vuelve a bodega al cierre del proyecto — bloque 16
  `MovimientoStock` tipo `DevolucionBodega` — o cuando hay corrección
  de cantidad imputada. Cantidades, precios y subtotales se siguen
  almacenando en positivo; el flag indica el sentido del efecto.)

> **Cálculo del consumo neto y de la desviación real al baseline** (BL,
> usado por reportes de control de gestión):
> ```
> ConsumoNetoCantidad = SUM(CantidadImputada)  WHERE bHabilitado = 1 AND bEsAjusteReverso = 0
>                     − SUM(CantidadImputada)  WHERE bHabilitado = 1 AND bEsAjusteReverso = 1
> ConsumoNetoMonto    = SUM(SubtotalImputado)  WHERE bHabilitado = 1 AND bEsAjusteReverso = 0
>                     − SUM(SubtotalImputado)  WHERE bHabilitado = 1 AND bEsAjusteReverso = 1
> ```

> **Política** (por tenant):
> - `Estricta` ⇒ la BL bloquea la imputación si `SaldoCantidad < 0` o
>   `SaldoMonto < 0` (calculados en vivo).
> - `Flexible` ⇒ la BL permite, marca `bExcedeBaseline = 1`, exige
>   `MotivoSobreconsumo` y `AutorizadoPorId`.
>
> Hoy esta política vive **hardcoded en BL como `Flexible`**. Cuando exista
> `ConfiguracionTenant` (pendiente global), se mueve allí. La columna
> `PoliticaAplicada` snapshot se mantiene desde el día uno para histórico.

Trazabilidad de la imputación:
- `ImputadoPorId` (FK a `Usuario`; quién registró)
- `FechaImputacion` (TIMESTAMPTZ)
- `Notas` (libre)

Anulación:
- `MotivoAnulacion` (libre; obligatorio cuando se hace `bHabilitado = 0`)
- (`UsuarioModificacion` y `FechaModificacion` ya están en columnas estándar
  y cubren "anulado por / cuándo")

> **Restricciones y reglas BL**:
> - Exactamente una FK baseline no nula; `CHECK` en BD + validación BL.
> - Coherencia `TipoBaseline` ↔ FK presente.
> - `TenantId` y `ProyectoId` deben coincidir entre el baseline, la entidad
>   de ejecución y esta fila (BL).
> - Una entidad de ejecución puede tener N referencias a baselines distintos
>   (1 ejecución → N refs); `(TipoEjecucion, EntidadEjecucionId)` **no es
>   único**.
> - Si la entidad de ejecución se anula (`bHabilitado = 0`), la BL anula
>   en cascada todas sus `ReferenciaPresupuesto` con
>   `MotivoAnulacion = "Anulación de <TipoEjecucion> #<id>"`.
> - Audit trail completo en `AuditLog` (bloque 27): toda inserción y toda
>   anulación quedan registradas.
>
> **Adjuntos**: si una imputación requiere respaldo (foto del consumo,
> guía de despacho que justifica un sobreconsumo), se sube vía tabla
> genérica `Adjunto` (bloque 26) con `EntidadTabla = 'ReferenciaPresupuesto'`.

---

## 16. Inventario: Bodega, ItemInventario, MovimientoStock, TomaInventario ✅

> **Concepto**: módulo del inventario físico. Lleva el stock por bodega y
> por material, registra cada movimiento (entrada, salida hacia un
> proyecto, transferencia entre bodegas, ajuste por toma física, devolución
> al cierre, consumo directo del proyecto), y cierra el ciclo de
> trazabilidad financiera enlazándose con `ReferenciaPresupuesto` (bloque 15).
>
> **Reglas duras**:
> - El `MovimientoStock` es **append-only**. Para corregir un error se anula
>   con `bHabilitado = 0` y se ingresa otro de signo contrario.
> - El stock **nunca puede quedar negativo**. La BL bloquea cualquier
>   movimiento o anulación que rompa esa regla.
> - Toda `Salida` con `ProyectoId NOT NULL` y todo `ConsumoDirecto`
>   **deben generar al menos una `ReferenciaPresupuesto`** en la misma
>   transacción (regla de oro `AGENT.md §4.5`).
> - El costo "vivo" del material es `Material.PrecioReferencia` (bloque 9).
>   `MovimientoStock.CostoUnitario` es snapshot histórico para auditoría.
>   No se persiste un "último costo" por bodega/material.

### `Bodega`

Catálogo configurado por el admin del tenant. Mínimo 1 bodega (sembrada al
crear el tenant). Soporta N bodegas físicas (matriz, sucursales, bodegas de
obra, etc.).

Identidad:
- `Codigo` (libre, no editable, único por tenant entre habilitadas; ej:
  `BOD-CENTRAL`, `BOD-SUC-VINA`, `BOD-OBRA-01`)
- `Nombre` (editable)
- `Descripcion` (libre)
- `TipoBodega` (`Central` / `Sucursal` / `Obra` / `Transito`; enum hardcoded)

Ubicación:
- `DireccionTenantId` (FK opcional a `DireccionTenant`; si la bodega vive
  en una dirección registrada del tenant)
- `DireccionLibre` (TEXT libre, opcional; si la bodega es móvil o no calza
  con una `DireccionTenant`)

Operación:
- `ResponsableId` (FK opcional a `Usuario`; el bodeguero a cargo)
- `ProyectoId` (FK opcional a `Proyecto`; obligatorio cuando
  `TipoBodega = 'Obra'`)
- `bEsBodegaSistema` (1/0; marca la bodega `BOD-CENTRAL` sembrada al crear
  el tenant; editable, **no borrable**, mismo patrón que `EstadoProyecto`)
- `bPermiteSalidaDirectaSinVale` (1/0; default 0; si la bodega permite
  salidas rápidas sin pasar por `ValeBodega` formal —útil para bodegas de
  obra donde el operario toma material y se registra ex post)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitadas.
> - Si `TipoBodega = 'Obra'` ⇒ `ProyectoId IS NOT NULL` (BL).
> - Una sola bodega con `bEsBodegaSistema = 1` por tenant.
>
> **Seed automático al crear tenant**: una bodega `BOD-CENTRAL` /
> "Bodega Central" / `TipoBodega = 'Central'` / `bEsBodegaSistema = 1`.

### `ItemInventario`

Ficha de stock por combinación `(BodegaId, MaterialId)`. La fila se crea
automáticamente al primer movimiento que toca esa combinación. La
`CantidadActual` la recalcula la BL desde `MovimientoStock`.

- `BodegaId` (FK obligatoria)
- `MaterialId` (FK obligatoria)
- `UbicacionFisica` (TEXT libre, opcional; ej: "Estante A3, casillero 12")
- `CantidadActual` (NUMERIC; recalculado por BL, **no editable a mano**;
  suma neta de movimientos habilitados)
- `CantidadReservada` (NUMERIC; default 0; preparado para reservas futuras.
  En el `ValeBodega` mínimo del bloque 21 no se usa reserva sofisticada:
  el stock se valida recién al despachar)
- `CantidadDisponible` (NUMERIC; calculado: `CantidadActual − CantidadReservada`)
- `StockMinimo` (NUMERIC; default 0; alerta cuando `CantidadDisponible < StockMinimo`)
- `StockMaximo` (NUMERIC; default 0 = sin tope; alerta cuando `CantidadActual > StockMaximo`)
- `bRequiereAlertaStockMinimo` (1/0; default 1; permite silenciar la
  alerta para items específicos)

> **Restricciones**:
> - Combinación única `(BodegaId, MaterialId)` entre habilitados.
> - `CantidadActual` no se edita por API (la BL recalcula desde `MovimientoStock`).
> - La unidad de medida del item siempre es `Material.UnidadMedidaId`
>   (no se persiste en esta tabla para evitar redundancia).
> - `bHabilitado = 0` significa "este material ya no aplica para esta
>   bodega" (limpieza de catálogo); no afecta movimientos históricos.
>
> **Política de costeo**: simple. `Material.PrecioReferencia` es la fuente
> única del costo "vivo"; `MovimientoStock.CostoUnitario` es snapshot
> histórico. FIFO / promedio ponderado quedan como pendientes globales.

### `MovimientoStock`

Registro append-only de cada movimiento físico. La BL valida coherencia,
recalcula stock afectado y orquesta efectos colaterales (creación de
`ReferenciaPresupuesto`, entrada en `BitacoraProyecto`, etc.).

Identidad y tipo:
- `Codigo` (correlativo `MOV-YYYY-#######` global del tenant, reinicia por año)
- `TipoMovimiento` (enum hardcoded):
  - `Entrada` — material que ingresa a una bodega
  - `Salida` — material que sale de una bodega hacia un proyecto
  - `SalidaExterna` — material que sale de una bodega hacia destino
    externo no-proyecto (venta directa, regalo, mermado dado de baja);
    requiere `Notas` con justificación
  - `Transferencia` — material que se mueve de bodega A a bodega B en
    una sola fila atómica
  - `Ajuste` — corrección de inventario (toma física); ver `Signo`
  - `DevolucionBodega` — material no consumido al cierre del proyecto
    que vuelve a una bodega
  - `DevolucionProveedor` — material previamente recibido (vía
    `RecepcionOrdenCompra`, bloque 19) que se devuelve al proveedor
    por defecto, error de despacho o no requerimiento; sale de bodega
    sin entrar a otra; requiere `Notas` con motivo y
    `EntidadOrigenTabla = 'RecepcionOrdenCompra'` apuntando a la
    recepción original
  - `ConsumoDirecto` — material comprado para un proyecto que va directo
    al consumo sin pasar físicamente por bodega; **no toca stock de
    ninguna bodega**, solo registra la imputación al proyecto

Bodegas (según `TipoMovimiento`):
- `BodegaOrigenId` (FK opcional)
- `BodegaDestinoId` (FK opcional)

> **Coherencia bodega ↔ tipo** (validada en BL):
> | TipoMovimiento | BodegaOrigen | BodegaDestino | ProyectoId |
> |---|---|---|---|
> | `Entrada` | NULL | NOT NULL | opcional |
> | `Salida` | NOT NULL | NULL | NOT NULL |
> | `SalidaExterna` | NOT NULL | NULL | NULL |
> | `Transferencia` | NOT NULL | NOT NULL (≠ origen) | NULL |
> | `Ajuste +` | NULL | NOT NULL | NULL |
> | `Ajuste −` | NOT NULL | NULL | NULL |
> | `DevolucionBodega` | NULL | NOT NULL | NOT NULL |
> | `DevolucionProveedor` | NOT NULL | NULL | NULL |
> | `ConsumoDirecto` | NULL | NULL | NOT NULL |

Material y cantidad:
- `MaterialId` (FK obligatoria)
- `Cantidad` (NUMERIC; **siempre positiva**; el signo neto lo determina
  `TipoMovimiento` + `Signo`)
- `Signo` (`+` / `−`; relevante solo para `Ajuste`; en los demás se infiere
  del tipo)
- `CostoUnitario` (NUMERIC; en `Entrada` viene de la OC o se ingresa a
  mano; en `Salida` / `SalidaExterna` / `Transferencia` / `Ajuste` se
  autocompleta desde `Material.PrecioReferencia` si el usuario no lo
  declara; en `ConsumoDirecto` viene de la factura/OC origen)
- `Subtotal` (NUMERIC; calculado: `Cantidad × CostoUnitario`)
- `Moneda` (default `'CLP'`)

> No se persiste `UnidadMedidaId` (siempre = `Material.UnidadMedidaId`).

Trazabilidad de origen (polimórfico, validado por BL):
- `EntidadOrigenTabla` (TEXT; ej: `RecepcionOrdenCompra`, `ValeBodega`,
  `TomaInventario`, `MachineUsage`, `OrdenTrabajo`, `Manual`)
- `EntidadOrigenId` (BIGINT; ID de la fila en esa tabla; NULL si es `Manual`)
- `ProyectoId` (FK opcional a `Proyecto`; obligatorio según el `TipoMovimiento`
  como muestra la tabla de coherencia)

Trazabilidad operacional:
- `FechaMovimiento` (TIMESTAMPTZ; momento físico del movimiento, puede
  diferir de `FechaCreacion` si se carga ex post)
- `RealizadoPorId` (FK a `Usuario`; quién hizo físicamente el movimiento;
  puede ser distinto al `UsuarioCreacion` si lo carga el bodeguero por
  un tercero)
- `Notas` (TEXT libre; **obligatorio** cuando `TipoMovimiento = 'SalidaExterna'`
  para justificar la salida; opcional en el resto)
- `MotivoAnulacion` (TEXT libre; obligatorio si `bHabilitado = 0`)

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitadas.
> - Stock no puede quedar negativo: la BL bloquea `Salida` /
>   `SalidaExterna` / `Transferencia` / `Ajuste −` si
>   `CantidadDisponible < Cantidad`. Si hay diferencia física, primero
>   se hace `Ajuste +` y después la salida.
> - **Generación obligatoria de `ReferenciaPresupuesto`**: toda `Salida`
>   con `ProyectoId NOT NULL` y todo `ConsumoDirecto` deben generar al
>   menos una `ReferenciaPresupuesto` en la misma transacción. La BL lo
>   orquesta. Si no se puede asignar a un baseline, el movimiento se
>   rechaza.
> - **Generación obligatoria de `ReferenciaPresupuesto` con
>   `bEsAjusteReverso = 1`**: toda `DevolucionBodega` debe generar refs
>   reversas que cancelen proporcionalmente el consumo previo de la línea
>   baseline correspondiente (BL). Idéntica regla aplica a
>   `DevolucionProveedor` cuando la `RecepcionOrdenCompra` original
>   había generado refs (`TipoEjecucion = 'LineaOrdenCompra'`); se
>   anulan vía refs reversas proporcionales a la cantidad devuelta.
> - **Anulación lógica** (`bHabilitado = 0`): la BL recalcula los stocks
>   afectados. Si la anulación deja stock negativo en algún
>   `ItemInventario`, la BL bloquea la anulación y exige primero anular
>   los movimientos posteriores.
> - **Cascada con `ReferenciaPresupuesto`**: anular un `MovimientoStock`
>   que generó refs ⇒ la BL anula esas refs en cascada con
>   `MotivoAnulacion = "Anulación de MovimientoStock #<id>"` (regla
>   acordada en bloque 15).
> - **Creación automática de `ItemInventario`**: si llega un movimiento
>   que toca una combinación `(Bodega, Material)` que no existe, la BL la
>   crea automáticamente con `CantidadActual = 0` y luego procesa el
>   movimiento.
> - **`ConsumoDirecto` deja rastro automático en `BitacoraProyecto`**:
>   al registrarse, la BL crea una entrada con
>   `TipoEntradaBitacora = 'AVANCE'`, `Visibilidad = 'Proyecto'` y
>   contenido auto-generado: *"Compra directa al proyecto: {Cantidad}
>   {Unidad} de {Material}, costo {Subtotal} {Moneda}, ref. {origen}"*.
>   No requiere modificar el bloque 13 (esquema de `BitacoraProyecto`
>   queda intacto).
>
> **Adjuntos**: guías de despacho, fotos del material recibido, vales
> firmados, vía tabla `Adjunto` con `EntidadTabla = 'MovimientoStock'`.

### `TomaInventario` (cabecera de toma física)

> Sesión de inventario físico. El bodeguero abre la toma, va comparando
> físico vs sistema material por material en una bodega, registra los
> conteos en `DetalleTomaInventario`, y al cerrar la toma la BL genera
> los `MovimientoStock` tipo `Ajuste` correspondientes.

- `Codigo` (correlativo `TI-YYYY-####` por tenant)
- `BodegaId` (FK obligatoria; la toma es de una bodega a la vez)
- `FechaInicio` (TIMESTAMPTZ)
- `FechaCierre` (TIMESTAMPTZ NULL hasta cerrarse)
- `ResponsableId` (FK a `Usuario`; quién dirige la toma)
- `Estado` (`EnCurso` / `Cerrada` / `Anulada`)
- `Observaciones` (TEXT libre)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitadas.
> - Solo puede haber **una** `TomaInventario` con `Estado = 'EnCurso'`
>   por bodega (BL).
> - Una `TomaInventario` `Anulada` no genera ajustes.

### `DetalleTomaInventario` (N por toma)

- `TomaInventarioId` (FK obligatoria)
- `MaterialId` (FK obligatoria)
- `CantidadSistema` (NUMERIC; lo que decía la BD al iniciar el conteo de
  esta línea; snapshot)
- `CantidadFisica` (NUMERIC; lo que se contó físicamente)
- `Diferencia` (NUMERIC; calculado: `CantidadFisica − CantidadSistema`)
- `MovimientoStockId` (FK opcional a `MovimientoStock`; el ajuste generado
  al cerrar la toma; NULL si la diferencia es 0 o si la toma sigue
  `EnCurso`)
- `Observaciones` (TEXT libre; ej: "5 unidades quebradas, descontadas")

> **Restricciones**:
> - Combinación única `(TomaInventarioId, MaterialId)` entre habilitados.
> - Al cerrar la `TomaInventario`, la BL itera los detalles con
>   `Diferencia != 0` y crea los `MovimientoStock` tipo `Ajuste`
>   correspondientes con `EntidadOrigenTabla = 'TomaInventario'` y
>   `EntidadOrigenId = TomaInventarioId`, dejando el FK reverso en
>   `DetalleTomaInventario.MovimientoStockId` para auditoría bidireccional.

### Informe de sobrantes / devolución a bodega (en vivo)

Reporte de cierre. **No requiere tabla nueva**. Se calcula al vuelo desde
las `LineaCotizacion` y `LineaChangeOrder` del proyecto contra las
`ReferenciaPresupuesto` netas:

```
Para cada línea baseline tipo Material/Consumible del Proyecto:
  ConsumoNeto = SUM(CantidadImputada) WHERE bHabilitado=1 AND bEsAjusteReverso=0
              − SUM(CantidadImputada) WHERE bHabilitado=1 AND bEsAjusteReverso=1
  Sobrante = CantidadPresupuestada − ConsumoNeto
  Si Sobrante > 0 → entra al informe "devolver a bodega"
```

El bodeguero, viendo el informe, registra los `MovimientoStock` tipo
`DevolucionBodega` por cada material sobrante. La BL al hacerlo crea las
`ReferenciaPresupuesto` reversas (`bEsAjusteReverso = 1`) cerrando el
ciclo financiero del proyecto.

---

## 17. Activos depreciables: CategoriaActivo, EstadoActivo, Activo, DepreciacionEntry, MantenimientoLog ✅

> **Concepto**: módulo de activos físicos depreciables (maquinaria,
> herramientas mayores, vehículos, equipos). A diferencia de los materiales
> (que se **consumen**), los activos se **usan** y **opcionalmente se
> deprecian** mes a mes durante su vida útil. Es el cimiento del cálculo
> de **hora-máquina** (`AGENT.md §10`) que se materializa en el bloque 18
> con `MachineBooking` / `MachineUsage`.
>
> **Reglas duras**:
> - Un activo **no** se modela como `Material`: vive en su tabla propia
>   porque tiene depreciación, vida útil y mantenciones.
> - La **depreciación es opt-in por activo** vía flag `bAplicaDepreciacion`
>   (default 0). Muchas empresas no llevan depreciación contable; otras
>   solo la activan en algunos activos específicos.
> - El job de depreciación corre **una vez por año** (no mensual). Decisión
>   alineada con la práctica contable habitual del rubro.
> - Solo método `Lineal`. Otros métodos (`SaldosDecrecientes`,
>   `UnidadesProducidas`) quedan fuera por ahora.

### `CategoriaActivo`

Catálogo editable por tenant. Agrupa activos por tipo y define defaults
heredables que el `Activo` puede sobrescribir.

- `Nombre` (ej: `Maquinaria Pesada`, `Herramienta`, `Vehículo`)
- `Codigo` (libre, ej: `MAQ-PESADA`)
- `Descripcion` (libre)
- `VidaUtilAniosDefault` (entero; vida útil por defecto en años)
- `bEsCategoriaSistema` (1/0; las seedeadas son editables, **no borrables**)

> **Restricción**: `Nombre` único por tenant entre habilitadas.
>
> **Seed automático al crear tenant**:
> | Código | Nombre | VidaUtilAniosDefault |
> |---|---|---|
> | `MAQ-PESADA` | Maquinaria Pesada | 10 |
> | `MAQ-LIVIANA` | Maquinaria Liviana | 7 |
> | `HERR-MAYOR` | Herramienta Mayor | 5 |
> | `VEHICULO` | Vehículo | 7 |
> | `EQUIPO-COMP` | Equipo de Computación | 3 |
> | `MOBILIARIO` | Mobiliario | 7 |

### `EstadoActivo`

Catálogo editable por tenant. Mismo patrón que `EstadoProyecto` y
`EstadoOrdenTrabajo`. La BL referencia los estados de sistema por su
`Codigo` cuando necesita lógica especial (ej: setear `EN_REPARACION`
automáticamente al abrir un mantenimiento).

- `Codigo` (único por tenant entre habilitados, no editable; ej: `DISPONIBLE`)
- `Nombre` (editable)
- `Orden` (entero; orden visual)
- `bEsEstadoSistema` (1/0; los seedeados son editables, **no borrables**)
- `bEsEstadoFinal` (1/0; estados terminales como `DADO_DE_BAJA`)
- `Color` (libre, opcional; para listados/Kanban)
- `Descripcion` (libre)

> **Seed inicial al crear un tenant**:
> | Código | Nombre | Orden | bEsEstadoFinal | Color sugerido |
> |---|---|---|---|---|
> | `DISPONIBLE` | Disponible | 1 | 0 | verde |
> | `EN_REPARACION` | En reparación | 2 | 0 | amarillo |
> | `FUERA_SERVICIO` | Fuera de servicio | 3 | 0 | naranja |
> | `DADO_DE_BAJA` | Dado de baja | 4 | 1 | gris |
>
> El admin del tenant puede agregar más estados (`Reservado`, `En tránsito`,
> `Asignado a obra`, etc.) y la BL solo aplicará la lógica especial sobre
> los estados de sistema.

### `Activo`

Ficha del bien físico depreciable.

Identidad:
- `Codigo` (correlativo `ACT-####` global del tenant, no editable, único)
- `Nombre`
- `Descripcion` (TEXT libre)
- `CategoriaActivoId` (FK obligatoria)
- `NumeroSerie` (libre, opcional)
- `Marca`, `Modelo` (libres, opcionales)
- `AnioFabricacion` (entero, opcional)
- `FotoUrl` (libre, opcional)

Adquisición (snapshot histórico):
- `ProveedorId` (FK opcional a `Proveedor`)
- `FechaAdquisicion` (DATE)
- `CostoAdquisicion` (NUMERIC)
- `Moneda` (default `'CLP'`)
- `ReferenciaCompra` (libre; nº de factura, OC, etc.)
- `ProyectoOrigenId` (FK opcional a `Proyecto`; si fue comprado para un
  proyecto puntual)

Estado y operación:
- `EstadoActivoId` (FK obligatoria a `EstadoActivo`; default al estado
  seedeado con `Codigo = 'DISPONIBLE'`)
- `FechaDadoDeBaja` (DATE NULL; obligatoria si el estado actual es uno
  con `bEsEstadoFinal = 1` y `Codigo = 'DADO_DE_BAJA'`)
- `MotivoBaja` (libre, NULL salvo en baja)
- `ResponsableId` (FK opcional a `Usuario`; quién lo opera/custodia)
- `DepartamentoId` (FK opcional)
- `BodegaId` (FK opcional a `Bodega`; donde se guarda físicamente cuando
  no está en uso)
- `UbicacionLibre` (TEXT, opcional; complementa o reemplaza `BodegaId`
  para activos móviles, ej: una grúa que vive en obras)

Depreciación (todo opt-in):
- `bAplicaDepreciacion` (1/0; **default 0**; si la empresa quiere llevar
  depreciación contable de este activo)
- `VidaUtilAnios` (entero, opcional; obligatorio si `bAplicaDepreciacion = 1`;
  al activar la depreciación se autocompleta desde
  `CategoriaActivo.VidaUtilAniosDefault`)
- `ValorResidual` (NUMERIC, opcional; valor estimado al final de la vida
  útil; default 0)
- `MetodoDepreciacion` (enum hardcoded; hoy solo `Lineal`)
- `FechaInicioDepreciacion` (DATE, opcional; obligatorio si
  `bAplicaDepreciacion = 1`; típicamente = `FechaAdquisicion`)
- `FechaFinDepreciacionEstimada` (DATE; calculado por BL =
  `FechaInicioDepreciacion + VidaUtilAnios años`)
- `ValorContableActual` (NUMERIC; recalculado por BL desde
  `DepreciacionEntry`: `CostoAdquisicion − SUM(MontoDepreciado)`; NULL
  cuando `bAplicaDepreciacion = 0`)
- `bDepreciacionFinalizada` (1/0; default 0; flag rápido cuando
  `ValorContableActual ≤ ValorResidual` o cuando se cierra anticipadamente)
- `MotivoCierreAnticipadoDepreciacion` (TEXT libre, NULL salvo cuando
  `bDepreciacionFinalizada = 1` por acción manual antes del fin de vida útil)

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados.
> - Coherencia depreciación: si `bAplicaDepreciacion = 1` ⇒ `VidaUtilAnios`,
>   `FechaInicioDepreciacion` y `MetodoDepreciacion` deben estar seteados (BL).
> - Coherencia baja: `FechaDadoDeBaja IS NOT NULL` ⇔ el `EstadoActivo`
>   asignado tiene `Codigo = 'DADO_DE_BAJA'` (BL).
> - Una vez en estado con `Codigo = 'DADO_DE_BAJA'`, no se puede revertir
>   directamente a un estado activo (BL bloquea). Si físicamente "revive",
>   se crea un `Activo` nuevo. Mantiene la integridad de la depreciación
>   histórica.
> - `ValorContableActual` y `bDepreciacionFinalizada` no son editables a
>   mano (BL recalcula desde `DepreciacionEntry`).
>
> **Adjuntos**: factura de compra, manuales, certificados, fotos, vía
> `Adjunto` con `EntidadTabla = 'Activo'`.

### `DepreciacionEntry`

Registro append-only de la depreciación **anual**. Generado por job anual
(`IHostedService` similar al de `PagoSuscripcion`). También admite entries
manuales con `bEsAjuste = 1`.

- `ActivoId` (FK obligatoria)
- `PeriodoAnio` (entero; ej: 2026)
- `FechaCalculo` (TIMESTAMPTZ; cuándo se generó la entry)
- `MontoDepreciado` (NUMERIC; el monto del año; siempre positivo en
  entries normales; puede ser negativo en entries con `bEsAjuste = 1`
  para correcciones a la baja)
- `ValorContableAlInicio` (NUMERIC; snapshot del valor contable al inicio
  del año)
- `ValorContableAlFin` (NUMERIC; snapshot al fin = inicio − depreciado)
- `MetodoAplicado` (snapshot del método usado; hoy siempre `Lineal`)
- `VidaUtilAniosSnapshot` (entero; snapshot de la vida útil al momento
  del cálculo; permite auditar si después se modifica el activo)
- `bEsAjuste` (1/0; default 0; flag para entries manuales fuera del job —
  ej: corrección retroactiva, ajuste por tasación, evento extraordinario)
- `Notas` (TEXT libre; **obligatorio cuando `bEsAjuste = 1`**)

> **Restricciones**:
> - Combinación única `(ActivoId, PeriodoAnio)` entre habilitadas
>   **cuando `bEsAjuste = 0`** (un año normal solo tiene una entry; los
>   ajustes pueden agregarse encima — índice parcial).
> - El job no genera entries para activos donde `bAplicaDepreciacion = 0`,
>   `bDepreciacionFinalizada = 1`, `bHabilitado = 0`, o cuyo
>   `EstadoActivo` tenga `Codigo IN ('FUERA_SERVICIO', 'DADO_DE_BAJA')` (BL).
> - Cierre anticipado manual: el admin puede setear
>   `Activo.bDepreciacionFinalizada = 1` con `MotivoCierreAnticipadoDepreciacion`
>   antes del fin de vida útil (ej: tasación a la baja, equipo obsoleto).
>   La BL deja de generar entries automáticas.
>
> **Lógica del job anual** (BL):
> ```
> Para cada Activo donde bAplicaDepreciacion = 1
>                   y bDepreciacionFinalizada = 0
>                   y bHabilitado = 1
>                   y EstadoActivo.Codigo NOT IN ('FUERA_SERVICIO','DADO_DE_BAJA'):
>   Si NO existe DepreciacionEntry (ActivoId, anioActual, bEsAjuste=0):
>     MontoDepreciado = (CostoAdquisicion − ValorResidual) / VidaUtilAnios   [Lineal]
>     Si (ValorContableActual − MontoDepreciado) < ValorResidual:
>       MontoDepreciado = ValorContableActual − ValorResidual  (último año, ajuste)
>     Insertar la entry; actualizar Activo.ValorContableActual; si llegó al
>     ValorResidual, marcar bDepreciacionFinalizada = 1.
> ```
> El job se ejecuta el primer día hábil del año fiscal nuevo (configurable).
> Hay endpoint manual de respaldo (`POST /api/v1/jobs/calcular-depreciacion`)
> para Super Admin / AdminTenant.

### `MantenimientoLog`

Historial de mantenciones de un activo. Append-only.

- `ActivoId` (FK obligatoria)
- `TipoMantenimiento` (`Preventivo` / `Correctivo` / `Calibracion` /
  `Inspeccion`; enum hardcoded)
- `FechaInicio` (TIMESTAMPTZ; cuándo se inició el mantenimiento)
- `FechaFin` (TIMESTAMPTZ NULL; NULL si está en curso)
- `Descripcion` (TEXT obligatoria; qué se hizo)
- `Causa` (TEXT libre; por qué fue necesario; relevante en `Correctivo`)
- `Costo` (NUMERIC; total del mantenimiento; default 0)
- `Moneda` (default `'CLP'`)
- `ProveedorServicioId` (FK opcional a `Proveedor`; si lo hizo un externo)
- `ResponsableInternoId` (FK opcional a `Usuario`; si fue interno)
- `HorasParado` (NUMERIC; horas que el activo estuvo no-operativo;
  informativo)
- `KilometrajeOHorasUso` (NUMERIC opcional; el odómetro o contador de
  horas al momento del mantenimiento; útil para vehículos / máquinas con
  contador)
- `ProximoMantenimientoSugeridoFecha` (DATE NULL; para preventivos
  planificados)
- `bRequiereAjusteVidaUtil` (1/0; default 0; flag **informativo**: si
  este mantenimiento amerita revisar la vida útil. **No** dispara
  recálculo automático: el admin lo evalúa manualmente)

> **Restricciones**:
> - Mientras `FechaFin IS NULL`, la BL setea automáticamente
>   `Activo.EstadoActivoId` al estado con `Codigo = 'EN_REPARACION'`
>   y bloquea el uso del activo (no aparece como disponible para
>   `MachineBooking` del bloque 18). Al setear `FechaFin`, la BL devuelve
>   el activo a `'DISPONIBLE'` (salvo que haya otro mantenimiento abierto).
> - Solo puede haber **un `MantenimientoLog` con `FechaFin IS NULL`** por
>   activo a la vez (BL).
> - Costo del mantenimiento queda como **gasto general del activo /
>   gasto operativo de la maestranza**, **no** se enlaza a
>   `ReferenciaPresupuesto` de un proyecto (las máquinas no tienen tarifa
>   cobrable; su costo se absorbe en margen / overhead).
>
> **Adjuntos**: facturas del servicio, fotos antes/después, certificados
> de calibración, vía `Adjunto` con `EntidadTabla = 'MantenimientoLog'`.

### Conexiones con otros bloques

- **Bloques 12 y 14 (`LineaCotizacion`, `LineaChangeOrder`)**: las
  máquinas **no** se cotizan como línea (`Maquina` no existe en
  `TipoLinea`). Si una tarea requiere una máquina específica, va en
  `Descripcion` libre o se trackea vía `OrdenTrabajo.MaquinaId`
  (bloque 13).
- **Bloque 16 (`MovimientoStock`)**: el activo **no** se modela como
  material. La compra de un activo se registra directamente en `Activo`
  (sin `MovimientoStock`); el `Activo.ProveedorId` y `ReferenciaCompra`
  cierran la trazabilidad.
- **Bloque 18 (`MachineBooking`, `MachineUsage`)**: usará `Activo` como
  entidad reservable y trackeable operacionalmente. **No hay tarifa
  hora-máquina** ni costo prorrateado: las máquinas son recurso interno
  de la maestranza y su costo (depreciación, energía, mantenimiento) se
  absorbe en margen / overhead, no se imputa a un proyecto puntual.

---

## 18. Turnos, reservas de máquina y uso operacional ✅

> **Concepto**: este bloque resuelve dos preguntas operativas:
> 1. **¿Cuándo está disponible una máquina?** — vía `HorarioTurno` (catálogo
>    de turnos del taller) y `ActivoHorarioTurno` (qué turnos aplican a
>    qué activo).
> 2. **¿Quién la está usando o la va a usar?** — vía `MachineBooking`
>    (reserva planificada, "agenda") y `MachineUsage` (uso real ejecutado).
>
> **Importante**: las máquinas **no se cobran al cliente** (decisión de
> bloque 12/14/15: `Maquina` no es `TipoLinea` y `MachineUsage` no genera
> `ReferenciaPresupuesto`). Este bloque es puramente de **planificación
> y trazabilidad operativa**, no financiera. Los consumibles que un uso
> dispara (combustible, aceite, electrodos) sí se trackean al
> presupuesto, pero por las vías normales (`MovimientoStock`,
> `LineaOrdenCompra`).

### 18.1 `HorarioTurno`

> **Concepto**: catálogo de **turnos de trabajo** del tenant (`Diurno`,
> `Nocturno`, `Domingo`, etc.). Define la ventana horaria semanal en la
> que un activo puede estar reservado. Permite que la maestranza modele
> taller con doble turno, fines de semana, etc.

Identidad:
- `Codigo` (varchar, único por tenant; ej: `DIURNO`, `NOCTURNO`,
  `SABADO_AM`)
- `Nombre` (varchar; ej: `Turno Diurno`, `Nocturno 22:00–06:00`)
- `Descripcion` (TEXT, opcional)

Ventana horaria:
- `HoraInicio` (TIME; ej: `08:00`)
- `HoraFin` (TIME; ej: `18:00`; si `HoraFin < HoraInicio`, el turno
  cruza medianoche, ej: `22:00 → 06:00`)
- `bAplicaLunes`, `bAplicaMartes`, `bAplicaMiercoles`, `bAplicaJueves`,
  `bAplicaViernes`, `bAplicaSabado`, `bAplicaDomingo` (1/0; default 0;
  qué días de la semana opera el turno)
- `bIncluyeFeriados` (1/0; default 0; si los feriados de `Feriado` se
  consideran días hábiles para este turno)

Configuración:
- `Color` (varchar(7); default `#888888`; para vista calendario / Gantt
  de máquinas)
- `bEsTurnoSistema` (1/0; default 0; flag para semillas básicas que
  vienen con la suscripción y no se pueden eliminar, solo deshabilitar)

Auditoría estándar (10 columnas) + `bHabilitado`.

> **Restricciones**:
> - `Codigo` único por tenant entre habilitados (`UX_HorarioTurno_Codigo`).
> - Al menos uno de los `bAplicaXxx` debe ser 1 (BL).
> - `HoraInicio != HoraFin` (BL).
>
> **Semillas iniciales por tenant** (creadas automáticamente al provisionar):
> | Codigo | Nombre | HoraInicio | HoraFin | Días |
> |---|---|---|---|---|
> | `DIURNO` | Turno Diurno | 08:00 | 18:00 | L–V |
> | `SABADO_AM` | Sábado Mañana | 08:00 | 13:00 | Sa |
>
> El tenant puede agregar `NOCTURNO`, `DOMINGO_GUARDIA`, etc.

### 18.2 `ActivoHorarioTurno` (N:N)

> **Concepto**: relaciona **qué turnos aplican a qué activos**. Un torno
> puede operar solo en `DIURNO`, una soldadora en `DIURNO + NOCTURNO`,
> un grupo electrógeno 24/7 en todos. Si un activo no tiene ningún
> `HorarioTurno` asociado, la BL lo trata como "siempre disponible"
> (configuración por defecto).

Identidad:
- `ActivoId` (FK obligatoria a `Activo`, bloque 17)
- `HorarioTurnoId` (FK obligatoria a `HorarioTurno`)

Auditoría estándar (10 columnas) + `bHabilitado`.

> **Restricciones**:
> - `(ActivoId, HorarioTurnoId)` único entre habilitadas
>   (`UX_ActivoHorarioTurno`).
> - Ambos FK deben pertenecer al mismo `TenantId` (BL).

### 18.3 `MachineBooking`

> **Concepto**: **reserva planificada** de un activo para una ventana de
> tiempo (típicamente asociada a una `OrdenTrabajo`). Funciona como
> "agenda" de máquina: bloquea el slot para que dos ODT distintas no
> reserven el mismo torno a la misma hora. La BL valida doble que el
> slot esté dentro de un `HorarioTurno` asociado al activo y que no se
> superponga con otra reserva habilitada.

Identidad:
- `TenantId` (discriminador)
- `ActivoId` (FK obligatoria; máquina reservada)
- `OrdenTrabajoId` (FK opcional a `OrdenTrabajo`, bloque 13; si la
  reserva nace de una ODT específica)
- `ProyectoId` (FK redundante para reportes / filtros rápidos; igual a
  `OrdenTrabajo.ProyectoId` cuando aplica)

Ventana reservada:
- `FechaHoraInicio` (TIMESTAMP)
- `FechaHoraFin` (TIMESTAMP)
- `MotivoReserva` (TEXT corto, libre; ej: "Mecanizado eje principal
  pedido X")

Estado:
- `EstadoReserva` (enum hardcoded: `Planificada` / `Confirmada` /
  `Cancelada` / `Consumida`; default `Planificada`)
- `MotivoCancelacion` (TEXT, NULL salvo cuando `EstadoReserva = Cancelada`)
- `OperarioPrevistoId` (FK opcional a `Usuario`; sugerencia de operario
  asignado)

Auditoría estándar (10 columnas) + `bHabilitado`.

> **Restricciones**:
> - `FechaHoraInicio < FechaHoraFin` (CHECK BD + BL).
> - **Sin solape** entre reservas habilitadas no canceladas para el mismo
>   `ActivoId` (validación BL; no se puede expresar como UNIQUE en SQL,
>   pero hay índice `IX_MachineBooking_Activo_Ventana(ActivoId,
>   FechaHoraInicio, FechaHoraFin) WHERE bHabilitado = 1 AND
>   EstadoReserva != 'Cancelada'`).
> - El rango `[FechaHoraInicio, FechaHoraFin]` debe caer dentro de algún
>   `HorarioTurno` asociado al activo vía `ActivoHorarioTurno` (BL).
>   Excepción: activos sin ningún `ActivoHorarioTurno` se consideran
>   disponibles 24/7.
> - El activo debe estar en estado `DISPONIBLE` (no `EN_REPARACION`,
>   `BAJA`, etc.; valida BL contra `Activo.EstadoActivoId`).

### 18.4 `MachineUsage`

> **Concepto**: **uso real** de una máquina (lo que efectivamente
> ocurrió). Puede nacer desde una `MachineBooking` (caso normal:
> ejecutas lo planificado) o ser **ad-hoc** (caso emergencia: tomas la
> máquina sin reserva previa). Solo registra **horas y operario**, no
> costo cobrable, porque las máquinas no tienen tarifa.

Identidad:
- `TenantId` (discriminador)
- `ActivoId` (FK obligatoria)
- `MachineBookingId` (FK opcional; si nace desde una reserva
  planificada). NULL si fue ad-hoc.
- `OrdenTrabajoId` (FK opcional a `OrdenTrabajo`; si la BL puede inferirla
  o el operario la indica)
- `ProyectoId` (FK redundante para reportes)
- `OperarioId` (FK obligatoria a `Usuario`; quién operó la máquina)

Ventana real:
- `FechaHoraInicio` (TIMESTAMP)
- `FechaHoraFin` (TIMESTAMP, NULL mientras el uso está abierto)
- `HorasUtilizadas` (NUMERIC; calculado por BL al cerrar = duración
  real, descontando pausas si el flujo lo permite. Hoy: simple
  `(FechaHoraFin − FechaHoraInicio)` convertido a horas decimales)
- `bUsoMultidiario` (1/0; default 0; flag de conveniencia: `1` cuando
  el uso cruza medianoche)

Lectura de contadores (opcional, para activos con horómetro):
- `LecturaContadorInicio` (NUMERIC, opcional; ej: horómetro de un
  generador al inicio)
- `LecturaContadorFin` (NUMERIC, opcional; al cierre)
- `UnidadContador` (varchar, opcional; ej: `horas`, `km`)

Notas:
- `Observaciones` (TEXT libre; problemas detectados, paradas, etc.)
- `bRequiereMantenimiento` (1/0; default 0; flag rápido para que
  mantenimiento revise. NO crea automáticamente un `MantenimientoLog`,
  solo lo señala)

Auditoría estándar (10 columnas) + `bHabilitado`.

> **Restricciones**:
> - `FechaHoraInicio < FechaHoraFin` cuando `FechaHoraFin IS NOT NULL`
>   (CHECK BD + BL).
> - Solo puede haber **un `MachineUsage` con `FechaHoraFin IS NULL`** por
>   `ActivoId` a la vez (BL: la máquina solo puede estar "en uso ahora"
>   por un único operario / ODT).
> - Si `MachineBookingId` no es NULL, el rango `[FechaHoraInicio,
>   FechaHoraFin]` debe caer dentro (con tolerancia configurable) del
>   rango de la `MachineBooking` (BL).
> - Al cerrar el uso (set `FechaHoraFin`), si hay `MachineBookingId`, la
>   BL marca `MachineBooking.EstadoReserva = Consumida`.
> - El activo debe estar `DISPONIBLE` al iniciar el uso (BL).
>
> **Adjuntos**: fotos del trabajo realizado, partes consumidas, vía
> `Adjunto` con `EntidadTabla = 'MachineUsage'`.

### Conexiones con otros bloques

- **Bloque 13 (`OrdenTrabajo`)**: `MaquinaId` (ya existe) sigue siendo el
  vínculo lógico ODT → máquina requerida. Cuando una ODT se planifica,
  la BL puede sugerir crear `MachineBooking` automática. Cuando un
  operario inicia trabajo en la ODT, puede arrancar `MachineUsage`
  desde ahí.
- **Bloque 17 (`Activo`)**: `MachineBooking` y `MachineUsage` apuntan a
  `Activo`. La BL bloquea reservas/usos sobre activos en estado final
  (`BAJA`, `VENDIDO`) o en mantenimiento (`EN_REPARACION`).
- **Bloque 15 (`ReferenciaPresupuesto`)**: **no aplica** a `MachineUsage`
  (las máquinas no tienen tarifa cobrable). Si un uso de máquina
  consume materiales (combustible, lubricante), esos materiales se
  trackean por `MovimientoStock` con `EntidadOrigenTabla = 'MachineUsage'`
  o `'OrdenTrabajo'`, no por `MachineUsage` directamente.
- **Bloque 16 (`MovimientoStock`)**: el polimórfico
  `(EntidadOrigenTabla, EntidadOrigenId)` admite `'MachineUsage'` como
  origen válido para consumos asociados a un uso (combustible cargado a
  un generador en una jornada específica).

---

## 19. Compras: OrdenCompra, LineaOrdenCompra, RecepcionOrdenCompra, DetalleRecepcionOrdenCompra ✅

> **Concepto**: módulo de compras a proveedor. La OC es la **promesa
> formal de pago** al proveedor; la recepción es lo que **efectivamente
> entra a bodega** y dispara el costo real (`MovimientoStock` tipo
> `Entrada`). Cada línea de OC se enlaza al baseline por
> `ReferenciaPresupuesto` con `TipoEjecucion = 'LineaOrdenCompra'` (ya
> previsto en bloque 15). Soporta una línea repartida en N baselines
> (ej: 100 kg de acero para 2 proyectos distintos).
>
> **Ciclo**: `BORRADOR` → (líneas + refs presupuesto) → `ENVIADA` →
> recepciones → `RECIBIDA_PARCIAL` o `RECIBIDA_TOTAL` → (eventual)
> `CANCELADA`.
>
> **Reglas duras**:
> - Las líneas solo se editan mientras la OC está en `BORRADOR`. Una
>   vez `ENVIADA`, la OC es inmutable: si llega más / menos / a otro
>   precio, eso se refleja en la **recepción**, no en la OC.
> - Toda línea apunta a un `Material` catalogado (`MaterialId NOT NULL`).
>   Servicios no se compran por OC; van por `FacturaSubcontrato`
>   (bloque 22).
> - Una recepción es siempre de **una sola** OC (si dos OCs llegan
>   juntas, se crean dos recepciones).

### `EstadoOrdenCompra` (catálogo editable por tenant)

Mismo patrón que `EstadoProyecto` (bloque 13) y `EstadoOrdenTrabajo` (bloque 13):
- `Codigo` (único por tenant entre habilitados; sistema:
  `BORRADOR`, `ENVIADA`, `RECIBIDA_PARCIAL`, `RECIBIDA_TOTAL`,
  `CANCELADA`)
- `Nombre`
- `Color` (varchar hex, default `'#888888'`; para Kanban / badges)
- `Orden` (entero; sort visual en Kanban / dropdowns)
- `bEsEstadoFinal` (1/0; `RECIBIDA_TOTAL` y `CANCELADA` lo son)
- `bEsEstadoSistema` (1/0; los 5 estados anteriores son sistema:
  editables sí, borrables no)
- Auditoría estándar + `bHabilitado`.

> Seed automático al provisionar tenant: las 5 filas sistema con
> `bEsEstadoSistema = 1`.

### `OrdenCompra` (cabecera)

Identidad y contexto:
- `Codigo` (correlativo `OC-YYYY-####` por tenant, reinicia por año;
  único entre habilitadas)
- `ProveedorId` (FK obligatoria a `Proveedor`; sin snapshot de
  `RazonSocial` / `Rut`, igual criterio que `Cotizacion → ClienteId`:
  el borrado lógico protege contra desaparición)
- `ProyectoId` (FK **opcional** a `Proyecto`; atajo informativo para
  reportes "OCs de este proyecto" sin joins. La trazabilidad real
  vive en la línea → `ReferenciaPresupuesto`. La BL al guardar
  líneas valida coherencia: si todas las refs apuntan al mismo
  proyecto, sugiere/setea `ProyectoId = ese`; si son multi-proyecto,
  deja `NULL`. **No es restricción**, solo atajo.)
- `EstadoOrdenCompraId` (FK a `EstadoOrdenCompra`)
- `bEsAdministrativa` (1/0; default 0; cuando = 1, las líneas **no**
  requieren `ReferenciaPresupuesto` y la BL al recibir genera
  `MovimientoStock` tipo `Entrada` sin `ProyectoId`. Se usa para
  insumos de oficina, herramientas chicas, repuestos genéricos. Solo
  el rol con permiso `ordenCompra.create_admin:tenant` puede marcar
  el flag.)

Fechas y entrega:
- `FechaEmision` (DATE)
- `FechaEntregaPrevista` (DATE, opcional)
- `LugarEntregaTipo` (enum hardcoded: `BodegaTenant` / `Obra` /
  `Proveedor` / `Otra`)
- `DireccionTenantId` (FK opcional a `DireccionTenant`; cuando
  `LugarEntregaTipo = BodegaTenant` u `Obra` registrada en el tenant)
- `DireccionLibre` (TEXT, opcional; cuando `LugarEntregaTipo = 'Otra'`)
- `BodegaDestinoSugeridaId` (FK opcional a `Bodega`; sugerencia para
  prellenar `RecepcionOrdenCompra.BodegaDestinoId`, no es restricción)

> **Coherencia `LugarEntregaTipo`** (validada en BL):
> | LugarEntregaTipo | DireccionTenantId | DireccionLibre |
> |---|---|---|
> | `BodegaTenant` | NOT NULL | NULL |
> | `Obra` | NOT NULL | NULL |
> | `Proveedor` | NULL | NULL (retiro en local del proveedor) |
> | `Otra` | NULL | NOT NULL |

Comerciales:
- `Moneda` (default `'CLP'`; multi-moneda queda en pendientes globales)
- `CondicionPago` (enum hardcoded: `Contado` / `Credito`)
- `DiasPago` (entero, opcional; relevante solo si
  `CondicionPago = 'Credito'`; ej: 30, 60)
- `TasaIVA` (NUMERIC; snapshot al crear; default 19% hardcoded hasta
  que exista `ConfiguracionTenant`, mismo patrón que `Cotizacion.TasaIVA`)
- `DescuentoGlobalPorcentaje` (NUMERIC, opcional)

Totales (calculados por BL al guardar / actualizar líneas):
- `Subtotal` (NUMERIC; suma de `LineaOrdenCompra.Subtotal`)
- `DescuentoGlobalMonto` (NUMERIC)
- `BaseImponible` (NUMERIC)
- `MontoExento` (NUMERIC; suma de líneas con `bExentoIVA = 1`)
- `MontoIVA` (NUMERIC)
- `Total` (NUMERIC)

Trazabilidad de cambios de estado:
- `EnviadaPorId` (FK a `Usuario`; NULL hasta enviar)
- `FechaEnvio` (TIMESTAMPTZ; NULL hasta enviar)
- `FechaCancelacion` (TIMESTAMPTZ; NULL hasta cancelar)
- `MotivoCancelacion` (TEXT; obligatorio si `EstadoOrdenCompra.Codigo = 'CANCELADA'`)
- `bSaldoCancelado` (1/0; default 0; lo activa una acción manual del
  comprador cuando una OC quedó `RECIBIDA_PARCIAL` y se renuncia al
  remanente — el proveedor no entregará el resto. La BL al activarlo
  recalcula el estado a `RECIBIDA_TOTAL` con saldo cerrado y bloquea
  futuras recepciones. Mantiene la OC viva para histórico/reportes,
  no es lo mismo que cancelar.)
- `FechaSaldoCancelado` (TIMESTAMPTZ; NULL hasta activar `bSaldoCancelado`)
- `MotivoSaldoCancelado` (TEXT; obligatorio si `bSaldoCancelado = 1`)
- `Observaciones` (TEXT libre)

Auditoría estándar (10 columnas) + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitadas.
> - Solo se editan líneas mientras `EstadoOrdenCompra.Codigo = 'BORRADOR'`.
> - Para pasar a `ENVIADA`: cada línea debe tener al menos una
>   `ReferenciaPresupuesto` activa cuya suma de `CantidadImputada =
>   LineaOrdenCompra.Cantidad`. Excepción: `bEsAdministrativa = 1`.
> - Al pasar a `ENVIADA`: la BL actualiza `MaterialProveedor.PrecioActual`
>   y `FechaUltimoPrecio` con `LineaOrdenCompra.PrecioUnitarioAcordado`
>   (histórico completo queda para `HistorialPrecioProveedor`, pendiente global).
> - Cancelación bloqueada si ya hay alguna `RecepcionOrdenCompra`
>   habilitada: primero hay que anular las recepciones.
> - Edición de OC ya `ENVIADA` **no se permite**. Para corregir, se
>   anula (`bHabilitado = 0` con `MotivoAnulacion`) y se rehace.
>   Diferencias de cantidad / precio entregado se reflejan en la
>   recepción, no en la OC.
> - `bSaldoCancelado` solo se puede activar si la OC está
>   `RECIBIDA_PARCIAL` y no tiene recepciones pendientes en curso.

### `LineaOrdenCompra`

- `OrdenCompraId` (FK obligatoria)
- `Numero` (entero; orden visual de la línea dentro de la OC)
- `MaterialId` (FK obligatoria a `Material`; nunca NULL — toda línea
  apunta a un material catalogado)
- `Descripcion` (TEXT libre; default copiado de `Material.Descripcion`,
  editable para customizar para esta OC sin tocar el catálogo)
- `Cantidad` (NUMERIC)
- `UnidadMedidaId` (FK a `UnidadMedida`; snapshot copiado de
  `Material.UnidadMedidaId` al crear la línea, para que un cambio
  posterior en el catálogo no altere la OC histórica)
- `PrecioUnitarioAcordado` (NUMERIC; precio negociado con el proveedor
  para esta OC)
- `DescuentoLineaPorcentaje` (NUMERIC, opcional)
- `DescuentoLineaMonto` (NUMERIC; calculado por BL)
- `bExentoIVA` (1/0; default 0)
- `Subtotal` (NUMERIC; calculado:
  `Cantidad × PrecioUnitarioAcordado − DescuentoLineaMonto`)
- `Notas` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - La trazabilidad financiera vive en `ReferenciaPresupuesto` con
>   `TipoEjecucion = 'LineaOrdenCompra'`, `EntidadEjecucionId =
>   LineaOrdenCompra.Id` (no hay FK directa al baseline; permite
>   repartir una misma línea entre N baselines).
> - Σ `ReferenciaPresupuesto.CantidadImputada` activa por línea
>   debe igualar `LineaOrdenCompra.Cantidad` antes de pasar la OC
>   a `ENVIADA` (excepto si la OC es administrativa).
> - Si la OC es `bEsAdministrativa = 1`, las líneas no requieren refs.

### `RecepcionOrdenCompra` (cabecera)

- `Codigo` (correlativo `RC-YYYY-####` por tenant, reinicia por año;
  único entre habilitadas)
- `OrdenCompraId` (FK obligatoria; una recepción pertenece a **una sola** OC)
- `FechaRecepcion` (TIMESTAMPTZ; momento físico de la recepción)
- `ResponsableId` (FK a `Usuario`; quién recibió físicamente)
- `BodegaDestinoId` (FK obligatoria a `Bodega`; donde entra el material)
- `NumeroGuiaProveedor` (varchar, opcional)
- `NumeroFacturaProveedor` (varchar, opcional; puede llegar después de la recepción)
- `FechaFacturaProveedor` (DATE, opcional)
- `Observaciones` (TEXT libre)
- `MotivoAnulacion` (TEXT; obligatorio si `bHabilitado = 0`)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitadas.
> - Una OC puede tener N recepciones (entregas parciales).
> - Al **cerrar la recepción**, la BL genera N `MovimientoStock` tipo
>   `Entrada` (uno por `DetalleRecepcionOrdenCompra` con
>   `CantidadAceptada > 0`) con:
>   - `EntidadOrigenTabla = 'RecepcionOrdenCompra'`
>   - `EntidadOrigenId = RecepcionOrdenCompra.Id`
>   - `BodegaDestinoId = RecepcionOrdenCompra.BodegaDestinoId`
>   - `MaterialId = LineaOrdenCompra.MaterialId`
>   - `Cantidad = DetalleRecepcionOrdenCompra.CantidadAceptada`
>   - `CostoUnitario = DetalleRecepcionOrdenCompra.PrecioUnitarioReal`
>     (default = `LineaOrdenCompra.PrecioUnitarioAcordado`; si el
>     bodeguero/contable lo ajusta porque el proveedor facturó
>     distinto, ese valor viaja al `MovimientoStock.CostoUnitario`)
>   - El BL escribe el `MovimientoStock.Id` resultante en
>     `DetalleRecepcionOrdenCompra.MovimientoStockId` (auditoría
>     bidireccional, mismo patrón que `TomaInventario` ↔
>     `DetalleTomaInventario` del bloque 16).
> - **Anular una recepción** (`bHabilitado = 0`): la BL anula los
>   `MovimientoStock` que generó en cascada (regla del bloque 16).
> - **Recálculo automático del estado de la OC** tras cerrar /
>   anular una recepción:
>   - Si Σ `CantidadAceptada` (entre todas las recepciones
>     habilitadas) por línea = `LineaOrdenCompra.Cantidad` para
>     **todas** las líneas ⇒ `RECIBIDA_TOTAL`.
>   - Si Σ > 0 pero < pedido en al menos una línea ⇒ `RECIBIDA_PARCIAL`.
>   - Si Σ = 0 (todas las recepciones anuladas) ⇒ vuelve a `ENVIADA`.

### `DetalleRecepcionOrdenCompra` (N por recepción)

- `RecepcionOrdenCompraId` (FK obligatoria)
- `LineaOrdenCompraId` (FK obligatoria; qué línea pedida se está recibiendo)
- `CantidadRecibida` (NUMERIC; lo que llegó físicamente)
- `CantidadAceptada` (NUMERIC; lo que efectivamente entra a stock)
- `CantidadRechazada` (NUMERIC; calculada por BL:
  `CantidadRecibida − CantidadAceptada`)
- `MotivoRechazo` (TEXT libre; obligatorio si `CantidadRechazada > 0`)
- `PrecioUnitarioReal` (NUMERIC; default copiado de
  `LineaOrdenCompra.PrecioUnitarioAcordado` al crear el detalle. Si el
  proveedor facturó a un precio distinto, el bodeguero/contable lo
  ajusta antes de cerrar la recepción. Este valor viaja al
  `MovimientoStock.CostoUnitario` y a la
  `ReferenciaPresupuesto.PrecioUnitarioReal`, donde el
  `VariacionPrecio` lo refleja automáticamente, sin tocar la línea
  original de la OC.)
- `MovimientoStockId` (FK opcional a `MovimientoStock`; el movimiento
  de `Entrada` que la BL generó al cerrar la recepción. Auditoría
  bidireccional, mismo patrón `TomaInventario` ↔
  `DetalleTomaInventario` del bloque 16. NULL hasta que la
  recepción se cierra; NULL también si `CantidadAceptada = 0`.)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `(RecepcionOrdenCompraId, LineaOrdenCompraId)` único entre habilitados.
> - **Sobre-recepción bloqueada**: la BL valida que
>   `CantidadAceptada ≤ LineaOrdenCompra.Cantidad − Σ CantidadAceptada
>   acumulada de detalles previos habilitados`. Si llega de más,
>   el excedente queda en `CantidadRechazada` con
>   `MotivoRechazo` obligatorio. Si el comprador realmente quiere
>   aceptar el excedente, primero modifica la cantidad pedida en la
>   OC original (mientras esté en `BORRADOR`) o crea una OC adicional.
> - **Recepciones parciales**: la OC queda `RECIBIDA_PARCIAL`
>   indefinidamente hasta que se completen todas las líneas o el
>   comprador active manualmente `OrdenCompra.bSaldoCancelado` para
>   cerrar el saldo, o cancele la OC entera.
> - Solo movimientos generados por **recepciones cerradas** tocan
>   stock. Una recepción en estado borrador / abierto no afecta
>   `ItemInventario`.

### Devolución a proveedor

Se modela vía `MovimientoStock.TipoMovimiento = 'DevolucionProveedor'`
(ya previsto en el bloque 16, líneas de coherencia y reglas BL):

- `BodegaOrigenId` NOT NULL (la bodega de la que sale el material defectuoso),
  `BodegaDestinoId` NULL, `ProyectoId` NULL.
- `EntidadOrigenTabla = 'RecepcionOrdenCompra'`,
  `EntidadOrigenId = RecepcionOrdenCompra.Id` (apunta a la recepción
  original donde se aceptó el material).
- `Notas` obligatoria con motivo de devolución.
- Si la línea recepcionada había generado `ReferenciaPresupuesto`
  (`TipoEjecucion = 'LineaOrdenCompra'`), la BL genera refs reversas
  (`bEsAjusteReverso = 1`) proporcionales a la cantidad devuelta.

> Esta decisión absorbió el flujo en el polimorfismo existente de
> `MovimientoStock` en lugar de crear una tabla aparte
> `DevolucionProveedor`. Encaja limpio con la trazabilidad de stock
> y con el `bEsAjusteReverso` del bloque 15.

### Aprobación interna de OC

**No hay flujo de aprobación con etapas** para OCs (a diferencia de
`Oportunidad`, bloque 11). Quien tenga el permiso RBAC
`ordenCompra.send:tenant` puede pasar la OC de `BORRADOR` a `ENVIADA`.
Si en el futuro se quiere flujo de aprobación por monto, se modela en
el mismo lugar donde está pendiente la "Política de aprobación de
cotizaciones por monto" (pendientes globales).

### Conexiones con otros bloques

- **Bloque 9 (`MaterialProveedor`)**: al pasar la OC a `ENVIADA`, la
  BL actualiza `PrecioActual` y `FechaUltimoPrecio` con
  `LineaOrdenCompra.PrecioUnitarioAcordado`. El histórico completo
  vive en `HistorialPrecioProveedor` (pendiente global).
- **Bloque 13 (`Proyecto`)**: `OrdenCompra.ProyectoId` opcional como
  atajo informativo; la trazabilidad real va por línea →
  `ReferenciaPresupuesto`.
- **Bloque 15 (`ReferenciaPresupuesto`)**: `TipoEjecucion =
  'LineaOrdenCompra'` ya previsto. Una misma `LineaOrdenCompra`
  puede generar N refs apuntando a baselines distintos
  (multi-proyecto). Devoluciones a proveedor generan refs reversas
  (`bEsAjusteReverso = 1`).
- **Bloque 16 (`MovimientoStock`)**: `EntidadOrigenTabla =
  'RecepcionOrdenCompra'` para `Entrada` (al cerrar recepción) y
  para `DevolucionProveedor`. El `CostoUnitario` del movimiento de
  entrada viene de `DetalleRecepcionOrdenCompra.PrecioUnitarioReal`,
  no del `PrecioUnitarioAcordado` de la línea (permite reflejar
  diferencias entre precio pactado y precio realmente facturado).
- **Bloque 26 (`Adjunto`)**: cotización del proveedor, OC
  firmada, guía de despacho, factura, foto de material recibido. Vía
  `EntidadTabla = 'OrdenCompra'` o `'RecepcionOrdenCompra'`.

---

## 20. ParteHoras ⏸ (omitido por ahora; opcional futuro)

> **Decisión de alcance**: se omite el módulo `ParteHoras` del modelo base
> porque agranda demasiado la aplicación para la necesidad actual. No se crea
> tabla, no se genera SQL y no se implementa flujo de carga/aprobación de
> horas en esta etapa.
>
> La empresa puede seguir controlando horas de forma operativa mediante
> `OrdenTrabajo.HorasEstimadas`, `OrdenTrabajo.HorasReales`,
> `TareaProyecto.HorasEstimadas`, `TareaProyecto.HorasReales` y entradas
> informativas en `BitacoraProyecto.HorasReportadas`, sin convertir eso en
> un submódulo formal de costos de mano de obra.
>
> `ReferenciaPresupuesto.TipoEjecucion = 'ParteHoras'` queda reservado para
> una implementación futura. Mientras el módulo no exista, la BL no debe
> generar ni aceptar imputaciones con `TipoEjecucion = 'ParteHoras'`.

### Diseño futuro si el cliente lo pide

Si el cliente final necesita costear mano de obra real línea por línea, se
retoma este bloque con el siguiente diseño base:

### `ParteHoras`

- `Codigo` (correlativo `PH-YYYY-####` por tenant)
- `ProyectoId` (FK obligatoria)
- `TareaProyectoId` (FK obligatoria)
- `OrdenTrabajoId` (FK obligatoria; la ODT es la unidad ejecutable real)
- `UsuarioId` (FK obligatoria al operario)
- `CategoriaManoObraId` (FK obligatoria)
- `UsuarioCategoriaManoObraId` (FK opcional; si aplica tarifa override)
- `FechaTrabajo`
- `InicioTrabajo` (TIMESTAMPTZ opcional)
- `FinTrabajo` (TIMESTAMPTZ opcional)
- `MinutosColacion` (default 0)
- `CantidadHoras` (NUMERIC obligatoria)
- `DescripcionTrabajo` (TEXT libre)
- `CostoHoraAplicado` (NUMERIC; snapshot)
- `Moneda` (default `'CLP'`)
- `SubtotalBase` (NUMERIC; `CantidadHoras × CostoHoraAplicado`)
- `MontoRecargos` (NUMERIC)
- `CostoTotal` (NUMERIC)
- `OrigenCosto` (`Categoria` / `OverrideUsuario` / `Manual`)
- `EstadoParteHoras` (`Borrador` / `Enviado` / `Aprobado` / `Rechazado` / `Anulado`)
- `EnviadoPorId`, `FechaEnvio`
- `AprobadoPorId`, `FechaAprobacion`
- `RechazadoPorId`, `FechaRechazo`, `MotivoRechazo`
- `MotivoAnulacion`
- Auditoría estándar + `bHabilitado`.

> **Reglas futuras sugeridas**:
> - Solo partes `Aprobado` actualizan `HorasReales` en `OrdenTrabajo` y
>   `TareaProyecto`.
> - Solo partes `Aprobado` generan `ReferenciaPresupuesto` con
>   `TipoEjecucion = 'ParteHoras'`.
> - La suma de `ReferenciaPresupuesto.CantidadImputada` activa debe igualar
>   `ParteHoras.CantidadHoras`.
> - Si se anula un parte aprobado, se anulan en cascada sus referencias de
>   presupuesto y se recalculan horas reales.
> - El costo queda congelado como snapshot; cambios posteriores en tarifas
>   no alteran partes ya aprobados.
> - Por defecto, solo se permite cargar horas sobre ODTs donde el usuario
>   está asignado en `OrdenTrabajoAsignacion`. Excepción futura por permiso
>   específico, si el cliente la pide.

### `ParteHorasRecargo`

- `ParteHorasId`
- `RecargoCategoriaManoObraId`
- `NombreSnapshot`
- `PorcentajeSnapshot`
- `MontoRecargo`
- `bAplicadoAutomaticamente`
- `MotivoAplicacion`
- Auditoría estándar + `bHabilitado`.

> Esta tabla futura reutiliza el patrón ya cerrado de
> `RecargoCategoriaManoObra` y evita crear columnas fijas para hora extra,
> recargo nocturno, festivo, turno especial, etc.

### Decisión práctica actual

Por ahora, `ParteHoras` queda como **opción futura documentada**, no como
parte obligatoria del MVP.

---

## 21. ValeBodega ✅

> **Concepto**: documento operativo interno para solicitar y retirar
> materiales desde una bodega hacia un proyecto/ODT. El vale **no es** la
> entidad financiera ni la entidad que descuenta stock: eso lo hace
> `MovimientoStock`.
>
> Decisión de diseño: `ValeBodega` se mantiene mínimo. Sin flujo formal de
> aprobación, sin catálogo editable de estados y sin reservas sofisticadas.
> El vale ordena el trabajo de bodega; el costo real y la trazabilidad contra
> baseline se generan solo cuando se despacha material vía
> `MovimientoStock.TipoMovimiento = 'Salida'`.

### `ValeBodega`

- `Codigo` (correlativo `VB-YYYY-####` por tenant, reinicia por año)
- `ProyectoId` (FK obligatoria)
- `OrdenTrabajoId` (FK opcional; si el retiro corresponde a una ODT específica)
- `BodegaOrigenId` (FK obligatoria; bodega desde la que se solicita/despacha)
- `SolicitadoPorId` (FK a `Usuario`; quién pide el material)
- `FechaSolicitud` (TIMESTAMPTZ)
- `Estado` (`Borrador` / `Solicitado` / `DespachadoParcial` /
  `DespachadoTotal` / `Cancelado`; enum hardcoded, no catálogo editable)
- `FechaUltimoDespacho` (TIMESTAMPTZ NULL)
- `UltimoDespachadoPorId` (FK opcional a `Usuario`; último usuario que
  despachó material)
- `FechaCancelacion` (TIMESTAMPTZ NULL)
- `CanceladoPorId` (FK opcional a `Usuario`)
- `MotivoCancelacion` (TEXT; obligatorio si `Estado = 'Cancelado'`)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitados.
> - `OrdenTrabajoId`, si viene, debe pertenecer al mismo `ProyectoId`.
> - No hay aprobación formal: quien tenga permiso RBAC
>   `valeBodega.dispatch:tenant` puede despachar.
> - `Borrador`: editable, todavía no visible como solicitud formal.
> - `Solicitado`: listo para bodega; no reserva stock y no genera movimiento.
> - `DespachadoParcial`: hay al menos un movimiento de salida generado, pero
>   queda cantidad pendiente en una o más líneas.
> - `DespachadoTotal`: todas las cantidades solicitadas fueron despachadas.
> - `Cancelado`: permitido solo si no hay movimientos de stock habilitados
>   asociados al vale. Si ya hubo despacho, primero deben anularse los
>   `MovimientoStock` correspondientes.
> - Si `Bodega.bPermiteSalidaDirectaSinVale = 0`, la BL bloquea salidas de
>   proyecto desde esa bodega que no tengan `EntidadOrigenTabla = 'ValeBodega'`.
>   Si el flag = 1, se permiten salidas rápidas directas vía `MovimientoStock`
>   para operación ex post.

### `DetalleValeBodega`

- `ValeBodegaId` (FK obligatoria)
- `Numero` (entero; orden visual dentro del vale)
- `MaterialId` (FK obligatoria)
- `Descripcion` (TEXT libre; default copiado de `Material.Descripcion`)
- `CantidadSolicitada` (NUMERIC)
- `CantidadDespachada` (NUMERIC; recalculada por BL desde los
  `MovimientoStock` habilitados asociados al vale y material)
- `CantidadPendiente` (NUMERIC; calculada:
  `CantidadSolicitada - CantidadDespachada`)
- `Notas` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `(ValeBodegaId, MaterialId)` único entre habilitados para que los
>   movimientos asociados puedan reconciliarse por vale + material sin tabla
>   intermedia.
> - `CantidadSolicitada > 0`.
> - Las líneas solo se editan mientras el vale está en `Borrador`.
> - Al despachar, la BL valida stock disponible en `ItemInventario` para
>   `(BodegaOrigenId, MaterialId)`. Si no alcanza, permite despacho parcial
>   por la cantidad disponible o deja la línea pendiente; no reserva stock.
> - Cada despacho crea un `MovimientoStock` por material despachado con:
>   - `TipoMovimiento = 'Salida'`
>   - `BodegaOrigenId = ValeBodega.BodegaOrigenId`
>   - `BodegaDestinoId = NULL`
>   - `ProyectoId = ValeBodega.ProyectoId`
>   - `MaterialId = DetalleValeBodega.MaterialId`
>   - `Cantidad = cantidad despachada`
>   - `CostoUnitario = Material.PrecioReferencia` salvo override permitido
>     por la BL
>   - `EntidadOrigenTabla = 'ValeBodega'`
>   - `EntidadOrigenId = ValeBodega.Id`
>   - `RealizadoPorId = usuario que despacha`
> - Como el movimiento es una `Salida` con `ProyectoId NOT NULL`, la BL debe
>   generar `ReferenciaPresupuesto` con `TipoEjecucion = 'MovimientoStock'`.
>   **No** se genera `ReferenciaPresupuesto` contra `ValeBodega`.
> - Tras cada despacho o anulación de movimiento asociado, la BL recalcula
>   `CantidadDespachada`, `CantidadPendiente` y el `Estado` del vale.

### Decisiones prácticas del bloque

- **Sin aprobación formal**: el permiso de despacho reemplaza un workflow de
  aprobación. Si el cliente futuro exige aprobación por jefe de proyecto,
  se agrega después.
- **Sin reservas**: `ItemInventario.CantidadReservada` queda preparado para
  una mejora futura, pero el vale mínimo no compromete stock al solicitar.
- **Despacho parcial permitido**: si no hay stock suficiente, se despacha lo
  disponible y el vale queda `DespachadoParcial`.
- **Devoluciones**: no se modelan dentro de `ValeBodega`. La devolución desde
  proyecto a bodega sigue usando `MovimientoStock.TipoMovimiento =
  'DevolucionBodega'` con refs reversas (`bEsAjusteReverso = 1`) según lo
  cerrado en los bloques 15 y 16.
- **Adjuntos**: vales firmados, fotos o respaldos se cubren con `Adjunto`
  (bloque 26) usando `EntidadTabla = 'ValeBodega'`.

### Conexiones con otros bloques

- **Bloque 13 (`Proyecto`, `OrdenTrabajo`)**: el vale siempre pertenece a un
  proyecto y opcionalmente a una ODT.
- **Bloque 15 (`ReferenciaPresupuesto`)**: no usa
  `TipoEjecucion = 'ValeBodega'`; la imputación se hace por
  `MovimientoStock`.
- **Bloque 16 (`MovimientoStock`, `ItemInventario`)**: el despacho del vale
  genera salidas de stock. El stock disponible se valida al despachar.
- **Bloque 26 (`Adjunto`)**: respaldo documental asociado al vale.

---

## 22. FacturaSubcontrato ✅

> **Concepto**: registro de servicios y subcontratos ejecutados por un
> proveedor externo para un proyecto/ODT. No pasa por `OrdenCompra` ni por
> inventario: las OCs quedaron reservadas para materiales catalogados y
> entradas a stock. La factura de subcontrato es una entidad financiera
> directa y su costo real se imputa contra baseline vía
> `ReferenciaPresupuesto.TipoEjecucion = 'FacturaSubcontrato'`.

### `FacturaSubcontrato`

Identidad y contexto:
- `Codigo` (correlativo `FS-YYYY-####` por tenant, reinicia por año)
- `ProveedorId` (FK obligatoria a `Proveedor`; permitido solo si
  `TipoProveedor IN (Subcontrato, Servicios, Mixto)`)
- `ProyectoId` (FK obligatoria)
- `OrdenTrabajoId` (FK opcional; si viene, debe pertenecer al mismo
  `ProyectoId`)
- `DescripcionServicio` (TEXT obligatorio; qué servicio/subcontrato se
  ejecutó)

Documento:
- `TipoDocumento` (`Factura` / `BoletaHonorarios` / `NotaCobro` / `Otro`;
  enum hardcoded, no catálogo editable)
- `NumeroDocumento` (varchar obligatorio)
- `FechaEmision` (DATE)
- `FechaRecepcion` (DATE; cuándo el tenant recibió/registró el documento)
- `FechaVencimiento` (DATE)
- `Moneda` (default `'CLP'`; multi-moneda queda en pendientes globales)

Montos:
- `MontoNeto` (NUMERIC; monto base del servicio antes de IVA. Este es el
  monto que se imputa contra el presupuesto)
- `bExentoIVA` (1/0; default 0)
- `TasaIVA` (NUMERIC; snapshot al crear; default 19% hardcoded hasta que
  exista `ConfiguracionTenant`, mismo patrón que `Cotizacion` y
  `OrdenCompra`)
- `MontoIVA` (NUMERIC; calculado por BL)
- `MontoTotal` (NUMERIC; calculado por BL)
- `MontoPagado` (NUMERIC; default 0)
- `SaldoPendiente` (NUMERIC; calculado por BL = `MontoTotal - MontoPagado`)

Estados:
- `Estado` (`Borrador` / `PendienteAprobacion` / `Aprobada` /
  `Rechazada` / `Anulada`; enum hardcoded, no catálogo editable)
- `EstadoPago` (`Pendiente` / `PagadoParcial` / `Pagado`; enum hardcoded,
  no catálogo editable)

Trazabilidad de aprobación:
- `EnviadaAprobacionPorId` (FK opcional a `Usuario`)
- `FechaEnvioAprobacion` (TIMESTAMPTZ NULL)
- `AprobadoPorId` (FK opcional a `Usuario`)
- `FechaAprobacion` (TIMESTAMPTZ NULL)
- `RechazadoPorId` (FK opcional a `Usuario`)
- `FechaRechazo` (TIMESTAMPTZ NULL)
- `MotivoRechazo` (TEXT; obligatorio si `Estado = 'Rechazada'`)

Pago:
- `FechaUltimoPago` (DATE NULL)
- `ReferenciaPago` (TEXT libre; número de transferencia, cheque, etc.)
- `NotasPago` (TEXT libre)

Anulación y notas:
- `MotivoAnulacion` (TEXT; obligatorio si `Estado = 'Anulada'` o si se
  hace `bHabilitado = 0`)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitadas.
> - Duplicado bloqueado por `(ProveedorId, TipoDocumento, NumeroDocumento)`
>   entre habilitadas.
> - `Proveedor.TipoProveedor = 'Materiales'` puro no puede usarse en
>   `FacturaSubcontrato`; debe ser `Subcontrato`, `Servicios` o `Mixto`.
> - `Borrador`: editable y sin costo real reconocido.
> - `PendienteAprobacion`: ya fue enviada para revisión; solo se puede
>   aprobar, rechazar o devolver a borrador según permisos.
> - `Aprobada`: reconoce costo real. Al aprobar, la BL exige crear en la
>   misma transacción las `ReferenciaPresupuesto` correspondientes con
>   `TipoEjecucion = 'FacturaSubcontrato'` y
>   `EntidadEjecucionId = FacturaSubcontrato.Id`.
> - La suma activa de `ReferenciaPresupuesto.SubtotalImputado` para esa
>   factura debe igualar `FacturaSubcontrato.MontoNeto`.
> - Una factura puede repartirse entre N líneas baseline; por eso usa el
>   mismo patrón polimórfico del bloque 15 y no lleva FK directa a
>   `LineaCotizacion` ni a `LineaChangeOrder`.
> - `Rechazada`: no genera costo real ni `ReferenciaPresupuesto`; puede
>   corregirse volviendo a `Borrador` si la BL lo permite.
> - `Anulada`: si estaba aprobada, la BL anula en cascada sus
>   `ReferenciaPresupuesto` con `MotivoAnulacion =
>   "Anulación de FacturaSubcontrato #<id>"`.
> - El pago no genera costo adicional ni nuevas referencias de presupuesto;
>   solo actualiza `MontoPagado`, `SaldoPendiente`, `EstadoPago`,
>   `FechaUltimoPago`, `ReferenciaPago` y `NotasPago`.
> - `EstadoPago` se calcula por BL: `Pendiente` si `MontoPagado = 0`,
>   `PagadoParcial` si `0 < MontoPagado < MontoTotal`, `Pagado` si
>   `MontoPagado >= MontoTotal`.
> - No genera `MovimientoStock`.
> - Aprobación simple: no hay workflow por etapas ni catálogo editable de
>   estados. Quien tenga permiso RBAC
>   `facturaSubcontrato.approve:tenant` puede aprobar.
> - `OrdenTrabajoId` es opcional; cuando existe, sirve para trazabilidad
>   operativa fina, pero el mínimo obligatorio es `ProyectoId`.

### Decisiones prácticas del bloque

- **Servicios fuera de OC**: los servicios/subcontratos no se compran por
  `OrdenCompra`; se registran directamente en `FacturaSubcontrato`.
- **Costo reconocido al aprobar**: una factura en borrador o pendiente no
  impacta control de gestión. El costo real nace al aprobar y crear sus
  `ReferenciaPresupuesto`.
- **Pagos parciales simples**: no se crea tabla de pagos por ahora. Se
  manejan con `MontoPagado`, `SaldoPendiente`, `EstadoPago` y campos de
  última referencia de pago.
- **Sin retenciones/anticipos/descuentos formales**: quedan fuera del
  modelo base. Si aparecen en operación, se registran en `Observaciones`;
  si el cliente final los necesita como cálculo formal, se modelan después.
- **Adjuntos**: factura PDF, orden de servicio, acta de conformidad,
  certificado o respaldo del proveedor se cubren con `Adjunto` (bloque 26)
  usando `EntidadTabla = 'FacturaSubcontrato'`.

### Conexiones con otros bloques

- **Bloque 2 (`Proveedor`)**: se usa un proveedor de tipo `Subcontrato`,
  `Servicios` o `Mixto`.
- **Bloque 12 (`LineaCotizacion`) y bloque 14 (`LineaChangeOrder`)**:
  normalmente imputa contra líneas `TipoLinea = 'Subcontrato'`, aunque la
  BL puede permitir imputar contra otra línea si el negocio lo autoriza
  como sobreconsumo/corrección.
- **Bloque 13 (`Proyecto`, `OrdenTrabajo`)**: siempre pertenece a un
  proyecto y opcionalmente a una ODT.
- **Bloque 15 (`ReferenciaPresupuesto`)**: usa
  `TipoEjecucion = 'FacturaSubcontrato'`; una misma factura puede generar
  N referencias contra distintas líneas baseline.
- **Bloque 16 (`MovimientoStock`)**: no hay movimiento de stock asociado.
- **Bloque 19 (`OrdenCompra`)**: complementa la regla cerrada de compras:
  materiales por OC; servicios/subcontratos por `FacturaSubcontrato`.
- **Bloque 26 (`Adjunto`)**: respaldo documental asociado a la factura.

---

## 23. ControlCalidad ✅

> **Concepto**: registro operativo de inspecciones de calidad sobre un
> proyecto y opcionalmente sobre una ODT específica. Permite dejar evidencia
> de qué se revisó, quién lo revisó, qué resultado tuvo, qué hallazgos
> aparecieron y si el trabajo queda liberado para despacho final.
>
> Decisión de diseño: `ControlCalidad` no genera costo real ni
> `ReferenciaPresupuesto`. Si una corrección consume materiales o requiere
> servicios externos, ese costo se registra por las vías normales ya cerradas
> (`MovimientoStock`, `FacturaSubcontrato`, etc.).

### `ControlCalidad`

- `Codigo` (correlativo `CC-YYYY-####` por tenant, reinicia por año)
- `ProyectoId` (FK obligatoria)
- `OrdenTrabajoId` (FK opcional; si viene, debe pertenecer al mismo
  `ProyectoId`)
- `ControlCalidadOrigenId` (FK opcional a `ControlCalidad`; para
  reinspecciones de un control anterior)
- `TipoControl` (`Dimensional` / `Soldadura` / `Pintura` / `Montaje` /
  `Final` / `RecepcionSubcontrato` / `Otro`; enum hardcoded, no catálogo
  editable)
- `Titulo` (varchar libre)
- `Descripcion` (TEXT libre)
- `FechaInspeccion` (TIMESTAMPTZ)
- `InspectorId` (FK a `Usuario`)
- `Estado` (`Borrador` / `Cerrado` / `Anulado`; enum hardcoded, no catálogo
  editable)
- `ResultadoGlobal` (`Conforme` / `ConObservaciones` / `NoConforme`;
  enum hardcoded)
- `bLiberaDespacho` (1/0; calculado por BL)
- `FechaCierre` (TIMESTAMPTZ NULL)
- `CerradoPorId` (FK opcional a `Usuario`)
- `MotivoAnulacion` (TEXT; obligatorio si `Estado = 'Anulado'` o si se hace
  `bHabilitado = 0`)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitados.
> - `OrdenTrabajoId`, si viene, debe pertenecer al mismo `ProyectoId`.
> - `ControlCalidadOrigenId`, si viene, debe pertenecer al mismo
>   `ProyectoId`.
> - `Borrador`: editable; no libera despacho.
> - `Cerrado`: ya no se edita. Si hay que corregir, se crea una
>   reinspección apuntando a `ControlCalidadOrigenId`.
> - `Anulado`: no libera despacho y requiere motivo.
> - Solo controles `Cerrado` con `ResultadoGlobal IN (Conforme,
>   ConObservaciones)` pueden tener `bLiberaDespacho = 1`.
> - Si existe algún `DetalleControlCalidad` bloqueante no aceptado,
>   `bLiberaDespacho = 0`.
> - Para despacho final (bloque 24), la BL debe exigir al menos un
>   `ControlCalidad` cerrado y habilitado con `bLiberaDespacho = 1` para el
>   proyecto, salvo permiso excepcional futuro.
> - No genera `ReferenciaPresupuesto`.
> - No genera `MovimientoStock`.

### `DetalleControlCalidad`

- `ControlCalidadId` (FK obligatoria)
- `Numero` (entero; orden visual dentro del control)
- `Criterio` (TEXT libre; qué se revisa)
- `MetodoVerificacion` (TEXT libre; cómo se revisa: medición, visual,
  ensayo, certificado, etc.)
- `Resultado` (`Conforme` / `Observacion` / `NoConforme` / `NoAplica`;
  enum hardcoded)
- `bBloqueante` (1/0; default 0)
- `DescripcionHallazgo` (TEXT libre; obligatorio si `Resultado IN
  (Observacion, NoConforme)`)
- `AccionCorrectiva` (TEXT libre)
- `ResponsableCorreccionId` (FK opcional a `Usuario`)
- `FechaCompromisoCorreccion` (DATE NULL)
- `FechaCorreccion` (DATE NULL)
- `CorregidoPorId` (FK opcional a `Usuario`)
- `ResultadoCorreccion` (`Pendiente` / `Corregido` / `Aceptado` /
  `Rechazado`; enum hardcoded, NULL si no aplica)
- `Notas` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `(ControlCalidadId, Numero)` único entre habilitados.
> - `Resultado = 'NoAplica'` no requiere hallazgo ni corrección.
> - Si `Resultado IN (Observacion, NoConforme)`, `DescripcionHallazgo` es
>   obligatoria.
> - Si `Resultado = 'NoConforme'` y `bBloqueante = 1`, el control no libera
>   despacho hasta que `ResultadoCorreccion = 'Aceptado'`.
> - `ResultadoCorreccion` aplica solo cuando hay hallazgo/corrección.
> - Si una corrección requiere costo real, la BL no lo registra aquí: se
>   carga por `MovimientoStock`, `FacturaSubcontrato` u otra entidad de
>   ejecución válida.

### Decisiones prácticas del bloque

- **Bloquea despacho final**: el bloque 24 (`Despacho`) debe validar que
  exista un control cerrado y liberador antes de permitir despacho final.
- **ODT opcional**: permite controles finos por ODT y también controles
  finales del proyecto completo.
- **Estados hardcoded**: no se crea catálogo editable para no agrandar el
  módulo.
- **Sin plantillas por ahora**: el checklist se carga libremente en
  `DetalleControlCalidad`. Plantillas reutilizables quedan como mejora
  futura si el cliente final lo pide.
- **`bLiberaDespacho` calculado por BL**: se persiste como flag rápido para
  consultas y para que el bloque 24 pueda validar de forma simple.
- **Adjuntos**: fotos, certificados, informes, mediciones, planos marcados
  o actas firmadas se cubren con `Adjunto` (bloque 26) usando
  `EntidadTabla = 'ControlCalidad'` o `'DetalleControlCalidad'`.

### Conexiones con otros bloques

- **Bloque 13 (`Proyecto`, `OrdenTrabajo`)**: todo control pertenece a un
  proyecto y opcionalmente a una ODT.
- **Bloque 15 (`ReferenciaPresupuesto`)**: no genera imputación financiera
  directa.
- **Bloque 16 (`MovimientoStock`)**: correcciones con consumo de materiales
  se imputan por movimientos de stock normales.
- **Bloque 22 (`FacturaSubcontrato`)**: controles de recepción de
  subcontratos pueden respaldar la aceptación de una factura de servicio,
  pero no crean costo por sí mismos.
- **Bloque 24 (`Despacho`)**: antes del despacho final debe existir al
  menos un control cerrado y habilitado con `bLiberaDespacho = 1`.
- **Bloque 26 (`Adjunto`)**: respaldo documental asociado al control o a
  sus detalles.

---

## 24. Despacho ✅

> **Concepto**: documento operativo que registra la salida y entrega al
> cliente de productos, piezas, estructuras o entregables de un proyecto.
> No es factura, no imputa costos y no mueve stock. Su objetivo es dejar
> evidencia de qué se entregó, cuándo, a dónde, quién lo despachó, quién lo
> recibió y con qué respaldo.
>
> Decisión de diseño: el despacho final queda condicionado por calidad. Antes
> de permitir un `Despacho.TipoDespacho = 'Final'`, la BL exige un
> `ControlCalidad` cerrado, habilitado y con `bLiberaDespacho = 1`.

### `Despacho`

Identidad y contexto:
- `Codigo` (correlativo `DSP-YYYY-####` por tenant, reinicia por año)
- `ProyectoId` (FK obligatoria)
- `ControlCalidadId` (FK opcional; obligatorio si `TipoDespacho = 'Final'`)
- `TipoDespacho` (`Parcial` / `Final`; enum hardcoded)
- `Estado` (`Borrador` / `Preparado` / `Despachado` / `Recibido` /
  `Anulado`; enum hardcoded, no catálogo editable)
- `FechaProgramada` (DATE opcional)
- `FechaDespacho` (TIMESTAMPTZ NULL)
- `FechaRecepcionCliente` (TIMESTAMPTZ NULL)

Destino:
- `DestinoTipo` (`DireccionCliente` / `DireccionProyecto` /
  `RetiroCliente` / `Otra`; enum hardcoded)
- `DireccionClienteId` (FK opcional a `DireccionCliente`; cuando el destino
  corresponde a una dirección del cliente)
- `DireccionDestinoSnapshot` (TEXT obligatorio salvo
  `DestinoTipo = 'RetiroCliente'`; copia textual del destino al momento de
  despachar)
- `ContactoRecepcionNombre` (varchar opcional)
- `ContactoRecepcionTelefono` (varchar opcional)

Origen y logística:
- `DireccionTenantOrigenId` (FK opcional a `DireccionTenant`; planta,
  sucursal o punto desde donde sale el despacho)
- `ResponsableDespachoId` (FK a `Usuario`)
- `TransportistaTipo` (`Interno` / `Externo` / `Cliente`; enum hardcoded)
- `TransportistaNombre` (varchar opcional)
- `RutTransportista` (varchar opcional)
- `PatenteVehiculo` (varchar opcional)
- `ConductorNombre` (varchar opcional)
- `ConductorTelefono` (varchar opcional)
- `NumeroGuiaDespacho` (varchar opcional; campo libre, sin integración SII)
- `ObservacionesLogistica` (TEXT libre)

Recepción:
- `RecibidoPorNombre` (varchar opcional)
- `RecibidoPorRut` (varchar opcional)
- `ObservacionesRecepcion` (TEXT libre)

Anulación y notas:
- `MotivoAnulacion` (TEXT; obligatorio si `Estado = 'Anulado'` o si se hace
  `bHabilitado = 0`)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitados.
> - `ControlCalidadId`, si viene, debe pertenecer al mismo `ProyectoId`.
> - Si `TipoDespacho = 'Final'`, `ControlCalidadId` es obligatorio y debe
>   apuntar a un `ControlCalidad` cerrado, habilitado y con
>   `bLiberaDespacho = 1`.
> - `DestinoTipo = 'DireccionCliente'` exige `DireccionClienteId`.
> - `DestinoTipo = 'DireccionProyecto'` usa la dirección/lugar de ejecución
>   del `Proyecto` como base para el snapshot.
> - `DestinoTipo = 'Otra'` exige `DireccionDestinoSnapshot`.
> - `DestinoTipo = 'RetiroCliente'` permite `DireccionDestinoSnapshot` NULL.
> - `Borrador`: editable.
> - `Preparado`: bloquea cambios de detalle salvo volver a `Borrador` por
>   permiso.
> - `Despachado`: registra la salida física; setea `FechaDespacho` si no
>   venía.
> - `Recibido`: registra recepción/aceptación del cliente; setea
>   `FechaRecepcionCliente` si no venía.
> - Al marcar como `Recibido` un despacho final, la BL pasa el `Proyecto` a
>   `EstadoProyecto.Codigo = 'EN_REVISION'` si aún no está en un estado
>   final. No lo cierra automáticamente: el cierre queda para revisión
>   administrativa/facturación.
> - `Anulado`: requiere motivo y no altera costos ni stock.
> - No genera `ReferenciaPresupuesto`.
> - No genera `MovimientoStock`.
> - No genera `FacturaCliente`; eso queda para el bloque 25.

### `DetalleDespacho`

- `DespachoId` (FK obligatoria)
- `Numero` (entero; orden visual dentro del despacho)
- `OrdenTrabajoId` (FK opcional; entregable/ODT que se está despachando)
- `Descripcion` (TEXT obligatoria; qué se entrega)
- `Cantidad` (NUMERIC)
- `UnidadMedidaId` (FK a `UnidadMedida`)
- `PesoEstimadoKg` (NUMERIC opcional)
- `DimensionesTexto` (TEXT opcional; largo/ancho/alto, bultos, etc.)
- `NumeroSerieEtiqueta` (varchar opcional; etiqueta, marca, pieza, serie o
  identificación interna)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `(DespachoId, Numero)` único entre habilitados.
> - `Cantidad > 0`.
> - `OrdenTrabajoId`, si viene, debe pertenecer al mismo `ProyectoId` del
>   despacho.
> - Un despacho parcial puede incluir solo algunos entregables/ODTs.
> - El despacho final debe representar la entrega completa del alcance
>   pendiente, validado operativamente por la BL según el estado de las ODTs
>   y el control de calidad liberador.
> - Las líneas solo se editan mientras el despacho está en `Borrador`.

### Decisiones prácticas del bloque

- **Despachos parciales y final**: se permite `TipoDespacho = Parcial` para
  entregas intermedias y `Final` para cierre de entrega.
- **Gate de calidad obligatorio para final**: el despacho final exige
  `ControlCalidadId` liberador.
- **Proyecto a revisión, no cerrado**: al recibir el despacho final, el
  proyecto pasa a `EN_REVISION`; el cierre queda separado para revisión
  administrativa y facturación.
- **Snapshot de dirección**: además de la FK opcional, se guarda
  `DireccionDestinoSnapshot` para que cambios posteriores en direcciones no
  alteren el histórico.
- **Guía libre sin SII**: `NumeroGuiaDespacho` es solo referencia manual; no
  hay integración tributaria.
- **Adjuntos**: guía firmada, acta de entrega, foto de carga, respaldo de
  transporte o comprobante de recepción se cubren con `Adjunto` (bloque 26)
  usando `EntidadTabla = 'Despacho'` o `'DetalleDespacho'`.

### Conexiones con otros bloques

- **Bloque 1 (`DireccionCliente`)**: puede usarse como destino formal del
  despacho.
- **Bloque 6 (`DireccionTenant`)**: puede usarse como origen del despacho.
- **Bloque 13 (`Proyecto`, `OrdenTrabajo`)**: todo despacho pertenece a un
  proyecto y sus detalles pueden apuntar a ODTs específicas.
- **Bloque 15 (`ReferenciaPresupuesto`)**: no genera imputación financiera.
- **Bloque 16 (`MovimientoStock`)**: no mueve stock. La salida de materiales
  usados en ejecución ya ocurrió antes por `ValeBodega`/`MovimientoStock`.
- **Bloque 23 (`ControlCalidad`)**: despacho final requiere control
  liberador.
- **Bloque 25 (`FacturaCliente`)**: la factura al cliente podrá basarse en
  despachos recibidos, pero se modela aparte.
- **Bloque 26 (`Adjunto`)**: respaldo documental asociado al despacho o a
  sus detalles.

---

## 25. FacturaCliente ✅

> **Concepto**: documento interno de cobro al cliente por un proyecto. Puede
> representar anticipo, cobro parcial, cobro contra despacho, cobro final o
> ajuste comercial. No implementa emisión electrónica ni integración SII en
> esta etapa, pero queda preparado con metadata DTE nullable para una
> integración futura.
>
> Decisión de diseño: `FacturaCliente` no genera costo real,
> `ReferenciaPresupuesto` ni `MovimientoStock`. Es la base documental para
> cobranza del proyecto y consolida los campos de pago ya existentes en
> `Proyecto`.

### `FacturaCliente`

Identidad y contexto:
- `Codigo` (correlativo `FC-YYYY-####` por tenant, reinicia por año)
- `ProyectoId` (FK obligatoria)
- `ClienteId` (FK obligatoria; snapshot desde `Proyecto.ClienteId`)
- `CotizacionId` (FK obligatoria; snapshot desde `Proyecto.CotizacionId`)
- `DespachoId` (FK opcional; obligatorio cuando la factura se emite contra
  un único despacho específico; si la factura cubre múltiples despachos queda
  NULL en cabecera y se referencia a nivel de detalle)
- `FacturaClienteOrigenId` (FK opcional a `FacturaCliente`; para ajustes
  futuros tipo nota de crédito/débito sobre un documento anterior)
- `TipoFactura` (`Anticipo` / `Parcial` / `ContraDespacho` / `Final` /
  `Ajuste`; enum hardcoded)
- `Glosa` (TEXT libre; descripción general del cobro)

Documento comercial:
- `TipoDocumento` (`FacturaAfecta` / `FacturaExenta` / `Boleta` /
  `NotaCredito` / `NotaDebito` / `NotaCobro` / `Otro`; enum hardcoded,
  preparado para mapear a DTE futuro)
- `NumeroDocumento` (varchar opcional; número interno o folio manual
  mientras no exista integración SII)
- `FechaEmision` (DATE)
- `FechaVencimiento` (DATE)
- `FechaEnvioCliente` (DATE NULL)
- `Moneda` (default `'CLP'`; multi-moneda queda en pendientes globales)

Preparación SII futura (sin integración por ahora):
- `TipoDTE` (varchar opcional; código SII futuro, ej. `33`, `34`, `39`,
  `56`, `61`)
- `FolioDTE` (BIGINT opcional; NULL hasta emitir/integrar con SII)
- `EstadoSII` (`NoEnviado` / `PendienteEnvio` / `Enviado` / `Aceptado` /
  `Rechazado` / `Anulado`; default `NoEnviado`)
- `TrackIdSII` (varchar opcional)
- `FechaEnvioSII` (TIMESTAMPTZ NULL)
- `FechaRespuestaSII` (TIMESTAMPTZ NULL)
- `CodigoRespuestaSII` (varchar opcional)
- `MensajeRespuestaSII` (TEXT opcional)

Montos:
- `MontoNeto` (NUMERIC)
- `bExentoIVA` (1/0; default 0)
- `TasaIVA` (NUMERIC; snapshot al crear; default 19% hardcoded hasta que
  exista `ConfiguracionTenant`)
- `MontoIVA` (NUMERIC; calculado por BL)
- `MontoTotal` (NUMERIC; calculado por BL)
- `MontoPagado` (NUMERIC; default 0)
- `SaldoPendiente` (NUMERIC; calculado por BL = `MontoTotal - MontoPagado`)

Estados:
- `Estado` (`Borrador` / `Emitida` / `EnviadaCliente` /
  `PagadaParcial` / `Pagada` / `Anulada`; enum hardcoded)
- `FechaPago` (DATE NULL; última fecha de pago registrada)
- `MetodoPago` (varchar libre; Transferencia, Cheque, Efectivo, Otro)
- `ReferenciaPago` (TEXT libre; número de transferencia, cheque, etc.)
- `NotasPago` (TEXT libre)

Facturación y anulación:
- `FacturadoPorId` (FK opcional a `Usuario`)
- `FechaFacturacion` (TIMESTAMPTZ NULL)
- `AnuladoPorId` (FK opcional a `Usuario`)
- `FechaAnulacion` (TIMESTAMPTZ NULL)
- `MotivoAnulacion` (TEXT; obligatorio si `Estado = 'Anulada'` o si se
  hace `bHabilitado = 0`)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `Codigo` único por tenant entre habilitadas.
> - `NumeroDocumento` único por tenant entre habilitadas cuando venga
>   informado.
> - `FolioDTE` único por tenant para un mismo `TipoDTE` cuando venga
>   informado.
> - `ClienteId` y `CotizacionId` deben coincidir con los del `Proyecto`.
> - `DespachoId`, si viene, debe pertenecer al mismo `ProyectoId`.
> - Si `FacturaCliente.DespachoId` viene informado, la factura representa un
>   único despacho y las líneas solo pueden apuntar a ese mismo despacho o
>   dejar su `DespachoId` NULL.
> - Si la factura cubre múltiples despachos, `FacturaCliente.DespachoId` debe
>   quedar NULL y la trazabilidad vive en `DetalleFacturaCliente`.
> - `TipoFactura = 'Anticipo'` puede emitirse antes de despacho.
> - `TipoFactura IN (ContraDespacho, Final)` exige al menos un
>   `Despacho` recibido.
> - `TipoFactura = 'Final'` exige un despacho final recibido y normalmente
>   el proyecto en `EstadoProyecto.Codigo = 'EN_REVISION'`.
> - `Borrador`: editable.
> - `Emitida`: congela montos principales y líneas; setea
>   `FacturadoPorId` y `FechaFacturacion`.
> - `EnviadaCliente`: indica que el documento fue enviado al cliente.
> - `PagadaParcial` y `Pagada`: actualizan cobranza.
> - `Anulada`: requiere motivo y no cuenta para `Proyecto.MontoCobrado`.
> - No hay integración SII ni emisión electrónica en esta etapa. La BL deja
>   `EstadoSII = 'NoEnviado'` salvo que en una fase futura exista un módulo
>   autorizado de integración SII.
> - No genera `ReferenciaPresupuesto`.
> - No genera `MovimientoStock`.
> - No cierra el proyecto automáticamente; el paso a `CERRADO` queda manual
>   para revisión administrativa.
> - Al registrar pago, editar pago o anular, la BL recalcula en `Proyecto`:
>   - `MontoCobrado = SUM(MontoPagado)` de facturas habilitadas no anuladas.
>   - `EstadoPagoCliente = Pendiente` si no hay pagos.
>   - `EstadoPagoCliente = PagadoParcial` si hay pagos pero la suma es menor
>     que el total activo facturado.
>   - `EstadoPagoCliente = Pagado` si la suma pagada cubre el total activo
>     facturado.
>   - `FechaPagoCliente = última FechaPago` cuando el proyecto queda pagado.

### `DetalleFacturaCliente`

- `FacturaClienteId` (FK obligatoria)
- `Numero` (entero; orden visual dentro de la factura)
- `Descripcion` (TEXT obligatoria)
- `Cantidad` (NUMERIC)
- `UnidadMedidaId` (FK a `UnidadMedida`)
- `PrecioUnitario` (NUMERIC)
- `DescuentoPorcentaje` (NUMERIC; default 0)
- `DescuentoMonto` (NUMERIC; calculado por BL)
- `Subtotal` (NUMERIC; calculado por BL)
- `DespachoId` (FK opcional)
- `DetalleDespachoId` (FK opcional)
- `LineaCotizacionId` (FK opcional a `LineaCotizacion`)
- `LineaChangeOrderId` (FK opcional a `LineaChangeOrder`)
- `CodigoItemExterno` (varchar opcional; preparado para código interno /
  futuro mapeo DTE)
- `Observaciones` (TEXT libre)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - `(FacturaClienteId, Numero)` único entre habilitados.
> - `Cantidad > 0`.
> - Las líneas solo se editan en `Borrador`.
> - Las FK a despacho/detalle/línea son trazabilidad comercial, no
>   imputación de costo.
> - Si se informa `DespachoId` en la línea, debe pertenecer al mismo
>   `ProyectoId` de la factura.
> - Si se informa `DetalleDespachoId`, debe pertenecer al `DespachoId` de
>   la línea o al `DespachoId` de la cabecera.
> - Si se informa `LineaCotizacionId` o `LineaChangeOrderId`, debe
>   pertenecer al mismo proyecto.
> - `MontoNeto` de la cabecera se recalcula como suma de
>   `DetalleFacturaCliente.Subtotal`.

### Decisiones prácticas del bloque

- **Sin SII ahora, preparado para futuro**: se guardan campos DTE/estado SII
  nullable, pero no se emite ni consulta contra SII en esta etapa.
- **Documento de cobro, no costo**: `FacturaCliente` no toca
  `ReferenciaPresupuesto`.
- **Pagos simples en la misma tabla**: no se crea `PagoFacturaCliente` por
  ahora. Si el cliente final requiere historial detallado de pagos, se agrega
  una tabla hija después.
- **Pantalla de cobranza**: la ruta `PagoCliente` lista `FacturaCliente`
  habilitadas no anuladas y permite marcar pago total/parcial o volver a por
  pagar, reutilizando la logica visual de `PagoEmpresa`.
- **Permisos de cobranza**: el listado usa `facturaCliente.view`; las acciones
  de registrar/editar/revertir pago usan `facturaCliente.pay`. Para tenants
  existentes, aplicar `sql/08-pago-cliente-permisos.sql`.
- **Resumen en `Proyecto`**: los campos `EstadoPagoCliente`,
  `MontoCobrado`, `FechaPagoCliente` y `NotasPago` se mantienen como resumen
  consolidado para pantallas/reportes rápidos. Con facturas habilitadas, la
  BL los recalcula desde `FacturaCliente`; `Proyecto` no es la fuente primaria
  del detalle de pago.
- **Anticipos permitidos**: se puede facturar anticipo antes del despacho.
- **Factura final exige despacho final recibido**: conecta con bloque 24.
- **Cierre manual del proyecto**: la factura final pagada no pasa el
  proyecto a `CERRADO` automáticamente.
- **Adjuntos**: PDF, XML DTE futuro, comprobante de envío al cliente,
  comprobante de pago, nota de crédito/débito respaldatoria se cubren con
  `Adjunto` (bloque 26) usando `EntidadTabla = 'FacturaCliente'`.

### Conexiones con otros bloques

- **Bloque 1 (`Cliente`)**: la factura queda asociada al cliente del
  proyecto.
- **Bloque 12 (`Cotizacion`)**: la factura conserva referencia a la
  cotización adjudicada como base comercial.
- **Bloque 13 (`Proyecto`)**: consolida el estado de cobranza del proyecto.
- **Bloque 14 (`ChangeOrder`)**: detalles pueden referenciar líneas de CO
  aprobadas cuando se facture un adicional.
- **Bloque 15 (`ReferenciaPresupuesto`)**: no genera imputación financiera;
  esto es ingreso/cobranza, no costo real.
- **Bloque 24 (`Despacho`)**: facturas contra despacho/finales requieren
  despachos recibidos.
- **Bloque 26 (`Adjunto`)**: respaldo documental asociado a la factura.

---

## 26. Adjunto ✅

> **Concepto**: tabla genérica para asociar archivos a cualquier entidad
> operativa del sistema sin crear una tabla de adjuntos por módulo. La BD no
> guarda el binario: guarda ruta, metadata, hash, versionado, visibilidad y
> trazabilidad de subida/eliminación lógica.
>
> Decisión de diseño: `Adjunto` usa relación polimórfica
> `EntidadTabla + EntidadId`, validada por BL contra una whitelist del
> sistema. Esto permite adjuntar documentos, fotos, planos, guías, facturas,
> certificados, XML/PDF DTE futuros y respaldos operativos a todos los
> bloques cerrados.

### `Adjunto`

Asociación:
- `EntidadTabla` (varchar obligatorio; ejemplo: `Proyecto`, `Cotizacion`,
  `OrdenTrabajo`, `FacturaCliente`)
- `EntidadId` (BIGINT obligatorio)
- `TipoAdjunto` (`Plano` / `Foto` / `Documento` / `Factura` /
  `GuiaDespacho` / `Certificado` / `Acta` / `DTE` / `Otro`; enum
  hardcoded)
- `Titulo` (varchar libre)
- `Descripcion` (TEXT libre)

Archivo:
- `NombreOriginal` (varchar obligatorio; nombre subido por el usuario)
- `NombreAlmacenado` (varchar obligatorio; nombre interno único en storage)
- `Extension` (varchar, normalizada en minúsculas)
- `MimeType` (varchar)
- `TamanoBytes` (BIGINT)
- `HashSha256` (varchar; hash del contenido para integridad/deduplicación)
- `RutaAlmacenamiento` (TEXT; ruta local o key del proveedor externo)
- `ProveedorAlmacenamiento` (`Local` / `Externo`; default `Local`)

Control y versionado:
- `Version` (entero; default 1)
- `AdjuntoAnteriorId` (FK opcional a `Adjunto`; versión reemplazada)
- `bEsUltimaVersion` (1/0; default 1)
- `bEsPrincipal` (1/0; default 0)
- `Visibilidad` (`Interno` / `Proyecto` / `Cliente`; enum hardcoded)
- `SubidoPorId` (FK a `Usuario`)
- `FechaSubida` (TIMESTAMPTZ)
- `MotivoEliminacion` (TEXT; obligatorio si se hace `bHabilitado = 0`)
- Auditoría estándar + `bHabilitado`.

> **Restricciones y reglas BL**:
> - No hay FK real a `EntidadTabla/EntidadId`; la BL valida que la entidad
>   exista, esté habilitada y pertenezca al mismo `TenantId`.
> - `EntidadTabla` se valida contra una whitelist hardcoded del sistema, no
>   es texto libre abierto desde la UI.
> - Whitelist inicial: `Usuario`, `UsuarioCategoriaManoObra`, `Oportunidad`,
>   `Cotizacion`, `Proyecto`, `OrdenTrabajo`, `BitacoraProyecto`,
>   `ChangeOrder`, `ReferenciaPresupuesto`, `MovimientoStock`, `Activo`,
>   `MantenimientoLog`, `MachineUsage`, `OrdenCompra`,
>   `RecepcionOrdenCompra`, `ValeBodega`, `FacturaSubcontrato`,
>   `ControlCalidad`, `DetalleControlCalidad`, `Despacho`,
>   `DetalleDespacho`, `FacturaCliente`, `DetalleFacturaCliente`.
> - `TamanoBytes > 0`.
> - `HashSha256` permite detectar duplicados, validar integridad y auditar
>   cambios de archivo.
> - Si se sube una nueva versión, la BL setea `bEsUltimaVersion = 0` en la
>   versión anterior y crea la nueva con `Version = anterior + 1`.
> - Solo un adjunto `bEsPrincipal = 1` por
>   `(EntidadTabla, EntidadId, TipoAdjunto)` entre habilitados.
> - `bHabilitado = 0` elimina lógicamente el adjunto; no borra el archivo
>   físico de inmediato. La purga física queda para una política/job futuro.
> - `Visibilidad = 'Cliente'` no habilita portal cliente. Solo prepara qué
>   archivos podrían exportarse/mostrarse al cliente en una fase futura.
> - Toda subida, nueva versión y eliminación lógica se audita en `AuditLog`
>   (bloque 27).

### Decisiones prácticas del bloque

- **Ruta/metadata, no binario**: la BD no guarda bytes del archivo.
- **Storage local inicial**: `ProveedorAlmacenamiento = 'Local'` cubre el
  MVP; `Externo` queda preparado para S3, Azure Blob u otro proveedor futuro.
- **Versionado simple**: `AdjuntoAnteriorId`, `Version` y
  `bEsUltimaVersion` permiten reemplazar un archivo sin perder histórico.
- **Visibilidad preparada**: `Interno`, `Proyecto`, `Cliente`; sin portal
  cliente por ahora.
- **Whitelist por BL**: evita que cualquier texto arbitrario apunte a tablas
  no soportadas.
- **DTE/SII futuro**: `TipoAdjunto = 'DTE'` permite guardar XML/PDF
  tributario cuando se implemente la integración SII futura.

### Conexiones con otros bloques

- **Bloques operativos cerrados**: `Adjunto` cubre respaldo documental para
  oportunidades, cotizaciones, proyectos, ODTs, bitácoras, inventario,
  activos, máquinas, OC, vales, facturas, calidad y despacho mediante
  `EntidadTabla + EntidadId`.
- **Bloque 25 (`FacturaCliente`)**: podrá guardar PDF interno, XML/PDF DTE
  futuro, comprobantes de envío y comprobantes de pago.
- **Bloque 27 (`AuditLog`)**: toda escritura sensible sobre adjuntos queda
  auditada, especialmente subida, reemplazo y eliminación lógica.

---

## 27. AuditLog ✅ ⚑

> **Concepto**: bitácora técnica/funcional append-only para responder de
> forma simple: quién hizo qué, sobre qué recurso, cuándo, desde dónde y con
> qué resultado. Cubre principalmente CRUD escritural, cambios de estado y
> eventos sensibles de seguridad/negocio.
>
> Decisión de diseño: se optimiza el volumen guardando **diffs de campos
> modificados**, no snapshots completos de filas enormes. Para lecturas
> normales (`SELECT`, listados, vistas) no se registra auditoría. Exportaciones
> o descargas sensibles sí pueden registrarse.

### `AuditLog` ⚑

> Excepción append-only:
> - Sin `bHabilitado`.
> - Sin `FechaModificacion`.
> - Sin `UsuarioModificacion`.
> - No se edita ni elimina desde la aplicación.

Identidad y contexto:
- `Id`
- `TenantId` (nullable; NULL solo para eventos globales de Super Admin)
- `TenantAfectadoId` (FK opcional a `Tenant`; útil cuando Super Admin crea,
  edita, pausa o cancela un tenant)
- `UsuarioId` (FK opcional a `Usuario`; NULL si el evento ocurre antes de
  autenticar o por job técnico sin usuario)
- `UsuarioEmailSnapshot` (varchar opcional)
- `UsuarioNombreSnapshot` (varchar opcional)
- `Modulo` (varchar; ej. `Proyecto`, `Cotizacion`, `Inventario`,
  `SuperAdmin`)
- `Recurso` (varchar; tabla o entidad lógica afectada)
- `RecursoId` (BIGINT opcional; NULL si la acción fallida no alcanzó a
  identificar recurso)
- `RecursoCodigo` (varchar opcional; ej. `COT-2026-0001-V1`,
  `PRY-2026-0004`, `OC-2026-0007`)

Acción y resultado:
- `Accion` (`Crear` / `Actualizar` / `EliminarLogico` / `Restaurar` /
  `CambiarEstado` / `Enviar` / `Aprobar` / `Rechazar` / `Anular` /
  `Cerrar` / `Despachar` / `Recibir` / `Pagar` / `CambiarPassword` /
  `CambiarPermisos` / `SubirAdjunto` / `ReemplazarAdjunto` / `Login` /
  `Exportar`; enum hardcoded)
- `Resultado` (`Exitoso` / `Fallido` / `Bloqueado`; enum hardcoded)
- `Resumen` (TEXT corto, pensado para UI; ej. "Juan aprobó
  OC-2026-0007")

Datos auditados:
- `CamposModificados` (JSONB; lista de nombres de campos modificados)
- `DatosAntes` (JSONB; solo valores anteriores de campos cambiados)
- `DatosDespues` (JSONB; solo valores nuevos de campos cambiados)
- `Metadata` (JSONB opcional; contexto liviano: motivo, estado anterior,
  estado nuevo, endpoint, job, validación que bloqueó, etc.)

Origen técnico:
- `IpOrigen` (varchar opcional)
- `UserAgent` (TEXT opcional)
- `RequestId` (varchar opcional)
- `CorrelationId` (varchar opcional; agrupa varios logs de la misma
  operación transaccional)
- `Fecha` (TIMESTAMPTZ)

> **Restricciones y reglas BL**:
> - `AuditLog` es append-only. No hay actualización ni borrado lógico desde
>   la app.
> - Se auditan escrituras CRUD: crear, actualizar, eliminación lógica y
>   restaurar.
> - Se auditan cambios de estado sensibles: aprobar, rechazar, anular,
>   cerrar, enviar, despachar, recibir, pagar.
> - Se auditan eventos de seguridad: login exitoso, login fallido, bloqueo,
>   cambio de password, cambio de roles/permisos.
> - Se auditan adjuntos: subir, reemplazar versión, eliminar lógico.
> - No se auditan lecturas normales ni listados para controlar volumen.
> - Exportaciones, descargas de adjuntos sensibles o acciones de auditoría
>   pueden auditarse con `Accion = 'Exportar'` u otra acción hardcoded futura.
> - Para `Actualizar`, `DatosAntes` y `DatosDespues` contienen solo los
>   campos modificados.
> - Para `Crear`, `DatosAntes = NULL` y `DatosDespues` contiene solo campos
>   clave/resumen, no toda la fila.
> - Para `EliminarLogico`, se guarda motivo y campos clave.
> - Para operaciones fallidas/bloqueadas, se guarda metadata mínima sin
>   persistir payload completo.
> - Nunca se guardan secretos: `PasswordHash`, tokens, JWT, claves API,
>   tokens de invitación, reset tokens ni archivos binarios. Si por contexto
>   aparece un campo sensible, la BL lo enmascara como `***`.
> - El `Resumen` lo genera la BL con texto corto y legible para UI.
> - `CorrelationId` permite relacionar una operación grande con varios logs
>   derivados, por ejemplo crear tenant + seeds + usuario admin inicial.
> - La política de retención/archivo histórico queda como decisión futura de
>   infraestructura; el modelo base conserva los logs append-only.

### Alcance inicial de auditoría

Auditar siempre:
- Super Admin: crear/editar/inhabilitar/restaurar tenant, pausar/reanudar/
  suspender/cancelar suscripción, marcar/anular/reabrir pagos de plataforma,
  CRUD de permisos globales.
- Seguridad: login exitoso/fallido, bloqueo por intentos, cambio de password,
  cambios de rol/permisos.
- Tenant operativo: CRUD escritural de entidades de negocio, aprobaciones,
  rechazos, anulaciones, cambios de estado, pagos, despachos recibidos,
  cierre/cancelación de proyecto.
- Trazabilidad financiera: creación/anulación de `ReferenciaPresupuesto`,
  aprobación/anulación de `FacturaSubcontrato`, movimientos de stock con
  impacto en proyecto.
- Archivos: subida, nueva versión y eliminación lógica de `Adjunto`.

No auditar por defecto:
- `SELECT`, vistas, búsquedas, paginación, filtros normales.
- Recalculos internos idempotentes que no cambian estado persistido.
- Jobs de mantenimiento que no modifican datos de negocio.

### Decisiones prácticas del bloque

- **Diffs, no snapshots completos**: controla crecimiento de BD.
- **Resumen legible**: facilita vista de auditoría tipo timeline.
- **Eventos fallidos mínimos**: se registra bloqueo/fallo sin guardar payload
  sensible.
- **Global y tenant**: `TenantId` puede ser NULL para Super Admin global;
  `TenantAfectadoId` permite saber qué empresa fue tocada.
- **Sin auditoría de lectura normal**: evita llenar la tabla con navegación
  cotidiana.
- **Preparado para particionado futuro**: si el volumen crece, `Fecha` y
  `TenantId` permiten particionar/archivar sin cambiar contrato lógico.

### Conexiones con otros bloques

- **Todos los bloques operativos**: registran escrituras sensibles en
  `AuditLog` desde BL.
- **Bloque 7 (`Usuario`, `Rol`, `Permiso`)**: registra cambios de seguridad y
  autorización.
- **Bloque 15 (`ReferenciaPresupuesto`)**: audita toda creación/anulación de
  imputaciones financieras.
- **Bloque 26 (`Adjunto`)**: audita subida, reemplazo y eliminación lógica
  de archivos.

---

## Decisiones transversales tomadas hasta ahora
- **Stack**: .NET 8 LTS estable + Dapper + PostgreSQL + Vue + DataTables + SweetAlert.
- **Borrado lógico universal** mediante `bHabilitado` (1/0).
- **Convención de booleanos en BD**: prefijo `b` minúscula seguido de
  PascalCase (`bHabilitado`, `bEsPrincipal`, `bEsRolSistema`, `bEsAdicion`,
  `bEsExentoIVA`, `bDebeCambiarPassword`, `bTieneCertificacion`, etc.). Sin
  excepciones para columnas booleanas. Los campos de auditoría no aplican.
- **Multi-tenant** por discriminador `TenantId`.
- **Region/Comuna** = constantes del proyecto, no tablas BD.
- **Sin integración SII / sin portal cliente** por ahora. `FacturaCliente`
  queda preparada con metadata DTE nullable para una integración SII futura,
  pero el MVP no emite ni consulta documentos tributarios electrónicos.
- **Pagos plataforma**: tablas globales `SuscripcionTenant` + `PagoSuscripcion`; catálogo editable `PlanSuscripcion` alineado a `SuscripcionTenant.Plan`, con **`LimiteUsuariosReferencia`** y **`MontoMensualReferencia`** para precios diferenciados por cantidad de usuarios/trabajadores contratados (`BASE_50`, `BASE_100`, `BASE_150`, etc.). `PlanSuscripcionPermiso` queda como extensión opcional si más adelante se venden capacidades funcionales distintas por plan.
- **Pagos proyecto**: resumen consolidado en `Proyecto`; pagos simples en
  `FacturaCliente`; sin tabla hija `PagoFacturaCliente` por ahora.
- **Suscripción pausable**: estado `Pausada` + bloqueo de login con mensaje
  *"Servicio pausado, póngase en contacto con nubihost.cl"*.
- **Usuario ↔ Departamento es N:N** (`UsuarioDepartamento`).
- **Bloqueo de login**: 5 intentos = 15 minutos.
- **Activación de cuenta**: en desarrollo, clave inicial = email; en producción, flujo con token (mismo esquema, distinto comportamiento).
- **2FA**: fuera de alcance por ahora.
- **Roles editables** por el admin del tenant via UI (selecciona permisos y scopes).
- **Tenant**: una sola UI/paleta de colores para toda la plataforma (no se personaliza por tenant).
- **Direcciones del tenant en N:N** (`DireccionTenant`) por casa matriz / sucursales / ODT.
- **`SitioWeb`** concentra la presencia web en Tenant, Cliente y Proveedor (URL o dominio); no hay columna `Dominio` aparte.
- **Máquinas = recurso interno, sin tarifa cobrable**: las máquinas no
  son `TipoLinea` cotizable y `MachineUsage` no genera
  `ReferenciaPresupuesto`. Su costo (depreciación, energía,
  mantenimiento) se absorbe en margen / overhead. El bloque 18 modela
  solo planificación y trazabilidad operativa (turnos, reservas, uso
  real), no costo cobrable.
- **Turnos del taller** vía `HorarioTurno` + `ActivoHorarioTurno`: cada
  activo puede tener N turnos asociados que definen su disponibilidad
  semanal. Sin turnos asociados = disponible 24/7. Las semillas básicas
  (`DIURNO`, `SABADO_AM`) se crean automáticamente al provisionar
  tenant.
- **Compras a proveedor**: la `OrdenCompra` es **inmutable una vez
  enviada** (las correcciones se hacen en la recepción, no en la OC).
  Toda línea apunta a un `Material` catalogado (sin línea libre).
  Servicios no van por OC, van por `FacturaSubcontrato` (bloque 22).
  Las OCs administrativas (`bEsAdministrativa = 1`) no requieren
  baseline y solo las activa el rol con permiso
  `ordenCompra.create_admin:tenant`. El precio realmente facturado por
  el proveedor se captura en `DetalleRecepcionOrdenCompra.PrecioUnitarioReal`
  y se propaga al `MovimientoStock.CostoUnitario` y a la
  `ReferenciaPresupuesto.PrecioUnitarioReal`. Las devoluciones a
  proveedor se modelan como `MovimientoStock` tipo
  `DevolucionProveedor` (no como tabla aparte). Sin flujo de
  aprobación interna por monto: quien tenga `ordenCompra.send:tenant`
  envía la OC.
- **ParteHoras omitido por ahora**: no se modela ni implementa un módulo
  formal de carga/aprobación/costeo de horas en esta etapa porque agranda
  demasiado la aplicación. Queda documentado como opción futura si el cliente
  final pide costeo real de mano de obra línea por línea. Mientras no exista,
  `ReferenciaPresupuesto.TipoEjecucion = 'ParteHoras'` queda reservado y no
  debe usarse en BL.
- **ValeBodega mínimo**: se modela solo como documento operativo de solicitud
  y despacho de materiales desde bodega hacia proyecto/ODT. No tiene
  aprobación formal, no reserva stock y no genera `ReferenciaPresupuesto`
  directo. Al despachar, la BL crea `MovimientoStock.Salida` con
  `EntidadOrigenTabla = 'ValeBodega'`; ese movimiento es el que descuenta
  stock y genera la imputación financiera contra baseline.
- **FacturaSubcontrato como costo directo**: servicios y subcontratos no
  pasan por `OrdenCompra` ni por `MovimientoStock`. El costo real se
  reconoce al aprobar la factura y se imputa directamente con
  `ReferenciaPresupuesto.TipoEjecucion = 'FacturaSubcontrato'`. Tiene
  aprobación simple por permiso, pagos parciales con campos en la misma
  tabla y `OrdenTrabajoId` opcional.
- **ControlCalidad operativo y liberador**: calidad no genera costo directo
  ni `ReferenciaPresupuesto`. Sirve como evidencia operativa y como gate de
  despacho final: el bloque 24 debe exigir un `ControlCalidad` cerrado,
  habilitado y con `bLiberaDespacho = 1` antes de despachar.
- **Despacho operativo, no financiero**: el despacho documenta entregas al
  cliente, pero no genera costo, stock ni factura. El despacho final requiere
  control de calidad liberador y, al quedar recibido, pasa el proyecto a
  `EN_REVISION` para cierre administrativo/facturación.
- **FacturaCliente preparada para SII futuro**: registra documentos de
  cobro al cliente y consolida pagos en `Proyecto`. No genera costo,
  `ReferenciaPresupuesto` ni stock. Guarda campos DTE/estado SII nullable
  para integración futura, sin implementar SII en esta etapa.
- **Adjuntos genéricos por ruta/metadata**: los archivos no se guardan como
  binario en BD. `Adjunto` usa `EntidadTabla + EntidadId` validado por BL,
  versionado simple, visibilidad y `HashSha256`, con storage local inicial
  y preparación para DTE/SII futuro.
- **AuditLog optimizado por diffs**: se auditan escrituras CRUD, cambios de
  estado y eventos sensibles, no lecturas normales. Guarda datos antes/después
  solo de campos modificados, con resumen legible para UI y sin secretos.

---

## Pendientes globales que todavía no abordamos
- Política de aprobación de cotizaciones por monto (matriz configurable por tenant).
- Multi-moneda y tipos de cambio (hoy todo CLP).
- `ConfiguracionTenant` (numeradores correlativos OP-, COT-, OC-, **`TasaIVADefault`**, **`PoliticaSobreconsumoBaseline`** (`Estricta` / `Flexible`), mensajes personalizables). **⚠️ Mientras esta tabla no exista**: la BL usa 19% IVA hardcoded como default al crear cotizaciones (campo `Cotizacion.TasaIVA` ya preparado como snapshot); y la política de sobreconsumo se asume `Flexible` hardcoded (campo `ReferenciaPresupuesto.PoliticaAplicada` ya preparado como snapshot).
- **Validación con el cliente final**: confirmar si en `Cotizacion` se usan
  `OverheadPorcentaje`, `ImprevistosPorcentaje` y `MargenPorcentaje` en la
  cabecera, o solo se manejan como líneas `Indirecto`. Hoy quedan opcionales
  (NULL) en el esquema para no condicionar la decisión.
- Sesiones / refresh tokens (¿stateless puro o con tabla `SesionUsuario`?).
- `HistorialPrecioProveedor` (append-only, histórico completo de precios).
- **Integración SII futura**: emisión DTE, timbraje/folios, envío,
  consulta de estado, XML/PDF tributario y manejo formal de notas de crédito
  / débito. `FacturaCliente` queda preparada con metadata, pero la
  integración queda fuera del modelo base actual.
- **Historial detallado de pagos de factura cliente**: hoy los pagos se
  manejan simple en `FacturaCliente`. Si se requiere múltiples pagos con
  auditoría completa por evento, se agrega `PagoFacturaCliente`.
- **Escaneo antivirus / validación avanzada de archivos**: fuera del modelo
  base. El MVP valida extensión, MIME, tamaño y hash; escaneo formal queda
  para una fase técnica posterior.
- **Política de purga física de adjuntos eliminados**: `bHabilitado = 0`
  oculta el adjunto, pero la eliminación física diferida queda para un job
  futuro.
- **Retención / archivado de AuditLog**: el modelo conserva logs append-only.
  Si el volumen crece, se definirá política de particionado, retención o
  archivado histórico por fecha/tenant.
- **Retenciones, anticipos y descuentos formales en subcontratos**: fuera
  del modelo base. Si el cliente final los exige como cálculo/auditoría
  formal, se modelan sobre `FacturaSubcontrato` o una tabla hija específica.
- **Plantillas reutilizables de control de calidad**: fuera del modelo base.
  Hoy `DetalleControlCalidad` es libre; si el cliente final pide checklists
  estándar por tipo de trabajo, se modelan tablas de plantilla después.
- **`ParteHoras` futuro opcional**: solo si el cliente final exige costeo
  formal de mano de obra real contra baseline. Diseño base documentado en
  bloque 20, pero fuera del modelo base actual.
- Política de cuántos `Vencido` consecutivos suspenden la suscripción.
- **Política de costeo avanzada** (FIFO / Promedio Ponderado): hoy usamos
  costo de referencia (`Material.PrecioReferencia`) más snapshot histórico
  por movimiento (`MovimientoStock.CostoUnitario`). Si después se
  necesitan reportes contables exactos por lote, se calcula ex post desde
  `MovimientoStock` (la información cruda ya queda almacenada).
- **Métodos de depreciación adicionales** (`SaldosDecrecientes`,
  `UnidadesProducidas`): hoy solo `Lineal`. Si el cliente final lo pide,
  se agregan al enum sin migrar el esquema.
- **Préstamos de materiales** entre proyectos / bodegas (aún no modelado;
  podría requerir `PrestamoMaterial` con tipo de movimiento dedicado o
  resolverse con `Transferencia` + flag).
- **Tipo de entrada de bitácora dedicado a compras directas**: hoy la BL
  usa `TipoEntradaBitacora = 'AVANCE'` para registrar `ConsumoDirecto`.
  Si se quiere distinguirlo, agregar tipo `COMPRA_DIRECTA` al seed del
  bloque 13 (no rompe nada, es aditivo).
- **`TareaDependencia`** (precedencias entre tareas / ODTs): se modelará
  cuando lleguemos a la implementación del Kanban con flujos secuenciales.
- **Vista Kanban**: tres niveles previstos — Kanban de proyectos (por
  `EstadoProyecto`), Kanban de ODTs por proyecto (por `EstadoOrdenTrabajo`)
  y Kanban personal del operario (sus ODTs asignadas vía
  `OrdenTrabajoAsignacion`). El campo `Color` en los catálogos de estado
  ya queda preparado para esto.
- **Sistema de notificaciones + tags / menciones** (`@usuario` en bitácora,
  asignación de ODT, cambios de estado): frente abierto para más adelante,
  sin tabla aún.
- **Automatizaciones al adjudicar una `Cotizacion`** (todas a evaluar
  cuando lleguemos al frontend / BL):
  - Pre-generar `TareaProyecto` agrupando líneas por tipo.
  - Pre-generar `OrdenCompra` sugeridas desde líneas tipo `Material` con
    proveedor preferido (bloque 19).
  - Pre-generar `MachineBooking` desde `OrdenTrabajo.MaquinaId` cuando
    las ODTs se generen (bloque 18).
  - Copiar dirección de obra desde la oportunidad/cotización al proyecto.
  - Calcular `FechaTerminoPlanificada` desde
    `Cotizacion.PlazoEjecucionDiasHabiles` saltando `Feriado`.
  - Notificar al jefe de proyecto al ser asignado.

---

*Última actualización: bloque 27 (`AuditLog`) cerrado. Decisión clave: auditoría append-only optimizada por diffs; cubre escrituras CRUD, cambios de estado y eventos sensibles, no lecturas normales. Guarda resumen legible, datos antes/después solo de campos modificados y evita secretos para controlar volumen. Roadmap de modelado base cerrado.*
