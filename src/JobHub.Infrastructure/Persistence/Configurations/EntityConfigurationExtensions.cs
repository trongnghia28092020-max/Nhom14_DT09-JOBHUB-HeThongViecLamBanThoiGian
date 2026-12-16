using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal static class EntityConfigurationExtensions
{
    public static PropertyBuilder<TEnum> HasUppercaseStringConversion<TEnum>(
        this PropertyBuilder<TEnum> propertyBuilder)
        where TEnum : struct, Enum =>
        propertyBuilder.HasConversion(
            value => value.ToString().ToUpperInvariant(),
            value => Enum.Parse<TEnum>(value, ignoreCase: true));

    public static PropertyBuilder<TEnum?> HasUppercaseStringConversion<TEnum>(
        this PropertyBuilder<TEnum?> propertyBuilder)
        where TEnum : struct, Enum =>
        propertyBuilder.HasConversion(
            new ValueConverter<TEnum?, string?>(
                value => value.HasValue ? value.Value.ToString().ToUpperInvariant() : null,
                value => value == null ? null : Enum.Parse<TEnum>(value, ignoreCase: true)));

    public static void ConfigureConcurrencyToken<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class =>
        builder.Property<uint>("RowVersion")
            .HasColumnName("xmin")
            .IsRowVersion();
}
