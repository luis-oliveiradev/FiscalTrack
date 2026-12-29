namespace FiscalTrack.Domain;

public class HistoricoStatus
{
    public int Id { get; private set; }
    public StatusDocumento Status { get; private set; }
    public string? Motivo { get; private set; }
    public DateTime Em { get; private set; }

    private HistoricoStatus() { }

    public HistoricoStatus(StatusDocumento status, string? motivo)
    {
        Status = status;
        Motivo = motivo;
        Em = DateTime.UtcNow;
    }
}
