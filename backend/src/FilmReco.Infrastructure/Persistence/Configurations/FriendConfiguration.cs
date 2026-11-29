using FilmReco.Domain.Friends;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FilmReco.Infrastructure.Persistence.Configurations;

internal sealed class FriendConfiguration : IEntityTypeConfiguration<FriendProfile>
{
    public void Configure(EntityTypeBuilder<FriendProfile> builder)
    {
        builder.ToTable("Friends");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder.Property(f => f.Name).HasMaxLength(FriendProfile.MaxNameLength).IsRequired();
        builder.HasIndex(f => f.OwnerId);
        builder.HasIndex(f => f.LibraryUserId).IsUnique();
    }
}
