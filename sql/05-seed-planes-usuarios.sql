-- Seed inicial de planes por limite de usuarios/trabajadores.
-- Idempotente: crea los tramos base si no existen y refresca sus datos editables de referencia.

WITH planes("Plan", "Titulo", "Descripcion", "LimiteUsuariosReferencia", "Orden") AS (
    VALUES
        ('BASE_50', 'Base 50 trabajadores', 'Plan base para hasta 50 usuarios/trabajadores habilitados.', 50, 50),
        ('BASE_100', 'Base 100 trabajadores', 'Plan base para hasta 100 usuarios/trabajadores habilitados.', 100, 100),
        ('BASE_150', 'Base 150 trabajadores', 'Plan base para hasta 150 usuarios/trabajadores habilitados.', 150, 150)
)
INSERT INTO public."PlanSuscripcion" (
    "Plan",
    "Titulo",
    "Descripcion",
    "MontoMensualReferencia",
    "Orden",
    "bHabilitado",
    "FechaCreacion",
    "UsuarioCreacion",
    "LimiteUsuariosReferencia"
)
SELECT
    p."Plan",
    p."Titulo",
    p."Descripcion",
    0,
    p."Orden",
    1,
    now(),
    1,
    p."LimiteUsuariosReferencia"
FROM planes p
WHERE NOT EXISTS (
    SELECT 1
    FROM public."PlanSuscripcion" ps
    WHERE lower(trim(ps."Plan")) = lower(trim(p."Plan"))
);

WITH planes("Plan", "Titulo", "Descripcion", "LimiteUsuariosReferencia", "Orden") AS (
    VALUES
        ('BASE_50', 'Base 50 trabajadores', 'Plan base para hasta 50 usuarios/trabajadores habilitados.', 50, 50),
        ('BASE_100', 'Base 100 trabajadores', 'Plan base para hasta 100 usuarios/trabajadores habilitados.', 100, 100),
        ('BASE_150', 'Base 150 trabajadores', 'Plan base para hasta 150 usuarios/trabajadores habilitados.', 150, 150)
)
UPDATE public."PlanSuscripcion" ps
SET
    "Titulo" = p."Titulo",
    "Descripcion" = p."Descripcion",
    "LimiteUsuariosReferencia" = p."LimiteUsuariosReferencia",
    "Orden" = p."Orden",
    "FechaModificacion" = now(),
    "UsuarioModificacion" = 1
FROM planes p
WHERE lower(trim(ps."Plan")) = lower(trim(p."Plan"));
