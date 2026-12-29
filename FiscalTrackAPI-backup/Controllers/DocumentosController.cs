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
        // Idempotência: a mesma chave devolve o documento já gravado
        var existente = await db.Documentos.FirstOrDefaultAsync(d => d.ChaveAcesso == request.ChaveAcesso);
        if (existente is not null) return Ok(existente);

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
        await db.SaveChangesAsync();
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
            .Include(d => d.Historico)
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

        await db.SaveChangesAsync();
        return Accepted(documento);
    }
}
