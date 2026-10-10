using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GoArchUI.Core.Infra.DataProtection.Mappers;

/// <summary>
/// Keys that encrypt the OAuth state, the PKCE verifier and the temporary "External" cookie. Kept
/// in the database so every instance reads the same ring and a deploy doesn't discard it, which
/// would break every external login started before it.
/// </summary>
public class DataProtectionKeyConfiguration : IEntityTypeConfiguration<DataProtectionKey>
{
    public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
    {
        builder.ToTable("data_protection_keys");

        builder.HasKey(k => k.Id);

        builder.Property(k => k.Id)
            .HasColumnName("id");

        builder.Property(k => k.FriendlyName)
            .HasColumnName("friendly_name");

        builder.Property(k => k.Xml)
            .HasColumnName("xml");
    }
}
