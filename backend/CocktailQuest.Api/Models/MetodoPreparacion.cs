namespace CocktailQuest.Api.Models;

/// <summary>Cómo se prepara un cóctel. Se guarda como texto, igual que <see cref="Dificultad"/>.</summary>
public enum MetodoPreparacion
{
    Directo,     // se arma en el mismo vaso en que se sirve (Cuba Libre, Negroni)
    Refrescado,  // se revuelve con hielo en vaso mezclador y se cuela (Martini, Manhattan)
    Batido,      // se agita en coctelera con hielo y se cuela (Daiquiri, Margarita)
    Licuado,     // se procesa con hielo en licuadora (Piña Colada frozen)
    Capas        // los ingredientes se superponen por densidad (B-52)
}
