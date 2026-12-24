using CocktailQuest.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CocktailQuest.Api.Data.Configurations;

public class IngredienteCocktailConfiguration : IEntityTypeConfiguration<IngredienteCocktail>
{
    public void Configure(EntityTypeBuilder<IngredienteCocktail> entity)
    {
        entity.Property(i => i.Nombre).IsRequired().HasMaxLength(100);
        entity.Property(i => i.Cantidad).IsRequired().HasMaxLength(50);

        // Cascade: los ingredientes son parte de la receta; si se borra el cóctel, se van con él.
        entity.HasOne(i => i.Cocktail)
              .WithMany(c => c.Ingredientes)
              .HasForeignKey(i => i.CocktailId)
              .OnDelete(DeleteBehavior.Cascade);
    }
}
