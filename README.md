# RETSYS — Sistema de gestão para óticas

ERP/CRM para óticas e redes de óticas (matriz + filiais): ordens de serviço com receita e medidas técnicas,
laboratório e montagem, PDV de balcão, crediário/carnê, caixa, comissões, estoque de armações, tabela de
lentes (com **meio par**), CRM de recall e **WhatsApp automático**. Em produção em **wo-retsys.tech**.

> ⚠️ Todo push na `main` publica em produção automaticamente. Leia [docs/deploy-e-operacao.md](docs/deploy-e-operacao.md) antes.

## Stack

| Camada | Tecnologia |
|---|---|
| Backend | .NET 10 / ASP.NET Core MVC, EF Core 10 + Npgsql |
| Frontend | Vue 3 (Composition API) + Inertia.js + Tailwind CSS, build com Vite 8, fonte Source Sans 3 (auto-hospedada) |
| Banco | PostgreSQL 16 |
| IA / OCR | Ollama (leitura de receitas) + Tesseract |
| Pagamentos | Mercado Pago da própria ótica (Pix, link de pagamento, maquininha Point) ou Pix pela chave da loja — opcional |
| WhatsApp | Manual (wa.me) ou automático via Evolution API, Z-API ou Webhook |
| Infra | Docker Compose na VPS, Nginx + Let's Encrypt, deploy por GitHub Actions (runner self-hosted) |

## Estrutura

```
RETSYS.Domain/          Entidades, enums, contratos
RETSYS.Infrastructure/  EF Core (DbContext, migrations, seeder), Tenancy/ (isolamento), serviços externos
RETSYS.Web/             Program.cs, Controllers/, Infrastructure/ (middleware, políticas), Services/WhatsApp/,
                        Frontend/ (Vue: Pages/, Shared/), Dockerfile
RETSYS.Tests/           xUnit (domínio, isolamento, meio par, WhatsApp)
docs/                   Documentação técnica e funcional
.Agents/                Base de conhecimento para agentes de IA (ver AGENTS.md)
nginx/                  Virtual host de produção
```

## Documentação

| Documento | Conteúdo |
|---|---|
| [docs/arquitetura.md](docs/arquitetura.md) | Camadas, pipeline HTTP, módulos, convenções |
| [docs/multi-tenancy.md](docs/multi-tenancy.md) | **Isolamento entre óticas** (3 camadas) e correção de dados legados |
| [docs/perfis-e-permissoes.md](docs/perfis-e-permissoes.md) | Vendedor, Admin (gestor), Dono, Sistema — matriz de permissões |
| [docs/pagamentos.md](docs/pagamentos.md) | **Pagamentos**: Mercado Pago (Pix, link, maquininha Point) e Pix pela chave da loja; passo a passo do Mercado Pago Developers |
| [docs/whatsapp.md](docs/whatsapp.md) | Mensagens manuais e automáticas, provedores, gatilhos, fila |
| [docs/tabela-precos-meio-par.md](docs/tabela-precos-meio-par.md) | Tabela de lentes, herança matriz→filial, meio par |
| [docs/deploy-e-operacao.md](docs/deploy-e-operacao.md) | Deploy, checklist, cópia do banco, consultas, rollback |
| [docs/design-system.md](docs/design-system.md) | **Guia visual** (tipografia, cores, componentes) e o que evitar |
| [AGENTS.md](AGENTS.md) | Regras para agentes de IA trabalhando no repositório |

## Rodando localmente

Pré-requisitos: .NET SDK 10, Node 20+, Docker.

```powershell
# 1. Banco local descartável
docker run -d --name retsys_dev_db -e POSTGRES_USER=retsys_dev -e POSTGRES_PASSWORD=local -e POSTGRES_DB=retsys_db_prod -p 127.0.0.1:55432:5432 postgres:16-alpine
```
```powershell
# 2. Frontend (gera RETSYS.Web/wwwroot/assets)
cd RETSYS.Web; npm install; npm run build
```
```powershell
# 3. Aplicação (aplica as migrations e semeia admin@otica.com / Admin@2026 num banco vazio)
$env:RETSYS_CONNECTION_STRING="Host=127.0.0.1;Port=55432;Database=retsys_db_prod;Username=retsys_dev;Password=local;SSL Mode=Disable"
dotnet run --project RETSYS.Web
```
```powershell
# 4. Testes
dotnet test RETSYS.Tests/RETSYS.Tests.csproj
```

Para o OCR de receitas, rode o Ollama local (`ollama run moondream`). Sem ele o restante funciona normalmente.

## Conceitos-chave

- **Ótica = tenant.** Todo dado pertence a uma ótica; a filial herda a tabela de lentes da matriz.
  O isolamento é garantido no EF (filtros globais + trava no `SaveChanges`), não só nos controllers.
- **Perfis:** Vendedor (balcão) · Admin (gestor da loja) · Dono (rede) · Sistema (plataforma).
- **OS:** `EM_ABERTO → CONFIRMADA → AGUARDANDO_LENTE → EM_MONTAGEM → PRONTA → ENTREGUE` (ou `CANCELADO`),
  com auditoria de edições e comissões travadas após o fechamento do mês.
- **Migrations automáticas** no start do container — precisam ser aditivas.

## Política de uso do OCR

A leitura automática de receitas é **consultiva**: quem emite a OS deve conferir cada grau (esférico,
cilíndrico, eixo, adição) antes de salvar. O botão de leitura exige aceite do termo a cada atendimento.

---
Uso restrito. Todos os direitos reservados.
