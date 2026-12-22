using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.ToTable("Companies");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.TaxNumber).HasMaxLength(20);
            builder.Property(x => x.StandardDailyHours).HasPrecision(5, 2);
            builder.Property(x => x.OvertimeMultiplier).HasPrecision(5, 2);
        }
    }

    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Username).HasMaxLength(30);
            builder.Property(x => x.PasswordHash).IsRequired().HasMaxLength(200);
            builder.Ignore(x => x.IsOperatorAccount);
            // Hesap sistem genelinde tekildir (silinmişler hariç).
            builder.HasIndex(x => x.Email).IsUnique().HasFilter("\"IsDeleted\" = false");
            builder.HasIndex(x => x.Username).IsUnique().HasFilter("\"IsDeleted\" = false");
        }
    }

    public class CompanyMemberConfiguration : IEntityTypeConfiguration<CompanyMember>
    {
        public void Configure(EntityTypeBuilder<CompanyMember> builder)
        {
            builder.ToTable("CompanyMembers");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.UserId, x.CompanyId }).IsUnique().HasFilter("\"IsDeleted\" = false");
            builder.HasIndex(x => x.CompanyId);
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
