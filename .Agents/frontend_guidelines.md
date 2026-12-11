# Frontend Guidelines - RETSYS (Diretrizes de UI/UX e Frontend)

> **Guia visual oficial: `docs/design-system.md`** (obrigatório). Desde 12/2026 o front segue um visual de
> software comercial tradicional e sóbrio — o oposto da "cara de IA". O build falha se os padrões proibidos
> voltarem (`RETSYS.Web/scripts/verificar-design.mjs`, executado no `npm run build`).

## 0. Proibido (o verificador barra)

- Emojis em qualquer texto da interface (botões, títulos, menus, toasts, rótulos).
- `font-mono`, `uppercase` + `tracking-wider/widest`, `font-black`/`font-extrabold`, `text-[8px]`…`text-[11px]`.
- `rounded-xl/2xl/3xl`, `backdrop-blur`, gradientes, `animate-pulse/ping/bounce`, `hover:scale-*`.
- Cores `indigo`, `purple`, `violet`, `cyan`, `teal`, `pink`, `fuchsia` (destaque é `marca`).
- Escape pontual só com comentário `design-ok` na mesma linha e justificativa.

## 1. Regras de estilização

### 1.1 Tailwind apenas
- Proibido `<style>`/`<style scoped>` em `.vue`; use Tailwind (estilo inline só para valores calculados).
- Tokens globais em `tailwind.config.js` (cor `marca`, fonte Source Sans 3) e `Frontend/app.css`
  (base de campos, foco, `tabular-nums` em tabelas). Não sobrescreva campo a campo o que a base já resolve.

### 1.2 Estrutura de página
- Container: `<div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">`.
- Título: `<h1 class="text-xl font-semibold text-slate-900">` + subtítulo curto `text-sm text-slate-600`,
  direto na página (sem card em volta).
- Painel: `bg-white border border-slate-200 rounded-md` (`p-4`/`p-5`). Nada de card dentro de card.
- Grade: `grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4`.

### 1.3 Texto
- pt-BR direto, termos de balcão de ótica: "Ordens de serviço", "Nova OS", "Detalhes", "Salvar", "Enviar pelo
  WhatsApp". Sem jargão de marketing ("inteligente", "especialista", "performance"), sem exclamação,
  sem "&" em títulos, rótulos em caixa normal.

## 2. Tabelas (alinhamento imutável)

| Tipo de dado | Alinhamento | Classe |
| :--- | :--- | :--- |
| Textos / nomes | Esquerda | `text-left` |
| Números / valores | Direita | `text-right tabular-nums` |
| Datas e status | Centro | `text-center` |

```html
<table class="w-full text-sm">
  <thead>
    <tr class="border-b border-slate-200 text-xs font-medium text-slate-600">
      <th class="py-2 px-3 text-left">Cliente</th>
      <th class="py-2 px-3 text-center">Vencimento</th>
      <th class="py-2 px-3 text-right">Valor</th>
      <th class="py-2 px-3 text-center">Situação</th>
    </tr>
  </thead>
  <tbody class="divide-y divide-slate-100">
    <tr v-for="item in lista" :key="item.id" class="hover:bg-slate-50">
      <td class="py-2 px-3 text-slate-900">{{ item.nome }}</td>
      <td class="py-2 px-3 text-center text-slate-600">{{ formatarData(item.dataVencimento) }}</td>
      <td class="py-2 px-3 text-right tabular-nums">R$ {{ formatarMoeda(item.valor) }}</td>
      <td class="py-2 px-3 text-center">
        <span class="rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800">Pago</span>
      </td>
    </tr>
  </tbody>
</table>
```

## 3. Layout e componentes globais

### 3.1 `AuthenticatedLayout.vue`
- Toda tela interna fica dentro de `<AuthenticatedLayout>`.
- Menu lateral **somente texto**, definido como dados (`menu` no `<script>`), agrupado por área; itens com
  `gestao: true` só aparecem para Admin/Dono/Sistema (o backend também bloqueia).
- Cabeçalho branco: loja ativa (seletor para Dono/Sistema), "Nova OS" (primário), "Venda balcão"
  (secundário) e menu do usuário (nome, perfil, tempo conectado, Minha conta, Sair).
- Permissões no front: `$page.props.auth.permissoes.*` (ver `docs/perfis-e-permissoes.md`).
- Spotify: player fixo no canto inferior direito, oculto na impressão (`.no-print`).

### 3.2 Formatação
- Moeda: `formatarMoeda(valor)` de `utils/currency.js` (`1.250,50`). Datas `DD/MM/AAAA` e `DD/MM/AAAA HH:mm`.

### 3.3 Formulários e estado
- Vue 3 `<script setup>`; envios com `router.post`/`useForm` do `@inertiajs/vue3`.
- Erros e sucessos vêm do servidor via flash (toast do layout) — não use `alert()` em telas novas.
