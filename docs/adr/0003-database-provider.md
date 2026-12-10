# ADR 0003 — PostgreSQL en producción, SQLite en desarrollo y tests

## Estado

Aceptado.

## Contexto

El entorno de desarrollo no siempre tiene Docker disponible y los tests de integración
necesitan una base de datos rápida y aislada. PostgreSQL es el motor objetivo en
producción por su tipado, índices y ecosistema.

## Decisión

- **Producción / Docker**: PostgreSQL con migraciones de EF Core (`Database:AutoMigrate`).
- **Desarrollo local**: SQLite con `EnsureCreated` para arrancar sin infraestructura.
- **Tests de integración**: SQLite en memoria con una conexión compartida y un
  `WebApplicationFactory`.
- Las migraciones se generan solo para PostgreSQL (`IDesignTimeDbContextFactory`).

## Consecuencias

- Positivo: onboarding inmediato, tests rápidos y sin dependencias externas.
- Negativo: SQLite no soporta todo lo que PostgreSQL (por ejemplo, `ORDER BY` sobre
  `DateTimeOffset`). Por eso los timestamps usan `DateTime` UTC, que funciona en ambos.
- Pendiente: añadir tests con **Testcontainers** para validar el esquema real de
  PostgreSQL en CI.
