# Arquitetura

## Visão geral

Monólito moderno: **ASP.NET Core 10 (MVC)** renderiza páginas **Vue 3** via **Inertia.js** — não há API REST
pública nem JWT; o controller devolve `Inertia.Render("Pasta/Pagina", props)` e o Vue recebe as props.
Algumas rotas `/api/...` devolvem JSON para chamadas `axios` pontuais (busca de CPF, preço de lente, WhatsApp).

```
Navegador (Vue 3 + Inertia)  ──HTTPS──►  Nginx (VPS, TLS Let's Encrypt)  ──►  retsys_app :8080 (container)
                                                                                 │  EF Core 10 / Npgsql
                                                                                 ├──► retsys_db  (PostgreSQL 16)
                                                                                 ├──► ollama     (OCR de receitas)
                                                                                 └──► OpenPix / provedor WhatsApp (HTTPS)
```

## Projetos (`RETSYS.slnx`)

| Projeto | Responsabilidade |
|---|---|
| `RETSYS.Domain` | Entidades, enums e contratos (`IServicoPix`, `IServicoIa`, `IServicoCriptografia`). Sem dependência de framework web. |
| `RETSYS.Infrastructure` | `ApplicationDbContext` (EF Core + filtros de isolamento), migrations, seeder, `Tenancy/` (ContextoTenant, GuardiaoIsolamento), gatilhos de WhatsApp, BCrypt, OpenPix, Ollama. |
| `RETSYS.Web` | `Program.cs` (pipeline), controllers, middleware de tenant, políticas de perfil, serviços de WhatsApp + worker, frontend Vue (`Frontend/`), Vite. |
| `RETSYS.Tests` | xUnit + EF InMemory: regras de domínio, isolamento, meio par, WhatsApp. |

## Pipeline HTTP (`Program.cs`)

1. Exception handler (Inertia recebe 409 + `X-Inertia-Location`; violação de isolamento vira mensagem amigável)
2. `UseStaticFiles` → `UseSession` → `UseRouting` → `UseAuthentication` (cookie "Cookies", 8h)
3. **`ResolvedorTenantMiddleware`** — usuário/perfil/loja do banco → `ContextoTenant` (ver `multi-tenancy.md`)
4. `UseAuthorization` — políticas `Gestao` / `Sistema` (ver `perfis-e-permissoes.md`)
5. Middleware de props globais Inertia (`auth`, `auth.permissoes`, seletor de lojas) + **flash** de mensagens
6. `UseInertia` → controllers
7. Na inicialização: migrations automáticas + `DatabaseSeeder` (modo sistema) → `app.Run()`
8. Serviço em segundo plano: `WhatsAppWorker` (1 ciclo/minuto)

## Módulos funcionais

| Módulo | Controller(s) | Tela(s) Vue |
|---|---|---|
| Login / cadastro de ótica | `AutenticacaoController`, `RegistroController` | `Auth/` |
| Dashboard | `DashboardController` | `Dashboard/Index` |
| Ordens de serviço (emissão, edição, kanban, entrega, WhatsApp manual, OCR) | `OrdensServicoController` | `OrdensServico/*` |
| Laboratório / montagem | `LaboratorioController` | `Laboratory/Index` |
| PDV balcão + comprovante | `VendasBalcaoController` | `Vendas/*` |
| Clientes, histórico, ficha clínica | `ClientesController`, `ReceitasController` | `Clientes/*` |
| CRM (recall, aniversários, pós-venda) | `CrmController` | `Crm/Index` |
| Carnê / parcelas | `CarneController` | `Carne/ImpressaoCarne` |
| Caixa e fechamento | `CaixaController` | `Caixa/Index`, `Admin/Fechamento` |
| Comissões | `ComissoesController` | `Admin/Comissoes/*` |
| Estoque, marcas, lentes (+ meio par) | `ArmacoesController`, `MarcasController`, `LentesController` | `Estoque`, `Marcas`, `Lentes` |
| Equipe | `UsuariosController` | `Users/Index` |
| Parâmetros da ótica (PIX, WhatsApp, meio par) | `ConfiguracoesController` | `Configuracoes/Index` |
| Seletor de loja / criar ótica | `SistemaController` | layout |

Todos os controllers de negócio herdam **`TenantController`** (`[Authorize]`, `ObterOticaId()`,
`ObterOticasPermitidas()`, `ResolverFiltroLojas()`, `EhAdministrador()/EhDono()/EhSistema()`).

## Fluxo principal da OS

`EM_ABERTO → CONFIRMADA → AGUARDANDO_LENTE → EM_MONTAGEM → PRONTA → ENTREGUE` (ou `CANCELADO`).
`OrdemServico` 1:1 `OsReceita`, 1:1 `OsFinanceiro`, 1:N `ParcelaPagamento`; edições pós-emissão geram
`OsAuditoriaLog`; comissões são geradas/recalculadas e travadas quando o mês está `FECHADO`/`PAGO`.

## Convenções

- **Visual:** `docs/design-system.md`; o build do front executa `scripts/verificar-design.mjs` antes do Vite.

- **Mensagens ao usuário:** `MensagemFlash.Definir(HttpContext, "erro"|"sucesso", texto)` + redirect.
- **JSON tolerante:** `ConversorJsonTolerante` converte `""` do Vue em `null` (Guid, data, número, bool).
- **Props Inertia:** o front aceita PascalCase e camelCase (`p.PrecoVenda ?? p.precoVenda`); em código novo
  prefira chaves em camelCase.
- **Datas:** gravar sempre em UTC (`DateTimeKind.Utc`) — exigência do Npgsql com `timestamp with time zone`.
- **Migrations:** aplicadas automaticamente no start do container. Toda migration precisa ser **aditiva e
  segura para dados existentes**; correções de dados vão em SQL idempotente e auditado.
