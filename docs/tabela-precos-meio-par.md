# Tabela de lentes e meio par

## Estrutura

- **Lente** (`lentes`) — o "bloco": laboratório + design (ex.: Essilor • Varilux Comfort), flag surfaçada.
- **LentePreco** (`lentes_tabela_precos`) — cada combinação vendável: tipo (MONOFOCAL, BIFOCAL, PROGRESSIVA,
  OCUPACIONAL), índice de refração, tratamento, **preço de custo** (só gestão vê) e **preço de venda do PAR**.
- **Herança de rede:** a filial enxerga e vende a tabela da **matriz** além da sua própria; só quem é dono da
  linha pode alterá-la (a filial vê as linhas da matriz como "Matriz", somente leitura).

## Meio par (uma lente só)

Quando o cliente leva **apenas uma lente**, o preço é um **percentual do valor de tabela do par**:

```
preço meio par = preço de venda do par × % meio par ÷ 100   (arredondado em centavos)
```

O percentual vem, nesta ordem:
1. **% da própria linha** (`LentePreco.PercentualMeioPar`) — opcional, para lentes com regra diferente;
2. **% padrão da loja** (`ConfiguracaoLoja.PercentualMeioPar`, padrão **50%**).

### Quem configura (somente gestão: Admin, Dono, Sistema)
- **Tabela de Lentes** → card **"½ Meio Par"**: define o % padrão da loja.
- **Tabela de Lentes** → *Editar preço* / *Novo preço*: campo **"% Meio Par desta linha"** (vazio = padrão).
- Também em **Parâmetros da Ótica → Tabela de Lentes — Meio Par**.

A coluna **Meio Par** da tabela mostra o valor calculado e se o % é da linha ou o padrão.

### Na emissão da OS
1. Selecione a lente da tabela → o valor do **par** é preenchido.
2. Marque **"Meio par (apenas 1 lente)"** → o valor passa para o preço do meio par
   (a legenda mostra par, % e valor). Desmarcando volta ao valor do par.
3. O valor continua editável manualmente, como antes.
4. A OS grava `OsFinanceiro.MeioPar = true`; na edição administrativa o campo pode ser alterado
   (com registro na auditoria) e a mensagem de WhatsApp indica "(meio par)" no resumo do pedido.

### Código
- Cálculo: `LentePreco.CalcularPrecoMeioPar()` / `LentePreco.CalcularMeioPar()` (Domain, testado em
  `RETSYS.Tests/Web/MeioParEWhatsAppAutomacaoTests.cs`).
- API: `POST /lentes/meio-par` (gestão), `GET /api/lentes/calcular-preco` devolve `precoMeioPar`.
- Telas: `Frontend/Pages/Lentes/Index.vue`, `OrdensServico/Create.vue`, `OrdensServico/Edit.vue`.
