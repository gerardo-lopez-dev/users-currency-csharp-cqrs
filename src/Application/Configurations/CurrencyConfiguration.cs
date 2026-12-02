using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Application.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("Currencies");
        builder.HasKey(currency => currency.Id);

        builder.Property(currency => currency.Code).IsRequired().HasMaxLength(10);
        builder.Property(currency => currency.Name).IsRequired().HasMaxLength(100);
        builder.Property(currency => currency.RateToBase).IsRequired();

        builder.HasIndex(currency => currency.Code).IsUnique();
    }
}
