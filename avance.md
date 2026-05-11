# Avance del Proyecto — Maestranza Composer

> Última actualización: 2026-05-07

Este documento refleja el estado de implementación de cada bloque funcional definido en `propuestabd.md`, cruzando las capas: **Schema (BD)** → **DAL** → **BL** → **Controller** → **Frontend (JS + Razor)**.

---

## Tabla resumen

| # | Bloque | Schema | DAL | BL | Controller | Frontend | Estado |
|---|--------|:------:|:---:|:--:|:----------:|:--------:|:------:|
| 1 | Cliente, DireccionCliente, ContactoCliente | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 2 | Proveedor, Giro, DireccionProveedor, ContactoProveedor | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 3 | SuscripcionTenant, PagoSuscripcion, PlanSuscripcion | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 4 | Campos de pago en Proyecto | ✅ | — | — | — | — | ✅ |
| 5 | Usuario, Departamento, UsuarioDepartamento | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 6 | Tenant, DireccionTenant | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 7 | RBAC: Permiso, Rol, RolPermiso, UsuarioRol | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 8 | UnidadMedida | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 8b | FormaPago | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 9 | CategoriaMaterial, Material, MaterialProveedor | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 10 | CategoriaManoObra, RecargoCatMO, UsuarioCatMO | ✅ | 🟡 | 🟡 | 🟡 | 🟡 | 🟡 |
| 11 | Oportunidad, FlujoAprobacion, Feriados | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 12 | Cotizacion, LineaCotizacion | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 13 | Proyecto, EstadoProyecto, TareaProyecto, ODT, Bitacora | ✅ | 🔄 | 🔄 | ✅ | 🔄 | 🔄 |
| 14 | ChangeOrder, LineaChangeOrder | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 15 | ReferenciaPresupuesto | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 16 | Inventario (Bodega, ItemInventario, MovimientoStock, TomaInventario) | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 17 | Activos depreciabes (CategoriaActivo, EstadoActivo, Activo, Depreciacion, Mantenimiento) | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 18 | Turnos, reservas y uso de maquinas | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 19 | Compras (OrdenCompra, LineaOC, RecepcionOC, DetalleRecepcion) | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 20 | ParteHoras | ⏸ | ⏸ | ⏸ | ⏸ | ⏸ | ⏸ |
| 21 | ValeBodega, DetalleValeBodega | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 22 | FacturaSubcontrato | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 23 | ControlCalidad, DetalleCC | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 24 | Despacho, DetalleDespacho | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 25 | FacturaCliente, DetalleFC | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 26 | Adjunto | ✅ | ✅ | ✅ | ❌ | ❌ | 🔄 |
| 27 | AuditLog | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |

**Leyenda:** ✅ Completo | 🔄 En progreso | 🟡 Parcial (solo algunas tablas del bloque) | ⏸ Diferido/Pausado | ❌ No iniciado | — No aplica en esa capa

---

## Conteo global

| Estado | Cantidad | Bloques |
|--------|----------|---------|
| ✅ Completos | **13** | #1, #2, #3, #4, #5, #6, #7, #8, #8b, #9, #11, #12 |
| 🔄 En progreso | **2** | #13, #26 |
| 🟡 Parcial | **1** | #10 |
| ⏸ Diferido | **1** | #20 |
| ❌ Sin iniciar | **13** | #14, #15, #16, #17, #18, #19, #21, #22, #23, #24, #25, #27 |

---

## Detalle por bloque

### #1 — Cliente y relacionadas ✅
- **Tablas**: `Cliente`, `DireccionCliente`, `ContactoCliente`
- **DAL**: Repositorio completo
- **BL**: Servicio completo
- **Controller**: CRUD endpoints
- **Frontend**: Pantalla completa con DataTables

### #2 — Proveedor y relacionadas ✅
- **Tablas**: `Proveedor`, `Giro`, `DireccionProveedor`, `ContactoProveedor`
- **DAL**: Repositorio completo
- **BL**: Servicio completo
- **Controller**: CRUD endpoints
- **Frontend**: Pantalla completa con DataTables

### #3 — Suscripcion y pagos de plataforma ✅
- **Tablas**: `SuscripcionTenant`, `PagoSuscripcion`, `PlanSuscripcion`
- **DAL**: Repositorio completo
- **BL**: Servicio completo
- **Controller**: Endpoints Super Admin + PagoEmpresa + PlanAdmin
- **Frontend**: Pantallas de gestion de suscripciones, pagos y planes

### #4 — Estado de pago del proyecto ✅
- **Tablas**: Campos agregados a `Proyecto` (no entidades independientes)
- Schema listo; se integra cuando #13 avance

### #5 — Usuario y Departamento ✅
- **Tablas**: `Usuario`, `Departamento`, `UsuarioDepartamento`
- **DAL**: `UsuarioRepositorio` (maneja `ReemplazarDepartamentos`, `ListarDepartamentos`), `DepartamentoRepositorio`
- **BL**: `UsuarioServicio` (incluye `GuardarDepartamentosAsync`), `DepartamentoServicio`
- **Controller**: `UsuarioController` (12 endpoints, incluye `GuardarDepartamentos`, `DepartamentosDisponibles`), `DepartamentoController`
- **Frontend**: `usuario.js` (asignacion de departamentos con checkboxes + principal), `departamento.js`; vistas Razor para ambos
- **Patron**: `UsuarioDepartamento` se maneja con patron *"replace-all"* (se deshabilitan filas existentes y se insertan nuevas, no hay CRUD individual)
- **Pendiente menor**: UI de Departamento no permite seleccionar `JefeDepartamentoId` (siempre envia `null`)

### #6 — Tenant y DireccionTenant ✅
- **Tablas**: `Tenant`, `DireccionTenant`
- **DAL**: `TenantAltaRepositorio`
- **BL**: `SuperAdminTenantServicio`, `EmpresaSesionServicio`
- **Frontend**: `superadmin-tenant.js`, `empresa-panel.js`
- **Provisionamiento al alta**: crea suscripción con `PlanSuscripcionId` cuando existe, usuario admin inicial, roles base, `RolPermiso` por defecto y catálogos semilla mínimos del tenant (`UnidadMedida`, oportunidad/cierre/feriados, mano de obra, estados de proyecto/ODT/bitácora, bodega central, activos, turnos y estados de OC).

### #7 — RBAC: Permiso, Rol, RolPermiso, UsuarioRol ✅
- **Tablas**: `Permiso`, `Rol`, `RolPermiso`, `UsuarioRol`
- **DAL + BL + Controller + Frontend**: Completos, gestion de roles y permisos
- **Seed al crear tenant**: se aseguran permisos globales base, nacen 7 roles sistema y se asigna `RolPermiso` inicial; `ADMIN_TENANT` recibe todos los permisos activos.

### #3 — Planes (PlanSuscripcion) — CRUD propio ✅
- **DAL**: `PlanAdminRepositorio` (Listar, Obtener, ObtenerActivoPorTextoPlan, Guardar, MarcarInhabilitado, ExisteOtroPlanHabilitado, ContarUsoSuscripcionPorPlan)
- **BL**: `PlanAdminServicio` (validaciones, Guardar, Eliminar)
- **Controller**: `PlanAdminController` (Index, Listar, Obtener, Guardar, Eliminar)
- **Frontend**: `plan-admin.js` + `Views/PlanAdmin/Index.cshtml` (DataTables, modal, CRUD completo)

### #8 — UnidadMedida ✅
- **Tablas**: `UnidadMedida`
- **DAL**: `UnidadMedidaRepositorio` (ListarPorTenant, ObtenerPorTenant, ExisteCodigoOtro, Insertar, Actualizar, MarcarInhabilitado)
- **BL**: `UnidadMedidaServicio` (validaciones: Codigo, Nombre, Tipo, Decimales; Guardar con transaccion)
- **Controller**: `UnidadMedidaController` (Index, Listar, Obtener, Guardar, Eliminar)
- **Frontend**: `unidad-medida.js` + `Views/UnidadMedida/Index.cshtml` (DataTables, modal, CRUD completo)
- **Seed al crear tenant**: UN, KG, TON, M, M2, M3, LT, HR, DIA, GL.

### #8b — FormaPago ✅
- **Tablas**: `FormaPago`
- **DAL**: `FormaPagoRepositorio` (ListarPorTenant, ObtenerPorTenant, ExisteCodigoOtro, EstaUsadaEnCotizacion, Insertar, Actualizar, MarcarInhabilitado) + `FormaPagoRepositorioNulo`. Guard dinámico con `SoportaTablaAsync` para evitar error 42P01 si la tabla no se migró aún.
- **BL**: `FormaPagoServicio` (validaciones: Tipo, Codigo único case-insensitive, cuotas > 0, anticipo 0–100, bloqueo de borrado para formas sistema y cotizaciones activas; Guardar con transacción)
- **Controller**: `FormaPagoController` (Index, Listar, Obtener, Guardar, Eliminar)
- **Frontend**: `forma-pago.js` + `Views/FormaPago/Index.cshtml` (tabla manual, modal Bootstrap 5, helpers de `Generic.js`)
- **Menu**: Sección Sistema, ícono `mdi-cash-multiple`
- **Seed**: `sql/07-forma-pago.sql` (CONTADO, CREDITO_30, ANTICIPO_50_SALDO_ENTREGA, ANTICIPO_30_SALDO_ENTREGA, OTRO)

### #9 — CategoriaMaterial, Material, MaterialProveedor ✅
- **Tablas**: `CategoriaMaterial`, `Material`, `MaterialProveedor`
- **DAL**: `CategoriaMaterialRepositorio` (7 métodos), `MaterialRepositorio` (7 métodos), `MaterialProveedorRepositorio` (7 métodos) + interfaces + Nulo
- **BL**: `CategoriaMaterialServicio`, `MaterialServicio`, `MaterialProveedorServicio` con validaciones de negocio y transacciones
- **Controller**: `CategoriaMaterialController` (CRUD completo), `MaterialController` (CRUD + endpoints anidados de proveedores: ListarProveedores, GuardarProveedor, EliminarProveedor)
- **Frontend**: `categoria-material.js` + `material.js` + vistas Razor con modales Bootstrap 5
- **DI**: Registrado en DAL (InMemory + PostgreSQL) y BL
- **Observaciones menores**: MaterialProveedor sin botón "Editar" en UI (solo "Quitar"); tablas de listado renderizadas manualmente sin DataTables

### #10 — CategoriaManoObra, RecargoCategoriaManoObra, UsuarioCategoriaManoObra 🟡
- **Tablas**: `CategoriaManoObra` (implementada), `RecargoCategoriaManoObra` (✅ implementado), `UsuarioCategoriaManoObra` (pendiente)
- **DAL**: `CategoriaManoObraRepositorio` (CRUD completo) + Nulo; `RecargoCategoriaManoObraRepositorio` (ListarPorCategoria, ObtenerPorTenant, ExisteNombreOtro, Insertar, Actualizar, MarcarInhabilitado) + Nulo
- **BL**: `CategoriaManoObraServicio`; `RecargoCategoriaManoObraServicio` (validaciones: nombre único por categoría, porcentaje ≥ 0, baja lógica)
- **Controller**: `CategoriaManoObraController` (CRUD completo); `RecargoCategoriaManoObraController` (Index con `categoriaId`, Listar, Obtener, Guardar, Eliminar)
- **Frontend**: `categoria-mano-obra.js`; `recargo-categoria-mano-obra.js` + `Views/RecargoCategoriaManoObra/Index.cshtml`
- **DI**: Ambos registrados en DAL (InMemory + PostgreSQL) y BL
- **Falta**: CRUD de UsuarioCategoriaManoObra (asignación de usuarios a categorías)

### #11 — Oportunidad + FlujoAprobacion + Feriados ✅
- **Tablas**: `Oportunidad`, `OrigenOportunidad`, `MotivoCierreOportunidad`, `EtapaAprobacionPlantilla`, `FlujoAprobacionOportunidad`, `PasoFlujoAprobacion`, `Feriado`
- **DAL + BL + Controller + Frontend**: Completos

### #12 — Cotizacion y LineaCotizacion ✅
- **Tablas**: `Cotizacion`, `LineaCotizacion`
- **DAL**: `CotizacionRepositorio` (Listar con filtros de estado/busqueda, Obtener con lineas anidadas, GuardarCabecera, GuardarLinea, EliminarLinea, EnviarCliente, AdjudicarYCrearProyecto, ObtenerCatalogos) + Nulo
- **BL**: `CotizacionServicio` (validaciones, calculos de subtotales/IVA, transiciones de estado: EnEdicion → Enviada → Adjudicada)
- **Controller**: `CotizacionController` (Index, Listar, Obtener, Catalogos, GuardarCabecera, GuardarLinea, EliminarLinea, EnviarCliente, Adjudicar). `PreCotizacionController` como stub de navegacion (redirige a Cotizacion)
- **Frontend**: `cotizacion.js` + `Views/Cotizacion/Index.cshtml`
- **Flujo**: Cotizacion nace directa (sin propuesta/oportunidad obligatoria) o desde una Oportunidad. Al adjudicar se crea automaticamente un Proyecto
- **DI**: Registrado en DAL (InMemory + PostgreSQL) y BL

### #13 — Proyecto, Tareas, ODT, Bitacora 🔄
- **Schema**: ✅ Todas las tablas existen (`Proyecto`, `EstadoProyecto`, `TareaProyecto`, `OrdenTrabajo`, `EstadoOrdenTrabajo`, `OrdenTrabajoAsignacion`, `BitacoraProyecto`, `TipoEntradaBitacora`)
- **DAL**: `ProyectoFlujoRepositorio` existe pero limitado
- **BL**: `ProyectoFlujoServicio` existe pero limitado
- **Controller**: `ProyectoController`, `ProyectoGpt55Controller`
- **Frontend**: `proyecto.js`, `proyecto-gpt55.js`
- **Falta**: CRUD completo de TareaProyecto, OrdenTrabajo, BitacoraProyecto

### #14 — ChangeOrder y LineaChangeOrder ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #15 — ReferenciaPresupuesto ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #16 — Inventario ❌
- **Schema**: ✅ (`Bodega`, `ItemInventario`, `MovimientoStock`, `TomaInventario`, `DetalleTomaInventario`)
- **DAL/BL/Controller/Frontend**: No implementado

### #17 — Activos depreciabes ❌
- **Schema**: ✅ (`CategoriaActivo`, `EstadoActivo`, `Activo`, `DepreciacionEntry`, `MantenimientoLog`)
- **DAL/BL/Controller/Frontend**: No implementado

### #18 — Turnos y uso de maquinas ❌
- **Schema**: ✅ (`HorarioTurno`, `ActivoHorarioTurno`, `MachineBooking`, `MachineUsage`)
- **DAL/BL/Controller/Frontend**: No implementado

### #19 — Compras (Orden de compra) ❌
- **Schema**: ✅ (`EstadoOrdenCompra`, `OrdenCompra`, `LineaOrdenCompra`, `RecepcionOrdenCompra`, `DetalleRecepcionOrdenCompra`)
- **DAL/BL/Controller/Frontend**: No implementado

### #20 — ParteHoras ⏸
- **Decisión**: Omitido por ahora (opcional futuro)

### #21 — ValeBodega ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #22 — FacturaSubcontrato ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #23 — ControlCalidad ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #24 — Despacho ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #25 — FacturaCliente ❌
- **Schema**: ✅
- **DAL/BL/Controller/Frontend**: No implementado

### #26 — Adjunto 🔄
- **DAL + BL**: Existen pero sin controller dedicado ni frontend
- **Falta**: Endpoint y pantalla de subida/descarga de archivos

### #27 — AuditLog ❌
- **Schema**: ✅ Tabla `AuditLog` existe
- **DAL/BL/Controller/Frontend**: No implementado

---

## Progreso estimado por capa

| Capa | Completado | Pendiente | % |
|------|-----------|-----------|---|
| Schema (tablas BD) | ~27 bloques | 1 diferido | ~96% |
| DAL (repositorios) | ~13 bloques | ~13 bloques | ~50% |
| BL (servicios) | ~13 bloques | ~13 bloques | ~50% |
| Controllers (endpoints) | ~13 bloques | ~13 bloques | ~50% |
| Frontend (JS + Razor) | ~13 bloques | ~13 bloques | ~50% |

**Progreso global estimado: ~46%** (#8b FormaPago completado, #10 parcial, #12 completado)

---

## Proximos pasos sugeridos (por dependencia funcional)

1. **#10 completar RecargoCatMO + UsuarioCatMO** — Recargos y asignacion de usuarios a categorias de mano de obra
2. **#13 completar Proyecto** (TareaProyecto, ODT, Bitacora) — Ya parcialmente hecho
3. **#16 Inventario** — Bodegas, stock, movimientos
4. **#19 Compras** — Ordenes de compra y recepcion
5. **#14 ChangeOrder** — Cambios sobre cotizacion/proyecto
