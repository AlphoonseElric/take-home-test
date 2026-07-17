using Fundo.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fundo.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Amount).HasPrecision(18, 2);
        builder.Property(l => l.CurrentBalance).HasPrecision(18, 2);

        builder.Property(l => l.ApplicantName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(l => l.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(l => l.CreatedByUserId).IsRequired();
        builder.Property(l => l.CreatedAtUtc).IsRequired();

        builder.Property(l => l.RowVersion).IsRowVersion();

        builder.Navigation(l => l.Payments)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasField("_payments");

        builder.HasMany(l => l.Payments)
            .WithOne()
            .HasForeignKey(p => p.LoanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(l => l.Status);
        builder.HasIndex(l => l.CreatedAtUtc);
    }
}
