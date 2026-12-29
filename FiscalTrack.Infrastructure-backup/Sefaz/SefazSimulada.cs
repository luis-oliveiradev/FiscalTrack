namespace FiscalTrack.Infrastructure.Sefaz;

public class SefazSimulada
{
    // Sorteia o resultado: 70% autoriza, 15% rejeita, 15% dá timeout
    public async Task<(bool Autorizado, string? Motivo)> EnviarAsync(CancellationToken ct)
    {
        await Task.Delay(500, ct);
        var sorteio = Random.Shared.Next(100);

        if (sorteio < 70) return (true, null);
        if (sorteio < 85) return (false, "Rejeição simulada: dados inválidos.");
        throw new TimeoutException("Tempo de resposta da SEFAZ esgotado (simulado).");
    }
}
