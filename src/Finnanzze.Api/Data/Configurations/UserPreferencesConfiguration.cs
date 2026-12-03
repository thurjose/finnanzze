using Finnanzze.Domain.Preferences;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class UserPreferencesConfiguration : EntityConfiguration<UserPreferences>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserPreferences> builder) =>
        builder.HasIndex(preferences => preferences.UserId).IsUnique();
}
