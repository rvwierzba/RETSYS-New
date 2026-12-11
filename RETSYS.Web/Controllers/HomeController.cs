using Microsoft.AspNetCore.Mvc;
using InertiaCore;

namespace RETSYS.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return Inertia.Render("Home/LandingPage");
    }

    /// <summary>Página para onde o cliente final volta depois de pagar pelo link do Mercado Pago.</summary>
    [HttpGet("/pagamento/concluido")]
    public IActionResult PagamentoConcluido([FromQuery] string? status, [FromQuery(Name = "collection_status")] string? statusColecao)
    {
        var s = (status ?? statusColecao ?? "").ToLowerInvariant();
        return Inertia.Render("Pagamento/Concluido", new { situacao = s is "approved" ? "aprovado" : s is "pending" or "in_process" ? "pendente" : s == "" ? "aprovado" : "recusado" });
    }
}