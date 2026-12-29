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

        var ids = await db.Documentos
            .Where(d => d.Status == StatusDocumento.Recebido)
            .OrderBy(d => d.RecebidoEm)
            .Select(d => d.Id)
            .Take(10)
            .ToListAsync(ct);

        foreach (var id in ids)
        {
            try
            {
                await ProcessarAsync(id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // um erro em um documento não interrompe os demais
                logger.LogError(ex, "Erro ao processar o documento {Id}.", id);
            }
        }
    }

    private async Task ProcessarAsync(Guid id, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FiscalTrackDbContext>();
        var documento = await db.Documentos.SingleAsync(d => d.Id == id, ct);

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
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha inesperada no envio do documento {Id}.", id);
            documento.RegistrarFalha("Erro inesperado no envio.");
        }

        await db.SaveChangesAsync(ct);
    }
}
