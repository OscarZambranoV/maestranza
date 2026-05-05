-- Opcional pagos empresa: primer periodo desde el mes del alta aun cuando el alta sea posterior al dia de cobro ese mes.
ALTER TABLE public."SuscripcionTenant"
    ADD COLUMN IF NOT EXISTS "CobroPrimerMesInmediato" smallint NOT NULL DEFAULT 0;

ALTER TABLE public."SuscripcionTenant"
    DROP CONSTRAINT IF EXISTS "CK_SuscripcionTenant_CobroPrimerMesInmediato";

ALTER TABLE public."SuscripcionTenant"
    ADD CONSTRAINT "CK_SuscripcionTenant_CobroPrimerMesInmediato"
    CHECK (("CobroPrimerMesInmediato" = ANY (ARRAY[0, 1])));
