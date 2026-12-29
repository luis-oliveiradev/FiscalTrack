namespace FiscalTrack.Domain;

public class DocumentoFiscal
{
    public const int MaximoTentativas = 3;
    private readonly List<HistoricoStatus> _historico = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string ChaveAcesso { get; private set; } = null!;
    public decimal ValorTotal { get; private set; }
    public StatusDocumento Status { get; private set; }
    public DateTime RecebidoEm { get; private set; } = DateTime.UtcNow;
    public string? MotivoErro { get; private set; }
    public int Tentativas { get; private set; }
    public IReadOnlyCollection<HistoricoStatus> Historico => _historico;

    // usado pelo Entity Framework ao carregar do banco
    private DocumentoFiscal() { }

    public DocumentoFiscal(string chaveAcesso, decimal valorTotal)
    {
        if (chaveAcesso is null || chaveAcesso.Length != 44 || !chaveAcesso.All(char.IsAsciiLetterOrDigit))
            throw new ArgumentException("A chave de acesso deve ter 44 letras ou números.");
        if (valorTotal <= 0)
            throw new ArgumentException("O valor total deve ser maior que zero.");

        ChaveAcesso = chaveAcesso;
        ValorTotal = valorTotal;
        MudarStatus(StatusDocumento.Recebido);
    }

    public void IniciarProcessamento()
    {
        if (Status is not (StatusDocumento.Recebido or StatusDocumento.FalhaTecnica))
            throw new InvalidOperationException($"Não é possível processar um documento {Status}.");

        Tentativas++;
        MudarStatus(StatusDocumento.Processando);
    }

    public void Autorizar()
    {
        GarantirEmProcessamento();
        MudarStatus(StatusDocumento.Autorizado);
    }

    public void Rejeitar(string motivo) => Encerrar(StatusDocumento.Rejeitado, motivo);

    public void RegistrarFalha(string motivo) => Encerrar(StatusDocumento.FalhaTecnica, motivo);

    public void Reenfileirar()
    {
        if (Status != StatusDocumento.FalhaTecnica)
            throw new InvalidOperationException("Só documentos com falha técnica podem ser reprocessados.");
        if (Tentativas >= MaximoTentativas)
            throw new InvalidOperationException("Limite de tentativas atingido.");

        MudarStatus(StatusDocumento.Recebido);
    }

    private void Encerrar(StatusDocumento status, string motivo)
    {
        GarantirEmProcessamento();
        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        MudarStatus(status, motivo);
    }

    private void MudarStatus(StatusDocumento status, string? motivo = null)
    {
        Status = status;
        MotivoErro = motivo;
        _historico.Add(new HistoricoStatus(status, motivo));
    }

    private void GarantirEmProcessamento()
    {
        if (Status != StatusDocumento.Processando)
            throw new InvalidOperationException($"O documento não está em processamento. Status atual: {Status}.");
    }
}
