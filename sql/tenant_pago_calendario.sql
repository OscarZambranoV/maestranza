-- Calendario de cobro configurable por tenant (compatible con modulo Pagos empresa / Beta).
ALTER TABLE public."Tenant"
ADD COLUMN IF NOT EXISTS "TipoPagoDefault" character varying(20) DEFAULT 'MENSUAL' NOT NULL;

ALTER TABLE public."Tenant"
ADD COLUMN IF NOT EXISTS "DiaPagoDefault" integer DEFAULT 5 NOT NULL;

ALTER TABLE public."Tenant"
ADD COLUMN IF NOT EXISTS "MesPagoDefault" integer DEFAULT 1 NOT NULL;

ALTER TABLE public."Tenant"
DROP CONSTRAINT IF EXISTS "CK_Tenant_TipoPagoDefault";

ALTER TABLE public."Tenant"
ADD CONSTRAINT "CK_Tenant_TipoPagoDefault" CHECK (
  upper(trim(("TipoPagoDefault")::text)) = ANY (ARRAY['MENSUAL'::text, 'ANUAL'::text]));

ALTER TABLE public."Tenant"
DROP CONSTRAINT IF EXISTS "CK_Tenant_DiaPagoDefault";

ALTER TABLE public."Tenant"
ADD CONSTRAINT "CK_Tenant_DiaPagoDefault" CHECK (("DiaPagoDefault" >= 1) AND ("DiaPagoDefault" <= 31));

ALTER TABLE public."Tenant"
DROP CONSTRAINT IF EXISTS "CK_Tenant_MesPagoDefault";

ALTER TABLE public."Tenant"
ADD CONSTRAINT "CK_Tenant_MesPagoDefault" CHECK (("MesPagoDefault" >= 1) AND ("MesPagoDefault" <= 12));

CREATE INDEX IF NOT EXISTS "IX_PagoSuscripcion_Tenant_AnioMes"
ON public."PagoSuscripcion" USING btree ("TenantId", "PeriodoAnio", "PeriodoMes")
WHERE ("bHabilitado" = 1);
