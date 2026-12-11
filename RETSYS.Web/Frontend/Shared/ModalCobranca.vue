<template>
  <div v-if="aberto" class="fixed inset-0 bg-slate-900/50 z-[60] flex items-center justify-center p-4 no-print" @click.self="fechar">
    <div class="bg-white rounded-md border border-slate-200 shadow-xl w-full max-w-lg max-h-[92vh] overflow-y-auto">

      <div class="flex items-start justify-between px-5 py-3 border-b border-slate-200">
        <div>
          <h3 class="text-base font-semibold text-slate-900">Cobrar</h3>
          <p class="text-sm text-slate-600">{{ descricao }}</p>
        </div>
        <button type="button" class="text-lg leading-none text-slate-500 hover:text-slate-800" title="Fechar" @click="fechar">×</button>
      </div>

      <div class="p-5 space-y-4">
        <p class="text-2xl font-semibold tabular-nums text-slate-900">R$ {{ moeda(cobranca?.valor ?? valor) }}</p>

        <div v-if="erro" class="p-3 rounded border border-red-200 bg-red-50 text-sm text-red-800">{{ erro }}</div>

        <!-- 1. Escolha da forma -->
        <template v-if="!cobranca">
          <p v-if="carregandoMeios" class="text-sm text-slate-500">Carregando formas de cobrança…</p>
          <template v-else>
            <div class="space-y-2">
              <button v-for="o in opcoes" :key="o.meio" type="button" :disabled="!o.disponivel || criando"
                class="w-full text-left border rounded px-4 py-3 transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
                :class="o.disponivel ? 'border-slate-300 hover:border-marca-600 hover:bg-marca-50' : 'border-slate-200 bg-slate-50'"
                @click="criar(o.meio)">
                <span class="block text-sm font-medium text-slate-900">{{ o.titulo }}</span>
                <span class="block text-xs text-slate-600 mt-0.5">{{ o.disponivel ? o.descricao : o.indisponivel }}</span>
              </button>
            </div>
            <p v-if="meios.modoTeste" class="text-xs text-amber-800 bg-amber-50 border border-amber-200 rounded px-3 py-2">
              Conta Mercado Pago em modo de teste: nenhuma cobrança é real.
            </p>
            <p class="text-xs text-slate-500">
              Cliente vai pagar em dinheiro ou numa maquininha não integrada? Feche e registre o pagamento normalmente.
            </p>
          </template>
          <p v-if="criando" class="text-sm text-slate-600">Gerando cobrança…</p>
        </template>

        <!-- 2. Aguardando pagamento -->
        <template v-else-if="cobranca.status === 'PENDENTE'">
          <div v-if="cobranca.meio === 'MAQUININHA'" class="border border-slate-200 rounded p-4 space-y-1">
            <p class="font-medium text-slate-900">Cobrança enviada para a maquininha</p>
            <p class="text-sm text-slate-600">Peça ao cliente para aproximar, inserir ou passar o cartão na Point. A confirmação aparece aqui sozinha.</p>
          </div>

          <div v-else class="space-y-3">
            <div class="flex justify-center">
              <img v-if="cobranca.qrCodeBase64" :src="'data:image/png;base64,' + cobranca.qrCodeBase64" alt="QR Code para pagamento" class="w-56 h-56 border border-slate-200 rounded" />
            </div>
            <p class="text-sm text-slate-600 text-center">
              {{ cobranca.meio === 'LINK' ? 'O cliente pode ler o QR Code ou abrir o link: aceita Pix e cartão.' : 'Peça ao cliente para ler o QR Code no app do banco.' }}
            </p>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">{{ cobranca.meio === 'LINK' ? 'Link de pagamento' : 'Pix copia e cola' }}</label>
              <div class="flex gap-2">
                <input :value="cobranca.meio === 'LINK' ? cobranca.linkPagamento : cobranca.pixCopiaECola" readonly class="w-full rounded text-xs" @focus="$event.target.select()" />
                <button type="button" class="shrink-0 border border-slate-300 rounded px-3 text-sm hover:bg-slate-50" @click="copiar">{{ copiado ? 'Copiado' : 'Copiar' }}</button>
              </div>
            </div>
            <button type="button" class="w-full border border-slate-300 rounded px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50" @click="enviarWhatsApp">
              Enviar para o cliente pelo WhatsApp
            </button>
          </div>

          <div v-if="cobranca.confirmacaoManual" class="border-t border-slate-200 pt-3 space-y-2">
            <p class="text-sm text-slate-600">Pix pela chave da loja: confira o crédito no extrato do banco antes de confirmar.</p>
            <button type="button" :disabled="acaoEmAndamento" class="w-full bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded disabled:opacity-50" @click="confirmarManual">
              Confirmar que o Pix foi recebido
            </button>
          </div>
          <p v-else class="text-sm text-slate-500 flex items-center gap-2">
            <span class="inline-block w-3 h-3 border-2 border-slate-300 border-t-marca-600 rounded-full animate-spin"></span>
            Aguardando pagamento… a baixa é automática.
          </p>

          <div class="flex justify-between pt-1">
            <button type="button" :disabled="acaoEmAndamento" class="text-sm text-red-700 hover:underline" @click="cancelar">Cancelar cobrança</button>
            <button type="button" class="text-sm text-slate-600 hover:underline" @click="fechar">Fechar e acompanhar depois</button>
          </div>
        </template>

        <!-- 3. Resultado -->
        <template v-else>
          <div v-if="cobranca.status === 'APROVADA'" class="border border-emerald-200 bg-emerald-50 rounded p-4 space-y-1">
            <p class="font-semibold text-emerald-900">Pagamento aprovado</p>
            <p class="text-sm text-emerald-900">{{ resumoPagamento }}</p>
            <p v-if="cobranca.codigoAutorizacao || cobranca.nsu" class="text-xs text-emerald-800 tabular-nums">
              <span v-if="cobranca.codigoAutorizacao">Autorização {{ cobranca.codigoAutorizacao }}</span>
              <span v-if="cobranca.nsu"> · NSU {{ cobranca.nsu }}</span>
            </p>
            <p class="text-sm text-emerald-900 pt-1">{{ textoBaixa }}</p>
          </div>
          <div v-else class="border border-slate-200 bg-slate-50 rounded p-4">
            <p class="font-medium text-slate-900">Cobrança {{ rotuloStatus(cobranca.status).toLowerCase() }}</p>
            <p v-if="cobranca.detalhe" class="text-sm text-slate-600">Motivo: {{ cobranca.detalhe }}</p>
          </div>
          <div class="flex justify-end gap-2">
            <button v-if="cobranca.status !== 'APROVADA'" type="button" class="border border-slate-300 rounded px-4 py-2 text-sm hover:bg-slate-50" @click="recomecar">Tentar de novo</button>
            <button type="button" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded" @click="fechar">Concluir</button>
          </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch, onUnmounted } from 'vue'
import { rotuloStatus } from '../utils/status.js'

// Modal único de cobrança eletrônica (Mercado Pago ou Pix pela chave da loja). Ver docs/pagamentos.md
const props = defineProps({
  aberto: { type: Boolean, default: false },
  alvo: { type: String, required: true },            // PARCELA | SALDO_OS | AVULSA
  ordemServicoId: { type: String, default: null },
  parcelaId: { type: String, default: null },
  valor: { type: Number, default: 0 },
  descricao: { type: String, default: '' },
})
const emit = defineEmits(['fechar', 'aprovada'])

const meios = ref({})
const carregandoMeios = ref(false)
const cobranca = ref(null)
const criando = ref(false)
const acaoEmAndamento = ref(false)
const erro = ref('')
const copiado = ref(false)
let timer = null

const opcoes = computed(() => [
  {
    meio: 'PIX', titulo: 'Pix na tela',
    descricao: meios.value.pixAutomatico ? 'QR Code com baixa automática quando o cliente pagar.' : 'QR Code pela chave Pix da loja (confirmação manual).',
    disponivel: !!meios.value.pix, indisponivel: 'Cadastre a chave Pix ou conecte o Mercado Pago em Configurações.',
  },
  {
    meio: 'LINK', titulo: 'Link de pagamento',
    descricao: 'Para mandar pelo WhatsApp: o cliente paga com Pix ou cartão parcelado.',
    disponivel: !!meios.value.link, indisponivel: 'Disponível com a conta Mercado Pago conectada.',
  },
  {
    meio: 'MAQUININHA', titulo: meios.value.terminalNome ? `Maquininha (${meios.value.terminalNome})` : 'Maquininha Point',
    descricao: 'Envia o valor direto para a maquininha do balcão, sem digitar.',
    disponivel: !!meios.value.maquininha, indisponivel: 'Vincule uma maquininha Point em Configurações.',
  },
])

const moeda = (v) => Number(v || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

const resumoPagamento = computed(() => {
  const c = cobranca.value || {}
  const tipo = { credit_card: 'Cartão de crédito', debit_card: 'Cartão de débito', bank_transfer: 'Pix', pix: 'Pix', account_money: 'Saldo Mercado Pago' }[c.tipoPagamento] || 'Pagamento'
  const parcelas = c.parcelas > 1 ? ` em ${c.parcelas}x` : ''
  const bandeira = c.bandeira && c.tipoPagamento !== 'pix' && c.tipoPagamento !== 'bank_transfer' ? ` (${c.bandeira})` : ''
  return `${tipo}${bandeira}${parcelas} — R$ ${moeda(c.valorPago ?? c.valor)}`
})

const textoBaixa = computed(() => ({
  PARCELA: 'A parcela já foi baixada no carnê.',
  SALDO_OS: 'O saldo da OS foi quitado.',
  AVULSA: 'Pode finalizar a venda.',
}[props.alvo] || ''))

async function api(url, opcoes = {}) {
  const r = await fetch(url, { headers: { 'Content-Type': 'application/json', Accept: 'application/json' }, credentials: 'same-origin', ...opcoes })
  const dados = await r.json().catch(() => ({}))
  if (!r.ok) throw new Error(dados.mensagem || 'Não foi possível concluir. Tente de novo.')
  return dados
}

async function carregarMeios() {
  carregandoMeios.value = true
  try { meios.value = await api('/api/cobrancas/meios') } catch (e) { erro.value = e.message }
  finally { carregandoMeios.value = false }
}

async function criar(meio) {
  erro.value = ''
  criando.value = true
  try {
    cobranca.value = await api('/api/cobrancas', {
      method: 'POST',
      body: JSON.stringify({ alvo: props.alvo, meio, ordemServicoId: props.ordemServicoId, parcelaId: props.parcelaId, valor: props.valor, descricao: props.descricao }),
    })
    acompanhar()
  } catch (e) { erro.value = e.message }
  finally { criando.value = false }
}

function acompanhar() {
  pararAcompanhamento()
  if (!cobranca.value || cobranca.value.status !== 'PENDENTE' || cobranca.value.confirmacaoManual) {
    if (cobranca.value?.status === 'APROVADA') emit('aprovada', cobranca.value)
    return
  }
  timer = setInterval(async () => {
    try {
      cobranca.value = await api(`/api/cobrancas/${cobranca.value.id}`)
      if (cobranca.value.status !== 'PENDENTE') {
        pararAcompanhamento()
        if (cobranca.value.status === 'APROVADA') emit('aprovada', cobranca.value)
      }
    } catch { /* tenta de novo no próximo ciclo */ }
  }, 3000)
}
function pararAcompanhamento() { if (timer) { clearInterval(timer); timer = null } }

async function acao(caminho) {
  erro.value = ''
  acaoEmAndamento.value = true
  try {
    cobranca.value = await api(`/api/cobrancas/${cobranca.value.id}/${caminho}`, { method: 'POST' })
    pararAcompanhamento()
    if (cobranca.value.status === 'APROVADA') emit('aprovada', cobranca.value)
  } catch (e) { erro.value = e.message }
  finally { acaoEmAndamento.value = false }
}
const confirmarManual = () => { if (confirm('Confirma que o valor já caiu na conta da loja?')) acao('confirmar') }
const cancelar = () => { if (confirm('Cancelar esta cobrança?')) acao('cancelar') }

async function copiar() {
  const texto = cobranca.value.meio === 'LINK' ? cobranca.value.linkPagamento : cobranca.value.pixCopiaECola
  try { await navigator.clipboard.writeText(texto); copiado.value = true; setTimeout(() => (copiado.value = false), 2000) } catch { /* sem permissão */ }
}

async function enviarWhatsApp() {
  try {
    const r = await api(`/api/cobrancas/${cobranca.value.id}/whatsapp`)
    if (r.url) window.open(r.url, '_blank')
    else { await navigator.clipboard.writeText(r.texto); erro.value = 'O cliente não tem WhatsApp cadastrado. A mensagem foi copiada para você colar.' }
  } catch (e) { erro.value = e.message }
}

function recomecar() { cobranca.value = null; erro.value = '' }
function fechar() { pararAcompanhamento(); emit('fechar', cobranca.value) }

watch(() => props.aberto, (v) => {
  if (v) { cobranca.value = null; erro.value = ''; carregarMeios() }
  else pararAcompanhamento()
}, { immediate: true })
onUnmounted(pararAcompanhamento)
</script>
