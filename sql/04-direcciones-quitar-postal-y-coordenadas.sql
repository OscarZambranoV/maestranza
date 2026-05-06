-- Quitar etiqueta libre, código postal y coordenadas de tablas de direcciones (no usadas por la app).
-- Afecta: DireccionCliente, DireccionProveedor, DireccionTenant.
-- Ejecutar contra la BD del tenant/proyecto; idempotente (IF EXISTS).

BEGIN;

ALTER TABLE IF EXISTS public."DireccionCliente"
    DROP COLUMN IF EXISTS "Etiqueta",
    DROP COLUMN IF EXISTS "CodigoPostal",
    DROP COLUMN IF EXISTS "Latitud",
    DROP COLUMN IF EXISTS "Longitud";

ALTER TABLE IF EXISTS public."DireccionProveedor"
    DROP COLUMN IF EXISTS "Etiqueta",
    DROP COLUMN IF EXISTS "CodigoPostal",
    DROP COLUMN IF EXISTS "Latitud",
    DROP COLUMN IF EXISTS "Longitud";

ALTER TABLE IF EXISTS public."DireccionTenant"
    DROP COLUMN IF EXISTS "Etiqueta",
    DROP COLUMN IF EXISTS "CodigoPostal",
    DROP COLUMN IF EXISTS "Latitud",
    DROP COLUMN IF EXISTS "Longitud";

COMMIT;
