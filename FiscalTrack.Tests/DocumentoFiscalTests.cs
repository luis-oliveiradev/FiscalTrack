using FiscalTrack.Domain;
using Xunit;

namespace FiscalTrack.Tests;

public class DocumentoFiscalTests
{
    public const string ChaveValida = "32261211222333000181550010000000011123456786";

    private static DocumentoFiscal CriarEmProcessamento()
    {
        var documento = new DocumentoFiscal(ChaveValida, 100m);
        documento.IniciarProcessamento();
        return documento;
    }

    [Fact]
    public void Documento_autorizado_nao_pode_ser_reprocessado()
    {
        var documento = CriarEmProcessamento();
        documento.Autorizar();

        Assert.Throws<InvalidOperationException>(() => documento.IniciarProcessamento());
        Assert.Equal(StatusDocumento.Autorizado, documento.Status);
    }

    [Fact]
    public void Documento_com_falha_tecnica_pode_ser_reprocessado()
    {
        var documento = CriarEmProcessamento();
        documento.RegistrarFalha("timeout");

        documento.Reenfileirar();
        documento.IniciarProcessamento();

        Assert.Equal(StatusDocumento.Processando, documento.Status);
    }

    [Fact]
    public void Documento_rejeitado_nao_pode_ser_reprocessado()
    {
        var documento = CriarEmProcessamento();
        documento.Rejeitar("dados inválidos");

        Assert.Throws<InvalidOperationException>(() => documento.IniciarProcessamento());
    }

    [Fact]
    public void Reenfileirar_respeita_o_limite_de_tentativas()
    {
        var documento = CriarEmProcessamento();
        documento.RegistrarFalha("timeout");

        for (var i = 1; i < DocumentoFiscal.MaximoTentativas; i++)
        {
            documento.Reenfileirar();
            documento.IniciarProcessamento();
            documento.RegistrarFalha("timeout");
        }

        Assert.Throws<InvalidOperationException>(() => documento.Reenfileirar());
    }

    [Theory]
    [InlineData("123", 100)]
    [InlineData(ChaveValida, 0)]
    public void Dados_invalidos_nao_criam_documento(string chave, int valor)
    {
        Assert.Throws<ArgumentException>(() => new DocumentoFiscal(chave, valor));
    }

    [Theory]
    [InlineData("32261211222333000181550010000000011123456787")]
    [InlineData("32261211222333000181570010000000011123456783")]
    public void Chave_invalida_e_recusada(string chave)
    {
        Assert.False(ValidadorChaveAcesso.EhValida(chave));
    }
}
