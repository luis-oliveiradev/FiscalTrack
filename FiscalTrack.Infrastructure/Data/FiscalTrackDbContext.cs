using FiscalTrack.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FiscalTrack.Infrastructure.Data;

public class FiscalTrackDbContext(DbContextOptions<FiscalTrackDbContext> options) : DbContext(options)
{
    public DbSet<DocumentoFiscal> Documentos => Set<DocumentoFiscal>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Properties<DateTime>().HaveConversion<UtcConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var documento = modelBuilder.Entity<DocumentoFiscal>();
        documento.HasIndex(d => d.ChaveAcesso).IsUnique();
        documento.Property(d => d.ChaveAcesso).HasMaxLength(44);
        documento.Property(d => d.Status).IsConcurrencyToken();
        documento.HasMany(d => d.Historico).WithOne().HasForeignKey("DocumentoFiscalId").IsRequired();
    }
}

public class UtcConverter() : ValueConverter<DateTime, DateTime>(
    v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
