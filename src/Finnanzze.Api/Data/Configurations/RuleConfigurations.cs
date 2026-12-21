using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class CategoryRuleConfiguration : EntityConfiguration<CategoryRule>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CategoryRule> builder)
    {
        builder.Property(rule => rule.DescriptionContains).HasMaxLength(CategoryRule.TextMaxLength);
        builder.Property(rule => rule.DescriptionStartsWith).HasMaxLength(CategoryRule.TextMaxLength);
        builder.Property(rule => rule.CounterpartDocument).HasMaxLength(CategoryRule.DocumentMaxLength);
        builder.HasOne<Category>().WithMany().HasForeignKey(rule => rule.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(rule => rule.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(rule => new { rule.UserId, rule.Position });
    }
}

public sealed class CategoryMappingConfiguration : EntityConfiguration<CategoryMapping>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CategoryMapping> builder)
    {
        builder.Property(mapping => mapping.PluggyCategoryId).HasMaxLength(CategoryMapping.PluggyCategoryIdMaxLength);
        builder.HasOne<Category>().WithMany().HasForeignKey(mapping => mapping.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(mapping => new { mapping.UserId, mapping.PluggyCategoryId })
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");
    }
}
