# Perfis e permissões

O RETSYS tem **4 perfis** (`RETSYS.Domain/Enums/PerfilUsuario.cs`). O perfil é lido **do banco a cada
requisição** (`ResolvedorTenantMiddleware`), então promover, rebaixar, transferir ou desativar um usuário
vale na hora — não é preciso esperar o cookie (8h) expirar.

| Perfil | Valor | Quem é | Alcance |
|---|---|---|---|
| **Vendedor** | 2 | Atendente de balcão | Somente a própria loja |
| **Admin** | 1 | **Gestor da loja** (o "Gerente") | Somente a própria loja |
| **Dono** | 4 | Proprietário de uma rede (matriz + filiais) | Todas as lojas **da sua rede**, com seletor de loja |
| **Sistema** | 3 | Suporte da plataforma RETSYS | Todas as óticas (filtros desligados), cria óticas |

> Não existe perfil "Gerente" no banco: o gestor da loja é o **Admin**. As menções a "Gerente" no código
> antigo são tratadas como Admin.
>
> O cadastro público (`/cadastro`) cria uma ótica nova e o seu primeiro usuário como **Admin**. Para
> transformar uma ótica em rede, o perfil **Sistema** cria as filiais e um **Dono** é atribuído.

## Matriz de permissões

✅ permitido · ❌ bloqueado no backend (e o botão some na tela) · 🔸 com restrição

| Funcionalidade | Vendedor | Admin (gestor) | Dono | Sistema |
|---|:-:|:-:|:-:|:-:|
| Dashboard | 🔸 visão própria | ✅ | ✅ | ✅ |
| Clientes: cadastrar / editar | ✅ | ✅ | ✅ | ✅ |
| Clientes: **excluir** | ❌ | ✅ | ✅ | ✅ |
| Ficha clínica / receitas | ✅ | ✅ | ✅ | ✅ |
| CRM (recall, aniversários, pós-venda) | ✅ | ✅ | ✅ | ✅ |
| OS: emitir | 🔸 sempre em seu nome | ✅ escolhe vendedora da loja | ✅ | ✅ |
| OS: avançar status, laboratório, kanban, entregar | ✅ | ✅ | ✅ | ✅ |
| OS: editar após emissão | 🔸 só as próprias, desconto até o seu limite | ✅ | ✅ | ✅ |
| OS: trocar a loja da OS | ❌ | ❌ | ✅ (na rede) | ✅ |
| OS: **cancelar** | ❌ | ✅ | ✅ | ✅ |
| Meio par na OS (checkbox) | ✅ | ✅ | ✅ | ✅ |
| PDV balcão / comprovante | ✅ | ✅ | ✅ | ✅ |
| Carnê: imprimir / receber parcela | ✅ | ✅ | ✅ | ✅ |
| Cobrar por Pix, link ou maquininha (OS, carnê, caixa, venda balcão) | ✅ | ✅ | ✅ | ✅ |
| Confirmar Pix pela chave da loja | ✅ | ✅ | ✅ | ✅ |
| **Estornar** cobrança eletrônica | ❌ | ✅ | ✅ | ✅ |
| Conectar Mercado Pago, maquininha e chave Pix | ❌ | ✅ | ✅ | ✅ |
| Estoque, marcas, tabela de lentes: **consultar** | ✅ (sem custo) | ✅ | ✅ | ✅ |
| Estoque, marcas, tabela de lentes: **criar/editar/excluir** | ❌ | ✅ | ✅ | ✅ |
| **% do meio par** (padrão da loja e por linha) | ❌ | ✅ | ✅ | ✅ |
| Fluxo de caixa / fechamento / conferência | ❌ | ✅ | ✅ | ✅ |
| Minhas comissões | ✅ | ✅ | ✅ | ✅ |
| Comissões da equipe / fechar mês / pagar | ❌ | ✅ | ✅ | ✅ |
| Equipe (usuários) | ❌ | 🔸 sua loja, até Admin | 🔸 sua rede, até Dono | ✅ |
| Configurações da ótica (PIX, WhatsApp, mensagens) | ❌ | ✅ | ✅ | ✅ |
| Trocar a loja ativa (seletor do topo) | ❌ | ❌ | ✅ (na rede) | ✅ |
| Criar ótica | ❌ | ❌ | ❌ | ✅ |

Regras extras de equipe: ninguém gerencia um perfil **acima** do seu (Admin não cria Dono; só Sistema cria
Sistema) e ninguém desativa/exclui a si mesmo.

## Como é implementado

1. **Backend (quem realmente barra)**
   - Políticas em `RETSYS.Web/Infrastructure/Politicas.cs`:
     - `Politicas.Gestao` = Admin, Dono ou Sistema;
     - `Politicas.Sistema` = somente Sistema.
   - Uso: `[Authorize(Policy = Politicas.Gestao)]` no controller ou na action
     (ex.: `ConfiguracoesController`, `UsuariosController`, escrita de marcas/armações, exclusão de cliente,
     `/lentes/meio-par`, `/sistema/criar-otica`).
   - Checagens finas continuam nos controllers com `EhAdministrador()`, `EhDono()`, `EhSistema()`
     (herdados de `TenantController`).
   - Sem permissão: telas voltam com a mensagem *"Seu perfil não tem permissão para esta ação."*;
     chamadas `/api` recebem **403** (`Program.cs → OnRedirectToAccessDenied`).
2. **Frontend (só esconde)** — o servidor envia `auth.permissoes` em toda página Inertia
   (`gestao`, `catalogo`, `precos`, `equipe`, `caixa`, `configuracoes`, `cancelarOs`, `excluirClientes`,
   `trocarLoja`, `criarOtica`). Use `$page.props.auth.permissoes.xxx` nos `v-if`.
   **Nunca** confie só no front: toda regra nova precisa existir no backend.

## Adicionando uma regra nova

1. Decida o perfil mínimo e aplique `[Authorize(Policy = ...)]` (ou crie uma política nova em `Politicas.cs`).
2. Se a tela precisar esconder algo, adicione a flag em `auth.permissoes` (`Program.cs`) e use no Vue.
3. Atualize a matriz acima.
4. Cubra no teste E2E/manual com um usuário de cada perfil.
