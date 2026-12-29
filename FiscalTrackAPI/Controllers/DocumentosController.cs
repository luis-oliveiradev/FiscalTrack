using FiscalTrack.Domain;
using FiscalTrack.Infrastructure.Data;
using FiscalTrackAPI.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FiscalTrackAPI.Controllers;

[ApiController]
[Route("documentos")]
public class DocumentosController(FiscalTrackDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Enviar(EnviarDocumentoRequest request)
    {
        // Idempotência: a mesma chave não gera um segundo documento
        var existente = await BuscarPorChaveAsync(request.ChaveAcesso);
        if (existente is not null) return ResponderExistente(existente, request);

        DocumentoFiscal documento;
        try
        {
            documento = new DocumentoFiscal(request.ChaveAcesso, request.ValorTotal);
        }
        catch (ArgumentException ex)
        {
            return Problem(ex.Message, statusCode: 400);
        }

        db.Documentos.Add(documento);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // outra requisição pode ter gravado a mesma chave neste intervalo
            db.ChangeTracker.Clear();
            var gravado = await BuscarPorChaveAsync(request.ChaveAcesso);
            if (gravado is null) throw;
            return ResponderExistente(gravado, request);
        }

        return CreatedAtAction(nameof(Obter), new { id = documento.Id }, documento);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(StatusDocumento? status, int pagina = 1, int tamanho = 20)
    {
        pagina = Math.Max(pagina, 1);
        tamanho = Math.Clamp(tamanho, 1, 100);

        var consulta = db.Documentos.AsNoTracking();
        if (status is not null) consulta = consulta.Where(d => d.Status == status);

        return Ok(await consulta
            .OrderByDescending(d => d.RecebidoEm)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id)
    {
        var documento = await db.Documentos.AsNoTracking()
            .Include(d => d.Historico.OrderBy(h => h.Id))
            .FirstOrDefaultAsync(d => d.Id == id);

        return documento is null ? NotFound() : Ok(documento);
    }

    [HttpPost("{id:guid}/reprocessar")]
    public async Task<IActionResult> Reprocessar(Guid id)
    {
        var documento = await db.Documentos.FirstOrDefaultAsync(d => d.Id == id);
        if (documento is null) return NotFound();

        try
        {
            documento.Reenfileirar();
        }
        catch (InvalidOperationException ex)
        {
            return Problem(ex.Message, statusCode: 409);
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem("O documento foi alterado por outra requisição.", statusCode: 409);
        }

        return Accepted(documento);
    }

    private Task<DocumentoFiscal?> BuscarPorChaveAsync(string chave) =>
        db.Documentos.AsNoTracking()
            .Include(d => d.Historico.OrderBy(h => h.Id))
            .FirstOrDefaultAsync(d => d.ChaveAcesso == chave);

    private IActionResult ResponderExistente(DocumentoFiscal documento, EnviarDocumentoRequest request) =>
        documento.ValorTotal == request.ValorTotal
            ? Ok(documento)
            : Problem("Esta chave já foi enviada com outro valor.", statusCode: 409);
}
