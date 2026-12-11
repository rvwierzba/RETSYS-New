# AGENTS.md — guia para agentes de IA no RETSYS

Este arquivo vale para qualquer agente (Claude Code, Codex, Cursor...). Leia-o inteiro antes de mudar código.

## 1. Contexto obrigatório

- **Produção ao vivo.** Push na `main` = deploy automático na VPS (`.github/workflows/deploy.yml`) com
  migrations aplicadas no start. Um erro de startup derruba o site.
- **Multi-ótica.** A ótica é o tenant. Vazar dado entre óticas é o pior bug possível neste sistema.
- Idioma do código, comentários, commits e UI: **português (pt-BR)**.

## 2. Leitura recomendada (nesta ordem)

1. `docs/arquitetura.md` — camadas, pipeline, módulos, convenções
2. `docs/multi-tenancy.md` — as 3 camadas de isolamento
3. `docs/perfis-e-permissoes.md` — o que cada perfil pode fazer
4. `.Agents/entity_mapping.md` — entidades e tabelas
5. `.Agents/frontend_guidelines.md` — padrões visuais e de Vue/Inertia
6. `.Agents/current_state.md` e `.Agents/memory_log.md` — estado atual e histórico de decisões

## 3. Regras de ouro

### Isolamento entre óticas
- Toda entidade operacional nova **precisa** de `OticaId` (ou ser filha de uma entidade que tenha) e de:
  1. `HasQueryFilter` em `ApplicationDbContext.ConfigurarFiltrosDeIsolamento`;
  2. registro em `GuardiaoIsolamento.TiposDiretos` ou `TiposFilhos`;
  3. teste em `RETSYS.Tests/Domain/IsolamentoGlobalTests.cs`.
- Continue filtrando por loja nos controllers (`ObterOticaId()`, `ResolverFiltroLojas()`): os filtros
  globais são a rede de segurança, não um convite a remover o `Where`.
- `IgnoreQueryFilters()`, `ContextoTenant.Elevar()` e `AtivarModoSistema()` só em código sem usuário ou que
  precisa de unicidade global — e sempre filtrando `OticaId` à mão. Justifique em comentário.
- Nunca leia a loja do usuário do cookie/claim/query string: use `ObterOticaId()` (vem do banco).

### Permissões
- Regra de perfil se aplica **no backend**: `[Authorize(Policy = Politicas.Gestao)]` ou checagem
  `EhAdministrador()/EhDono()/EhSistema()`. O front só esconde (`$page.props.auth.permissoes`).
- "Gerente" não existe no enum: o gestor da loja é `Admin`.
- Atualize `docs/perfis-e-permissoes.md` ao criar/alterar permissões.

### Banco e migrations
- `dotnet ef migrations add Nome --project RETSYS.Infrastructure --startup-project RETSYS.Web`
- Migrations devem ser **aditivas** (colunas novas com default, tabelas novas). Nada de `DropColumn` em
  coluna com dados sem plano explícito do responsável.
- Correção de dados em migration: SQL determinístico, com guardas (sem colisão de índice único) e auditoria.
- Teste a migration contra uma **cópia** do banco (`docs/deploy-e-operacao.md`), nunca contra produção.
- Datas em UTC (`DateTimeKind.Utc`).

### Visual (frontend)
- Siga `docs/design-system.md`: visual de software comercial tradicional, **nada de "cara de IA"** —
  sem emojis, sem `font-mono`/`uppercase` em rótulos, sem `rounded-2xl`, sem gradiente/blur/pulse, uma única
  cor de destaque (`marca`), status com cor de status, textos diretos em pt-BR.
- O `npm run build` roda `scripts/verificar-design.mjs` e **falha** se esses padrões aparecerem.
- Ao criar tela, comece copiando a estrutura de uma tela existente já no padrão (ex.: `Pages/Estoque/Index.vue`)
  em vez de inventar componentes visuais novos.

### Código
- Controllers de negócio herdam `TenantController`.
- Feedback ao usuário: `MensagemFlash.Definir(HttpContext, "erro"|"sucesso", texto)` + redirect.
- Requisições Inertia que falham devem **redirecionar** com flash (JSON puro abre o modal de erro do Inertia).
- Props Inertia novas em camelCase; o front existente aceita as duas grafias.
- WhatsApp: textos e variáveis em `ServicoMensagensWhatsApp`; envio só pelo `ServicoEnvioWhatsApp`/worker.

## 4. Antes de entregar

```powershell
dotnet build RETSYS.slnx
```
```powershell
dotnet test RETSYS.Tests/RETSYS.Tests.csproj
```
```powershell
cd RETSYS.Web; npm run build
```
- Se mudou fluxo de tela, rode a aplicação local (banco descartável ou cópia) e teste com **um usuário de
  cada perfil** e **duas óticas diferentes**.
- Registre a mudança relevante em `.Agents/memory_log.md` (data, contexto, decisão, arquivos).
- Não versione `.env`, dumps `.sql`, `scratch/` nem segredos.
- Commits em pt-BR no padrão `tipo: descrição` (`feat`, `fix`, `docs`, `refactor`, `chore`).
