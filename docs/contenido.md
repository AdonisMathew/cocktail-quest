# Contenido: cómo agregar módulos, lecciones, preguntas y cócteles

Hay dos archivos de contenido, cada uno con su seeder: las lecciones (esta primera parte) y el [catálogo de cócteles](#catálogo-de-cócteles) (al final).

Todo el contenido de aprendizaje (módulos, lecciones, preguntas y opciones) vive en un solo archivo:

```
backend/CocktailQuest.Api/Content/contenido.json
```

Al arrancar la API en desarrollo, `Data/ContentSeeder.cs` lee ese archivo y lo carga en la base. No hace falta escribir SQL ni crear migraciones para agregar contenido.

## Forma del archivo

```json
{
  "modulos": [
    {
      "nombre": "Fundamentos: el mundo de las bebidas",
      "descripcion": "Antes de agitar una coctelera: qué hay dentro de cada botella y cómo llegó ahí.",
      "orden": 1,
      "lecciones": [
        {
          "titulo": "Fermentadas, destiladas y licores",
          "orden": 1,
          "xpRecompensa": 10,
          "contenido": "## Todo empieza con la fermentación\n\nLa **fermentación alcohólica** es...",
          "preguntas": [
            {
              "enunciado": "¿Qué producen las levaduras durante la fermentación alcohólica?",
              "opciones": [
                { "texto": "Azúcar y agua", "esCorrecta": false },
                { "texto": "Alcohol y dióxido de carbono", "esCorrecta": true },
                { "texto": "Alcohol y oxígeno", "esCorrecta": false },
                { "texto": "Almidón y alcohol", "esCorrecta": false }
              ]
            }
          ]
        }
      ]
    }
  ]
}
```

Los nombres de los campos van en camelCase y coinciden con las propiedades de los modelos (`Modulo`, `Leccion`, `Pregunta`, `Opcion`). **No se ponen `id`**: los genera la base, y EF completa solo las claves foráneas (`moduloId`, `leccionId`, `preguntaId`) porque cada cosa está anidada dentro de su "padre".

## Reglas de cada campo

| Campo | Regla |
|---|---|
| `modulo.nombre` | Obligatorio, hasta 100 caracteres. |
| `modulo.descripcion` | Hasta 500 caracteres. |
| `modulo.orden` | Único entre todos los módulos. Define el orden en el mapa. |
| `leccion.titulo` | Obligatorio, hasta 150 caracteres. |
| `leccion.orden` | Único **dentro de su módulo**. |
| `leccion.xpRecompensa` | XP que da la lección la primera vez que se aprueba. Las actuales dan 10 o 15: el nivel 2 se alcanza con 20 (ver la [curva de niveles](./api.md#get-apiusuariosmeprogreso)). |
| `leccion.contenido` | Obligatorio, en **Markdown**, sin límite de largo. Los saltos de línea se escriben `\n` porque es un string de JSON. |
| `pregunta.enunciado` | Obligatorio, hasta 500 caracteres. |
| `pregunta.tipoPregunta` | Opcional. Si no se pone, es `"OpcionMultiple"`, el único tipo por ahora. |
| `pregunta.opciones` | **Al menos 2** opciones y **exactamente 1** con `"esCorrecta": true`. |
| `opcion.texto` | Obligatorio, hasta 200 caracteres. |

La regla de las opciones la controla el seeder **antes** de guardar nada: si una pregunta no la cumple, la API no arranca y el error dice qué pregunta es. Así nunca entra a la base un quiz imposible de aprobar.

Para que un quiz se pueda aprobar con el umbral de 70 %, conviene que cada lección tenga 4 o más preguntas (con 3, un error ya deja el puntaje en 67).

## Cómo agregar contenido

1. Editá `contenido.json`: agregá la lección dentro de su módulo, o un módulo nuevo al final de `"modulos"`.
2. Revisá que el JSON sea válido (VS Code marca en rojo los errores de sintaxis).
3. Recargá la base (ver abajo) y arrancá la API con `dotnet run`.
4. Probá con Swagger: `GET /api/modulos` tiene que mostrar la lección nueva.

## ⚠️ El seeder solo carga una vez

El seeder **solo actúa si la base no tiene ningún módulo**. Esto permite que corra en cada arranque sin duplicar nada, pero tiene una consecuencia: si la base ya tiene contenido, **los cambios en el JSON no se cargan solos**.

Para ver los cambios en tu base local, hay que vaciarla y dejar que se vuelva a cargar. La forma más simple en desarrollo es borrar la base entera y que la API la recree al arrancar (las migraciones se aplican solas en desarrollo). `dotnet-ef` está instalado como herramienta local del repo, así que la primera vez corré `dotnet tool restore`:

```bash
dotnet tool restore            # desde la raíz del repo, solo la primera vez
cd backend/CocktailQuest.Api
dotnet ef database drop
dotnet run
```

Ojo: esto borra también los usuarios, intentos y progreso de tu base local.

Más adelante, cuando haya datos de usuarios reales que no se puedan borrar, vamos a necesitar otra estrategia para actualizar el contenido (por ejemplo, que el seeder compare y agregue solo lo nuevo). Queda anotado como decisión pendiente.

---

## Catálogo de cócteles

Las recetas del catálogo viven en otro archivo:

```
backend/CocktailQuest.Api/Content/cocteles.json
```

Al arrancar en desarrollo, `Data/CatalogoSeeder.cs` lo carga después del contenido de lecciones. Funciona igual que el otro seeder: valida todo antes de guardar y **solo actúa si la base no tiene ninguna categoría**.

### Forma del archivo

```json
{
  "categorias": ["Aromáticos", "Sours", "Largos y refrescantes", "Modernos"],
  "cocteles": [
    {
      "nombre": "Daiquiri",
      "categoria": "Sours",
      "dificultad": "Facil",
      "metodo": "Batido",
      "vaso": "Coupe",
      "instrucciones": "1. Enfriá la copa coupe con hielo o en el freezer.\n2. Poné el ron, el jugo de lima y el almíbar en la coctelera.\n...",
      "ingredientes": [
        { "nombre": "Ron blanco", "cantidad": "60 ml" },
        { "nombre": "Jugo de lima", "cantidad": "20 ml" },
        { "nombre": "Almíbar simple", "cantidad": "15 ml" }
      ]
    }
  ]
}
```

A diferencia de `contenido.json`, acá los cócteles **no** van anidados dentro de su categoría: cada uno dice su `categoria` **por nombre**. Así se lee como una receta, y mover un cóctel de categoría es cambiar una palabra. Tampoco se ponen `id`.

### Reglas de cada campo

| Campo | Regla |
|---|---|
| `categorias` | Al menos una. Nombres no vacíos, sin repetir, hasta 50 caracteres. |
| `nombre` | Obligatorio, único en todo el catálogo, hasta 100 caracteres. |
| `categoria` | Tiene que ser **exactamente** uno de los nombres de `categorias`. |
| `dificultad` | `Facil`, `Media` o `Dificil`. |
| `metodo` | `Directo`, `Refrescado`, `Batido`, `Licuado` o `Capas`. |
| `vaso` | `Coupe`, `Martini`, `OldFashioned`, `Highball`, `Collins`, `CopaDeVino`, `Flauta`, `Shot`, `Hurricane`, `Tiki` o `TazaDeCobre`. |
| `instrucciones` | Obligatorio, en **Markdown** con pasos numerados (`1. ...\n2. ...`). Sin límite de largo. |
| `ingredientes` | **Al menos 2**, en el orden de la receta. Cada uno con `nombre` (hasta 100) y `cantidad` (hasta 50). |
| `cantidad` | Texto libre: `"45 ml"`, `"2 dashes"`, `"1, para decorar"`, `"para completar"`. |

En el JSON, `dificultad`, `metodo` y `vaso` tienen que escribirse **exacto**, con mayúsculas: `"batido"` o `"Agitado"` no sirven. Si algo no cumple las reglas, la API no arranca y el error dice qué cóctel corregir y cuáles son los valores válidos.

### Cómo agregar un cóctel

1. Agregalo al final de `"cocteles"` en `cocteles.json`. Si es de una categoría nueva, sumala también a `"categorias"`.
2. Si necesitás un vaso o un método que no existe, agregalo al enum (`Models/TipoVaso.cs` o `Models/MetodoPreparacion.cs`). Como se guardan como texto, no hace falta una migración.
3. Corré las pruebas: `dotnet test CocktailQuest.slnx` desde `backend/`. La prueba `ElJsonDelRepo_SeCopiaAlOutputYEsValido` valida el JSON real, así que un error aparece ahí sin levantar la API. Esa prueba también cuenta cuántos cócteles hay: si agregás uno, actualizá el número.
4. Recargá la base, igual que con las lecciones (sección "El seeder solo carga una vez", más arriba), y probá con `GET /api/cocteles`.
