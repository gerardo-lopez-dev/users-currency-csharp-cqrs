using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Application.Configurations;

public sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Addresses");
        builder.HasKey(address => address.Id);

        builder.Property(address => address.Street).IsRequired().HasMaxLength(200);
        builder.Property(address => address.City).IsRequired().HasMaxLength(100);
        builder.Property(address => address.Country).IsRequired().HasMaxLength(100);
        builder.Property(address => address.ZipCode).HasMaxLength(20);

        builder
            .HasOne(address => address.User)
            .WithMany()
            .HasForeignKey(address => address.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(address => address.UserId);
    }
}
