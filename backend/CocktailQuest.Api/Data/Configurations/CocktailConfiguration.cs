using CocktailQuest.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CocktailQuest.Api.Data.Configurations;

public class CocktailConfiguration : IEntityTypeConfiguration<Cocktail>
{
    public void Configure(EntityTypeBuilder<Cocktail> entity)
    {
        entity.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
        entity.Property(c => c.Instrucciones).IsRequired(); // sin largo máximo → "text" en Postgres
        entity.Property(c => c.ImagenUrl).HasMaxLength(500);

        // Guarda "Facil", "Media" o "Dificil" en vez de 0, 1, 2, igual que TipoPregunta.
        entity.Property(c => c.Dificultad).HasConversion<string>().HasMaxLength(20);
        entity.Property(c => c.Metodo).HasConversion<string>().HasMaxLength(20);
        entity.Property(c => c.Vaso).HasConversion<string>().HasMaxLength(20);

        // No puede haber dos cócteles con el mismo nombre en el catálogo.
        entity.HasIndex(c => c.Nombre).IsUnique();

        // Restrict: una categoría que todavía tiene cócteles no se puede borrar.
        entity.HasOne(c => c.Categoria)
              .WithMany(cat => cat.Cocktails)
              .HasForeignKey(c => c.CategoriaId)
              .OnDelete(DeleteBehavior.Restrict);
    }
}
