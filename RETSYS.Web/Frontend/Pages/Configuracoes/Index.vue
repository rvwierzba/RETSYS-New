<template>
  <!-- Injeta a moldura unificada com o Header e o Timer automáticos -->
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-5xl mx-auto">
      
      <!-- Cabeçalho de Título -->
      <div>
        <h1 class="text-xl font-semibold text-slate-900">Configurações</h1>
        <p class="text-sm text-slate-600">Dados da loja, WhatsApp, meio par, PIX e Spotify.</p>
      </div>

      <div class="space-y-5">
        
        <!-- Formulário de Parâmetros Básicos, PIX e WhatsApp -->
        <form @submit.prevent="salvarConfiguracoes" class="space-y-5">
          
          <!-- Identificação da Empresa -->
          <div class="bg-white p-5 rounded-md border border-slate-200 space-y-4">
            <h3 class="text-base font-semibold text-slate-900">Dados da loja</h3>
            
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Nome da loja *</label>
                <input v-model="form.NomeLoja" type="text" class="w-full rounded border-slate-300 text-sm" required />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CNPJ *</label>
                <input v-model="form.Cnpj" type="text" placeholder="00.000.000/0001-00" class="w-full rounded border-slate-300 text-sm tabular-nums" required />
              </div>
            </div>
          </div>

          <!-- INTEGRAÇÃO WHATSAPP & MENSAGENS AUTOMÁTICAS -->
          <div class="bg-white p-5 rounded-md border border-slate-200 space-y-5">
            <div class="flex items-center justify-between border-b border-slate-200 pb-4">
              <div class="flex items-center gap-3">
                <div>
                  <h3 class="text-base font-semibold text-slate-900">WhatsApp e mensagens aos clientes</h3>
                  <p class="text-xs text-slate-600">Número da loja e textos das mensagens enviadas ao cliente.</p>
                </div>
              </div>
              <span :class="form.WhatsappNumero ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'" class="px-1.5 py-0.5 rounded text-xs font-medium">
                {{ form.WhatsappNumero ? 'Configurado' : 'Não configurado' }}
              </span>
            </div>

            <!-- Número Oficial do WhatsApp da Ótica -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">
                WhatsApp da loja (DDD + número)
              </label>
              <input 
                v-model="form.WhatsappNumero" 
                type="text" 
                placeholder="(11) 99999-9999" 
                class="w-full max-w-md rounded border-slate-300 text-sm tabular-nums" 
              />
              <p class="text-xs text-slate-600 mt-1">Número usado como remetente nos contatos com o cliente.</p>
            </div>

            <!-- ENVIO AUTOMÁTICO: provedor -->
            <div class="border-t border-slate-200 pt-4 space-y-4">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <p class="text-sm font-semibold text-slate-900">Envio automático</p>
                <span v-if="form.Whatsapp.Provedor === 'MANUAL'" class="px-1.5 py-0.5 rounded text-xs font-medium bg-slate-100 text-slate-700">Somente manual</span>
                <span v-else-if="pendencias.length" class="px-1.5 py-0.5 rounded text-xs font-medium bg-amber-50 text-amber-800">Configuração incompleta</span>
                <span v-else class="px-1.5 py-0.5 rounded text-xs font-medium bg-emerald-50 text-emerald-800">Envio automático ativo</span>
              </div>

              <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Provedor de envio</label>
                  <select v-model="form.Whatsapp.Provedor" class="w-full rounded border-slate-300 text-sm">
                    <option value="MANUAL">Manual — sem integração (abre o WhatsApp Web)</option>
                    <option value="EVOLUTION">Evolution API (self-hosted, QR Code)</option>
                    <option value="ZAPI">Z-API</option>
                    <option value="WEBHOOK">Webhook (n8n / Make / gateway próprio)</option>
                  </select>
                </div>
                <div v-if="form.Whatsapp.Provedor !== 'MANUAL'">
                  <label class="block text-xs font-medium text-slate-600 mb-1">
                    {{ form.Whatsapp.Provedor === 'ZAPI' ? 'URL da API (opcional — padrão https://api.z-api.io)' : 'URL da API / Webhook' }}
                  </label>
                  <input v-model="form.Whatsapp.ApiUrl" type="url" placeholder="https://..." class="w-full rounded border-slate-300 text-sm tabular-nums" />
                </div>
                <div v-if="form.Whatsapp.Provedor === 'EVOLUTION' || form.Whatsapp.Provedor === 'ZAPI'">
                  <label class="block text-xs font-medium text-slate-600 mb-1">{{ form.Whatsapp.Provedor === 'ZAPI' ? 'ID da instância' : 'Nome da instância' }}</label>
                  <input v-model="form.Whatsapp.Instancia" type="text" class="w-full rounded border-slate-300 text-sm tabular-nums" />
                </div>
                <div v-if="form.Whatsapp.Provedor !== 'MANUAL'">
                  <label class="block text-xs font-medium text-slate-600 mb-1">
                    {{ form.Whatsapp.Provedor === 'EVOLUTION' ? 'API key' : (form.Whatsapp.Provedor === 'ZAPI' ? 'Token da instância' : 'Bearer token (opcional)') }}
                  </label>
                  <input v-model="form.Whatsapp.ApiToken" type="password" autocomplete="new-password" placeholder="Cole o token" class="w-full rounded border-slate-300 text-sm tabular-nums" />
                  <p class="text-xs text-slate-600 mt-1">Por segurança o token salvo aparece mascarado. Deixe como está para manter; apague para remover.</p>
                </div>
                <div v-if="form.Whatsapp.Provedor === 'ZAPI'">
                  <label class="block text-xs font-medium text-slate-600 mb-1">Client-Token da conta (opcional)</label>
                  <input v-model="form.Whatsapp.ClientToken" type="password" autocomplete="new-password" class="w-full rounded border-slate-300 text-sm tabular-nums" />
                </div>
              </div>

              <ul v-if="form.Whatsapp.Provedor !== 'MANUAL' && pendencias.length" class="text-xs text-amber-800 bg-amber-50 border border-amber-200 rounded p-3 list-disc list-inside">
                <li v-for="p in pendencias" :key="p">{{ p }}</li>
              </ul>

              <!-- Gatilhos -->
              <div v-if="form.Whatsapp.Provedor !== 'MANUAL'" class="space-y-3">
                <p class="text-xs font-medium text-slate-600">Quando enviar automaticamente</p>
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-x-4 gap-y-2 text-sm">
                  <label v-for="g in gatilhos" :key="g.campo" class="flex items-start gap-2 py-1 cursor-pointer">
                    <input type="checkbox" v-model="form.Whatsapp[g.campo]" class="mt-0.5 rounded border-slate-300 text-marca-700" />
                    <span><span class="font-medium text-slate-900">{{ g.titulo }}</span><span class="block text-xs text-slate-600">{{ g.descricao }}</span></span>
                  </label>
                </div>
                <div class="grid grid-cols-2 gap-4 max-w-md">
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Hora da rotina diária</label>
                    <select v-model.number="form.Whatsapp.HoraRotinaDiaria" class="w-full rounded border-slate-300 text-sm">
                      <option v-for="h in 13" :key="h" :value="h + 7">{{ String(h + 7).padStart(2, '0') }}:00</option>
                    </select>
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Avisar parcela (dias antes)</label>
                    <input v-model.number="form.Whatsapp.DiasAntesVencimento" type="number" min="0" max="15" class="w-full rounded border-slate-300 text-sm" />
                  </div>
                </div>
                <p class="text-xs text-slate-600">Mensagens só saem entre 08:00 e 20:59 (horário de Brasília). Eventos fora desse horário aguardam a abertura. Cada cliente recebe cada aviso uma única vez.</p>
              </div>
            </div>

            <!-- Tags disponíveis para templates -->
            <div class="border-t border-slate-200 pt-4">
              <p class="text-xs font-medium text-slate-600 mb-2">Variáveis que podem ser usadas nos textos</p>
              <div class="flex flex-wrap gap-2 text-xs tabular-nums">
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{cliente}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{numero_os}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{otica}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{resumo_pedido}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{previsao_entrega}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{status_pagamento}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{saldo_devedor}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{data_exame}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{numero_parcela}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{valor_parcela}</span>
                <span class="bg-slate-100 px-1.5 py-0.5 rounded text-slate-800">{vencimento}</span>
              </div>
            </div>

            <!-- Template 1: Mensagem de Boas-Vindas / Cadastro da OS -->
            <div class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-sm font-medium text-slate-900">
                  Mensagem 1: OS registrada (confirmação e resumo)
                </label>
                <button 
                  type="button" 
                  @click="restaurarTemplateCadastro" 
                  class="text-sm text-marca-700 hover:underline"
                >
                  Restaurar padrão
                </button>
              </div>
              <textarea 
                v-model="form.WhatsappMsgCadastroTemplate" 
                rows="6" 
                class="w-full rounded border-slate-300 text-sm leading-relaxed"
                placeholder="Digite o texto da mensagem de confirmação de cadastro..."
              ></textarea>
            </div>

            <!-- Template 2: Mensagem de OS Pronta para Retirada -->
            <div class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-sm font-medium text-slate-900">
                  Mensagem 2: Óculos pronto para retirada (com situação do pagamento)
                </label>
                <button 
                  type="button" 
                  @click="restaurarTemplatePronto" 
                  class="text-sm text-marca-700 hover:underline"
                >
                  Restaurar padrão
                </button>
              </div>
              <textarea 
                v-model="form.WhatsappMsgProntoTemplate" 
                rows="6" 
                class="w-full rounded border-slate-300 text-sm leading-relaxed"
                placeholder="Digite o texto da mensagem de óculos pronto..."
              ></textarea>
            </div>

            <!-- Templates da rotina diária -->
            <div v-for="t in templatesExtras" :key="t.campo" class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-sm font-medium text-slate-900">{{ t.titulo }}</label>
                <button type="button" @click="form.Whatsapp[t.campo] = t.padrao" class="text-sm text-marca-700 hover:underline">Restaurar padrão</button>
              </div>
              <textarea v-model="form.Whatsapp[t.campo]" rows="4" class="w-full rounded border-slate-300 text-sm leading-relaxed"></textarea>
            </div>
          </div>

          <!-- Meio par (tabela de lentes) -->
          <div class="bg-white p-5 rounded-md border border-slate-200 space-y-3">
            <h3 class="text-base font-semibold text-slate-900">Tabela de lentes: meio par</h3>
            <div class="flex items-end gap-3 max-w-md">
              <div class="flex-1">
                <label class="block text-xs font-medium text-slate-600 mb-1">% do valor do par cobrado por 1 lente</label>
                <input v-model.number="form.PercentualMeioPar" type="number" min="1" max="100" step="0.5" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>
            <p class="text-xs text-slate-600">Também pode ser ajustado na tela Tabela de lentes, inclusive por linha de preço.</p>
          </div>

          <!-- Botão de Gravação do Formulário Principal -->
          <div class="flex justify-end">
            <button 
              type="submit" 
              :disabled="form.processing"
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="form.processing">Salvando...</span>
              <span v-else>Salvar configurações</span>
            </button>
          </div>
        </form>

        <!-- PAGAMENTOS: Mercado Pago (conta da própria ótica) e Pix pela chave da loja — ver docs/pagamentos.md -->
        <section id="pagamentos" class="bg-white p-5 rounded-md border border-slate-200 space-y-5">
          <div class="flex flex-wrap items-start justify-between gap-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900">Pagamentos</h3>
              <p class="text-sm text-slate-600 max-w-2xl">
                Receba por Pix na tela, link de pagamento e maquininha com baixa automática. O dinheiro vai direto para a conta da
                ótica — o RETSYS não cobra taxa. Usa outra maquininha (Stone, Cielo, Rede…)? Continue registrando o pagamento normalmente.
              </p>
            </div>
            <span :class="pag.conectado ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'" class="px-1.5 py-0.5 rounded text-xs font-medium">
              {{ pag.conectado ? 'Mercado Pago conectado' : 'Sem integração' }}
            </span>
          </div>

          <!-- Conta Mercado Pago -->
          <div class="border border-slate-200 rounded p-4 space-y-3">
            <p class="text-sm font-semibold text-slate-900">Conta Mercado Pago da ótica</p>

            <template v-if="pag.conectado">
              <dl class="grid sm:grid-cols-3 gap-3 text-sm">
                <div><dt class="text-xs text-slate-500">Conta</dt><dd class="text-slate-900">{{ pag.contaNome || '—' }}</dd></div>
                <div><dt class="text-xs text-slate-500">Conexão</dt><dd class="text-slate-900">{{ pag.modoConexao === 'OAUTH' ? 'Autorizada pelo Mercado Pago' : 'Access token' }}</dd></div>
                <div v-if="pag.tokenExpiraEm"><dt class="text-xs text-slate-500">Renovação automática até</dt><dd class="text-slate-900 tabular-nums">{{ dataBr(pag.tokenExpiraEm) }}</dd></div>
              </dl>
              <p v-if="pag.modoTeste" class="text-xs text-amber-800 bg-amber-50 border border-amber-200 rounded px-3 py-2">Credenciais de teste: as cobranças não movimentam dinheiro real.</p>
              <button type="button" class="text-sm text-red-700 hover:underline" @click="desconectarMp">Desconectar conta</button>
            </template>

            <template v-else>
              <div class="flex flex-wrap items-center gap-3">
                <a v-if="pag.oauthDisponivel" href="/configuracoes/mercadopago/conectar" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded">
                  Conectar com Mercado Pago
                </a>
                <a href="https://www.mercadopago.com.br/" target="_blank" rel="noopener" class="text-sm text-marca-700 hover:underline">
                  Ainda não tem conta? Crie grátis no Mercado Pago
                </a>
              </div>
              <p class="text-xs text-slate-600">
                Você entra na sua conta Mercado Pago, autoriza o RETSYS a criar cobranças e volta para cá. O cadastro e a análise
                da conta (CNPJ, documentos) são feitos pelo próprio Mercado Pago.
              </p>
              <details class="text-sm" :open="!pag.oauthDisponivel">
                <summary class="cursor-pointer text-slate-700">Conectar colando o access token</summary>
                <form class="mt-3 space-y-2" @submit.prevent="salvarTokenMp">
                  <label class="block text-xs font-medium text-slate-600">Access Token de produção da conta da ótica</label>
                  <input v-model="tokenManual" type="password" autocomplete="off" placeholder="APP_USR-..." class="w-full rounded text-sm" />
                  <p class="text-xs text-slate-500">Mercado Pago Developers → Suas integrações → aplicação → Credenciais de produção → Access Token.</p>
                  <button type="submit" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded">Validar e conectar</button>
                </form>
              </details>
            </template>
          </div>

          <!-- Maquininha Point -->
          <div v-if="pag.conectado" class="border border-slate-200 rounded p-4 space-y-3">
            <div class="flex items-center justify-between gap-3">
              <p class="text-sm font-semibold text-slate-900">Maquininha Point no balcão</p>
              <span v-if="pag.terminalId" class="px-1.5 py-0.5 rounded text-xs font-medium bg-emerald-50 text-emerald-800">Vinculada</span>
            </div>
            <p v-if="pag.terminalId" class="text-sm text-slate-700">{{ pag.terminalNome }} <span class="text-xs text-slate-500 tabular-nums">({{ pag.terminalId }})</span></p>
            <p class="text-xs text-slate-600">O valor da OS ou da venda vai direto para a maquininha, sem digitar. Funciona com Point Smart e Point Pro ligadas à conta acima.</p>
            <div class="flex flex-wrap gap-2 items-end">
              <button type="button" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded" :disabled="buscandoTerminais" @click="buscarTerminais">
                {{ buscandoTerminais ? 'Buscando…' : 'Buscar maquininhas da conta' }}
              </button>
              <button v-if="pag.terminalId" type="button" class="text-sm text-red-700 hover:underline" @click="vincularTerminal(null)">Desvincular</button>
            </div>
            <p v-if="erroTerminais" class="text-sm text-red-700">{{ erroTerminais }}</p>
            <ul v-if="terminais.length" class="divide-y divide-slate-100 border border-slate-200 rounded">
              <li v-for="t in terminais" :key="t.id" class="flex items-center justify-between px-3 py-2 text-sm">
                <span class="tabular-nums">{{ t.id }} <span class="text-xs text-slate-500">· modo {{ t.modo || '—' }}</span></span>
                <button type="button" class="text-marca-700 hover:underline" @click="vincularTerminal(t.id)">Usar esta</button>
              </li>
            </ul>
            <p v-else-if="terminaisBuscados" class="text-sm text-slate-600">Nenhuma maquininha encontrada nesta conta.</p>
          </div>

          <!-- Pix pela chave + parcelamento -->
          <form class="border border-slate-200 rounded p-4 space-y-3" @submit.prevent="salvarPagamentos">
            <p class="text-sm font-semibold text-slate-900">Pix pela chave da loja e parcelamento</p>
            <p class="text-xs text-slate-600">
              Sem Mercado Pago, o RETSYS gera o QR Code Pix com a chave da loja (gratuito, o dinheiro cai direto na conta).
              Nesse modo o atendente confirma o recebimento conferindo o extrato. Com o Mercado Pago conectado a confirmação é automática.
            </p>
            <div class="grid sm:grid-cols-3 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Chave Pix</label>
                <input v-model="formPag.pixChave" type="text" placeholder="CNPJ, e-mail, +55... ou aleatória" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Nome do recebedor</label>
                <input v-model="formPag.pixNomeRecebedor" type="text" maxlength="60" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Cidade</label>
                <input v-model="formPag.pixCidade" type="text" maxlength="40" class="w-full rounded text-sm" />
              </div>
            </div>
            <div class="max-w-xs">
              <label class="block text-xs font-medium text-slate-600 mb-1">Parcelamento máximo no link de pagamento</label>
              <select v-model.number="formPag.parcelasMaximas" class="w-full rounded text-sm">
                <option v-for="n in 12" :key="n" :value="n">{{ n === 1 ? 'À vista' : `Até ${n}x` }}</option>
              </select>
            </div>
            <button type="submit" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded">Salvar pagamentos</button>
          </form>

          <details v-if="ehSistema" class="text-xs text-slate-600">
            <summary class="cursor-pointer">Dados técnicos da integração (suporte)</summary>
            <dl class="mt-2 space-y-1 tabular-nums">
              <div>URL de notificações (webhook): <code>{{ pag.webhookUrl }}</code></div>
              <div>URL de retorno do OAuth: <code>{{ pag.redirectUri || 'não configurada (MERCADOPAGO_REDIRECT_URI)' }}</code></div>
            </dl>
          </details>
        </section>

        <!-- Teste e fila de mensagens -->
        <div class="bg-white p-5 rounded-md border border-slate-200 space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-3">
            <h3 class="text-base font-semibold text-slate-900">WhatsApp: teste e fila de envio</h3>
            <div class="flex flex-wrap items-center gap-2 text-xs tabular-nums font-medium">
              <span v-for="r in resumoFila" :key="r.status" :class="classeStatus(r.status)" class="px-1.5 py-0.5 rounded">{{ rotuloStatus(r.status) }}: {{ r.total }}</span>
              <span class="text-slate-600 font-normal">(últimos 30 dias)</span>
            </div>
          </div>

          <form @submit.prevent="testarEnvio" class="flex flex-wrap items-end gap-2">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Enviar mensagem de teste para</label>
              <input v-model="telefoneTeste" type="tel" placeholder="(11) 99999-9999" class="rounded border-slate-300 text-sm tabular-nums" required />
            </div>
            <button type="submit" :disabled="testando || form.Whatsapp.Provedor === 'MANUAL'" class="bg-white border border-slate-300 hover:bg-slate-50 disabled:opacity-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
              {{ testando ? 'Enviando...' : 'Testar envio' }}
            </button>
            <span v-if="form.Whatsapp.Provedor === 'MANUAL'" class="text-xs text-slate-600 self-center">Escolha e salve um provedor para testar.</span>
          </form>

          <div v-if="fila.length === 0" class="text-center py-8 text-slate-600 text-sm">Nenhuma mensagem automática registrada.</div>
          <div v-else class="overflow-x-auto">
            <table class="w-full text-left text-sm">
              <thead>
                <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                  <th class="py-2 px-3">Quando</th><th class="py-2 px-3">Tipo</th><th class="py-2 px-3">Cliente / OS</th><th class="py-2 px-3">Status</th><th class="py-2 px-3">Detalhe</th><th class="py-2 px-3"></th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="m in fila" :key="m.id" class="align-top">
                  <td class="py-2 px-3 tabular-nums text-slate-600 whitespace-nowrap">{{ formatarData(m.enviadoEm || m.criadoEm) }}</td>
                  <td class="py-2 px-3 text-slate-900">{{ nomeTipo(m.tipo) }}</td>
                  <td class="py-2 px-3">{{ m.cliente || m.telefone || '—' }}<span v-if="m.numeroOs" class="block text-xs text-slate-600 tabular-nums">OS #{{ m.numeroOs }}</span></td>
                  <td class="py-2 px-3"><span :class="classeStatus(m.status)" class="px-1.5 py-0.5 rounded text-xs font-medium">{{ rotuloStatus(m.status) }}</span>
                    <span v-if="m.tentativas" class="block text-xs text-slate-600">{{ m.tentativas }} tentativa(s)</span></td>
                  <td class="py-2 px-3 text-xs text-slate-600 max-w-xs break-words">{{ m.erro || (m.status === 'PENDENTE' ? 'Próxima tentativa: ' + formatarData(m.proximaTentativaEm) : '') }}</td>
                  <td class="py-2 px-3 whitespace-nowrap text-right">
                    <button v-if="m.status === 'FALHA' || m.status === 'CANCELADA'" @click="acaoFila('reenviar', m.id)" class="text-marca-700 hover:underline text-sm">Reenviar</button>
                    <button v-if="m.status === 'PENDENTE'" @click="acaoFila('cancelar', m.id)" class="text-red-700 hover:underline text-sm">Cancelar</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Bloco de Sonorização Ambiente -->
        <div class="bg-white p-5 rounded-md border border-slate-200 space-y-3">
          <div class="flex items-center justify-between">
            <h3 class="text-base font-semibold text-slate-900">Música ambiente (Spotify)</h3>
            <span :class="$page.props.auth?.spotifyTokenAtivo ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'" class="px-1.5 py-0.5 rounded text-xs font-medium">
              {{ $page.props.auth?.spotifyTokenAtivo ? 'Conectado' : 'Desconectado' }}
            </span>
          </div>
          <p class="text-sm text-slate-600">
            Conecte a conta Spotify Premium da loja para controlar as músicas pelo player do sistema.
          </p>
          <div>
            <a 
              href="/api/spotify/login" 
              class="inline-flex items-center justify-center bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              {{ $page.props.auth?.spotifyTokenAtivo ? 'Reconectar Spotify' : 'Conectar Spotify' }}
            </a>
          </div>
        </div>

      </div>
    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { rotuloStatus } from '../../utils/status.js'
import { ref, computed } from 'vue'
import { useForm, router, usePage } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  pagamentos: { type: Object, default: () => ({}) },
  Pagamentos: { type: Object, default: null },
  nomeLoja: String,
  NomeLoja: String,
  cnpj: String,
  Cnpj: String,
  pixApiKey: String,
  PixApiKey: String,
  whatsappNumero: String,
  WhatsappNumero: String,
  whatsappMsgCadastroTemplate: String,
  WhatsappMsgCadastroTemplate: String,
  whatsappMsgProntoTemplate: String,
  WhatsappMsgProntoTemplate: String,
  templatePadraoCadastro: String,
  TemplatePadraoCadastro: String,
  templatePadraoPronto: String,
  TemplatePadraoPronto: String,
  whatsapp: { type: Object, default: () => ({}) },
  Whatsapp: { type: Object, default: null },
  percentualMeioPar: { type: Number, default: null },
  PercentualMeioPar: { type: Number, default: null }
})

const wa = props.Whatsapp ?? props.whatsapp ?? {}
const padroes = wa.padroes ?? {}
const pendencias = computed(() => wa.pendencias ?? [])
const resumoFila = computed(() => wa.resumoFila ?? [])
const fila = computed(() => wa.fila ?? [])

const gatilhos = [
  { campo: 'AutoOsCriada', titulo: 'OS registrada', descricao: 'Confirmação com resumo e previsão de entrega, logo após a emissão.' },
  { campo: 'AutoOsPronta', titulo: 'Óculos pronto', descricao: 'Quando a OS muda para PRONTA (kanban, laboratório ou botão).' },
  { campo: 'AutoAniversario', titulo: 'Aniversário', descricao: 'Parabéns no dia, na hora da rotina diária.' },
  { campo: 'AutoRecall', titulo: 'Recall anual', descricao: 'Lembrete de novo exame ~1 ano após a última receita.' },
  { campo: 'AutoPosVenda', titulo: 'Pós-venda', descricao: '7 a 14 dias após a entrega: checagem de adaptação.' },
  { campo: 'AutoParcelaVencendo', titulo: 'Parcela a vencer', descricao: 'Lembrete do carnê antes do vencimento.' }
]

const templatesExtras = [
  { campo: 'MsgAniversario', titulo: 'Mensagem 3: Aniversário', padrao: padroes.aniversario ?? '' },
  { campo: 'MsgRecall', titulo: 'Mensagem 4: Recall anual (novo exame)', padrao: padroes.recall ?? '' },
  { campo: 'MsgPosVenda', titulo: 'Mensagem 5: Pós-venda / adaptação', padrao: padroes.posVenda ?? '' },
  { campo: 'MsgParcela', titulo: 'Mensagem 6: Parcela do carnê a vencer', padrao: padroes.parcela ?? '' }
]

const padraoCadastro = props.TemplatePadraoCadastro ?? props.templatePadraoCadastro ?? ''
const padraoPronto = props.TemplatePadraoPronto ?? props.templatePadraoPronto ?? ''

const form = useForm({
  NomeLoja: props.NomeLoja ?? props.nomeLoja ?? '',
  Cnpj: props.Cnpj ?? props.cnpj ?? '',
  PixApiKey: props.PixApiKey ?? props.pixApiKey ?? '',
  WhatsappNumero: props.WhatsappNumero ?? props.whatsappNumero ?? '',
  WhatsappMsgCadastroTemplate: props.WhatsappMsgCadastroTemplate ?? props.whatsappMsgCadastroTemplate ?? padraoCadastro,
  WhatsappMsgProntoTemplate: props.WhatsappMsgProntoTemplate ?? props.whatsappMsgProntoTemplate ?? padraoPronto,
  PercentualMeioPar: props.PercentualMeioPar ?? props.percentualMeioPar ?? 50,
  Whatsapp: {
    Provedor: wa.provedor || 'MANUAL',
    ApiUrl: wa.apiUrl || '',
    ApiToken: wa.apiToken || '',
    Instancia: wa.instancia || '',
    ClientToken: wa.clientToken || '',
    AutoOsCriada: !!wa.autoOsCriada,
    AutoOsPronta: !!wa.autoOsPronta,
    AutoAniversario: !!wa.autoAniversario,
    AutoRecall: !!wa.autoRecall,
    AutoPosVenda: !!wa.autoPosVenda,
    AutoParcelaVencendo: !!wa.autoParcelaVencendo,
    HoraRotinaDiaria: wa.horaRotinaDiaria ?? 9,
    DiasAntesVencimento: wa.diasAntesVencimento ?? 2,
    MsgAniversario: wa.msgAniversario || '',
    MsgRecall: wa.msgRecall || '',
    MsgPosVenda: wa.msgPosVenda || '',
    MsgParcela: wa.msgParcela || ''
  }
})

const telefoneTeste = ref('')
const testando = ref(false)
const testarEnvio = () => {
  testando.value = true
  router.post('/configuracoes/whatsapp/testar', { telefone: telefoneTeste.value }, {
    preserveScroll: true,
    onFinish: () => { testando.value = false }
  })
}
const acaoFila = (acao, id) => router.post(`/configuracoes/whatsapp/${acao}/${id}`, {}, { preserveScroll: true })

const nomesTipo = { OS_CRIADA: 'OS registrada', OS_PRONTA: 'Óculos pronto', ANIVERSARIO: 'Aniversário', RECALL: 'Recall', POS_VENDA: 'Pós-venda', PARCELA_VENCENDO: 'Parcela', TESTE: 'Teste' }
const nomeTipo = (t) => nomesTipo[t] || t
const classeStatus = (s) => ({
  ENVIADA: 'bg-emerald-50 text-emerald-800',
  PENDENTE: 'bg-sky-50 text-sky-800',
  FALHA: 'bg-red-50 text-red-800',
  CANCELADA: 'bg-slate-100 text-slate-700'
}[s] || 'bg-slate-100 text-slate-700')
const formatarData = (d) => d ? new Date(d).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' }) : '—'

const restaurarTemplateCadastro = () => {
  if (confirm('Deseja restaurar o modelo padrão da mensagem de cadastro?')) {
    form.WhatsappMsgCadastroTemplate = padraoCadastro
  }
}

const restaurarTemplatePronto = () => {
  if (confirm('Deseja restaurar o modelo padrão da mensagem de OS pronta?')) {
    form.WhatsappMsgProntoTemplate = padraoPronto
  }
}

const salvarConfiguracoes = () => {
  form.post('/configuracoes', {
    preserveScroll: true,
    preserveState: false
  })
}

// ===== Pagamentos (Mercado Pago / Pix pela chave) =====
const pag = computed(() => props.Pagamentos ?? props.pagamentos ?? {})
const ehSistema = computed(() => !!usePage().props.auth?.ehSistema)
const tokenManual = ref('')
const terminais = ref([])
const terminaisBuscados = ref(false)
const buscandoTerminais = ref(false)
const erroTerminais = ref('')
const formPag = ref({
  pixChave: pag.value.pixChave || '',
  pixNomeRecebedor: pag.value.pixNomeRecebedor || '',
  pixCidade: pag.value.pixCidade || '',
  parcelasMaximas: pag.value.parcelasMaximas || 12,
})
const dataBr = (d) => d ? new Date(d).toLocaleDateString('pt-BR') : '—'
const opcoesRecarga = { preserveScroll: true, preserveState: false }
const salvarTokenMp = () => router.post('/configuracoes/mercadopago/token', { accessToken: tokenManual.value }, opcoesRecarga)
const desconectarMp = () => { if (confirm('Desconectar a conta Mercado Pago? As cobranças voltam a ser manuais.')) router.post('/configuracoes/mercadopago/desconectar', {}, opcoesRecarga) }
const salvarPagamentos = () => router.post('/configuracoes/pagamentos', formPag.value, opcoesRecarga)
const vincularTerminal = (id) => router.post('/configuracoes/mercadopago/terminal', { terminalId: id, nome: id ? 'Maquininha do balcão' : null }, opcoesRecarga)
async function buscarTerminais() {
  erroTerminais.value = ''
  buscandoTerminais.value = true
  try {
    const r = await fetch('/api/configuracoes/mercadopago/terminais', { headers: { Accept: 'application/json' }, credentials: 'same-origin' })
    const dados = await r.json().catch(() => ({}))
    if (!r.ok) throw new Error(dados.mensagem || 'Não foi possível consultar as maquininhas.')
    terminais.value = dados
    terminaisBuscados.value = true
  } catch (e) { erroTerminais.value = e.message }
  finally { buscandoTerminais.value = false }
}
</script>