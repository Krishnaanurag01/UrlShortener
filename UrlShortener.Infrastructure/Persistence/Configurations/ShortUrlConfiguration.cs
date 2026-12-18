using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UrlShortener.Domain.Entities;

namespace UrlShortener.Infrastructure.Persistence.Configurations
{
    public class ShortUrlConfiguration : IEntityTypeConfiguration<ShortUrl>
    {
        public void Configure(EntityTypeBuilder<ShortUrl> builder)
        {
            builder.ToTable("ShortUrls"); // this is our table name

            builder.HasKey(x => x.Id); // making primary key

            builder.Property(x => x.Id) // not generating id becuase we will be managing this by sequence.
                .ValueGeneratedNever();

            builder.Property(x => x.ShortCode)
                .IsRequired()
                .HasMaxLength(16)
                .IsUnicode(false)
                .UseCollation("Latin1_General_100_BIN2"); // this is to make this column case sensitive

            builder.HasIndex(x => x.ShortCode)
                .IsUnique();

            builder.Property(x => x.OriginalUrl)
                .IsRequired()
                .HasMaxLength(2048);

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .IsRequired();

        }
    }
}
