using CocktailQuest.Api.Data;
using CocktailQuest.Api.Models;
using static CocktailQuest.Api.Data.CatalogoSeeder;

namespace CocktailQuest.Api.Tests;

/// <summary>
/// Pruebas de la carga del catálogo. CatalogoSeeder.Construir no usa la base,
/// así que alcanza con armar el archivo en memoria, como con el QuizService.
/// </summary>
public class CatalogoSeederTests
{
    // ---------- El JSON real del repo ----------

    [Fact]
    public async Task ElJsonDelRepo_SeCopiaAlOutputYEsValido()
    {
        // Si el JSON no se copiara a bin/, File.OpenRead fallaría acá.
        var ruta = Path.Combine(AppContext.BaseDirectory, CatalogoSeeder.RutaArchivo);

        var categorias = await CatalogoSeeder.LeerAsync(ruta);

        Assert.Equal(4, categorias.Count);
        Assert.Equal(10, categorias.Sum(c => c.Cocktails.Count));
    }

    // ---------- Validaciones ----------

    [Fact]
    public void Construir_ArchivoBien_ArmaCategoriasConSusCocteles()
    {
        var categorias = CatalogoSeeder.Construir(CrearArchivo());

        var coctel = Assert.Single(Assert.Single(categorias).Cocktails);
        Assert.Equal(Dificultad.Facil, coctel.Dificultad);
        Assert.Equal(MetodoPreparacion.Batido, coctel.Metodo);
        Assert.Equal(TipoVaso.Coupe, coctel.Vaso);
        Assert.Equal(2, coctel.Ingredientes.Count);
    }

    [Fact]
    public void Construir_CategoriaQueNoExiste_Falla()
    {
        var archivo = CrearArchivo();
        archivo.Cocteles[0].Categoria = "Tiki";

        var error = Assert.Throws<InvalidOperationException>(() => CatalogoSeeder.Construir(archivo));
        Assert.Contains("Tiki", error.Message);
    }

    [Theory]
    [InlineData(0)]  // sin ingredientes
    [InlineData(1)]  // con uno solo
    public void Construir_MenosDeDosIngredientes_Falla(int cantidad)
    {
        var archivo = CrearArchivo();
        archivo.Cocteles[0].Ingredientes = archivo.Cocteles[0].Ingredientes.Take(cantidad).ToList();

        var error = Assert.Throws<InvalidOperationException>(() => CatalogoSeeder.Construir(archivo));
        Assert.Contains("al menos 2", error.Message);
    }

    [Fact]
    public void Construir_DificultadInvalida_FallaConLosValoresValidos()
    {
        var archivo = CrearArchivo();
        archivo.Cocteles[0].Dificultad = "Imposible";

        var error = Assert.Throws<InvalidOperationException>(() => CatalogoSeeder.Construir(archivo));
        Assert.Contains("Facil, Media, Dificil", error.Message);
    }

    [Theory]
    [InlineData("batido")]   // tiene que coincidir exacto, con mayúscula
    [InlineData("Agitado")]  // no es un valor del enum
    [InlineData("2")]        // un número no vale aunque exista ese índice
    public void Construir_MetodoInvalido_FallaConLosValoresValidos(string metodo)
    {
        var archivo = CrearArchivo();
        archivo.Cocteles[0].Metodo = metodo;

        var error = Assert.Throws<InvalidOperationException>(() => CatalogoSeeder.Construir(archivo));
        Assert.Contains("Refrescado", error.Message);
    }

    [Fact]
    public void Construir_NombreRepetido_Falla()
    {
        var archivo = CrearArchivo();
        archivo.Cocteles.Add(CrearCoctel());

        Assert.Throws<InvalidOperationException>(() => CatalogoSeeder.Construir(archivo));
    }

    // ---------- Ayudantes ----------

    private static ArchivoCatalogo CrearArchivo() => new()
    {
        Categorias = new() { "Sours" },
        Cocteles = new() { CrearCoctel() }
    };

    private static CoctelJson CrearCoctel() => new()
    {
        Nombre = "Daiquiri",
        Categoria = "Sours",
        Dificultad = "Facil",
        Metodo = "Batido",
        Vaso = "Coupe",
        Instrucciones = "1. Batir.\n2. Colar.",
        Ingredientes = new()
        {
            new() { Nombre = "Ron blanco", Cantidad = "60 ml" },
            new() { Nombre = "Jugo de lima", Cantidad = "20 ml" }
        }
    };
}
