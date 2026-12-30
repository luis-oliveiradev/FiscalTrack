using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FiscalTrack.Domain;
using FiscalTrack.Infrastructure.Data;
using FiscalTrackAPI.Workers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace FiscalTrack.Tests;

// API em memória, com banco temporário e sem o worker
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _banco = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<FiscalTrackDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FiscalTrackDbContext>>();
            services.AddDbContext<FiscalTrackDbContext>(o =>
                o.UseSqlite($"Data Source={_banco};Pooling=False"));

            var worker = services.Single(s => s.ImplementationType == typeof(ProcessadorDocumentos));
            services.Remove(worker);
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_banco)) File.Delete(_banco);
    }
}

public class DocumentosApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly string _chave = new('1', 44);

    public DocumentosApiTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> EnviarAsync(decimal valor = 100m) =>
        _client.PostAsJsonAsync("/documentos", new { chaveAcesso = _chave, valorTotal = valor });

    private static async Task<Guid> LerIdAsync(HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    [Fact]
    public async Task Envio_valido_retorna_201()
    {
        var resposta = await EnviarAsync();

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }

    [Fact]
    public async Task Chave_repetida_retorna_o_mesmo_documento()
    {
        var primeiro = await EnviarAsync();
        var segundo = await EnviarAsync();

        Assert.Equal(HttpStatusCode.OK, segundo.StatusCode);
        Assert.Equal(await LerIdAsync(primeiro), await LerIdAsync(segundo));
    }

    [Fact]
    public async Task Chave_repetida_com_outro_valor_retorna_409()
    {
        await EnviarAsync(100m);
        var resposta = await EnviarAsync(200m);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Falha_tecnica_pode_ser_reprocessada()
    {
        var id = await LerIdAsync(await EnviarAsync());

        // simula o que o worker faria em um timeout
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FiscalTrackDbContext>();
            var documento = await db.Documentos.SingleAsync(d => d.Id == id);
            documento.IniciarProcessamento();
            documento.RegistrarFalha("timeout");
            await db.SaveChangesAsync();
        }

        var resposta = await _client.PostAsync($"/documentos/{id}/reprocessar", null);

        Assert.Equal(HttpStatusCode.Accepted, resposta.StatusCode);
    }
}
