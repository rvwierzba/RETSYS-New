using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using RETSYS.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;
using InertiaCore;
using RETSYS.Infrastructure.Data;
using RETSYS.Domain.Interfaces;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Web.Controllers
{
    public class AutenticacaoController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IServicoCriptografia _criptografia;
        private readonly ContextoTenant _tenant;

        public AutenticacaoController(ApplicationDbContext context, IServicoCriptografia criptografia, ContextoTenant tenant)
        {
            _context = context;
            _criptografia = criptografia;
            _tenant = tenant;
        }

        // 1. Renderiza a Tela de Login (GET)
        [HttpGet("/login")]
        public IActionResult Login()
        {
            // Retorna o componente Vue localizado em Frontend/Pages/Auth/Login.vue
            return Inertia.Render("Auth/Login");
        }

        // 2. Processa a Tentativa de Entrada (POST)
        [HttpPost("/login")]
        public async Task<IActionResult> Autenticar([FromBody] DtoLogin requisicao)
        {
            // Login acontece sem usuário autenticado: o ContextoTenant está bloqueado (não enxerga nada).
            // Elevamos SÓ este trecho, que filtra pelo próprio e-mail informado.
            Domain.Entities.Usuario? usuario;
            using (_tenant.Elevar())
            {
                var emailLogin = (requisicao.Email ?? string.Empty).Trim().ToLower();
                usuario = await _context.Usuarios
                    .Include(u => u.Otica)
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == emailLogin && u.Ativo);

                // Se não achar ou a senha encriptada não bater, devolve erro
                if (usuario == null || string.IsNullOrEmpty(requisicao.Senha) || !_criptografia.VerificarSenha(requisicao.Senha, usuario.SenhaHash))
                {
                    MensagemFlash.Definir(HttpContext, "erro", "Credenciais inválidas ou usuário inativo.");
                    return RedirectToAction(nameof(Login));
                }

                // Atualiza e grava no banco a data e hora do último login
                usuario.UltimoAcesso = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            // Sessão nova: nenhuma loja selecionada herdada de outro usuário no mesmo navegador
            HttpContext.Session.Remove("OticaAtivaId");

            var principal = AutenticacaoClaims.CriarPrincipal(usuario, usuario.Otica?.Nome ?? "Ótica RETSYS");

            // Grava o cookie criptografado no navegador do usuário
            await HttpContext.SignInAsync("Cookies", principal);
            
            return RedirectToRoute(new { controller = "Dashboard", action = "Index" });
        }

        // 3. Efetua a Saída do Sistema (POST)
        [HttpPost("/logout")]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync("Cookies");
            return RedirectToAction(nameof(Login));
        }
    }

    // Objeto auxiliar de transferência para receber os dados do Vue
    public record DtoLogin(string Email, string Senha);
}
