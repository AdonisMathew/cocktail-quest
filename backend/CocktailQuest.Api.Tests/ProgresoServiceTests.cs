using CocktailQuest.Api.Configuration;
using CocktailQuest.Api.Models;
using CocktailQuest.Api.Services;
using Microsoft.Extensions.Options;

namespace CocktailQuest.Api.Tests;

/// <summary>
/// Pruebas de las reglas de XP y niveles. Igual que QuizService, ProgresoService no usa
/// la base: alcanza con armar el usuario, la lección y el resultado en memoria.
/// </summary>
public class ProgresoServiceTests
{
    private static readonly DateTime Hoy = new(2026, 12, 24, 20, 0, 0, DateTimeKind.Utc);

    // El servicio real, con la misma curva que appsettings.json: 20.
    private readonly ProgresoService _servicio = CrearServicio(xpBase: 20);

    // ---------- La curva de niveles ----------

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 20)]
    [InlineData(3, 60)]
    [InlineData(4, 120)]
    [InlineData(5, 200)]
    public void XpParaNivel_CadaNivelCuestaMasQueElAnterior(int nivel, int esperado)
    {
        Assert.Equal(esperado, _servicio.XpParaNivel(nivel));
    }

    [Fact]
    public void XpParaNivel_NivelCero_TiraExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _servicio.XpParaNivel(0));
    }

    // Los bordes son donde se esconden los errores: justo antes, justo en, y justo después.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(19, 1)]
    [InlineData(20, 2)]
    [InlineData(21, 2)]
    [InlineData(59, 2)]
    [InlineData(60, 3)]
    [InlineData(119, 3)]
    [InlineData(120, 4)]
    public void CalcularNivel_CambiaJustoEnElBorde(int xp, int esperado)
    {
        Assert.Equal(esperado, _servicio.CalcularNivel(xp));
    }

    [Fact]
    public void CalcularNivel_ConOtraBase_CambiaLaCurva()
    {
        // Cambiar Progreso:XpBase alcanza para hacer los niveles más largos.
        var masLento = CrearServicio(xpBase: 100);

        Assert.Equal(1, masLento.CalcularNivel(99));
        Assert.Equal(2, masLento.CalcularNivel(100));
        Assert.Equal(3, masLento.CalcularNivel(300));
    }

    [Fact]
    public void CalcularAvance_AMitadDeNivel_DiceCuantoFalta()
    {
        // 35 XP: nivel 2 (empieza en 20), al 3 se llega con 60.
        var avance = _servicio.CalcularAvance(35);

        // 15 de los 40 que dura el nivel = 37,5 → 37.
        Assert.Equal(new AvanceNivel(2, 20, 60, 25, 37), avance);
    }

    [Theory]
    [InlineData(0, 0)]   // recién registrado
    [InlineData(20, 0)]  // recién subido: la barra arranca de cero
    [InlineData(59, 97)] // a 1 XP de subir: todavía no es 100
    public void CalcularAvance_PorcentajeNuncaLlegaA100(int xp, int esperado)
    {
        Assert.Equal(esperado, _servicio.CalcularAvance(xp).PorcentajeNivel);
    }

    // ---------- Ganar XP ----------

    [Fact]
    public void RegistrarQuiz_PrimeraVezQueAprueba_SumaLaXpYCompletaLaLeccion()
    {
        var usuario = new Usuario();
        var progreso = new ProgresoLeccion();

        var recompensa = _servicio.RegistrarQuiz(usuario, progreso, CrearLeccion(xp: 10), Aprobado(80), Hoy);

        Assert.Equal(new RecompensaQuiz(XpGanada: 10, SubioDeNivel: false), recompensa);
        Assert.Equal(10, usuario.Xp);
        Assert.Equal(1, usuario.Nivel);
        Assert.True(progreso.Completada);
        Assert.Equal(Hoy, progreso.FechaCompletado);
        Assert.Equal(80, progreso.MejorPuntaje);
    }

    [Fact]
    public void RegistrarQuiz_LeccionYaCompletada_NoVuelveASumar()
    {
        var usuario = new Usuario { Xp = 10 };
        var completadaAyer = Hoy.AddDays(-1);
        var progreso = new ProgresoLeccion
        {
            Completada = true, FechaCompletado = completadaAyer, MejorPuntaje = 80
        };

        var recompensa = _servicio.RegistrarQuiz(usuario, progreso, CrearLeccion(xp: 10), Aprobado(100), Hoy);

        Assert.Equal(new RecompensaQuiz(XpGanada: 0, SubioDeNivel: false), recompensa);
        Assert.Equal(10, usuario.Xp);
        Assert.Equal(100, progreso.MejorPuntaje);                // el puntaje sí mejora
        Assert.Equal(completadaAyer, progreso.FechaCompletado);  // la fecha es la de la primera vez
    }

    [Fact]
    public void RegistrarQuiz_Desaprobado_NoSumaPeroGuardaElPuntaje()
    {
        var usuario = new Usuario();
        var progreso = new ProgresoLeccion();

        var recompensa = _servicio.RegistrarQuiz(usuario, progreso, CrearLeccion(xp: 10), Desaprobado(60), Hoy);

        Assert.Equal(new RecompensaQuiz(XpGanada: 0, SubioDeNivel: false), recompensa);
        Assert.Equal(0, usuario.Xp);
        Assert.False(progreso.Completada);
        Assert.Null(progreso.FechaCompletado);
        Assert.Equal(60, progreso.MejorPuntaje);
    }

    [Fact]
    public void RegistrarQuiz_DesapruebaDespuesDeCompletar_NoPierdeNada()
    {
        var usuario = new Usuario { Xp = 20, Nivel = 2 };
        var progreso = new ProgresoLeccion { Completada = true, FechaCompletado = Hoy, MejorPuntaje = 80 };

        _servicio.RegistrarQuiz(usuario, progreso, CrearLeccion(xp: 10), Desaprobado(20), Hoy);

        Assert.True(progreso.Completada);
        Assert.Equal(80, progreso.MejorPuntaje);
        Assert.Equal(20, usuario.Xp);
        Assert.Equal(2, usuario.Nivel);
    }

    [Fact]
    public void RegistrarQuiz_ApruebaDespuesDeDesaprobar_SumaLaXp()
    {
        var usuario = new Usuario();
        var progreso = new ProgresoLeccion();
        var leccion = CrearLeccion(xp: 10);

        _servicio.RegistrarQuiz(usuario, progreso, leccion, Desaprobado(40), Hoy);
        var recompensa = _servicio.RegistrarQuiz(usuario, progreso, leccion, Aprobado(80), Hoy);

        Assert.Equal(10, recompensa.XpGanada);
        Assert.Equal(10, usuario.Xp);
    }

    // ---------- Subir de nivel ----------

    [Fact]
    public void RegistrarQuiz_LlegaAlBorde_SubeDeNivel()
    {
        var usuario = new Usuario { Xp = 10, Nivel = 1 };

        var recompensa = _servicio.RegistrarQuiz(
            usuario, new ProgresoLeccion(), CrearLeccion(xp: 10), Aprobado(100), Hoy);

        Assert.True(recompensa.SubioDeNivel);
        Assert.Equal(20, usuario.Xp);
        Assert.Equal(2, usuario.Nivel);
    }

    [Fact]
    public void RegistrarQuiz_MuchaXpDeGolpe_PuedeSubirMasDeUnNivel()
    {
        var usuario = new Usuario();

        var recompensa = _servicio.RegistrarQuiz(
            usuario, new ProgresoLeccion(), CrearLeccion(xp: 130), Aprobado(100), Hoy);

        Assert.True(recompensa.SubioDeNivel);
        Assert.Equal(4, usuario.Nivel);
    }

    // ---------- Ayudantes ----------

    private static ProgresoService CrearServicio(int xpBase) =>
        new(Options.Create(new ProgresoSettings { XpBase = xpBase }));

    private static Leccion CrearLeccion(int xp) =>
        new() { Id = 1, Titulo = "Lección de prueba", XpRecompensa = xp };

    // A ProgresoService le importan el puntaje y si aprobó: el detalle va vacío.
    private static ResultadoQuiz Aprobado(int puntaje) => new(0, 0, puntaje, Aprobado: true, []);

    private static ResultadoQuiz Desaprobado(int puntaje) => new(0, 0, puntaje, Aprobado: false, []);
}
