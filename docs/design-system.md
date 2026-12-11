# Guia visual do RETSYS

O RETSYS é um **sistema de gestão usado o dia inteiro no balcão**. O visual deve parecer software comercial
sóbrio e confiável — não um protótipo gerado por IA. Este guia é obrigatório para qualquer tela nova ou
alterada (por pessoas ou agentes).

## Por que existe

Em dez/2026 o front acumulava os sinais clássicos de interface "AI slop" apontados por referências de design
([Anthropic — frontend design](https://claude.com/blog/improving-frontend-design-through-skills),
[925 Studios](https://www.925studios.co/blog/ai-slop-design-tells),
[Kosta Canatselis](https://world.hey.com/kostac/spot-the-slop-a-ui-designer-s-guide-to-fixing-ai-defaults-4c448c9c),
[Pixelslop catalog](https://cdn.jsdelivr.net/npm/pixelslop@0.3.8/dist/skill/resources/ai-slop-patterns.md),
[DEV — fix the AI-generated look](https://dev.to/alanwest/how-to-fix-the-ai-generated-look-in-your-frontend-1ahh)):
fonte padrão, emojis como ícones, rótulos em `font-mono` MAIÚSCULO com espaçamento largo, cantos
`rounded-2xl` em tudo, várias cores de destaque competindo, selos/pílulas decorativos, blur e animações sem
função. A pergunta-guia é: **"uma pessoa escolheu isso, ou é o padrão que a IA sempre usa?"**

## Tipografia

- Fonte única: **Source Sans 3** (auto-hospedada via `@fontsource-variable/source-sans-3`, configurada como
  `font-sans` no Tailwind). Não usar Inter, Roboto, Space Grotesk nem fontes "tech".
- Tamanhos: corpo `text-sm` (14px); rótulos e textos auxiliares `text-xs` (12px) — **nada abaixo de 12px**
  (sem `text-[8px]`…`text-[11px]`).
- Títulos de página `text-xl font-semibold`; títulos de seção `text-base font-semibold`.
- Pesos: `font-normal`, `font-medium`, `font-semibold`. **Sem `font-black`/`font-extrabold`.**
- Rótulos de campo e cabeçalhos de tabela em **caixa normal** ("Valor das lentes"), cor `text-slate-600`.
  **Sem `uppercase` + `tracking-wider`** em rótulos, botões ou menus.
- **Sem `font-mono`** em interface. Números (valores, nº de OS, CPF, graus) usam `tabular-nums` para alinhar.

## Cores

- **Uma cor de marca: `marca`** (petróleo escuro, definida no `tailwind.config.js`). Usada só em: botão
  primário, links, item ativo do menu, foco de campo.
- Neutros: `slate` (fundo da página `bg-slate-100`, superfícies `bg-white`, bordas `border-slate-200/300`).
- Cores de **status** só para status: verde (`emerald`) = concluído/pago, âmbar (`amber`) = atenção/pendente,
  vermelho (`red`/`rose`) = erro/atraso/cancelado, azul (`sky`) = informativo. Nunca como decoração.
- **Proibido:** `indigo`, `purple`, `violet`, `cyan`, `teal` (use `marca`; o turquesa do logo é `logo`, só para a marca), gradientes, texto com gradiente,
  brilho/glow, glassmorphism (`backdrop-blur`).

## Marca e página inicial

- O nome do sistema é **RETSYS**. Não escreva o nome solto em telas: use o componente
  `Frontend/Shared/MarcaRetsys.vue` (símbolo WO + "RET" + "SYS" em turquesa), com `tamanho="sm|md|lg"` e
  `escuro` sobre fundo escuro.
- Cor `logo` (turquesa do símbolo WO, em `tailwind.config.js`): **só** para a marca, a página inicial
  (`Pages/Home/LandingPage.vue`) e o painel lateral do login/cadastro. Dentro do sistema o destaque é `marca`.
- A página inicial pode ser mais expressiva que o sistema (faixas verde-escuras `bg-marca-900`, faixa
  `bg-logo-50`), mas segue as mesmas proibições do verificador.
- **Imagens = capturas reais do sistema**, feitas com um banco de demonstração **com dados fictícios**
  (nunca com clientes reais), salvas em `wwwroot/img/landing/*.webp` (1440×900, escala 1,5). Ao mudar uma
  tela importante, refaça a captura correspondente. Use `:src="'/img/...'"` (string ligada) para o Vite não
  tentar empacotar a imagem.

## Formas e superfícies

- Raio: `rounded` (4px) em campos, botões, selos; `rounded-md` (6px) em painéis e modais.
  **Sem `rounded-xl/2xl/3xl`.** `rounded-full` só para avatar e ponto de status.
- Painéis: `bg-white border border-slate-200` e, no máximo, `shadow-sm`. Sombra forte só em modal/dropdown.
- Não aninhar cards dentro de cards; separar seções com borda/título, não com mais caixas.
- Selos de status: `rounded px-1.5 py-0.5 text-xs font-medium` com fundo claro da cor de status. Nada de
  selos decorativos ("Admin", "Lab", "IA", "PRO") em menus e títulos.

## Ícones, emojis e texto

- **Sem emojis na interface** (botões, títulos, menus, rótulos, toasts). Ação se descreve com palavra:
  "Editar", "Imprimir", "Excluir", "Enviar pelo WhatsApp". Exceção: o *conteúdo* das mensagens de WhatsApp
  enviadas ao cliente, que é texto do lojista.
- Menu lateral só com texto, agrupado por seção. Ícone (SVG simples, traço único) apenas quando ajuda a
  reconhecer uma ação muito repetida e sempre acompanhado de texto.
- Caracteres tipográficos simples são permitidos: `×` para fechar, `→`, `✓` em tabelas de conferência.
- Texto direto e específico: "Salvar", "Emitir OS", "Nenhuma OS encontrada para este filtro." Evitar
  "Painel inteligente de performance", "Sincronizar agora!", exclamações e jargão de marketing.

## Movimento

- Sem `animate-pulse`/`ping`/`bounce` decorativos (pontinho piscando, selo pulsando).
  `animate-spin` só em indicador de carregamento.
- Transições curtas apenas em hover/foco (`transition-colors`). Sem `hover:scale`, `active:scale`.

## Componentes de referência (classes)

| Elemento | Classes |
|---|---|
| Página | `p-4 md:p-6 space-y-5 max-w-6xl mx-auto` |
| Título da página | `text-xl font-semibold text-slate-900` + subtítulo `text-sm text-slate-600` |
| Painel | `bg-white border border-slate-200 rounded-md` (+ `p-4`/`p-5`) |
| Rótulo | `block text-xs font-medium text-slate-600 mb-1` |
| Campo | `w-full rounded border-slate-300 text-sm focus:border-marca-600 focus:ring-marca-600` |
| Botão primário | `bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded` |
| Botão secundário | `bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded` |
| Botão destrutivo | `text-red-700 hover:bg-red-50` (texto) ou `bg-red-600 text-white` (confirmação) |
| Cabeçalho de tabela | `text-xs font-medium text-slate-600 border-b border-slate-200` |
| Selo de status | `rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800` |

## Checklist de revisão (PR / agente)

- [ ] Nenhum emoji em template Vue
- [ ] Nenhum `font-mono`, `uppercase tracking-*` em rótulo, `font-black`, `text-[≤11px]`
- [ ] Nenhum `rounded-xl/2xl/3xl`, `backdrop-blur`, gradiente, `animate-pulse`
- [ ] Nenhuma cor `indigo/purple/violet/cyan/teal`; destaque só com `marca`
- [ ] Status com cor de status; demais elementos neutros
- [ ] Texto de botões e mensagens específico e sem exclamação

O script `RETSYS.Web/scripts/verificar-design.mjs` (rodado no `npm run build`) falha o build se encontrar os
padrões proibidos acima.
