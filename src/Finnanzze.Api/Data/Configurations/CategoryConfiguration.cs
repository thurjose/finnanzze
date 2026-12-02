using Finnanzze.Domain.Categories;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class CategoryConfiguration : EntityConfiguration<Category>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Category> builder)
    {
        builder.Property(category => category.Name).HasMaxLength(Category.NameMaxLength);
        builder.Property(category => category.Icon).HasMaxLength(Category.IconMaxLength);
        builder.Property(category => category.Color).HasMaxLength(Category.ColorLength);
        builder.HasIndex(category => category.UserId);
    }
}
