# API — Endpoints

Documentación de referencia de los endpoints. Con la API corriendo en desarrollo, la versión interactiva está en **Swagger**: `http://localhost:5263/swagger`.

Todos los errores siguen el formato estándar [Problem Details (RFC 9110)](https://www.rfc-editor.org/rfc/rfc9110): un JSON con `title` y `status`, y `errors` cuando falla la validación.

## Autenticación

La API usa **JWT** (JSON Web Tokens):

1. El cliente hace login y recibe un `token`.
2. En cada request a un endpoint protegido, lo manda en el header `Authorization: Bearer {token}`.
3. El token vence a los 60 minutos (`Jwt:ExpiracionMinutos`). Después hay que volver a hacer login.

### Límite de intentos

El registro y el login son públicos, así que tienen un límite por dirección de internet (IP). Funciona como un frasco de fichas: cada intento gasta una, salga bien o mal, y el frasco se rellena solo.

| Endpoint | De corrido | Después |
|---|---|---|
| `POST /api/auth/login` | 20 intentos | 1 más cada 15 segundos |
| `POST /api/auth/registro` | 20 intentos | 1 más cada 3 minutos |

Al pasarse, la API responde `429 Too Many Requests` con un mensaje para mostrar, y la cabecera `Retry-After` con los segundos que hay que esperar:

```json
{
  "title": "Demasiados intentos seguidos. Esperá 15 segundos y probá de nuevo.",
  "status": 429
}
```

Se cuenta por conexión: todos los que comparten un Wi-Fi comparten el frasco. Los números están en `LimiteIntentos`, en `appsettings.json`.

En Swagger: hacé login, copiá el `token`, tocá **Authorize** y pegalo (sin la palabra `Bearer`).

---

## `GET /health`

Dice si la API está viva. Público. Devuelve `200 OK` con el texto `Healthy`. No consulta la base, así que no sirve para saber si PostgreSQL anda.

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
| `429 Too Many Requests` | Demasiados intentos seguidos. Ver [Límite de intentos](#límite-de-intentos). |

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
| `429 Too Many Requests` | Demasiados intentos seguidos. Ver [Límite de intentos](#límite-de-intentos). |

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

## `GET /api/usuarios/me/progreso`

Devuelve el progreso general del usuario dueño del token: lo que necesita el cliente para dibujar la barra de nivel. **Requiere token.**

| Campo | Qué es |
|---|---|
| `xp` | La XP total del usuario. |
| `nivel` | Su nivel actual. |
| `xpNivelActual` | La XP total con la que empieza este nivel. |
| `xpProximoNivel` | La XP total que hay que juntar para el próximo. |
| `xpFaltante` | Cuánta XP falta para subir (`xpProximoNivel` - `xp`). |
| `porcentajeNivel` | Qué parte del nivel actual ya recorrió, de 0 a 99. Va directo a la barra. |
| `leccionesCompletadas` / `leccionesTotales` | Para mostrar "3 de 12 lecciones". |

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve el progreso. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | El usuario del token ya no existe. |

```json
{
  "xp": 35,
  "nivel": 2,
  "xpNivelActual": 20,
  "xpProximoNivel": 60,
  "xpFaltante": 25,
  "porcentajeNivel": 37,
  "leccionesCompletadas": 3,
  "leccionesTotales": 3
}
```

**Cómo se calcula el nivel**

Cada nivel cuesta 20 XP más que el anterior. Los 20 salen de `Progreso:XpBase` en `appsettings.json`: con un número más alto se sube más lento.

| Nivel | Cuesta | XP total para llegar |
|---|---|---|
| 1 | - | 0 |
| 2 | 20 | 20 |
| 3 | 40 | 60 |
| 4 | 60 | 120 |
| 5 | 80 | 200 |

---

## Módulos y lecciones

El contenido está organizado en **módulos** (por ejemplo, "Fundamentos: el mundo de las bebidas"), y cada módulo tiene **lecciones** en orden. Cada lección tiene un texto para leer (`contenido`, en Markdown) y un quiz de opción múltiple. El contenido se carga desde un JSON al arrancar: ver [`contenido.md`](./contenido.md).

Flujo típico del cliente:

1. `GET /api/modulos` para dibujar el "mapa" de lecciones.
2. `GET /api/lecciones/{id}` cuando el usuario abre una lección: muestra el contenido y después las preguntas.
3. `POST /api/lecciones/{id}/quiz` cuando termina de responder: el servidor corrige y devuelve el resultado.

---

## `GET /api/modulos`

Lista los módulos ordenados por `orden`, cada uno con el resumen de sus lecciones (también ordenadas) y cómo le fue al usuario del token en cada una. **Requiere token.**

- `completada`: si el usuario ya aprobó la lección alguna vez.
- `mejorPuntaje`: su puntaje más alto, de 0 a 100. Es `null` si nunca rindió el quiz.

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
      { "id": 1, "titulo": "Fermentadas, destiladas y licores", "orden": 1, "xpRecompensa": 10, "completada": true, "mejorPuntaje": 80 },
      { "id": 2, "titulo": "La destilación", "orden": 2, "xpRecompensa": 10, "completada": false, "mejorPuntaje": 60 },
      { "id": 3, "titulo": "Los destilados base", "orden": 3, "xpRecompensa": 15, "completada": false, "mejorPuntaje": null }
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

Rinde el quiz de una lección. El servidor lo corrige, guarda el **intento** (con cada respuesta) y actualiza el **progreso** del usuario en esa lección. La primera vez que la aprueba, le suma la **XP**. **Requiere token**: el usuario sale del token, no del body.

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
- `xpGanada` = la `xpRecompensa` de la lección, **solo la primera vez que se aprueba**. Si desaprueba, o si la lección ya estaba completada, es 0.
- `xpTotal` y `nivel` = cómo quedó el usuario después de este intento.
- `subioDeNivel` = `true` si pasó de nivel con este intento, para que el cliente muestre el festejo.

Todo (intento, respuestas, progreso, XP y nivel) se guarda en una sola transacción: o se guarda todo o no se guarda nada. Si llegan dos quizzes del mismo usuario a la vez, el segundo espera a que termine el primero, así la XP nunca se suma dos veces.

**Respuestas**

| Código | Cuándo |
|---|---|
| `200 OK` | Quiz corregido y guardado. |
| `400 Bad Request` | Las respuestas no cumplen alguna de las reglas de arriba. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | No existe una lección con ese `id`, o el usuario del token ya no existe. |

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
  "xpGanada": 10,
  "xpTotal": 20,
  "nivel": 2,
  "subioDeNivel": true,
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

---

## Catálogo de cócteles

El catálogo es un recetario de **solo lectura**: categorías, cócteles y los ingredientes de cada uno. Lo curamos nosotros y se carga desde un JSON al arrancar: ver [`contenido.md`](./contenido.md#catálogo-de-cócteles).

Flujo típico del cliente:

1. `GET /api/categorias` para armar las pestañas o chips de filtro.
2. `GET /api/cocteles` (con o sin filtros) para el listado de tarjetas.
3. `GET /api/cocteles/{id}` cuando el usuario abre una receta.

`dificultad`, `metodo` y `vaso` viajan como texto, igual que `tipoPregunta`:

| Campo | Valores |
|---|---|
| `dificultad` | `Facil`, `Media`, `Dificil` |
| `metodo` | `Directo`, `Refrescado`, `Batido`, `Licuado`, `Capas` |
| `vaso` | `Coupe`, `Martini`, `OldFashioned`, `Highball`, `Collins`, `CopaDeVino`, `Flauta`, `Shot`, `Hurricane`, `Tiki`, `TazaDeCobre` |

---

## `GET /api/categorias`

Lista las categorías ordenadas por nombre, cada una con cuántos cócteles tiene. **Requiere token.**

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve la lista de categorías (puede estar vacía). |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |

```json
[
  { "id": 1, "nombre": "Aromáticos", "cantidadCocteles": 2 },
  { "id": 3, "nombre": "Largos y refrescantes", "cantidadCocteles": 3 },
  { "id": 4, "nombre": "Modernos", "cantidadCocteles": 1 },
  { "id": 2, "nombre": "Sours", "cantidadCocteles": 4 }
]
```

---

## `GET /api/cocteles`

Lista los cócteles ordenados por nombre, en versión resumida (sin ingredientes ni pasos). **Requiere token.**

**Filtros** (todos opcionales y combinables en la query string):

| Parámetro | Qué hace |
|---|---|
| `categoriaId` | Solo los cócteles de esa categoría. Si la categoría no existe, devuelve una lista vacía. |
| `dificultad` | Solo los de esa dificultad. Sin distinguir mayúsculas (`facil` sirve). Un número no vale. |
| `busqueda` | Texto que se busca en el **nombre** del cóctel **o en sus ingredientes**, sin distinguir mayúsculas. `campari` encuentra el Negroni; `lima` encuentra todos los que llevan lima. |

Ejemplo: `GET /api/cocteles?dificultad=facil&busqueda=lima`

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve los cócteles que cumplen los filtros (puede ser una lista vacía). |
| `400 Bad Request` | La `dificultad` no es un valor válido. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |

```json
[
  { "id": 6, "nombre": "Caipirinha", "categoriaId": 2, "categoria": "Sours", "dificultad": "Facil", "metodo": "Directo", "vaso": "OldFashioned" },
  { "id": 8, "nombre": "Cuba Libre", "categoriaId": 3, "categoria": "Largos y refrescantes", "dificultad": "Facil", "metodo": "Directo", "vaso": "Highball" },
  { "id": 3, "nombre": "Daiquiri", "categoriaId": 2, "categoria": "Sours", "dificultad": "Facil", "metodo": "Batido", "vaso": "Coupe" }
]
```

Ejemplo de `400`:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "dificultad": [
      "La dificultad \"imposible\" no existe. Valores válidos: Facil, Media, Dificil."
    ]
  }
}
```

---

## `GET /api/cocteles/{id}`

Devuelve la receta completa de un cóctel. **Requiere token.**

Los ingredientes vienen en el orden de la receta. `instrucciones` está en Markdown, con pasos numerados. `imagenUrl` por ahora siempre es `null`.

| Código | Cuándo |
|---|---|
| `200 OK` | Devuelve la receta. |
| `401 Unauthorized` | Falta el token, está vencido o fue modificado. |
| `404 Not Found` | No existe un cóctel con ese `id`. |

```json
{
  "id": 1,
  "nombre": "Negroni",
  "categoriaId": 1,
  "categoria": "Aromáticos",
  "dificultad": "Facil",
  "metodo": "Refrescado",
  "vaso": "OldFashioned",
  "instrucciones": "1. Llená el vaso mezclador con hielo.\n2. Agregá el gin, el Campari y el vermut.\n3. Revolvé con la cuchara de bar unos 20 segundos...",
  "imagenUrl": null,
  "ingredientes": [
    { "nombre": "Gin", "cantidad": "30 ml" },
    { "nombre": "Campari", "cantidad": "30 ml" },
    { "nombre": "Vermut rosso", "cantidad": "30 ml" },
    { "nombre": "Piel de naranja", "cantidad": "1, para decorar" }
  ]
}
```
