# Isolamento entre óticas (multi-tenancy)

A **Ótica** (`oticas`) é a entidade raiz: todo dado operacional pertence a uma ótica. Uma ótica pode ser
**matriz** (`MatrizId = null`) ou **filial** (`MatrizId` aponta para a matriz). Matriz + filiais = **rede**.

**Regra de ouro:** nenhum usuário pode ler, gravar, alterar, excluir ou referenciar dado de uma ótica que
ele não pode acessar — mesmo que um controller esqueça o `Where(x => x.OticaId == ...)`.

## As 3 camadas

```
Requisição ─► [1] ResolvedorTenantMiddleware ─► ContextoTenant (escopo da request)
                                                   │
                     Controllers / LINQ  ─────────►│ [2] Filtros globais do EF (leitura)
                     SaveChanges        ─────────►│ [3] GuardiaoIsolamento (gravação)
                                                   ▼
                                               PostgreSQL
```

### 1. Resolução do usuário e da loja (`RETSYS.Web/Infrastructure/ResolvedorTenantMiddleware.cs`)

Uma vez por requisição, **a partir do banco** (não do cookie):

- carrega o usuário; se foi **excluído, desativado ou ficou sem loja → sessão encerrada na hora**;
- se o perfil ou a loja do usuário mudou, **reemite o cookie** com os dados atuais;
- calcula a **loja ativa** e as **lojas permitidas**:
  - Vendedor / Admin → somente `Usuario.OticaId` (a seleção de loja na sessão é ignorada);
  - Dono → matriz + filiais da sua rede; a loja ativa vem do seletor (sessão) se for da rede;
  - Sistema → todas (filtros desligados);
- grava tudo no `ContextoTenant` (`RETSYS.Infrastructure/Tenancy/ContextoTenant.cs`).

`TenantController.ObterOticaId()` e `ObterOticasPermitidas()` apenas leem esse contexto.

### 2. Filtros globais de leitura (`ApplicationDbContext.ConfigurarFiltrosDeIsolamento`)

Todas as entidades da ótica têm `HasQueryFilter`. Qualquer consulta LINQ — `ToList`, `Find`, `Any`,
`Count`, `Include`, `ExecuteUpdate/Delete` — já sai filtrada:

| Entidades | Filtro |
|---|---|
| Usuario, Marca, Armacao, Cliente, ReceitaCliente, VendaBalcao, OrdemServico, ConfiguracaoLoja, OsAuditoriaLog, MensagemWhatsapp | `OticaId ∈ OticasPermitidas` |
| OsReceita, OsFinanceiro, ParcelaPagamento, Comissao | `OrdemServico.OticaId ∈ OticasPermitidas` |
| ItemVendaBalcao | `VendaBalcao.OticaId ∈ OticasPermitidas` |
| FechamentoComissao | `Vendedor.OticaId ∈ OticasPermitidas` |
| Lente, LentePreco, Otica | `∈ OticasCatalogo` (permitidas + **matriz**, porque a filial herda a tabela de lentes da matriz) |

**Estado padrão = bloqueado.** Sem usuário resolvido o contexto não enxerga nada.

### 3. Guardião de gravação (`RETSYS.Infrastructure/Tenancy/GuardiaoIsolamento.cs`)

Roda dentro do `SaveChanges`, antes de qualquer SQL de escrita:

1. **Posse** — todo registro inserido/alterado/excluído precisa ser de uma loja permitida. Em alterações e
   exclusões o `OticaId` **gravado no banco** também é conferido (impede "sequestrar" um registro trocando o
   `OticaId` ou anexando uma entidade montada a partir do request).
2. **Filhos** — a posse de OsFinanceiro, Parcela, ItemVenda, LentePreco etc. é a do pai.
   Ex.: a filial **lê** a tabela de lentes da matriz, mas **não grava** nela.
3. **Referências** — toda FK inserida/alterada precisa apontar para um registro visível ao usuário
   (OS da loja A não aceita Cliente, Armação ou Vendedora da loja B).
4. **Criar ótica** — só em modo sistema (perfil Sistema ou cadastro público).

Violação → `ViolacaoIsolamentoException` (nada é gravado), log `[ISOLAMENTO]` no console do container e
mensagem *"Operação bloqueada: o registro pertence a outra ótica."* na tela.

## Quando é preciso desligar o filtro

Somente em código **sem usuário** ou que precisa de unicidade global — e sempre filtrando por ótica na mão:

| Situação | Como |
|---|---|
| Migrations + seeder na inicialização | `ContextoTenant.AtivarModoSistema()` em `Program.cs` |
| Worker do WhatsApp | `AtivarModoSistema()` no escopo do ciclo |
| Login e cadastro público | `using (_tenant.Elevar()) { ... }` |
| E-mail único na equipe | `_context.Usuarios.IgnoreQueryFilters().AnyAsync(...)` |

Revise com atenção qualquer `IgnoreQueryFilters()`, `Elevar()` ou `AtivarModoSistema()` novo num PR.

## Testes

- `RETSYS.Tests/Domain/IsolamentoGlobalTests.cs` — leitura sem `Where`, gravação/alteração/referência
  cruzada, filho de outra loja, filial x catálogo da matriz, Dono na rede, `Elevar()`.
- Contextos criados com `new ApplicationDbContext(options)` (sem `ContextoTenant`) ficam **sem filtros** —
  é o comportamento dos testes antigos e do `dotnet ef`.

## Correção de dados legados (migration `20261211125903_IsolamentoMeioParWhatsapp`)

O antigo `DatabaseSeeder` (removido em 03/11/2026) movia OSs para a matriz por semelhança de nome. A
migration move de volta **apenas** as OSs em que cliente e vendedora são da mesma loja (diferente da loja da
OS), da mesma rede, sem colisão de número — e registra cada movimentação em `os_auditoria_logs`
("Correção automática..."). No backup de 28/10 isso afetou 46 OSs. Diagnóstico pós-deploy:

```sql
-- deve retornar 0
SELECT count(*) FROM ordens_servico o JOIN clientes c ON c."Id" = o."ClienteId" WHERE c."OticaId" <> o."OticaId";
-- OSs corrigidas automaticamente
SELECT count(*) FROM os_auditoria_logs WHERE "Descricao" LIKE 'Correção automática%';
```

## Próximo nível (opcional): Row-Level Security no PostgreSQL

Hoje a aplicação conecta com o superusuário do container (`retsys_dev`), que **ignora RLS**. Para uma 4ª
camada no próprio banco seria preciso: criar um role sem `BYPASSRLS` para a aplicação, `ENABLE/FORCE ROW
LEVEL SECURITY` nas tabelas com políticas por `current_setting('app.oticas')` e um interceptor do EF que faça
`SET app.oticas = ...` por conexão. Fica documentado como evolução, porque exige trocar a connection string
de produção.
