using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FilmReco.Infrastructure.Persistence.Configurations;

internal sealed class FilmMarkConfiguration : IEntityTypeConfiguration<FilmMark>
{
    public void Configure(EntityTypeBuilder<FilmMark> builder)
    {
        builder.ToTable("FilmMarks");
        builder.HasKey(m => new { m.UserId, m.TmdbId });
        builder.Property(m => m.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Rating).HasConversion<double?>();
        builder.HasOne<Film>().WithMany().HasForeignKey(m => m.TmdbId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => new { m.UserId, m.Kind });
    }
}
