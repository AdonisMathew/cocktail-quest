namespace CocktailQuest.Api.Models;

/// <summary>
/// En qué vaso se sirve un cóctel. Se guarda como texto: sumar un vaso nuevo al enum no necesita migración.
/// </summary>
public enum TipoVaso
{
    Coupe,
    Martini,
    OldFashioned,
    Highball,
    Collins,
    CopaDeVino,
    Flauta,
    Shot,
    Hurricane,
    Tiki,
    TazaDeCobre
}
