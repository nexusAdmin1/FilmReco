using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FilmReco.Infrastructure.Persistence.Configurations;

internal sealed class LibraryEntryConfiguration : IEntityTypeConfiguration<LibraryEntry>
{
    public void Configure(EntityTypeBuilder<LibraryEntry> builder)
    {
        builder.ToTable("LibraryEntries");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Title).HasMaxLength(500).IsRequired();
        builder.Property(e => e.LetterboxdUri).HasMaxLength(300);
        builder.Property(e => e.Rating).HasConversion<double?>();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<Film>().WithMany().HasForeignKey(e => e.TmdbId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.UserId, e.Title, e.Year }).IsUnique();
        builder.HasIndex(e => new { e.UserId, e.Status });
        builder.HasIndex(e => new { e.UserId, e.TmdbId });
    }
}
