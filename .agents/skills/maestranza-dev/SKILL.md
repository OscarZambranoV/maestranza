---
name: maestranza-dev
description: Skill para trabajar en el proyecto Maestranza .NET 8, revisar cambios y continuar desarrollo siguiendo las reglas del repositorio.
---

Trabaja siempre sobre la rama `develop`, salvo que se indique explícitamente otra rama.

Antes de hacer cambios:
1. Lee `agents.md`.
2. Revisa `sql/schema.sql` antes de escribir o modificar SQL.
3. Ejecuta `git status` para entender el estado actual.
4. No modifiques `main` directamente.

Reglas del proyecto:
- Backend: .NET 8, Razor, Bootstrap 5, jQuery, Dapper y PostgreSQL.
- La solución principal es `Maestranza.sln`.
- El proyecto web está en `src/Maestranza.CSL`.
- La lógica BL está en `src/Maestranza.BL`.
- El acceso a datos está en `src/Maestranza.DAL`.
- Los DTOs/interfaces compartidas están en `src/Maestranza.Compartido`.
- La fuente de verdad de base de datos es `sql/schema.sql`.
- Usar nombres exactos de tablas/columnas de PostgreSQL, incluyendo comillas dobles cuando correspondan.
- No asumir snake_case si el esquema usa PascalCase con comillas.
- Para frontend, usar `Generic.js` como capa única para URLs, fetch, CSRF, errores, toasts, confirmaciones y DataTables.
- No usar CDN, npm ni frameworks nuevos salvo instrucción explícita.

Validación antes de terminar:
- Ejecutar `dotnet build Maestranza.sln`.
- Si se tocan tests o lógica importante, ejecutar `dotnet test Maestranza.sln`.
- Responder en español con resumen breve de cambios, pruebas ejecutadas y cualquier pendiente.

Setup recomendado del environment:
`cd maestranza && git switch develop && dotnet restore Maestranza.sln && dotnet build Maestranza.sln`
