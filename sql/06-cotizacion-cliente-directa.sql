-- Habilita cotizaciones directas con cliente propio.
-- Ejecutar despues de crear el esquema base de bdFast.
-- Es idempotente: agrega columnas faltantes, respalda cotizaciones existentes desde Oportunidad
-- y crea las FK solo si no existen.

ALTER TABLE public."Cotizacion"
    ADD COLUMN IF NOT EXISTS "ClienteId" bigint;

ALTER TABLE public."Cotizacion"
    ADD COLUMN IF NOT EXISTS "ContactoClienteId" bigint;

UPDATE public."Cotizacion" c
SET
    "ClienteId" = op."ClienteId",
    "ContactoClienteId" = COALESCE(c."ContactoClienteId", op."ContactoClienteId"),
    "FechaModificacion" = NOW()
FROM public."Oportunidad" op
WHERE c."TenantId" = op."TenantId"
  AND c."OportunidadId" = op."Id"
  AND c."ClienteId" IS NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'Cotizacion_ClienteId_fkey'
          AND conrelid = 'public."Cotizacion"'::regclass
    ) THEN
        ALTER TABLE public."Cotizacion"
            ADD CONSTRAINT "Cotizacion_ClienteId_fkey"
            FOREIGN KEY ("ClienteId") REFERENCES public."Cliente"("Id");
    END IF;
END $$;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'Cotizacion_ContactoClienteId_fkey'
          AND conrelid = 'public."Cotizacion"'::regclass
    ) THEN
        ALTER TABLE public."Cotizacion"
            ADD CONSTRAINT "Cotizacion_ContactoClienteId_fkey"
            FOREIGN KEY ("ContactoClienteId") REFERENCES public."ContactoCliente"("Id");
    END IF;
END $$;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM public."Cotizacion"
        WHERE "ClienteId" IS NULL
    ) THEN
        ALTER TABLE public."Cotizacion"
            ALTER COLUMN "ClienteId" SET NOT NULL;
    ELSE
        RAISE NOTICE 'Cotizacion.ClienteId queda nullable porque existen filas sin cliente; corregir datos y volver a ejecutar.';
    END IF;
END $$;

