using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RETSYS.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;
using InertiaCore;
using RETSYS.Infrastructure.Data;
using RETSYS.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace RETSYS.Web.Controllers
{
    [Authorize]
    public class ClientesController : TenantController
    {
        private static readonly string[] ExtensoesReceita = { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };

        private readonly ApplicationDbContext _context;

        public ClientesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Listagem, Busca Textual, Filtro por Período e Status de Entrega
        [HttpGet("/clientes")]
        public async Task<IActionResult> Index([FromQuery] string? busca, [FromQuery] int? mes, [FromQuery] int? ano)
        {
            var oticaId = ObterOticaId();

            var query = _context.Clientes
                .Include(c => c.OrdensServico)
                    .ThenInclude(os => os.Financeiro)
                .Where(c => c.OticaId == oticaId)
                .AsQueryable();

            // PONTO 1: Busca expansiva por Nome, CPF e Telefone
            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim().ToLower();
                var termoDigitos = new string(termo.Where(char.IsDigit).ToArray());

                query = query.Where(c => 
                    c.Nome.ToLower().Contains(termo) || 
                    (c.CPF != null && (c.CPF.ToLower().Contains(termo) || (!string.IsNullOrEmpty(termoDigitos) && c.CPF.Contains(termoDigitos)))) ||
                    (c.Telefone != null && (c.Telefone.ToLower().Contains(termo) || (!string.IsNullOrEmpty(termoDigitos) && c.Telefone.Contains(termoDigitos))))
                );
            }

            // PONTO 1: Inclui c.CreatedAt para não sumir com o cliente recém-cadastrado sem OS
            if (mes.HasValue && ano.HasValue)
            {
                query = query.Where(c => 
                    c.OrdensServico.Any(os => os.DataEntrada.Month == mes.Value && os.DataEntrada.Year == ano.Value) ||
                    (c.DataUltimaCompra.HasValue && c.DataUltimaCompra.Value.Month == mes.Value && c.DataUltimaCompra.Value.Year == ano.Value) ||
                    (c.CreatedAt.Month == mes.Value && c.CreatedAt.Year == ano.Value)
                );
            }

            var hojeUtc = DataBrasil.Hoje;

            var listaClientes = await query
                .OrderByDescending(c => c.CreatedAt) // Ordena pelos cadastros mais recentes no topo
                .Select(c => new
                {
                    c.Id,
                    c.Nome,
                    c.CPF,
                    c.Telefone,
                    c.Email,
                    c.Convenio,
                    c.Cep,
                    c.Logradouro,
                    c.Numero,
                    c.Bairro,
                    c.Cidade,
                    c.Estado,
                    c.Observacoes,
                    
                    // Dados da OS mais recente
                    UltimaOs = c.OrdensServico.Where(os => os.OticaId == oticaId).OrderByDescending(os => os.DataEntrada).Select(os => os.NumeroOS).FirstOrDefault() ?? 
                               (!string.IsNullOrEmpty(c.NumeroOsAntiga) ? $"OS {c.NumeroOsAntiga} (Ficha)" : (c.DataUltimaCompra.HasValue ? "MIGRAÇÃO (CRM)" : "Nenhuma")),

                    // Mapeamento de Status de Entrega da OS mais recente
                    StatusEntrega = c.OrdensServico.Where(os => os.OticaId == oticaId).OrderByDescending(os => os.DataEntrada).Select(os => 
                        os.Status == "ENTREGUE" ? "Entregue" :
                        os.DataPrevistaEntrega.Date < hojeUtc ? "Atrasado" : "A entregar"
                    ).FirstOrDefault() ?? "Nenhum",

                    TotalGasto = (c.ValorGasto ?? 0) + (c.OrdensServico
                        .Where(os => os.Status == "ENTREGUE" && os.OticaId == oticaId)
                        .Sum(os => (decimal?)os.Financeiro.ValorTotalLiquido) ?? 0)
                })
                .ToListAsync();

            return Inertia.Render("Clientes/Index", new { 
                Clientes = listaClientes,
                FiltroBusca = busca ?? "",
                MesFiltro = mes,
                AnoFiltro = ano,
                AñoFiltro = ano
            });
        }

        // A consulta de CPF (/api/clientes/buscar-cpf/{cpf}) fica em OrdensServicoController.BuscarPorCpf

        // 2. Gravação de Cliente com suporte a Cadastro Rápido e Ficha de Migração (CPF Opcional)
        [HttpPost("/clientes")]
        public async Task<IActionResult> Store(ClienteCadastroRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.Nome))
            {
                if (Request.HasFormContentType)
                {
                    model.Nome = Request.Form["Nome"].ToString();
                    model.CPF = Request.Form["CPF"].ToString();
                    model.Telefone = Request.Form["Telefone"].ToString();
                    model.Email = Request.Form["Email"].ToString();
                    model.Convenio = Request.Form["Convenio"].ToString();
                    model.Cep = Request.Form["Cep"].ToString();
                    model.Logradouro = Request.Form["Logradouro"].ToString();
                    model.Numero = Request.Form["Numero"].ToString();
                    model.Bairro = Request.Form["Bairro"].ToString();
                    model.Cidade = Request.Form["Cidade"].ToString();
                    model.Estado = Request.Form["Estado"].ToString();
                    model.Observacoes = Request.Form["Observacoes"].ToString();
                }
                else if (Request.ContentType?.Contains("application/json") == true)
                {
                    try
                    {
                        using var reader = new System.IO.StreamReader(Request.Body);
                        var body = await reader.ReadToEndAsync();
                        if (!string.IsNullOrWhiteSpace(body))
                        {
                            var jsonModel = System.Text.Json.JsonSerializer.Deserialize<ClienteCadastroRequest>(body, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new RETSYS.Web.Json.ConversorJsonTolerante() } });
                            if (jsonModel != null) model = jsonModel;
                        }
                    }
                    catch { }
                }
            }

            if (string.IsNullOrWhiteSpace(model.Nome))
            {
                MensagemFlash.Definir(HttpContext, "erro", "Informe o nome completo do cliente.");
                return RedirectToAction(nameof(Index));
            }

            var oticaId = ObterOticaId();

            // Normaliza CPF se preenchido (ou deixa nulo caso esteja em branco)
            string? cpfFinal = !string.IsNullOrWhiteSpace(model.CPF) 
                ? new string(model.CPF.Where(char.IsDigit).ToArray()) 
                : null;

            if (string.IsNullOrWhiteSpace(cpfFinal))
            {
                cpfFinal = null;
            }

            Cliente? clienteExistente = null;
            if (!string.IsNullOrEmpty(cpfFinal))
            {
                clienteExistente = await _context.Clientes.FirstOrDefaultAsync(c => c.OticaId == oticaId && c.CPF == cpfFinal);
            }
            if (clienteExistente == null && !string.IsNullOrWhiteSpace(model.Nome) && !string.IsNullOrWhiteSpace(model.Telefone))
            {
                var nomeLower = model.Nome.Trim().ToLower();
                var cleanTel = new string(model.Telefone.Where(char.IsDigit).ToArray());
                if (!string.IsNullOrEmpty(cleanTel))
                {
                    var candidatos = await _context.Clientes
                        .Where(c => c.OticaId == oticaId && c.Nome.ToLower() == nomeLower)
                        .ToListAsync();
                    clienteExistente = candidatos.FirstOrDefault(c =>
                    {
                        var tExistente = !string.IsNullOrWhiteSpace(c.Telefone) 
                            ? new string(c.Telefone.Where(char.IsDigit).ToArray()) 
                            : "";
                        return tExistente == cleanTel;
                    });
                }
            }

            var novoCliente = clienteExistente ?? new Cliente
            {
                Id = Guid.NewGuid(),
                OticaId = oticaId,
                CreatedAt = DateTime.UtcNow
            };

            novoCliente.Nome = model.Nome.Trim();
            novoCliente.CPF = cpfFinal;
            novoCliente.Telefone = model.Telefone ?? string.Empty;
            novoCliente.Cep = model.Cep ?? string.Empty;
            novoCliente.Logradouro = model.Logradouro ?? string.Empty;
            novoCliente.Numero = model.Numero ?? string.Empty;
            novoCliente.Bairro = model.Bairro ?? string.Empty;
            novoCliente.Cidade = model.Cidade ?? string.Empty;
            novoCliente.Estado = model.Estado ?? string.Empty;
            novoCliente.Convenio = model.Convenio;
            novoCliente.Email = model.Email;
            if (!string.IsNullOrWhiteSpace(model.Observacoes))
            {
                novoCliente.Observacoes = model.Observacoes;
            }
            novoCliente.UpdatedAt = DateTime.UtcNow;

            // Se for cadastro de Ficha Antiga (Migração de Histórico)
            if (model.RegistrarHistorico && (model.HistoricoData.HasValue || !string.IsNullOrWhiteSpace(model.HistoricoNumeroOs) || !string.IsNullOrWhiteSpace(model.NumeroOsFichaAntiga)))
            {
                novoCliente.NumeroOsAntiga = !string.IsNullOrWhiteSpace(model.HistoricoNumeroOs) 
                    ? model.HistoricoNumeroOs.Trim() 
                    : (!string.IsNullOrWhiteSpace(model.NumeroOsFichaAntiga) ? model.NumeroOsFichaAntiga.Trim() : null);
                novoCliente.ValorGasto = model.HistoricoValor; 
                novoCliente.ProdutoAdquirido = model.HistoricoLente; 
                if (model.HistoricoData.HasValue)
                {
                    novoCliente.DataUltimaCompra = DateTime.SpecifyKind(model.HistoricoData.Value, DateTimeKind.Utc); 
                    novoCliente.DataReceita = DateTime.SpecifyKind(model.HistoricoData.Value, DateTimeKind.Utc); 
                } 

                novoCliente.UltimaOdEsferico = model.UltimaOdEsferico; 
                novoCliente.UltimaOdCilindrico = model.UltimaOdCilindrico; 
                novoCliente.UltimaOdEixo = model.UltimaOdEixo; 
                novoCliente.UltimaOeEsferico = model.UltimaOeEsferico; 
                novoCliente.UltimaOeCilindrico = model.UltimaOeCilindrico; 
                novoCliente.UltimaOeEixo = model.UltimaOeEixo; 
                novoCliente.UltimaAdicao = model.UltimaAdicao; 
                novoCliente.UltimaDnpOd = model.UltimaDnpOd; 
                novoCliente.UltimaDnpOe = model.UltimaDnpOe; 
                novoCliente.UltimaAlturaMontagem = model.UltimaAlturaMontagemOd ?? model.UltimaAlturaMontagem;

                if (model.HistoricoFotoReceita != null && model.HistoricoFotoReceita.Length > 0)
                {
                    var extensaoReceita = Path.GetExtension(model.HistoricoFotoReceita.FileName).ToLowerInvariant();
                    if (!ExtensoesReceita.Contains(extensaoReceita) || model.HistoricoFotoReceita.Length > 10 * 1024 * 1024)
                    {
                        MensagemFlash.Definir(HttpContext, "erro", "A foto da receita deve ser JPG, PNG, WEBP ou PDF de até 10 MB.");
                        return RedirectToAction(nameof(Index));
                    }

                    var pastaUploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receitas");
                    if (!Directory.Exists(pastaUploads))
                    {
                        Directory.CreateDirectory(pastaUploads);
                    }

                    var nomeUnicoArquivo = Guid.NewGuid().ToString() + extensaoReceita;
                    var caminhoCompleto = Path.Combine(pastaUploads, nomeUnicoArquivo);

                    using (var stream = new FileStream(caminhoCompleto, FileMode.Create))
                    {
                        await model.HistoricoFotoReceita.CopyToAsync(stream);
                    }

                    string caminhoReceitaSalva = "/uploads/receitas/" + nomeUnicoArquivo;
                    novoCliente.Observacoes = $"[Foto de Receita Legada Importada: {caminhoReceitaSalva}] " + model.Observacoes;
                }
            }

            if (clienteExistente == null)
            {
                _context.Clientes.Add(novoCliente);
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // 3. Prontuário Clínico (GET)
        [HttpGet("/clientes/{id:guid}/historico")]
        public async Task<IActionResult> Historico(Guid id)
        {
            var oticaId = ObterOticaId();

            var cliente = await _context.Clientes
                .Where(c => c.Id == id && c.OticaId == oticaId)
                .Select(c => new 
                { 
                    c.Id, c.Nome, c.CPF, c.Telefone, c.Convenio, c.Email, c.Observacoes,
                    c.ValorGasto, c.ProdutoAdquirido, c.DataUltimaCompra, c.DataReceita,
                    c.UltimaOdEsferico, c.UltimaOdCilindrico, c.UltimaOdEixo,
                    c.UltimaOeEsferico, c.UltimaOeCilindrico, c.UltimaOeEixo,
                    c.UltimaAdicao, c.UltimaDnpOd, c.UltimaDnpOe, c.UltimaAlturaMontagem
                })
                .FirstOrDefaultAsync();

            if (cliente == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var historicoOS = await _context.OrdensServico
                .Include(os => os.Receita)
                .Include(os => os.Financeiro)
                .Where(os => os.ClienteId == id && os.OticaId == oticaId && !os.IsRetroativa)
                .OrderByDescending(os => os.DataEntrada) 
                .Select(os => new
                {
                    os.NumeroOS,
                    DataVenda = os.DataEntrada, 
                    Medico = os.MedicoNome,      
                    ValorTotal = os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0, 
                    os.Status,
                    os.IsRetroativa,
                    ObsReceita = os.Receita != null ? os.Receita.ObsReceita : null,
                    odEsferico = os.Receita != null ? os.Receita.OdEsferico : 0m,
                    odCilindrico = os.Receita != null ? os.Receita.OdCilindrico : 0m,
                    odEixo = os.Receita != null ? os.Receita.OdEixo : 0,
                    oeEsferico = os.Receita != null ? os.Receita.OeEsferico : 0m,
                    oeCilindrico = os.Receita != null ? os.Receita.OeCilindrico : 0m,
                    oeEixo = os.Receita != null ? os.Receita.OeEixo : 0,
                    adicao = os.Receita != null ? os.Receita.Adicao : null
                })
                .ToListAsync();

            decimal totalOsaSistema = await _context.OrdensServico
                .Include(os => os.Financeiro)
                .Where(os => os.ClienteId == id && os.OticaId == oticaId && os.Status == "ENTREGUE" && !os.IsRetroativa && os.Financeiro != null)
                .SumAsync(os => os.Financeiro.ValorTotalLiquido);

            decimal totalGastoCalculado = (cliente.ValorGasto ?? 0) + totalOsaSistema;

            return Inertia.Render("Clientes/Historico", new
            {
                Cliente = cliente,
                Historico = historicoOS,
                TotalGasto = totalGastoCalculado 
            });
        }

        // 4. Lista de Aniversariantes do Mês (Centralizado no Módulo CRM)
        [HttpGet("/clientes/aniversariantes")]
        public IActionResult Aniversariantes([FromQuery] int? mes)
        {
            return Redirect("/crm");
        }

        // 5. Edição de Cliente
        [HttpPost("/clientes/editar/{id:guid}")]
        public async Task<IActionResult> Editar(Guid id, ClienteCadastroRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.Nome))
            {
                if (Request.HasFormContentType)
                {
                    model.Nome = Request.Form["Nome"].ToString();
                    model.CPF = Request.Form["CPF"].ToString();
                    model.Telefone = Request.Form["Telefone"].ToString();
                    model.Email = Request.Form["Email"].ToString();
                    model.Convenio = Request.Form["Convenio"].ToString();
                    model.Cep = Request.Form["Cep"].ToString();
                    model.Logradouro = Request.Form["Logradouro"].ToString();
                    model.Numero = Request.Form["Numero"].ToString();
                    model.Bairro = Request.Form["Bairro"].ToString();
                    model.Cidade = Request.Form["Cidade"].ToString();
                    model.Estado = Request.Form["Estado"].ToString();
                    model.Observacoes = Request.Form["Observacoes"].ToString();
                }
                else if (Request.ContentType?.Contains("application/json") == true)
                {
                    try
                    {
                        using var reader = new System.IO.StreamReader(Request.Body);
                        var body = await reader.ReadToEndAsync();
                        if (!string.IsNullOrWhiteSpace(body))
                        {
                            var jsonModel = System.Text.Json.JsonSerializer.Deserialize<ClienteCadastroRequest>(body, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new RETSYS.Web.Json.ConversorJsonTolerante() } });
                            if (jsonModel != null) model = jsonModel;
                        }
                    }
                    catch { }
                }
            }

            var oticaId = ObterOticaId();
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.OticaId == oticaId);
            if (cliente == null)
            {
                MensagemFlash.Definir(HttpContext, "erro", "Cliente não encontrado.");
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(model.Nome))
            {
                MensagemFlash.Definir(HttpContext, "erro", "Informe o nome completo do cliente.");
                return RedirectToAction(nameof(Index));
            }

            string? cpfFinal = !string.IsNullOrWhiteSpace(model.CPF) 
                ? new string(model.CPF.Where(char.IsDigit).ToArray()) 
                : null;
            if (string.IsNullOrWhiteSpace(cpfFinal)) cpfFinal = null;

            // CPF é único por loja: avisa em vez de estourar a constraint do banco
            if (cpfFinal != null && await _context.Clientes.AnyAsync(c => c.Id != id && c.OticaId == oticaId && c.CPF == cpfFinal))
            {
                MensagemFlash.Definir(HttpContext, "erro", "Já existe outro cliente com este CPF nesta loja.");
                return RedirectToAction(nameof(Index));
            }

            cliente.Nome = model.Nome.Trim();
            cliente.CPF = cpfFinal;
            cliente.Telefone = model.Telefone ?? string.Empty;
            // Campos não enviados pelo formulário de edição (null) preservam o valor atual do cadastro
            cliente.Cep = model.Cep ?? cliente.Cep;
            cliente.Logradouro = model.Logradouro ?? cliente.Logradouro;
            cliente.Numero = model.Numero ?? cliente.Numero;
            cliente.Bairro = model.Bairro ?? cliente.Bairro;
            cliente.Cidade = model.Cidade ?? cliente.Cidade;
            cliente.Estado = model.Estado ?? cliente.Estado;
            cliente.Convenio = model.Convenio ?? cliente.Convenio;
            cliente.Email = model.Email;
            if (!string.IsNullOrWhiteSpace(model.Observacoes))
            {
                cliente.Observacoes = model.Observacoes;
            }
            cliente.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // 6. Exclusão de Cliente
        [HttpPost("/clientes/excluir/{id:guid}")]
        [Authorize(Policy = Politicas.Gestao)]
        public async Task<IActionResult> Excluir(Guid id)
        {
            var oticaId = ObterOticaId();

            var possuiOs = await _context.OrdensServico.AnyAsync(o => o.ClienteId == id && o.OticaId == oticaId);
            if (possuiOs)
            {
                MensagemFlash.Definir(HttpContext, "erro", "Não é possível excluir um cliente que já possui Ordens de Serviço registradas.");
                return RedirectToAction(nameof(Index));
            }

            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.OticaId == oticaId);
            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }

    public class ClienteCadastroRequest
    {
        public string Nome { get; set; } = string.Empty;
        public string? CPF { get; set; }
        public string? Telefone { get; set; }
        public string? Cep { get; set; }
        public string? Logradouro { get; set; }
        public string? Numero { get; set; }
        public string? Bairro { get; set; }
        public string? Cidade { get; set; }
        public string? Estado { get; set; }
        public string? Convenio { get; set; }
        public string? Email { get; set; }
        public string? Observacoes { get; set; }

        public bool RegistrarHistorico { get; set; }
        public string? HistoricoNumeroOs { get; set; }
        public string? NumeroOsFichaAntiga { get; set; }
        public DateTime? HistoricoData { get; set; }
        public decimal? HistoricoValor { get; set; }
        public string? HistoricoLente { get; set; }
        public IFormFile? HistoricoFotoReceita { get; set; }

        public decimal? UltimaOdEsferico { get; set; }
        public decimal? UltimaOdCilindrico { get; set; }
        public int? UltimaOdEixo { get; set; }
        public decimal? UltimaOeEsferico { get; set; }
        public decimal? UltimaOeCilindrico { get; set; }
        public int? UltimaOeEixo { get; set; }
        public decimal? UltimaAdicao { get; set; }
        public decimal? UltimaDnpOd { get; set; }
        public decimal? UltimaDnpOe { get; set; }
        public decimal? UltimaAlturaMontagem { get; set; }
        public decimal? UltimaAlturaMontagemOd { get; set; }
        public decimal? UltimaAlturaMontagemOe { get; set; }
    }
}
