# Diseño de base de datos

## Diagrama Entidad-Relación

```mermaid
erDiagram
    USUARIO ||--o{ PROGRESO_LECCION : tiene
    USUARIO ||--o{ RACHA : tiene
    USUARIO ||--o{ INTENTO_QUIZ : realiza
    MODULO ||--o{ LECCION : contiene
    LECCION ||--o{ PREGUNTA : contiene
    LECCION ||--o{ PROGRESO_LECCION : "es completada en"
    PREGUNTA ||--o{ OPCION : tiene
    PREGUNTA ||--o{ RESPUESTA_USUARIO : "es respondida en"
    INTENTO_QUIZ ||--o{ RESPUESTA_USUARIO : contiene
    CATEGORIA_COCKTAIL ||--o{ COCKTAIL : clasifica
    COCKTAIL ||--o{ INGREDIENTE_COCKTAIL : contiene

    USUARIO {
        int Id PK
        string NombreUsuario
        string Email
        string PasswordHash
        int Xp
        int Nivel
        datetime FechaRegistro
    }

    MODULO {
        int Id PK
        string Nombre
        string Descripcion
        int Orden
    }

    LECCION {
        int Id PK
        int ModuloId FK
        string Titulo
        string Contenido
        int Orden
        int XpRecompensa
    }

    PREGUNTA {
        int Id PK
        int LeccionId FK
        string Enunciado
        string TipoPregunta
    }

    OPCION {
        int Id PK
        int PreguntaId FK
        string Texto
        bool EsCorrecta
    }

    PROGRESO_LECCION {
        int Id PK
        int UsuarioId FK
        int LeccionId FK
        bool Completada
        datetime FechaCompletado
        int MejorPuntaje
    }

    INTENTO_QUIZ {
        int Id PK
        int UsuarioId FK
        int LeccionId FK
        datetime Fecha
        int Puntaje
        bool Aprobado
    }

    RESPUESTA_USUARIO {
        int Id PK
        int IntentoQuizId FK
        int PreguntaId FK
        int OpcionSeleccionadaId FK
        bool EsCorrecta
    }

    RACHA {
        int Id PK
        int UsuarioId FK
        int DiasConsecutivos
        date UltimaFechaActividad
    }

    CATEGORIA_COCKTAIL {
        int Id PK
        string Nombre
    }

    COCKTAIL {
        int Id PK
        int CategoriaId FK
        string Nombre
        string Instrucciones
        string Dificultad
        string Metodo
        string Vaso
        string ImagenUrl
    }

    INGREDIENTE_COCKTAIL {
        int Id PK
        int CocktailId FK
        string Nombre
        string Cantidad
    }
```

## Notas sobre el diseño

**Usuario**
Guarda XP y Nivel desnormalizados (en vez de calcularlos siempre desde Progreso) por performance: se consultan en cada request para el ranking y el dashboard, así que conviene tenerlos ya calculados y actualizarlos cuando el usuario completa una lección.

**Lección vs Pregunta vs Opción**
Una lección tiene contenido teórico (`Contenido`, texto/markdown) y un quiz asociado. Cada pregunta tiene múltiples opciones, una sola marcada como correcta (`EsCorrecta`). Esto permite preguntas de opción múltiple; si más adelante queremos otros tipos (verdadero/falso, completar), el campo `TipoPregunta` ya deja la puerta abierta.

**Progreso vs Intento**
Separamos `ProgresoLeccion` (el estado del usuario en la lección: ¿está completada y cuál es su mejor puntaje?) de `IntentoQuiz` (el historial de cada vez que el usuario rindió el quiz, con sus `RespuestaUsuario`). Esto permite mostrar "mejor puntaje" y también "historial de intentos" sin duplicar lógica. Hay un solo `ProgresoLeccion` por usuario y lección (índice único en `UsuarioId` + `LeccionId`).

**Racha**
Se recalcula en el backend cada vez que el usuario completa una lección: si `UltimaFechaActividad` fue ayer, se suma 1 a `DiasConsecutivos`; si fue hoy, no cambia; si fue antes de ayer, se resetea a 1.

**Cocktail**
Por ahora es de solo lectura (contenido curado por nosotros), no hay relación con Usuario todavía. Además de los ingredientes, cada receta dice **cómo se prepara** (`Metodo`) y **en qué vaso se sirve** (`Vaso`): cuando uno aprende un trago, tiene que saber en qué sale y cómo, no solo qué lleva. Se podría agregar más adelante una tabla `Favorito` (Usuario-Cocktail) si queremos que los usuarios guarden recetas favoritas.

## Decisiones del Sprint 2

- **`TipoPregunta` es un enum de C#**, no una tabla. En la base se guarda como texto (`"OpcionMultiple"`, con `HasConversion<string>()`), así se lee bien en la base y no se rompe si algún día se reordena el enum. En el JSON de la API también viaja como texto. Por ahora el único valor es `OpcionMultiple`.
- **El progreso guarda el mejor puntaje, no el último.** `ProgresoLeccion.MejorPuntaje` se queda con el más alto de todos los intentos: si el usuario vuelve a rendir y le va peor, no pierde lo que ya logró. Por eso el campo se llama `MejorPuntaje` y no `Puntaje`.
- **Una lección completada no se "descompleta".** `Completada` pasa a `true` la primera vez que el usuario aprueba (y ahí se guarda `FechaCompletado`). Un intento desaprobado después no la cambia.
- **El intento guarda `Puntaje` (0 a 100) y `Aprobado`.** El umbral de aprobación vive en `appsettings.json` (`Quiz:PorcentajeAprobacion`, 70 por defecto) y puede cambiar; guardar `Aprobado` deja registrado cómo se juzgó ese intento con el umbral de ese momento. Por la misma razón, `RespuestaUsuario.EsCorrecta` se guarda como quedó al rendir.
- **La corrección se hace en el servidor.** El cliente nunca recibe qué opción es la correcta antes de rendir. La lógica vive en `QuizService`, que no toca la base (recibe la lección ya cargada), y por eso se puede probar con tests unitarios sin PostgreSQL.
- **Qué se puede borrar y qué no.** Si se borra un usuario, se borran en cascada sus intentos, respuestas y progreso: son datos suyos. En cambio, una lección con intentos o progreso, o una pregunta u opción que ya fue respondida, **no** se puede borrar (`DeleteBehavior.Restrict`): protege el historial.
- **El contenido se carga desde un JSON con un seeder** (`Content/contenido.json` + `Data/ContentSeeder.cs`), no con `HasData` en las migraciones. El texto de las lecciones es largo y va a cambiar seguido: en un JSON se edita cómodo y no genera una migración por cada coma. El seeder solo carga si la base no tiene módulos. Detalles en [`contenido.md`](./contenido.md).
- **Orden único.** No puede haber dos módulos con el mismo `Orden`, ni dos lecciones con el mismo `Orden` dentro de un módulo (índices únicos).

## Decisiones del Sprint 3

- **`Dificultad`, `MetodoPreparacion` y `TipoVaso` son enums de C#**, guardados como texto igual que `TipoPregunta`. Con texto libre, un cóctel podría decir "Old Fashion" y otro "Rocks", y los filtros fallarían. Como se guardan como texto, sumar un valor nuevo al enum (otro vaso, por ejemplo) no necesita migración.
- **Los métodos son cinco:** `Directo` (se arma en el vaso), `Refrescado` (se revuelve con hielo en vaso mezclador y se cuela), `Batido` (coctelera), `Licuado` (licuadora) y `Capas` (por densidad). El machacado no es un método aparte: es un paso dentro de uno directo (Mojito, Caipirinha).
- **`Instrucciones` va en Markdown**, con pasos numerados, como el `Contenido` de las lecciones. Así el cliente lo muestra con formato sin que inventemos una tabla de pasos.
- **La cantidad de un ingrediente es texto** (`"45 ml"`, `"2 dashes"`, `"para completar"`). En coctelería no todo se mide en ml, y por ahora no hace falta calcular con las cantidades.
- **Qué se puede borrar y qué no.** Los ingredientes se borran en cascada con su cóctel: son parte de la receta. Una categoría que todavía tiene cócteles **no** se puede borrar (`DeleteBehavior.Restrict`).
- **Nombres únicos:** no puede haber dos categorías ni dos cócteles con el mismo nombre (índices únicos).
- **El catálogo tiene su propio JSON y su propio seeder** (`Content/cocteles.json` + `Data/CatalogoSeeder.cs`), aparte del contenido de lecciones. Son cosas distintas que se editan por separado, y cada seeder solo carga si su parte de la base está vacía. En el JSON la categoría va por nombre y no por `id`, para que se pueda escribir a mano. Detalles en [`contenido.md`](./contenido.md#catálogo-de-cócteles).
- **La validación del catálogo no toca la base** (`CatalogoSeeder.Construir`), igual que `QuizService`: por eso se prueba sin PostgreSQL, y hay una prueba que valida el `cocteles.json` real en cada CI.
- **`ImagenUrl` es opcional** y por ahora queda en `null`. Las imágenes llegan con el frontend.

## Decisiones del Sprint 4

- **La XP se gana una sola vez por lección**, la primera vez que se aprueba. Si repetirla también sumara, alcanzaría con rendir la lección más fácil muchas veces para subir de nivel, y el ranking del Sprint 5 premiaría eso. Repetir sigue sirviendo para mejorar el `MejorPuntaje`.
- **La curva de niveles es una fórmula, no una tabla.** Pasar del nivel *n* al siguiente cuesta `XpBase × n`, así que para llegar al nivel *n* hacen falta `XpBase × n × (n - 1) / 2` puntos: con `XpBase = 20`, los niveles empiezan en 20, 60, 120, 200... Los primeros llegan rápido, para enganchar, y después cuestan más. `XpBase` es 20 porque hoy hay 3 lecciones que suman 35 XP: con números más grandes nadie subiría de nivel.
- **Cambiar la curva es cambiar un número**, `Progreso:XpBase` en `appsettings.json`. Ojo: `Usuario.Nivel` está guardado, así que cada usuario pasa al nivel de la curva nueva cuando completa su próxima lección. Para actualizarlos a todos de una vez hace falta una migración de datos.
- **Las reglas viven en `ProgresoService`**, que no toca la base, igual que `QuizService`. El controller carga los datos y los guarda; el servicio decide. Por eso toda la lógica de XP se prueba sin PostgreSQL.
- **Al rendir un quiz se bloquea la fila del usuario** (`SELECT ... FOR UPDATE`) hasta que termina la transacción. Sin eso, dos pedidos simultáneos podrían leer los dos "lección sin completar, 10 XP" y sumar los dos (una *condición de carrera*). Con el bloqueo, el segundo espera y lee los datos ya actualizados. Solo se frenan entre sí los pedidos del mismo usuario.
- **La XP de las lecciones ya completadas se cargó con una migración de datos** (`CargarXpDeLeccionesCompletadas`), que no cambia ninguna tabla. Antes de este sprint completar una lección no daba XP y, como se gana una sola vez, esos usuarios la hubieran perdido.

## Decisiones pendientes / a revisar en Sprint 1

- [x] ¿`TipoPregunta` es un enum en C# o una tabla separada? → Por simplicidad, arrancamos con enum.
- [x] ¿Los índices en `Email` y `NombreUsuario` deben ser únicos? → Sí. Definido con Fluent API en `CocktailQuestContext.OnModelCreating` (Email máx. 256 caracteres, NombreUsuario máx. 50).
- [ ] ¿Soft delete o delete físico? → A definir cuando implementemos el CRUD de usuarios.
- [ ] ¿Cómo actualizar el contenido cuando la base ya tiene datos de usuarios? → Hoy el seeder solo carga si no hay módulos (ver [`contenido.md`](./contenido.md)). Para el primer deploy alcanza, porque la base arranca vacía. Propuesta: que cada módulo, lección, pregunta y opción tenga una `clave` fija en el JSON, y que el comando `migrar` agregue lo nuevo y actualice lo que cambió. Hay que hacerlo antes del primer cambio de contenido después de publicar: [issue #39](https://github.com/AdonisMathew/cocktail-quest/issues/39).
