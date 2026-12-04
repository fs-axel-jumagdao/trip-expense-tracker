using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Persistence.Configurations;

public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.HasKey(x => x.Id);

        // Trimmed by the validator, not here.
        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        // The trip list filters by owner, so lookups by owner must be indexed.
        builder.HasIndex(x => x.OwnerUserId);

        // Audit fields hold a user Id as text, up to 320 characters (the same limit as Email).
        builder.Property(x => x.CreatedBy)
            .HasMaxLength(320)
            .IsRequired();

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(320);

        // Restrict, not cascade: a user who owns trips cannot be removed silently.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
