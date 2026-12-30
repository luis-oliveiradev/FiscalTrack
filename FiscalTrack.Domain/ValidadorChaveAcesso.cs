using System.Text.RegularExpressions;

namespace FiscalTrack.Domain;

public static class ValidadorChaveAcesso
{
    // UF+AAMM (6), CNPJ (14), demais campos (24). Letras só na raiz e ordem do CNPJ
    private const string Formato = @"^[0-9]{6}[0-9A-Z]{12}[0-9]{26}\z";

    public static bool EhValida(string? chave)
    {
        if (chave is null || !Regex.IsMatch(chave, Formato))
            return false;

        var modelo = chave.Substring(20, 2);
        if (modelo is not ("55" or "65"))
            return false;

        return chave[43] - '0' == CalcularDigito(chave[..43]);
    }

    // Módulo 11; cada caractere vale o código ASCII menos 48
    private static int CalcularDigito(string corpo)
    {
        var soma = 0;
        var peso = 2;

        for (var i = corpo.Length - 1; i >= 0; i--)
        {
            soma += (corpo[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
