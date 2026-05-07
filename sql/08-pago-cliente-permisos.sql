-- Permisos para la pantalla PagoCliente.
-- Idempotente: inserta permisos globales si faltan y los asigna a roles AdminTenant/Contador existentes.

BEGIN;

WITH permisos("Codigo", "Recurso", "Accion", "Descripcion") AS (
    VALUES
        ('facturaCliente.view', 'facturaCliente', 'view', 'Ver facturas de cliente'),
        ('facturaCliente.pay', 'facturaCliente', 'pay', 'Registrar pagos de factura cliente')
)
INSERT INTO public."Permiso" (
    "Codigo",
    "Recurso",
    "Accion",
    "Descripcion",
    "bHabilitado",
    "UsuarioCreacion"
)
SELECT
    p."Codigo",
    p."Recurso",
    p."Accion",
    p."Descripcion",
    1,
    1
FROM permisos p
WHERE NOT EXISTS (
    SELECT 1
    FROM public."Permiso" x
    WHERE lower(trim(x."Codigo")) = lower(trim(p."Codigo"))
      AND COALESCE(x."bHabilitado", 1) = 1
);

WITH permisos AS (
    SELECT "Id", "Codigo"
    FROM public."Permiso"
    WHERE lower(trim("Codigo")) IN ('facturacliente.view', 'facturacliente.pay')
      AND COALESCE("bHabilitado", 1) = 1
),
roles AS (
    SELECT "Id", "TenantId", "Codigo", "bEsAdminTenant"
    FROM public."Rol"
    WHERE COALESCE("bHabilitado", 1) = 1
      AND (
          COALESCE("bEsAdminTenant", 0) = 1
          OR upper(trim(COALESCE("Codigo", ''))) = 'CONTADOR'
      )
),
asignaciones AS (
    SELECT
        r."TenantId",
        r."Id" AS "RolId",
        p."Id" AS "PermisoId",
        'tenant'::character varying(20) AS "Scope"
    FROM roles r
    INNER JOIN permisos p
        ON COALESCE(r."bEsAdminTenant", 0) = 1
        OR (
            upper(trim(COALESCE(r."Codigo", ''))) = 'CONTADOR'
            AND lower(trim(p."Codigo")) IN ('facturacliente.view', 'facturacliente.pay')
        )
)
INSERT INTO public."RolPermiso" (
    "TenantId",
    "RolId",
    "PermisoId",
    "Scope",
    "bHabilitado",
    "UsuarioCreacion"
)
SELECT
    a."TenantId",
    a."RolId",
    a."PermisoId",
    a."Scope",
    1,
    1
FROM asignaciones a
WHERE NOT EXISTS (
    SELECT 1
    FROM public."RolPermiso" rp
    WHERE rp."TenantId" = a."TenantId"
      AND rp."RolId" = a."RolId"
      AND rp."PermisoId" = a."PermisoId"
      AND rp."Scope" = a."Scope"
      AND COALESCE(rp."bHabilitado", 1) = 1
);

COMMIT;
