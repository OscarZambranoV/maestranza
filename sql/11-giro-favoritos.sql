-- Agrega favoritos por tenant para el catalogo de giros.
-- Ejecutar antes de usar el flujo de favoritos en la aplicacion.
-- Idempotente: no duplica columnas, constraints ni indices.

ALTER TABLE public."Giro"
    ADD COLUMN IF NOT EXISTS "bFavorito" smallint NOT NULL DEFAULT 0;

ALTER TABLE public."Giro"
    ADD COLUMN IF NOT EXISTS "OrdenFavorito" integer NOT NULL DEFAULT 0;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'Giro_bFavorito_check'
          AND conrelid = 'public."Giro"'::regclass
    ) THEN
        ALTER TABLE public."Giro"
            ADD CONSTRAINT "Giro_bFavorito_check"
            CHECK ("bFavorito" = ANY (ARRAY[0, 1]));
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS "IX_Giro_Tenant_Favorito"
    ON public."Giro" ("TenantId", "bFavorito" DESC, "OrdenFavorito", "Orden", "Nombre")
    WHERE "bHabilitado" = 1;
