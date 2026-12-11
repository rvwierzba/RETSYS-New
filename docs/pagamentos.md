# Pagamentos: Mercado Pago e Pix

## Modelo: cada ótica usa a PRÓPRIA conta (sem intermediar dinheiro)

O RETSYS **não recebe dinheiro de ninguém**. Cada ótica conecta a conta Mercado Pago dela pelo botão
"Conectar com Mercado Pago" (OAuth). As cobranças são criadas **na conta da ótica**, o dinheiro cai **direto na
conta da ótica**, e as tarifas são as que a ótica já tem com o Mercado Pago. Por isso:

- não é preciso CNPJ do RETSYS nem modelo de marketplace/split;
- não há bitributação nem responsabilidade financeira da plataforma;
- o cadastro e a análise da conta da ótica (KYC) são feitos pelo próprio Mercado Pago.

A integração é **opcional**. A ótica que usa outra maquininha (Stone, Cielo, Rede, PagBank…) continua
registrando o pagamento manualmente, como sempre.

## O que cada ótica consegue fazer

| Recurso | Como funciona | Requer |
|---|---|---|
| **Pix na tela (automático)** | QR Code + copia e cola (API de Orders, validade 30 min); quando o cliente paga, a baixa é automática e o código E2E do Pix fica guardado | Conta Mercado Pago conectada |
| **Link de pagamento** | Link (Checkout Pro) para mandar no WhatsApp; Pix ou cartão em até 12x (configurável) | Conta Mercado Pago conectada |
| **Maquininha Point** | O valor vai direto para a Point do balcão; aprovação volta sozinha para o sistema | Conta conectada + Point vinculada |
| **Pix pela chave da loja** | BR Code gerado com a chave Pix da ótica; gratuito; o atendente confirma no extrato | Só a chave Pix (sem Mercado Pago) |

Onde aparece o botão **Cobrar**: lista de OS e modal de entrega, quadro de OS (prontas e entrega),
edição da OS (aba financeira, com histórico e estorno), carnê (por parcela), caixa (por parcela ou saldo)
e venda balcão (cobra e finaliza a venda sozinha quando aprova).

O que a baixa faz (regra única em `RETSYS.Infrastructure/Pagamentos/RegistroRecebimento.cs`):

- **Parcela** → parcela paga + saldo da OS abatido (quando zera, a OS fica quitada).
- **Saldo da OS** → saldo zerado, parcelas em aberto marcadas pagas, forma/parcelas registradas.
- **Venda balcão** → a venda é finalizada com a forma efetivamente paga (crédito 2x, Pix…).
- Guarda **autorização, NSU (referência da adquirente), bandeira, parcelas e final do cartão** para a NFC-e.
- **Estorno** (só gestão) devolve o dinheiro pelo Mercado Pago e desfaz a baixa.

## Configuração única da PLATAFORMA (feita uma vez, pelo dono do RETSYS)

### 1. Criar a aplicação no Mercado Pago Developers
1. Entre em <https://www.mercadopago.com.br/developers/panel/app> com a **sua** conta Mercado Pago
   (a conta do RETSYS; pode ser pessoa física).
2. **Criar aplicação** → **"Criar no painel de integração"** (não use "Criar com IA") → nome "RETSYS".
   - **Solução**: **Checkout Transparente**.
   - **Tipo de API**: **API de Orders** (a "API de Payments" está marcada como "será descontinuada").
   - O link de pagamento (Checkout Pro) e a maquininha Point funcionam com as mesmas credenciais: o token que
     cada ótica gera ao conectar é da conta dela e vale para essas APIs.
3. Em **Credenciais de produção** clique em "Ativar credenciais" (pede ramo de atividade e site:
   use `https://wo-retsys.tech`). Anote o **Client ID** e o **Client Secret**.
   **Nunca** use o seu Access Token pessoal no sistema: cada ótica usa o dela.

### 2. Configurar o OAuth (botão "Conectar com Mercado Pago")
Na aplicação → **Editar aplicação** → **Configurações avançadas**:
- **URL de redirecionamento**: `https://wo-retsys.tech/configuracoes/mercadopago/retorno`
  (tem que ser exatamente esta).
- **PKCE**: pode habilitar — o RETSYS já envia `code_challenge` (S256) e `code_verifier`.

### 3. Configurar o Webhook (notificações)
Na aplicação → **Webhooks** → **Configurar notificações** → modo **produção**:
- **URL**: `https://wo-retsys.tech/api/webhooks/mercadopago`
- **Eventos**: **Order (Mercado Pago)** (obrigatório: Pix na tela e maquininha só notificam por ele) e
  **Pagamentos** (usado pelo link de pagamento).
- Salve e copie a **assinatura secreta** gerada.

### 4. Cadastrar os segredos no GitHub (o deploy leva para o servidor)
No repositório → **Settings → Secrets and variables → Actions → New repository secret**:

| Secret | Valor |
|---|---|
| `MERCADOPAGO_CLIENT_ID` | Client ID da aplicação |
| `MERCADOPAGO_CLIENT_SECRET` | Client Secret da aplicação |
| `MERCADOPAGO_WEBHOOK_SECRET` | Assinatura secreta do webhook |

O workflow `.github/workflows/deploy.yml` grava esses valores no `.env` da VPS junto com
`MERCADOPAGO_REDIRECT_URI` e `RETSYS_URL_PUBLICA`, e o `docker-compose.yml` repassa o `.env` ao container.
Depois do próximo push na `main`, o botão "Conectar com Mercado Pago" aparece nas Configurações das óticas.

> Sem esses secrets o sistema continua funcionando: as óticas podem conectar **colando o Access Token**
> da própria conta (opção "Conectar colando o access token"), e o Pix pela chave da loja funciona sempre.

## Passo a passo para a ÓTICA (o gestor da loja)

1. **Configurações da loja → Pagamentos → Conectar com Mercado Pago.**
2. Entra na conta Mercado Pago da ótica (ou cria uma na mesma tela — o próprio Mercado Pago pede CNPJ,
   dados do sócio e documento) e clica em **Autorizar**.
3. Volta para o RETSYS com a conta conectada (nome da conta aparece na tela). O token é renovado sozinho.
4. Opcional — **maquininha**: "Buscar maquininhas da conta" → **Usar esta**. O RETSYS coloca a Point em
   modo integrado (PDV); se ela pedir, reinicie a maquininha.
5. Opcional — **chave Pix** (para quem não quer Mercado Pago) e **parcelamento máximo** do link.

## Como testar sem dinheiro de verdade

- No painel da aplicação → **Contas de teste**: crie uma conta *vendedor* e uma *comprador*.
- Conecte a ótica de testes com o **Access Token de teste** da conta vendedora (opção de colar o token).
- **Link de pagamento**: abra o link logado como comprador de teste e pague com cartão de teste
  (Mastercard `5480 8328 0103 3311`, CVV `123`, validade `11/30`, titular **APRO**, CPF `12345678909`).
- **Pix**: o Mercado Pago **não permite pagar Pix com credenciais de teste**; valide o Pix em produção
  com um valor pequeno (ex.: R$ 1,00) e depois use **Estornar**.
- **Point**: em teste, use o terminal fictício e a simulação de eventos da Orders API.
- Desenvolvimento local: o RETSYS aceita `MERCADOPAGO_API_URL`/`MERCADOPAGO_AUTH_URL` para apontar para um
  simulador. Sem URL pública HTTPS não há webhook; o worker consulta as cobranças pendentes a cada minuto.

## Arquitetura

| Peça | Arquivo |
|---|---|
| Cobrança (entidade, status, alvos, provedores) | `RETSYS.Domain/Entities/CobrancaPagamento.cs` |
| Conexão da ótica (tokens cifrados, Point, chave Pix) | `RETSYS.Domain/Entities/ConfiguracaoLoja.cs` |
| BR Code Pix (EMV + CRC16, padrão Banco Central) | `RETSYS.Infrastructure/Pagamentos/PixBrCode.cs` |
| Regra única de recebimento / estorno | `RETSYS.Infrastructure/Pagamentos/RegistroRecebimento.cs` |
| Cliente HTTP do Mercado Pago (OAuth, Pix, Checkout Pro, Orders/Point, assinatura do webhook) | `RETSYS.Web/Services/Pagamentos/ClienteMercadoPago.cs` |
| Orquestração (criar, consultar, baixar uma vez, cancelar, estornar) | `RETSYS.Web/Services/Pagamentos/ServicoCobrancas.cs` |
| Consulta de pendentes + renovação de token | `RETSYS.Web/Services/Pagamentos/CobrancasWorker.cs` |
| API das telas | `RETSYS.Web/Controllers/CobrancasController.cs` (`/api/cobrancas…`) |
| Webhook | `RETSYS.Web/Controllers/WebhookMercadoPagoController.cs` (`POST /api/webhooks/mercadopago`) |
| Conexão / maquininha / chave Pix | `RETSYS.Web/Controllers/ConfiguracoesController.cs` |
| Modal "Cobrar" (reutilizado em todas as telas) | `RETSYS.Web/Frontend/Shared/ModalCobranca.vue` |

Endpoints do Mercado Pago usados (conferidos na documentação oficial e no SDK .NET oficial v3.8.0, dez/2026):
`/authorization` + `POST /oauth/token` (com PKCE), `GET /users/me`,
`POST/GET /v1/orders` — **Pix** (`type: "online"`, `payment_method {id: "pix", type: "bank_transfer"}`) e **Point**
(`type: "point"`) —, `POST /v1/orders/{id}/cancel`, `POST /v1/orders/{id}/refund`,
`POST /checkout/preferences` + `GET /v1/payments/search` (link de pagamento), `GET /terminals/v1/list`,
`PATCH /terminals/v1/setup`. Pix criados antes da migração para Orders (se houver) continuam sendo consultados,
cancelados e estornados pela API de Payments.

## Segurança

- **Tokens das óticas cifrados** com ASP.NET Data Protection; as chaves ficam no banco
  (`DataProtectionKeys`), então sobrevivem a deploys. Nunca voltam ao navegador.
- **OAuth com `state` + PKCE** guardados na sessão; o retorno só é aceito pela mesma ótica que iniciou.
- **Webhook**: se `MERCADOPAGO_WEBHOOK_SECRET` estiver definido, `x-signature` inválido → 401. Mesmo com
  assinatura válida, o conteúdo nunca é usado como verdade: o RETSYS consulta o pagamento na API com o token
  da ótica e só aceita se a `external_reference` (`RETSYS-{id}`) for de uma cobrança daquela ótica.
- **Baixa única**: a cobrança é "reservada" no banco (`BaixaAplicada` false→true atômico) antes do lançamento;
  webhook, consulta automática e tela não lançam duas vezes.
- **Isolamento**: `cobrancas_pagamento` tem filtro global e passa pelo `GuardiaoIsolamento`.
- Estorno só pela gestão (`Politicas.Gestao`).

## Pontos em aberto (validar no primeiro uso real)

- O campo exato do **NSU** no Mercado Pago não é documentado com esse nome. O RETSYS guarda: no Pix, o
  **E2E id** (`payment_method.e2e_id`); na maquininha, o `reference_id` do pagamento da order; no link,
  `transaction_details.acquirer_reference`.
- A referência da API de Orders cita `shipment.address` como obrigatório para Pix, mas os exemplos oficiais
  criam Pix sem ele. O RETSYS não envia; se a API recusar no primeiro uso real, acrescentar.
- O link de pagamento (Checkout Pro) ainda localiza o pagamento pela busca de payments; se o Mercado Pago
  migrar o Checkout Pro para Orders, ajustar `BuscarPagamentoPorReferenciaAsync`.
- Se a aplicação não puder atender Point e online ao mesmo tempo, crie uma segunda aplicação para Point
  (o código suporta um único Client ID hoje — ajustar se for o caso).
