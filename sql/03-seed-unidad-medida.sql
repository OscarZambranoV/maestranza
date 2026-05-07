-- Seed inicial de UnidadMedida por tenant.
-- Inserta las 10 unidades base definidas en propuestabd.md (bloque 8).
-- Idempotente: solo inserta si no existen para el tenant indicado.
--
-- Uso: reemplazar @TENANT_ID por el TenantId correspondiente antes de ejecutar.
--      O bien ejecutar para todos los tenants con el bloque de la parte inferior.

-- ============================================================
-- 1. Seed para un tenant específico
-- ============================================================
-- DO $$
-- DECLARE
--     _tid BIGINT := 1;  -- <- cambiar al TenantId deseado
-- BEGIN
--     INSERT INTO public."UnidadMedida" ("TenantId", "Codigo", "Nombre", "Tipo", "Decimales", "bHabilitado", "UsuarioCreacion")
--     VALUES
--         (_tid, 'UN',   'Unidad',           'Cantidad', 0, 1, 1),
--         (_tid, 'KG',   'Kilogramo',        'Peso',     2, 1, 1),
--         (_tid, 'TON',  'Tonelada',         'Peso',     3, 1, 1),
--         (_tid, 'M',    'Metro',            'Longitud', 2, 1, 1),
--         (_tid, 'M2',   'Metro cuadrado',   'Area',     2, 1, 1),
--         (_tid, 'M3',   'Metro cúbico',     'Volumen',  3, 1, 1),
--         (_tid, 'LT',   'Litro',            'Volumen',  2, 1, 1),
--         (_tid, 'HR',   'Hora',             'Tiempo',   2, 1, 1),
--         (_tid, 'DIA',  'Día',              'Tiempo',   2, 1, 1),
--         (_tid, 'GL',   'Global / Suma alzada', 'Cantidad', 0, 1, 1)
--     ON CONFLICT DO NOTHING;
-- END $$;

-- ============================================================
-- 2. Seed para todos los tenants existentes que aún no tengan unidades
-- ============================================================
DO $$
DECLARE
    t RECORD;
BEGIN
    FOR t IN SELECT "Id" FROM public."Tenant" WHERE COALESCE("bHabilitado", 1) = 1
    LOOP
        INSERT INTO public."UnidadMedida" ("TenantId", "Codigo", "Nombre", "Tipo", "Decimales", "bHabilitado", "UsuarioCreacion")
        VALUES
            (t."Id", 'UN',   'Unidad',               'Cantidad', 0, 1, 1),
            (t."Id", 'KG',   'Kilogramo',            'Peso',     2, 1, 1),
            (t."Id", 'TON',  'Tonelada',             'Peso',     3, 1, 1),
            (t."Id", 'M',    'Metro',                'Longitud', 2, 1, 1),
            (t."Id", 'M2',   'Metro cuadrado',       'Area',     2, 1, 1),
            (t."Id", 'M3',   'Metro cúbico',         'Volumen',  3, 1, 1),
            (t."Id", 'LT',   'Litro',                'Volumen',  2, 1, 1),
            (t."Id", 'HR',   'Hora',                 'Tiempo',   2, 1, 1),
            (t."Id", 'DIA',  'Día',                  'Tiempo',   2, 1, 1),
            (t."Id", 'GL',   'Global / Suma alzada', 'Cantidad', 0, 1, 1)
        ON CONFLICT ("TenantId", lower(trim(both from "Codigo"))) WHERE "bHabilitado" = 1 DO NOTHING;
    END LOOP;
END $$;
