-- Consolida "Dominio" en "SitioWeb" y elimina la columna "Dominio" en Cliente, Proveedor y Tenant.
-- Idempotente parcialmente: ejecutar una vez tras respaldo. DROP COLUMN IF EXISTS permite re-ejecutar DROP.

-- Datos previos: si SitioWeb está vacío y Dominio tiene valor, copiar a SitioWeb.
UPDATE public."Cliente"
SET "SitioWeb" = NULLIF(TRIM("Dominio"), '')
WHERE COALESCE(NULLIF(TRIM(COALESCE("SitioWeb", '')), ''), '') = ''
  AND COALESCE(NULLIF(TRIM(COALESCE("Dominio", '')), ''), '') <> '';

UPDATE public."Proveedor"
SET "SitioWeb" = NULLIF(TRIM("Dominio"), '')
WHERE COALESCE(NULLIF(TRIM(COALESCE("SitioWeb", '')), ''), '') = ''
  AND COALESCE(NULLIF(TRIM(COALESCE("Dominio", '')), ''), '') <> '';

UPDATE public."Tenant"
SET "SitioWeb" = NULLIF(TRIM("Dominio"), '')
WHERE COALESCE(NULLIF(TRIM(COALESCE("SitioWeb", '')), ''), '') = ''
  AND COALESCE(NULLIF(TRIM(COALESCE("Dominio", '')), ''), '') <> '';

ALTER TABLE public."Cliente" DROP COLUMN IF EXISTS "Dominio";
ALTER TABLE public."Proveedor" DROP COLUMN IF EXISTS "Dominio";
ALTER TABLE public."Tenant" DROP COLUMN IF EXISTS "Dominio";
