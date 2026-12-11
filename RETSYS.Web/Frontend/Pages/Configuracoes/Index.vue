<template>
  <!-- Injeta a moldura unificada com o Header e o Timer automáticos -->
  <AuthenticatedLayout>
    <div class="p-4 md:p-8 space-y-6 max-w-5xl mx-auto">
      
      <!-- Cabeçalho de Título -->
      <div>
        <h1 class="text-2xl font-black text-slate-950">Configurações do Sistema</h1>
        <p class="text-sm text-slate-500">Gerencie os dados institucionais, integração WhatsApp de atendimento e chaves de pagamento.</p>
      </div>

      <div class="space-y-6">
        
        <!-- Formulário de Parâmetros Básicos, PIX e WhatsApp -->
        <form @submit.prevent="salvarConfiguracoes" class="space-y-6">
          
          <!-- Identificação da Empresa -->
          <div class="bg-white p-6 rounded-2xl border border-slate-200 shadow-sm space-y-4">
            <h3 class="text-sm font-bold uppercase tracking-wider text-slate-400">Identificação da Empresa</h3>
            
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <label class="block text-[11px] font-bold uppercase text-slate-400 tracking-wider mb-1.5">Razão Social / Nome Fantasia *</label>
                <input v-model="form.NomeLoja" type="text" class="w-full rounded-xl border-slate-200 text-sm focus:border-teal-500 focus:ring-teal-500" required />
              </div>
              <div>
                <label class="block text-[11px] font-bold uppercase text-slate-400 tracking-wider mb-1.5">CNPJ Estabelecimento *</label>
                <input v-model="form.Cnpj" type="text" placeholder="00.000.000/0001-00" class="w-full rounded-xl border-slate-200 text-sm focus:border-teal-500 focus:ring-teal-500 font-mono" required />
              </div>
            </div>
          </div>

          <!-- INTEGRAÇÃO WHATSAPP & MENSAGENS AUTOMÁTICAS -->
          <div class="bg-white p-6 rounded-2xl border border-emerald-200 shadow-sm space-y-6">
            <div class="flex items-center justify-between border-b border-slate-100 pb-4">
              <div class="flex items-center gap-3">
                <span class="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-600 flex items-center justify-center text-xl font-bold">
                  💬
                </span>
                <div>
                  <h3 class="text-base font-bold text-slate-900">Integração WhatsApp & Mensagens aos Clientes</h3>
                  <p class="text-xs text-slate-500">Configure o canal de contato da loja e personalize as mensagens automáticas de cadastro e retirada da OS.</p>
                </div>
              </div>
              <span :class="form.WhatsappNumero ? 'bg-emerald-50 text-emerald-700 border-emerald-200' : 'bg-slate-100 text-slate-500 border-slate-200'" class="px-2.5 py-1 rounded-lg text-[10px] font-black border uppercase font-mono">
                {{ form.WhatsappNumero ? '📱 WhatsApp Ativo' : 'Não Configurado' }}
              </span>
            </div>

            <!-- Número Oficial do WhatsApp da Ótica -->
            <div>
              <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">
                Número de WhatsApp Oficial da Loja / Balcão (DDD + Número)
              </label>
              <input 
                v-model="form.WhatsappNumero" 
                type="text" 
                placeholder="(11) 99999-9999" 
                class="w-full max-w-md rounded-xl border-slate-200 text-sm focus:border-emerald-500 focus:ring-emerald-500 font-mono" 
              />
              <p class="text-[11px] text-slate-400 mt-1">Este número será associado como o remetente oficial da ótica para contatos e atendimentos.</p>
            </div>

            <!-- ENVIO AUTOMÁTICO: provedor -->
            <div class="rounded-xl border border-slate-200 p-4 space-y-4">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <p class="text-xs font-black uppercase tracking-wider text-slate-800">🤖 Envio automático</p>
                <span v-if="form.Whatsapp.Provedor === 'MANUAL'" class="px-2 py-0.5 rounded text-[10px] font-bold border bg-slate-100 text-slate-500 uppercase">Somente manual (botões)</span>
                <span v-else-if="pendencias.length" class="px-2 py-0.5 rounded text-[10px] font-bold border bg-amber-50 text-amber-700 border-amber-200 uppercase">Configuração incompleta</span>
                <span v-else class="px-2 py-0.5 rounded text-[10px] font-bold border bg-emerald-50 text-emerald-700 border-emerald-200 uppercase">Automação ativa</span>
              </div>

              <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">Provedor de envio</label>
                  <select v-model="form.Whatsapp.Provedor" class="w-full rounded-xl border-slate-200 text-sm">
                    <option value="MANUAL">Manual — sem integração (abre o WhatsApp Web)</option>
                    <option value="EVOLUTION">Evolution API (self-hosted, QR Code)</option>
                    <option value="ZAPI">Z-API</option>
                    <option value="WEBHOOK">Webhook (n8n / Make / gateway próprio)</option>
                  </select>
                </div>
                <div v-if="form.Whatsapp.Provedor !== 'MANUAL'">
                  <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">
                    {{ form.Whatsapp.Provedor === 'ZAPI' ? 'URL da API (opcional — padrão https://api.z-api.io)' : 'URL da API / Webhook' }}
                  </label>
                  <input v-model="form.Whatsapp.ApiUrl" type="url" placeholder="https://..." class="w-full rounded-xl border-slate-200 text-sm font-mono" />
                </div>
                <div v-if="form.Whatsapp.Provedor === 'EVOLUTION' || form.Whatsapp.Provedor === 'ZAPI'">
                  <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">{{ form.Whatsapp.Provedor === 'ZAPI' ? 'ID da instância' : 'Nome da instância' }}</label>
                  <input v-model="form.Whatsapp.Instancia" type="text" class="w-full rounded-xl border-slate-200 text-sm font-mono" />
                </div>
                <div v-if="form.Whatsapp.Provedor !== 'MANUAL'">
                  <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">
                    {{ form.Whatsapp.Provedor === 'EVOLUTION' ? 'API key' : (form.Whatsapp.Provedor === 'ZAPI' ? 'Token da instância' : 'Bearer token (opcional)') }}
                  </label>
                  <input v-model="form.Whatsapp.ApiToken" type="password" autocomplete="new-password" placeholder="Cole o token" class="w-full rounded-xl border-slate-200 text-sm font-mono" />
                  <p class="text-[10px] text-slate-400 mt-1">Por segurança o token salvo aparece mascarado. Deixe como está para manter; apague para remover.</p>
                </div>
                <div v-if="form.Whatsapp.Provedor === 'ZAPI'">
                  <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">Client-Token da conta (opcional)</label>
                  <input v-model="form.Whatsapp.ClientToken" type="password" autocomplete="new-password" class="w-full rounded-xl border-slate-200 text-sm font-mono" />
                </div>
              </div>

              <ul v-if="form.Whatsapp.Provedor !== 'MANUAL' && pendencias.length" class="text-[11px] text-amber-700 bg-amber-50 border border-amber-200 rounded-lg p-3 list-disc list-inside">
                <li v-for="p in pendencias" :key="p">{{ p }}</li>
              </ul>

              <!-- Gatilhos -->
              <div v-if="form.Whatsapp.Provedor !== 'MANUAL'" class="space-y-3">
                <p class="text-[11px] font-bold uppercase text-slate-600 tracking-wider">Quando enviar automaticamente</p>
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-2 text-xs">
                  <label v-for="g in gatilhos" :key="g.campo" class="flex items-start gap-2 p-2.5 rounded-lg border border-slate-200 hover:bg-slate-50 cursor-pointer">
                    <input type="checkbox" v-model="form.Whatsapp[g.campo]" class="mt-0.5 rounded border-slate-300 text-emerald-600 focus:ring-emerald-500" />
                    <span><b class="text-slate-800">{{ g.titulo }}</b><span class="block text-slate-500">{{ g.descricao }}</span></span>
                  </label>
                </div>
                <div class="grid grid-cols-2 gap-4 max-w-md">
                  <div>
                    <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">Hora da rotina diária</label>
                    <select v-model.number="form.Whatsapp.HoraRotinaDiaria" class="w-full rounded-xl border-slate-200 text-sm">
                      <option v-for="h in 13" :key="h" :value="h + 7">{{ String(h + 7).padStart(2, '0') }}:00</option>
                    </select>
                  </div>
                  <div>
                    <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">Avisar parcela (dias antes)</label>
                    <input v-model.number="form.Whatsapp.DiasAntesVencimento" type="number" min="0" max="15" class="w-full rounded-xl border-slate-200 text-sm" />
                  </div>
                </div>
                <p class="text-[10px] text-slate-400">Mensagens só saem entre 08:00 e 20:59 (horário de Brasília). Eventos fora desse horário aguardam a abertura. Cada cliente recebe cada aviso uma única vez.</p>
              </div>
            </div>

            <!-- Tags disponíveis para templates -->
            <div class="bg-slate-50 border border-slate-200 rounded-xl p-4">
              <p class="text-[11px] font-bold uppercase text-slate-600 tracking-wider mb-2">🏷️ Variáveis Dinâmicas Disponíveis nos Textos:</p>
              <div class="flex flex-wrap gap-2 text-xs font-mono">
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-teal-700 font-bold">{cliente}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-teal-700 font-bold">{numero_os}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-teal-700 font-bold">{otica}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-teal-700 font-bold">{resumo_pedido}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-teal-700 font-bold">{previsao_entrega}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-emerald-700 font-bold">{status_pagamento}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-emerald-700 font-bold">{saldo_devedor}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-indigo-700 font-bold">{data_exame}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-indigo-700 font-bold">{numero_parcela}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-indigo-700 font-bold">{valor_parcela}</span>
                <span class="bg-white border border-slate-200 px-2 py-1 rounded text-indigo-700 font-bold">{vencimento}</span>
              </div>
            </div>

            <!-- Template 1: Mensagem de Boas-Vindas / Cadastro da OS -->
            <div class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-xs font-bold text-slate-800 uppercase tracking-wider">
                  📝 Mensagem 1: Confirmação de Cadastro da OS (Boas-vindas e Resumo)
                </label>
                <button 
                  type="button" 
                  @click="restaurarTemplateCadastro" 
                  class="text-[11px] text-teal-600 hover:text-teal-800 font-bold transition flex items-center gap-1"
                >
                  🔄 Restaurar Padrão
                </button>
              </div>
              <textarea 
                v-model="form.WhatsappMsgCadastroTemplate" 
                rows="6" 
                class="w-full rounded-xl border-slate-200 text-xs focus:border-emerald-500 focus:ring-emerald-500 font-mono leading-relaxed"
                placeholder="Digite o texto da mensagem de confirmação de cadastro..."
              ></textarea>
            </div>

            <!-- Template 2: Mensagem de OS Pronta para Retirada -->
            <div class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-xs font-bold text-slate-800 uppercase tracking-wider">
                  👓 Mensagem 2: Notificação de Óculos Pronto para Retirada (+ Status Financeiro)
                </label>
                <button 
                  type="button" 
                  @click="restaurarTemplatePronto" 
                  class="text-[11px] text-teal-600 hover:text-teal-800 font-bold transition flex items-center gap-1"
                >
                  🔄 Restaurar Padrão
                </button>
              </div>
              <textarea 
                v-model="form.WhatsappMsgProntoTemplate" 
                rows="6" 
                class="w-full rounded-xl border-slate-200 text-xs focus:border-emerald-500 focus:ring-emerald-500 font-mono leading-relaxed"
                placeholder="Digite o texto da mensagem de óculos pronto..."
              ></textarea>
            </div>

            <!-- Templates da rotina diária -->
            <div v-for="t in templatesExtras" :key="t.campo" class="space-y-2">
              <div class="flex items-center justify-between">
                <label class="block text-xs font-bold text-slate-800 uppercase tracking-wider">{{ t.titulo }}</label>
                <button type="button" @click="form.Whatsapp[t.campo] = t.padrao" class="text-[11px] text-teal-600 hover:text-teal-800 font-bold transition">🔄 Restaurar Padrão</button>
              </div>
              <textarea v-model="form.Whatsapp[t.campo]" rows="4" class="w-full rounded-xl border-slate-200 text-xs focus:border-emerald-500 focus:ring-emerald-500 font-mono leading-relaxed"></textarea>
            </div>
          </div>

          <!-- Meio par (tabela de lentes) -->
          <div class="bg-white p-6 rounded-2xl border border-slate-200 shadow-sm space-y-3">
            <h3 class="text-sm font-bold uppercase tracking-wider text-slate-400">Tabela de Lentes — Meio Par</h3>
            <div class="flex items-end gap-3 max-w-md">
              <div class="flex-1">
                <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">% do valor do par cobrado por 1 lente</label>
                <input v-model.number="form.PercentualMeioPar" type="number" min="1" max="100" step="0.5" class="w-full rounded-xl border-slate-200 text-sm font-mono" />
              </div>
            </div>
            <p class="text-[11px] text-slate-400">Também pode ser ajustado na tela Tabela de Lentes, inclusive por linha de preço.</p>
          </div>

          <!-- Integração Gateway PIX -->
          <div class="bg-white p-6 rounded-2xl border border-slate-200 shadow-sm space-y-4">
            <div class="flex items-center justify-between">
              <h3 class="text-sm font-bold uppercase tracking-wider text-slate-400">Gateway de Pagamentos (PIX API)</h3>
              <span :class="form.PixApiKey ? 'bg-emerald-50 text-emerald-700 border-emerald-100' : 'bg-slate-100 text-slate-500 border-slate-200'" class="px-2 py-0.5 rounded text-[10px] font-bold border font-sans uppercase">
                {{ form.PixApiKey ? 'Conectado' : 'Modo Manual' }}
              </span>
            </div>

            <div class="space-y-2">
              <label class="block text-[11px] font-bold uppercase text-slate-400 tracking-wider">Chave de Autorização OpenPix (App Token)</label>
              <input 
                v-model="form.PixApiKey" 
                type="password" 
                placeholder="Cole aqui o seu token de produção (ex: live_...) ou de sandbox (ex: tests_...)" 
                class="w-full rounded-xl border-slate-200 text-sm focus:border-teal-500 focus:ring-teal-500 font-mono placeholder:text-slate-300" 
              />
              <p class="text-[11px] text-slate-400 leading-relaxed">
                Deixe este campo em branco para operar o terminal de checkout em modo manual tradicional (Dinheiro/Maquininha física). Ao inserir um token válido, a geração de QR Code dinâmico será ativada automaticamente no caixa.
              </p>
            </div>
          </div>

          <!-- Botão de Gravação do Formulário Principal -->
          <div class="flex justify-end">
            <button 
              type="submit" 
              :disabled="form.processing"
              class="bg-slate-950 hover:bg-slate-800 disabled:bg-slate-200 disabled:text-slate-400 text-white font-bold py-3 px-8 rounded-xl text-xs transition shadow-sm uppercase tracking-wider min-w-[180px]"
            >
              <span v-if="form.processing">Salvando...</span>
              <span v-else>Salvar Parâmetros</span>
            </button>
          </div>
        </form>

        <!-- Teste e fila de mensagens -->
        <div class="bg-white p-6 rounded-2xl border border-slate-200 shadow-sm space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-3">
            <h3 class="text-sm font-bold uppercase tracking-wider text-slate-400">WhatsApp — Teste e Fila de Envio</h3>
            <div class="flex flex-wrap gap-2 text-[10px] font-mono font-bold">
              <span v-for="r in resumoFila" :key="r.status" :class="classeStatus(r.status)" class="px-2 py-0.5 rounded border">{{ r.status }}: {{ r.total }}</span>
              <span class="text-slate-400 font-normal">(últimos 30 dias)</span>
            </div>
          </div>

          <form @submit.prevent="testarEnvio" class="flex flex-wrap items-end gap-2">
            <div>
              <label class="block text-[11px] font-bold uppercase text-slate-500 tracking-wider mb-1.5">Enviar mensagem de teste para</label>
              <input v-model="telefoneTeste" type="tel" placeholder="(11) 99999-9999" class="rounded-xl border-slate-200 text-sm font-mono" required />
            </div>
            <button type="submit" :disabled="testando || form.Whatsapp.Provedor === 'MANUAL'" class="bg-emerald-600 hover:bg-emerald-700 disabled:bg-slate-200 disabled:text-slate-400 text-white font-bold py-2.5 px-5 rounded-xl text-xs uppercase tracking-wider">
              {{ testando ? 'Enviando...' : 'Testar envio' }}
            </button>
            <span v-if="form.Whatsapp.Provedor === 'MANUAL'" class="text-[11px] text-slate-400">Escolha e salve um provedor para testar.</span>
          </form>

          <div v-if="fila.length === 0" class="text-center py-8 border-2 border-dashed border-slate-100 rounded-xl text-slate-400 text-xs">Nenhuma mensagem automática registrada ainda.</div>
          <div v-else class="overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead>
                <tr class="border-b border-slate-100 text-slate-400 font-bold uppercase tracking-wider">
                  <th class="pb-2">Quando</th><th class="pb-2">Tipo</th><th class="pb-2">Cliente / OS</th><th class="pb-2">Status</th><th class="pb-2">Detalhe</th><th class="pb-2"></th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="m in fila" :key="m.id" class="border-b border-slate-50 align-top">
                  <td class="py-2 font-mono text-slate-500 whitespace-nowrap">{{ formatarData(m.enviadoEm || m.criadoEm) }}</td>
                  <td class="py-2 font-mono font-bold text-slate-700">{{ nomeTipo(m.tipo) }}</td>
                  <td class="py-2">{{ m.cliente || m.telefone || '—' }}<span v-if="m.numeroOs" class="block text-[10px] text-slate-400">OS #{{ m.numeroOs }}</span></td>
                  <td class="py-2"><span :class="classeStatus(m.status)" class="px-2 py-0.5 rounded border text-[10px] font-bold font-mono">{{ m.status }}</span>
                    <span v-if="m.tentativas" class="block text-[10px] text-slate-400">{{ m.tentativas }} tentativa(s)</span></td>
                  <td class="py-2 text-[11px] text-slate-500 max-w-xs break-words">{{ m.erro || (m.status === 'PENDENTE' ? 'Próxima tentativa: ' + formatarData(m.proximaTentativaEm) : '') }}</td>
                  <td class="py-2 whitespace-nowrap text-right">
                    <button v-if="m.status === 'FALHA' || m.status === 'CANCELADA'" @click="acaoFila('reenviar', m.id)" class="text-teal-700 hover:underline font-bold text-[10px]">Reenviar</button>
                    <button v-if="m.status === 'PENDENTE'" @click="acaoFila('cancelar', m.id)" class="text-red-600 hover:underline font-bold text-[10px]">Cancelar</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Bloco de Sonorização Ambiente -->
        <div class="bg-white p-6 rounded-2xl border border-slate-200 shadow-sm space-y-4">
          <div class="flex items-center justify-between">
            <h3 class="text-sm font-bold uppercase tracking-wider text-slate-400">Sonorização Ambiente (Spotify Loja)</h3>
            <span :class="$page.props.auth?.spotifyTokenAtivo ? 'bg-emerald-50 text-emerald-700 border-emerald-100' : 'bg-slate-100 text-slate-500 border-slate-200'" class="px-2 py-0.5 rounded text-[10px] font-bold border uppercase">
              {{ $page.props.auth?.spotifyTokenAtivo ? 'Sincronizado' : 'Desconectado' }}
            </span>
          </div>
          <p class="text-[11px] text-slate-400 leading-relaxed">
            Vincule a conta corporativa Premium da óptica para liberar o controle integrado de faixas musicais diretamente no player flutuante de todas as estações de atendimento.
          </p>
          <div class="pt-2">
            <a 
              href="/api/spotify/login" 
              class="inline-flex items-center justify-center bg-teal-600 hover:bg-teal-700 text-white font-bold py-2.5 px-6 rounded-xl text-xs uppercase tracking-wider transition shadow-sm active:scale-95"
            >
              {{ $page.props.auth?.spotifyTokenAtivo ? '🔄 Reautenticar Conta Spotify' : '🎵 Sincronizar com Spotify Premium' }}
            </a>
          </div>
        </div>

      </div>
    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { useForm, router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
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
  { campo: 'MsgAniversario', titulo: '🎂 Mensagem 3: Aniversário', padrao: padroes.aniversario ?? '' },
  { campo: 'MsgRecall', titulo: '🩺 Mensagem 4: Recall anual (novo exame)', padrao: padroes.recall ?? '' },
  { campo: 'MsgPosVenda', titulo: '😊 Mensagem 5: Pós-venda / adaptação', padrao: padroes.posVenda ?? '' },
  { campo: 'MsgParcela', titulo: '💳 Mensagem 6: Parcela do carnê a vencer', padrao: padroes.parcela ?? '' }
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
  ENVIADA: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  PENDENTE: 'bg-sky-50 text-sky-700 border-sky-200',
  FALHA: 'bg-red-50 text-red-700 border-red-200',
  CANCELADA: 'bg-slate-100 text-slate-500 border-slate-200'
}[s] || 'bg-slate-100 text-slate-500 border-slate-200')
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
</script>