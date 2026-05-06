-- Migración: cupos de usuarios + referencia por plan (propuestabd.md §3).
-- Idempotente: seguro ejecutar más de una vez.
-- Ejecutar en PostgreSQL contra la BD de Maestranza (ej. bdFast).

-- Catálogo: cupo típico asociado al SKU (opcional por fila).
ALTER TABLE public."PlanSuscripcion"
    ADD COLUMN IF NOT EXISTS "LimiteUsuariosReferencia" integer;

COMMENT ON COLUMN public."PlanSuscripcion"."LimiteUsuariosReferencia" IS
    'Cupo típico del plan en catálogo; se puede copiar como valor inicial en SuscripcionTenant.LimiteUsuarios al alta.';

-- Suscripción vigente por tenant: tope contractual de usuarios tenant habilitados (no Super Admin).
ALTER TABLE public."SuscripcionTenant"
    ADD COLUMN IF NOT EXISTS "LimiteUsuarios" integer;

COMMENT ON COLUMN public."SuscripcionTenant"."LimiteUsuarios" IS
    'NULL = sin tope pactado en BD. Entero ≥ 1 = máximo usuarios tenant con bHabilitado=1, bEsSuperAdmin=0.';

-- Restricciones (fallan si ya existen nombres: ignorar manualmente si reaplicás).
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'CK_PlanSuscripcion_LimiteUsuariosReferencia'
    ) THEN
        ALTER TABLE public."PlanSuscripcion"
            ADD CONSTRAINT "CK_PlanSuscripcion_LimiteUsuariosReferencia"
            CHECK ("LimiteUsuariosReferencia" IS NULL OR "LimiteUsuariosReferencia" >= 1);
    END IF;
END $$;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'CK_SuscripcionTenant_LimiteUsuarios'
    ) THEN
        ALTER TABLE public."SuscripcionTenant"
            ADD CONSTRAINT "CK_SuscripcionTenant_LimiteUsuarios"
            CHECK ("LimiteUsuarios" IS NULL OR "LimiteUsuarios" >= 1);
    END IF;
END $$;

-- Ejemplo opcional para filas ya existentes (ajusta según negocio).
UPDATE public."PlanSuscripcion"
SET "LimiteUsuariosReferencia" = COALESCE("LimiteUsuariosReferencia", 50)
WHERE lower(trim("Plan"::text)) = 'standard'
  AND COALESCE("bHabilitado", 1) = 1;
