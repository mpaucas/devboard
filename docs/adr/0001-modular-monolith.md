# ADR 0001 — Monolito modular antes que microservicios

## Estado

Aceptado.

## Contexto

DevBoard es una aplicación nueva, con un solo equipo y un dominio todavía pequeño:
usuarios, autenticación y tareas. Empezar con microservicios añadiría latencia de red,
consistencia eventual, despliegues múltiples y observabilidad distribuida antes de tener
usuarios reales.

## Decisión

Construir un **monolito modular**: un único proceso ASP.NET Core organizado por
*features* (`Features/Auth`, `Features/Tasks`), con entidades y DbContext compartidos,
pero con fronteras claras entre módulos.

## Consecuencias

- Positivo: despliegue simple, transacciones locales, refactors baratos y menos
  infraestructura.
- Negativo: el acoplamiento puede crecer si no se respetan las fronteras.
- Camino de salida: si un módulo necesita escalar por separado, ya tiene su propio
  espacio y contratos, lo que facilita extraerlo a un servicio.

Referencias: [Modular monolith](https://www.milanjovanovic.tech/blog/what-is-a-modular-monolith)
