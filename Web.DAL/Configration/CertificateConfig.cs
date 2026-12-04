using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entites;

namespace Web.DAL.Configration;

public class CertificateConfig : IEntityTypeConfiguration<Certificate>
{
    public void Configure(EntityTypeBuilder<Certificate> builder)
    {
        builder.HasKey(certificate => certificate.CertificateId);
        builder.Property(certificate => certificate.CertificateCode).IsRequired().HasMaxLength(40);
        builder.Property(certificate => certificate.IssuedAt).IsRequired();
        builder.HasIndex(certificate => certificate.EnrollmentId).IsUnique();
        builder.HasIndex(certificate => certificate.CertificateCode).IsUnique();

        builder.HasOne<Enrollment>()
            .WithMany()
            .HasForeignKey(certificate => certificate.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
