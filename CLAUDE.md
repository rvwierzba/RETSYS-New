# CLAUDE.md

As instruções para agentes estão em **[AGENTS.md](AGENTS.md)** — leia antes de qualquer alteração.

Resumo crítico:
- Push na `main` = deploy automático em produção (wo-retsys.tech), com migrations no start do container.
- A ótica é o tenant: isolamento em 3 camadas (`docs/multi-tenancy.md`). Entidade nova ⇒ filtro global +
  `GuardiaoIsolamento` + teste.
- Visual: `docs/design-system.md` (sem emojis, mono, uppercase, rounded-2xl, gradiente; cor única `marca`).
  O build falha se o guia for violado.
- Permissões no backend (`Politicas.Gestao`, `EhAdministrador()`); o front só esconde.
- Antes de entregar: `dotnet build RETSYS.slnx`, `dotnet test RETSYS.Tests/RETSYS.Tests.csproj`,
  `npm run build` em `RETSYS.Web`.
