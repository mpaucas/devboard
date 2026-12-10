# ADR 0002 — Access token JWT + refresh token rotativo

## Estado

Aceptado.

## Contexto

Se necesita autenticación sin sesiones en servidor (API consumida por una SPA) y con
posibilidad de revocar el acceso.

## Decisión

- **Access token JWT** firmado con HS256, vida corta (15 minutos) y claims `sub`, `jti`,
  `email` y `name`.
- **Refresh token opaco** de 64 bytes aleatorios, guardado **hasheado con SHA-256** en la
  base de datos (nunca en claro).
- **Rotación**: cada refresh revoca el token anterior y emite uno nuevo; reutilizar un
  token revocado devuelve `401`.
- El login bloquea la cuenta tras 5 intentos fallidos durante 5 minutos.
- Los endpoints de autenticación tienen *rate limiting* (20 peticiones/minuto por IP).

## Consecuencias

- Positivo: acceso revocable, ventana de exposición corta y tokens de refresh inútiles si
  se filtra la base de datos.
- Negativo: los tokens se guardan en `localStorage` en la SPA, lo que amplía el impacto de
  un XSS.
- Mejora pendiente: migrar a refresh token en cookie `HttpOnly` + `SameSite=Strict` y
  access token solo en memoria. Se documenta como siguiente iteración.
