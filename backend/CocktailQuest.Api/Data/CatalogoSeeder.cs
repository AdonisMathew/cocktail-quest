using System.Text.Json;
using CocktailQuest.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CocktailQuest.Api.Data;

/// <summary>
/// Carga el catálogo inicial (categorías, cócteles e ingredientes) desde
/// Content/cocteles.json. Solo actúa si la base todavía no tiene categorías.
/// </summary>
public static class CatalogoSeeder
{
    public const string RutaArchivo = "Content/cocteles.json";

    public static async Task SeedAsync(CocktailQuestContext db, ILogger logger)
    {
        // 1. Si ya hay catálogo, no hacemos nada (así puede correr en cada arranque).
        if (await db.CategoriasCocktail.AnyAsync())
        {
            return;
        }

        // 2. Leer y validar el archivo ANTES de tocar la base.
        var categorias = await LeerAsync(Path.Combine(AppContext.BaseDirectory, RutaArchivo));

        // 3. Insertar todo el árbol de una vez: EF completa las FK solo.
        db.CategoriasCocktail.AddRange(categorias);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Catálogo inicial cargado: {Categorias} categorías y {Cocteles} cócteles.",
            categorias.Count, categorias.Sum(c => c.Cocktails.Count));
    }

    /// <summary>Lee el JSON y lo convierte en entidades listas para guardar. No toca la base.</summary>
    public static async Task<List<CategoriaCocktail>> LeerAsync(string ruta)
    {
        await using var stream = File.OpenRead(ruta);

        // "Web" = camelCase y sin distinguir mayúsculas: "nombre" del JSON → Nombre en C#.
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var archivo = await JsonSerializer.DeserializeAsync<ArchivoCatalogo>(stream, opciones)
            ?? throw new InvalidOperationException($"'{RutaArchivo}' está vacío.");

        return Construir(archivo);
    }

    /// <summary>
    /// Valida el archivo y arma las entidades. Si algo está mal, falla con un mensaje
    /// que dice qué cóctel corregir, así la API no arranca con un catálogo roto.
    /// </summary>
    public static List<CategoriaCocktail> Construir(ArchivoCatalogo archivo)
    {
        if (archivo.Categorias.Count == 0)
        {
            throw new InvalidOperationException($"'{RutaArchivo}' no tiene categorías.");
        }

        // Diccionario nombre → categoría para encontrar la de cada cóctel.
        var categorias = new Dictionary<string, CategoriaCocktail>();
        foreach (var nombre in archivo.Categorias)
        {
            if (string.IsNullOrWhiteSpace(nombre) || !categorias.TryAdd(nombre, new CategoriaCocktail { Nombre = nombre }))
            {
                throw new InvalidOperationException($"Catálogo inválido: la categoría \"{nombre}\" está vacía o repetida.");
            }
        }

        var nombres = new HashSet<string>();
        foreach (var c in archivo.Cocteles)
        {
            var donde = $"Catálogo inválido en el cóctel \"{c.Nombre}\"";

            if (string.IsNullOrWhiteSpace(c.Nombre) || !nombres.Add(c.Nombre))
                throw new InvalidOperationException($"{donde}: el nombre está vacío o repetido.");

            if (!categorias.TryGetValue(c.Categoria, out var categoria))
                throw new InvalidOperationException($"{donde}: la categoría \"{c.Categoria}\" no está en la lista de categorías.");

            if (string.IsNullOrWhiteSpace(c.Instrucciones))
                throw new InvalidOperationException($"{donde}: no tiene instrucciones.");

            if (c.Ingredientes.Count < 2)
                throw new InvalidOperationException($"{donde}: tiene {c.Ingredientes.Count} ingrediente(s) y necesita al menos 2.");

            if (c.Ingredientes.Any(i => string.IsNullOrWhiteSpace(i.Nombre) || string.IsNullOrWhiteSpace(i.Cantidad)))
                throw new InvalidOperationException($"{donde}: hay un ingrediente sin nombre o sin cantidad.");

            categoria.Cocktails.Add(new Cocktail
            {
                Nombre = c.Nombre,
                Instrucciones = c.Instrucciones,
                Dificultad = Convertir<Dificultad>(c.Dificultad, "dificultad", donde),
                Metodo = Convertir<MetodoPreparacion>(c.Metodo, "método", donde),
                Vaso = Convertir<TipoVaso>(c.Vaso, "vaso", donde),
                Ingredientes = c.Ingredientes
                    .Select(i => new IngredienteCocktail { Nombre = i.Nombre, Cantidad = i.Cantidad })
                    .ToList()
            });
        }

        return categorias.Values.ToList();
    }

    /// <summary>
    /// Convierte "Batido" en MetodoPreparacion.Batido. Tiene que coincidir exacto con un valor
    /// del enum: "batido", "3" o "Agitado" fallan con la lista de valores válidos.
    /// </summary>
    private static T Convertir<T>(string valor, string campo, string donde) where T : struct, Enum
    {
        if (Enum.TryParse<T>(valor, ignoreCase: false, out var resultado)
            && Enum.IsDefined(resultado)
            && !int.TryParse(valor, out _))
        {
            return resultado;
        }

        throw new InvalidOperationException(
            $"{donde}: {campo} \"{valor}\" no existe. Valores válidos: {string.Join(", ", Enum.GetNames<T>())}.");
    }

    /// <summary>Forma del archivo: { "categorias": [ ... ], "cocteles": [ ... ] }.</summary>
    public sealed class ArchivoCatalogo
    {
        public List<string> Categorias { get; set; } = new();
        public List<CoctelJson> Cocteles { get; set; } = new();
    }

    /// <summary>
    /// Un cóctel tal como viene en el JSON: la categoría va por nombre y los enums como texto,
    /// así el archivo se lee y se edita cómodo.
    /// </summary>
    public sealed class CoctelJson
    {
        public string Nombre { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Dificultad { get; set; } = string.Empty;
        public string Metodo { get; set; } = string.Empty;
        public string Vaso { get; set; } = string.Empty;
        public string Instrucciones { get; set; } = string.Empty;
        public List<IngredienteJson> Ingredientes { get; set; } = new();
    }

    public sealed class IngredienteJson
    {
        public string Nombre { get; set; } = string.Empty;
        public string Cantidad { get; set; } = string.Empty;
    }
}
