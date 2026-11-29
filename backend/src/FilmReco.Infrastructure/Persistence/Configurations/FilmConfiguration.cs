using FilmReco.Domain.Films;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FilmReco.Infrastructure.Persistence.Configurations;

internal sealed class FilmConfiguration : IEntityTypeConfiguration<Film>
{
    public void Configure(EntityTypeBuilder<Film> builder)
    {
        builder.ToTable("Films");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        builder.Property(f => f.Title).HasMaxLength(500).IsRequired();
        builder.Property(f => f.OriginalTitle).HasMaxLength(500).IsRequired();
        builder.Property(f => f.PosterPath).HasMaxLength(200);
        builder.Property(f => f.Overview).HasMaxLength(4000);

        // Listes stockées en JSON dans une colonne (collections primitives EF Core).
        builder.PrimitiveCollection(f => f.Genres);
        builder.PrimitiveCollection(f => f.Directors);
        builder.PrimitiveCollection(f => f.Countries);
    }
}
