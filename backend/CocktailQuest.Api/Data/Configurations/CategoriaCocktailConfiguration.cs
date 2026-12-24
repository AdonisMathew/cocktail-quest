using CocktailQuest.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CocktailQuest.Api.Data.Configurations;

public class CategoriaCocktailConfiguration : IEntityTypeConfiguration<CategoriaCocktail>
{
    public void Configure(EntityTypeBuilder<CategoriaCocktail> entity)
    {
        entity.Property(c => c.Nombre).IsRequired().HasMaxLength(50);

        // No puede haber dos categorías con el mismo nombre.
        entity.HasIndex(c => c.Nombre).IsUnique();
    }
}
