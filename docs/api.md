# API — Endpoints

Documentación de referencia de los endpoints. Con la API corriendo en desarrollo, la versión interactiva está en **Swagger**: `http://localhost:5263/swagger`.

Todos los errores siguen el formato estándar [Problem Details (RFC 9110)](https://www.rfc-editor.org/rfc/rfc9110): un JSON con `title` y `status`, y `errors` cuando falla la validación.

## Autenticación

La API usa **JWT** (JSON Web Tokens):

1. El cliente hace login y recibe un `token`.
2. En cada request a un endpoint protegido, lo manda en el header `Authorization: Bearer {token}`.
3. El token vence a los 60 minutos (`Jwt:ExpiracionMinutos`). Después hay que volver a hacer login.

En Swagger: hacé login, copiá el `token`, tocá **Authorize** y pegalo (sin la palabra `Bearer`).

---

## `POST /api/auth/registro`

Crea un usuario nuevo. Público.

**Body**

```json
{
  "nombreUsuario": "bartender_tucu",
  "email": "matias@example.com",
  "password": "Negroni2026!"
}
```

| Campo | Reglas |
|---|---|
| `nombreUsuario` | 3 a 50 caracteres; letras, números, `_` y `.`. Único (sin distinguir mayúsculas). |
| `email` | Formato válido. Único. Se guarda en minúsculas. |
| `password` | 8 a 100 caracteres. Se guarda hasheada (PBKDF2), nunca en texto plano. |

**Respuestas**

| Código | Cuándo |
|---|---|
| `201 Created` | Usuario creado. Devuelve el usuario (sin la contraseña). |
| `400 Bad Request` | Algún campo no pasa la validación. |
| `409 Conflict` | El email o el nombre de usuario ya están en uso. |

```json
{
  "id": 1,
  "nombreUsuario": "bartender_tucu",
  "email": "matias@example.com",
  "xp": 0,
  "nivel": 1,
  "fechaRegistro": "2026-10-04T20:29:36.033878Z"
}
```

---

## `POST /api/auth/login`

Valida las credenciales y devuelve un token. Público.

**Body**

```json
{
  "email": "matias@example.com",
  "password": "Negroni2026!"
}
```

**Respuestas**

| Código | Cuándo |
|---|---|
| `200 OK` | Credenciales correctas. |
| `400 Bad Request` | Falta algún campo o el email no tiene formato válido. |
| `401 Unauthorized` | Email o contraseña incorrectos. Es el mismo mensaje en los dos casos, para no revelar qué emails están registrados. |

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiraEn": "2026-10-04T21:29:36Z",
  "usuario": { "id": 1, "nombreUsuario": "bartender_tucu", "email": "matias@example.com", "xp": 0, "nivel": 1, "fechaRegistro": "2026-10-04T20:29:36.033878Z" }
}
```

**Qué lleva el token** (se puede leer en [jwt.io](https://jwt.io); está firmado, no cifrado, así que no lleva datos sensibles):

| Claim | Valor |
|---|---|
| `sub` | Id del usuario |
| `unique_name` | Nombre de usuario |
| `email` | Email |
| `jti` | Id único del token |
| `iss` / `aud` | `CocktailQuest.Api` / `CocktailQuest.Client` |
| `exp` | Vencimiento |

---

## `GET /api/usuarios/me`

Devuelve el perfil del usuario dueño del token. **Requiere token.**

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve el usuario (mismo formato que el registro). |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | El usuario del token ya no existe. |

---

## Módulos y lecciones

El contenido está organizado en **módulos** (por ejemplo, "Fundamentos: el mundo de las bebidas"), y cada módulo tiene **lecciones** en orden. Cada lección tiene un texto para leer (`contenido`, en Markdown) y un quiz de opción múltiple. El contenido se carga desde un JSON al arrancar: ver [`contenido.md`](./contenido.md).

Flujo típico del cliente:

1. `GET /api/modulos` para dibujar el "mapa" de lecciones.
2. `GET /api/lecciones/{id}` cuando el usuario abre una lección: muestra el contenido y después las preguntas.
3. `POST /api/lecciones/{id}/quiz` cuando termina de responder: el servidor corrige y devuelve el resultado.

---

## `GET /api/modulos`

Lista los módulos ordenados por `orden`, cada uno con el resumen de sus lecciones (también ordenadas). **Requiere token.**

No trae el `contenido` de las lecciones: es texto largo y para el mapa no hace falta.

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve la lista de módulos (puede estar vacía). |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |

```json
[
  {
    "id": 1,
    "nombre": "Fundamentos: el mundo de las bebidas",
    "descripcion": "Antes de agitar una coctelera: qué hay dentro de cada botella y cómo llegó ahí.",
    "orden": 1,
    "lecciones": [
      { "id": 1, "titulo": "Fermentadas, destiladas y licores", "orden": 1, "xpRecompensa": 10 },
      { "id": 2, "titulo": "La destilación", "orden": 2, "xpRecompensa": 10 },
      { "id": 3, "titulo": "Los destilados base", "orden": 3, "xpRecompensa": 15 }
    ]
  }
]
```

---

## `GET /api/lecciones/{id}`

Devuelve una lección completa: su contenido y las preguntas del quiz con sus opciones. **Requiere token.**

Las opciones **no** dicen cuál es la correcta (no existe el campo `esCorrecta` en la respuesta). Si lo mandáramos, cualquiera podría abrir las herramientas del navegador y ver las respuestas antes de rendir. La corrección siempre la hace el servidor.

Las preguntas y las opciones vienen ordenadas por `id`. `tipoPregunta` viaja como texto; por ahora el único valor es `"OpcionMultiple"`.

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve la lección. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | No existe una lección con ese `id`. |

```json
{
  "id": 1,
  "moduloId": 1,
  "titulo": "Fermentadas, destiladas y licores",
  "contenido": "## Todo empieza con la fermentación\n\nLa **fermentación alcohólica** es...",
  "orden": 1,
  "xpRecompensa": 10,
  "preguntas": [
    {
      "id": 1,
      "enunciado": "¿Qué producen las levaduras durante la fermentación alcohólica?",
      "tipoPregunta": "OpcionMultiple",
      "opciones": [
        { "id": 1, "texto": "Azúcar y agua" },
        { "id": 2, "texto": "Alcohol y dióxido de carbono" },
        { "id": 3, "texto": "Alcohol y oxígeno" },
        { "id": 4, "texto": "Almidón y alcohol" }
      ]
    }
  ]
}
```

---

## `POST /api/lecciones/{id}/quiz`

Rinde el quiz de una lección. El servidor lo corrige, guarda el **intento** (con cada respuesta) y actualiza el **progreso** del usuario en esa lección. **Requiere token**: el usuario sale del token, no del body.

**Body**: una respuesta por cada pregunta de la lección.

```json
{
  "respuestas": [
    { "preguntaId": 1, "opcionId": 2 },
    { "preguntaId": 2, "opcionId": 7 },
    { "preguntaId": 3, "opcionId": 9 },
    { "preguntaId": 4, "opcionId": 14 },
    { "preguntaId": 5, "opcionId": 18 }
  ]
}
```

| Regla | Si no se cumple |
|---|---|
| Hay que responder **todas** las preguntas de la lección. | `400`, con la lista de las que faltan. |
| Cada pregunta se responde **una sola vez**. | `400` |
| Cada pregunta tiene que ser **de esta lección**. | `400` |
| Cada opción tiene que ser **de esa pregunta**. | `400` |

Si hay varios problemas, el `400` los trae todos juntos en `errors.Respuestas`, así el cliente los muestra de una vez.

**Cómo se calcula el resultado**

- `puntaje` = porcentaje de aciertos de 0 a 100, redondeado como en la escuela (el ,5 sube). Ejemplo: 2 de 3 = 66,67 → **67**.
- `aprobado` = `puntaje` ≥ `Quiz:PorcentajeAprobacion` (en `appsettings.json`, **70** por defecto). Se compara el puntaje redondeado, el mismo que ve el usuario.
- `mejorPuntaje` = el más alto entre todos los intentos del usuario en esa lección, contando este.
- `leccionCompletada` = pasa a `true` la primera vez que el usuario aprueba y **no vuelve a `false`**, aunque después desapruebe otro intento.

Todo (intento, respuestas y progreso) se guarda en un solo `SaveChanges`, o sea en una sola transacción: o se guarda todo o no se guarda nada.

**Respuestas**

| Código | Cuándo |
|---|---|
| `200 OK` | Quiz corregido y guardado. |
| `400 Bad Request` | Las respuestas no cumplen alguna de las reglas de arriba. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | No existe una lección con ese `id`. |

Ahora sí, en la corrección de cada pregunta se revela `opcionCorrectaId`, para que el cliente muestre en qué se equivocó el usuario.

```json
{
  "intentoId": 12,
  "correctas": 4,
  "total": 5,
  "puntaje": 80,
  "aprobado": true,
  "leccionCompletada": true,
  "mejorPuntaje": 80,
  "preguntas": [
    { "preguntaId": 1, "opcionElegidaId": 2, "opcionCorrectaId": 2, "esCorrecta": true },
    { "preguntaId": 4, "opcionElegidaId": 14, "opcionCorrectaId": 16, "esCorrecta": false }
  ]
}
```

*(En el ejemplo se muestran 2 de las 5 correcciones.)*

Ejemplo de `400`:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Respuestas": [
      "La opción 9 no es de la pregunta 2.",
      "Faltan responder las preguntas: 4, 5."
    ]
  }
}
```
