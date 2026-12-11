using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RETSYS.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;

namespace RETSYS.Web.Controllers;

[Authorize]
public class ArmacoesController : TenantController
{
    private readonly ApplicationDbContext _context;

    public ArmacoesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /estoque ou /armacoes
    [HttpGet("/estoque")]
    [HttpGet("/armacoes")]
    public async Task<IActionResult> Index()
    {
        var oticaId = ObterOticaId();
        bool isAdmin = EhAdministrador();

        var armacoes = await _context.Armacoes
            .Include(a => a.Marca)
            .AsNoTracking()
            .Where(a => a.OticaId == oticaId)
            .OrderByDescending(a => a.CriadoEm)
            .Select(a => new
            {
                a.Id,
                Codigo = a.CodigoSku,
                a.MarcaId,
                MarcaNome = a.Marca != null ? a.Marca.Nome : "Sem Marca",
                Modelo = a.ModeloReferencia,
                a.Cor,
                a.Tamanho,
                a.Material,
                a.Fornecedor,
                a.QuantidadeEstoque,
                a.QuantidadeMinima,
                PrecoCusto = isAdmin ? a.PrecoCusto : 0m,
                PrecoFinal = a.PrecoVenda,
                a.Ativo,
                a.CriadoEm
            })
            .ToListAsync();

        var marcas = await _context.Marcas
            .Where(m => m.Ativo && m.OticaId == oticaId)
            .AsNoTracking()
            .OrderBy(m => m.Nome)
            .Select(m => new { m.Id, m.Nome })
            .ToListAsync();

        return Inertia.Render("Estoque/Index", new { Armacoes = armacoes, Marcas = marcas, IsAdmin = isAdmin });
    }

    // POST: /armacoes
    [HttpPost("/armacoes")]
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Store([FromBody] DtoNovaArmacao model)
    {
        var oticaId = ObterOticaId();

        if (string.IsNullOrWhiteSpace(model.Codigo) || string.IsNullOrWhiteSpace(model.Modelo) || model.MarcaId == Guid.Empty)
        {
            MensagemFlash.Definir(HttpContext, "erro", "Preencha os campos obrigatórios (Código SKU, Modelo e Marca).");
            return RedirectToAction(nameof(Index));
        }

        var marcaValida = await _context.Marcas.AnyAsync(m => m.Id == model.MarcaId && m.OticaId == oticaId);
        if (!marcaValida)
        {
            MensagemFlash.Definir(HttpContext, "erro", "A marca selecionada não foi localizada.");
            return RedirectToAction(nameof(Index));
        }

        var codigoExiste = await _context.Armacoes
            .AnyAsync(a => a.OticaId == oticaId && a.CodigoSku.ToLower() == model.Codigo.Trim().ToLower());

        if (codigoExiste)
        {
            MensagemFlash.Definir(HttpContext, "erro", "Já existe uma armação cadastrada com este código SKU.");
            return RedirectToAction(nameof(Index));
        }

        var novaArmacao = new Armacao
        {
            Id = Guid.NewGuid(),
            OticaId = oticaId,
            CodigoSku = model.Codigo.Trim().ToUpper(),
            MarcaId = model.MarcaId,
            ModeloReferencia = model.Modelo.Trim(),
            Cor = model.Cor?.Trim() ?? string.Empty,
            Tamanho = model.Tamanho?.Trim() ?? string.Empty,
            Material = model.Material?.Trim() ?? string.Empty,
            Fornecedor = model.Fornecedor?.Trim() ?? string.Empty,
            QuantidadeEstoque = model.QuantidadeEstoque < 0 ? 0 : model.QuantidadeEstoque,
            QuantidadeMinima = model.QuantidadeMinima < 0 ? 0 : model.QuantidadeMinima,
            PrecoCusto = model.PrecoCusto < 0 ? 0 : model.PrecoCusto,
            PrecoVenda = model.PrecoFinal < 0 ? 0 : model.PrecoFinal,
            Ativo = true,
            CriadoEm = DateTime.UtcNow
        };

        _context.Armacoes.Add(novaArmacao);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // POST: /armacoes/editar/{id:guid}
    [HttpPost("/armacoes/editar/{id:guid}")]
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Editar(Guid id, [FromBody] DtoEditarArmacao model)
    {
        var oticaId = ObterOticaId();

        var armacao = await _context.Armacoes.FirstOrDefaultAsync(a => a.Id == id && a.OticaId == oticaId);
        if (armacao == null)
        {
            MensagemFlash.Definir(HttpContext, "erro", "Armação não encontrada.");
            return RedirectToAction(nameof(Index));
        }

        var marcaValida = await _context.Marcas.AnyAsync(m => m.Id == model.MarcaId && m.OticaId == oticaId);
        if (!marcaValida)
        {
            MensagemFlash.Definir(HttpContext, "erro", "A marca selecionada não foi localizada.");
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(model.Codigo) || string.IsNullOrWhiteSpace(model.Modelo))
        {
            MensagemFlash.Definir(HttpContext, "erro", "Informe o código SKU e o modelo da armação.");
            return RedirectToAction(nameof(Index));
        }

        var codigoExiste = await _context.Armacoes
            .AnyAsync(a => a.OticaId == oticaId && a.CodigoSku.ToLower() == model.Codigo.Trim().ToLower() && a.Id != id);

        if (codigoExiste)
        {
            MensagemFlash.Definir(HttpContext, "erro", "Este código SKU já pertence a outra armação.");
            return RedirectToAction(nameof(Index));
        }

        armacao.CodigoSku = model.Codigo.Trim().ToUpper();
        armacao.MarcaId = model.MarcaId;
        armacao.ModeloReferencia = model.Modelo.Trim();
        armacao.Cor = model.Cor?.Trim() ?? string.Empty;
        armacao.Tamanho = model.Tamanho?.Trim() ?? string.Empty;
        armacao.Material = model.Material?.Trim() ?? string.Empty;
        armacao.Fornecedor = model.Fornecedor?.Trim() ?? string.Empty;
        armacao.QuantidadeEstoque = model.QuantidadeEstoque;
        armacao.QuantidadeMinima = model.QuantidadeMinima;
        // Não-admin recebe o custo mascarado (0) na listagem: não sobrescrever o custo real
        if (EhAdministrador())
        {
            armacao.PrecoCusto = model.PrecoCusto;
        }
        armacao.PrecoVenda = model.PrecoFinal;

        _context.Armacoes.Update(armacao);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // POST: /armacoes/excluir/{id:guid}
    [HttpPost("/armacoes/excluir/{id:guid}")]
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var oticaId = ObterOticaId();

        var armacao = await _context.Armacoes.FirstOrDefaultAsync(a => a.Id == id && a.OticaId == oticaId);
        if (armacao != null)
        {
            // Armação já usada em OS ou venda balcão não pode ser apagada (FK Restrict): apenas desativa
            bool emUso = await _context.OsFinanceiros.AnyAsync(f => f.ArmacaoId == id)
                || await _context.ItensVendaBalcao.AnyAsync(i => i.ArmacaoId == id);
            if (emUso)
            {
                armacao.Ativo = false;
                MensagemFlash.Definir(HttpContext, "sucesso", "Armação possui vendas vinculadas e foi desativada do estoque.");
            }
            else
            {
                _context.Armacoes.Remove(armacao);
            }
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}

public record DtoNovaArmacao(
    string Codigo,
    Guid MarcaId,
    string Modelo,
    string? Cor,
    string? Tamanho,
    string? Material,
    string? Fornecedor,
    int QuantidadeEstoque,
    int QuantidadeMinima,
    decimal PrecoCusto,
    decimal PrecoFinal
);

public record DtoEditarArmacao(
    string Codigo,
    Guid MarcaId,
    string Modelo,
    string? Cor,
    string? Tamanho,
    string? Material,
    string? Fornecedor,
    int QuantidadeEstoque,
    int QuantidadeMinima,
    decimal PrecoCusto,
    decimal PrecoFinal
);
