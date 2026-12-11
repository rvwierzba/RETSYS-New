# WhatsApp: mensagens manuais e automáticas

O RETSYS envia mensagens aos clientes de dois jeitos:

| Modo | Como funciona | Precisa de integração? |
|---|---|---|
| **Manual** (padrão) | Botões na OS/kanban/CRM abrem o WhatsApp Web com o texto pronto (`api.whatsapp.com/send`). A atendente clica em enviar e marca como enviada. | Não |
| **Automático** | Eventos e uma rotina diária colocam mensagens numa **fila**; o `WhatsAppWorker` envia sozinho pelo provedor configurado. | Sim (Evolution API, Z-API ou Webhook) |

Os dois usam **os mesmos textos** (configurados pelo gestor em *Parâmetros da Ótica → Integração WhatsApp*).

## Quem configura

Somente **gestão** (Admin da loja, Dono, Sistema) — `/configuracoes` é protegido por `Politicas.Gestao`.
A configuração é **por ótica** (`configuracoes_loja`): cada loja tem provedor, número, gatilhos e textos próprios.

## Gatilhos automáticos

| Gatilho | Quando dispara | Deduplicação |
|---|---|---|
| OS registrada | Ao salvar uma OS nova (não retroativa) | 1 por OS |
| Óculos pronto | Quando o status da OS **muda** para `PRONTA` (kanban, laboratório, botão, edição) | 1 por OS |
| Aniversário | Rotina diária: clientes com aniversário hoje | 1 por cliente/ano |
| Recall anual | Rotina diária: última receita/exame entre 365 e 395 dias atrás | 1 por cliente/receita |
| Pós-venda | Rotina diária: OS entregue entre 7 e 14 dias atrás | 1 por OS |
| Parcela a vencer | Rotina diária: parcela em aberto vencendo nos próximos *N* dias | 1 por parcela/vencimento |

- OS criada/pronta são enfileiradas **dentro do `SaveChanges`** (`RETSYS.Infrastructure/Data/GatilhosWhatsapp.cs`),
  na mesma transação — nenhum caminho do sistema "esquece" de avisar.
- A rotina diária roda uma vez por dia por ótica, a partir da hora configurada (fuso America/Sao_Paulo).
- Envios só acontecem entre **08:00 e 20:59**; fora disso a mensagem espera a abertura.
- Falhas temporárias são repetidas até **5 vezes** com espera crescente (4, 8, 16, 32 min). Erros definitivos
  (configuração inválida, telefone inválido, HTTP 4xx) viram `FALHA` na hora.
- Ao enviar "OS registrada"/"Óculos pronto", a OS é marcada como notificada (o botão manual mostra ✓).
- Desligar um gatilho cancela as mensagens pendentes daquele tipo.

## Provedores suportados

### Evolution API (recomendado para começar — self-hosted, gratuito)
Pareia um número de WhatsApp por QR Code. Requisição feita pelo RETSYS:
```
POST {URL}/message/sendText/{instância}
apikey: {API key}
{ "number": "5511999998888", "text": "..." }
```
Campos: **URL** (ex.: `https://evo.suaotica.com.br`), **nome da instância**, **API key**.
> A Evolution **não** está no `docker-compose.yml` de produção: suba-a à parte (outro servidor ou outro compose)
> e aponte a URL. Mantenha-a atrás de HTTPS.

### Z-API (SaaS brasileiro, pago)
```
POST https://api.z-api.io/instances/{ID}/token/{TOKEN}/send-text
Client-Token: {token de segurança da conta, opcional}
{ "phone": "5511999998888", "message": "..." }
```
Campos: **ID da instância**, **token da instância**, **Client-Token** (se ativado na conta).

### Webhook genérico (n8n, Make, gateway próprio)
```
POST {URL}
Authorization: Bearer {token}   (opcional)
{ "tipo": "OS_PRONTA", "otica": "...", "telefone": "5511...", "mensagem": "...", "mensagemId": "..." }
```
Qualquer resposta 2xx é considerada enviada.

> **Por que não a API oficial da Meta (Cloud API)?** Ela só permite mensagens iniciadas pela empresa com
> *templates* aprovados previamente pela Meta, o que não combina com textos editáveis pela loja. Pode ser
> plugada via **Webhook** (ex.: n8n → Cloud API com templates).

## Passo a passo para ligar

1. Suba/contrate o provedor e conecte o número da loja.
2. *Parâmetros da Ótica* → escolha o provedor e preencha URL/instância/token → **Salvar**.
   (Se faltar algo, o sistema avisa o que está pendente.)
3. Em *WhatsApp — Teste e Fila de Envio*, envie uma **mensagem de teste** para o seu celular.
4. Marque os gatilhos desejados, ajuste a hora da rotina e os textos → **Salvar**.
5. Acompanhe a fila (enviadas, pendentes, falhas) na mesma tela; falhas podem ser **reenviadas**.

## Textos e variáveis

| Variável | Conteúdo |
|---|---|
| `{cliente}` / `{cliente_completo}` | Primeiro nome / nome completo |
| `{otica}` | Nome da loja (Configurações) |
| `{numero_os}` `{resumo_pedido}` `{previsao_entrega}` | Dados da OS (o resumo indica "meio par") |
| `{status_pagamento}` `{saldo_devedor}` | Situação financeira da OS |
| `{data_exame}` `{medico}` | Última receita (recall) |
| `{numero_parcela}` `{valor_parcela}` `{vencimento}` | Parcela do carnê |

Textos padrão: `RETSYS.Web/Services/WhatsApp/ServicoMensagensWhatsApp.cs`.

## Código

| Arquivo | Papel |
|---|---|
| `Domain/Entities/MensagemWhatsapp.cs` | Fila (`mensagens_whatsapp`), tipos, status e provedores |
| `Domain/Entities/ConfiguracaoLoja.cs` | Provedor, credenciais, gatilhos, textos |
| `Infrastructure/Data/GatilhosWhatsapp.cs` | Enfileira OS criada/pronta no `SaveChanges` |
| `Web/Services/WhatsApp/ServicoMensagensWhatsApp.cs` | Telefone, templates e renderização |
| `Web/Services/WhatsApp/ServicoEnvioWhatsApp.cs` | Chamada HTTP por provedor |
| `Web/Services/WhatsApp/WhatsAppWorker.cs` | `BackgroundService`: rotina diária + envio da fila |
| `Web/Controllers/ConfiguracoesController.cs` | Tela, teste, reenviar/cancelar |

## Segurança

- Tokens são guardados na tabela `configuracoes_loja` e **nunca voltam inteiros ao navegador** (aparecem
  mascarados). Quem tem acesso ao banco consegue lê-los — trate backups como confidenciais.
- O worker roda em modo sistema, mas todas as consultas filtram `OticaId` explicitamente e as mensagens
  ficam isoladas por ótica pelos filtros globais.
- Telefones são normalizados para `55 + DDD + número`; números inválidos não são enviados.
