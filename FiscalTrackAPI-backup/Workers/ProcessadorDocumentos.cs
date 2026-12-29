using FiscalTrack.Domain;
using FiscalTrack.Infrastructure.Data;
using FiscalTrack.Infrastructure.Sefaz;
using Microsoft.EntityFrameworkCore;

namespace FiscalTrackAPI.Workers;

public class ProcessadorDocumentos(
    IServiceScopeFactory scopes, SefazSimulada sefaz, ILogger<ProcessadorDocumentos> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ProcessarPendentesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro ao processar documentos.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }

    private async Task ProcessarPendentesAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FiscalTrackDbContext>();

        var pendentes = await db.Documentos
            .Where(d => d.Status == StatusDocumento.Recebido)
            .OrderBy(d => d.RecebidoEm)
            .Take(10)
            .ToListAsync(ct);

        foreach (var documento in pendentes)
        {
            documento.IniciarProcessamento();
            try
            {
                var (autorizado, motivo) = await sefaz.EnviarAsync(ct);
                if (autorizado) documento.Autorizar();
                else documento.Rejeitar(motivo!);
            }
            catch (TimeoutException ex)
            {
                documento.RegistrarFalha(ex.Message);
            }

            await db.SaveChangesAsync(ct);
        }
    }
}
