<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho e filtros -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Caixa</h1>
          <p class="text-sm text-slate-600">Vendas do período, valores recebidos e saldos a receber.</p>
        </div>

        <div class="flex flex-wrap items-end gap-3">
          <!-- Filtro de situação -->
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Situação</label>
            <select v-model="filtros.situacao" @change="filtrarCaixa" class="rounded border-slate-300 text-sm text-slate-700">
              <option value="todas">Todas</option>
              <option value="1/1">1/1 (quitada)</option>
              <option value="1/2">1/2 (entrada + saldo pendente)</option>
            </select>
          </div>
        </div>
      </div>

      <!-- Totais -->
      <div class="grid grid-cols-1 md:grid-cols-3 gap-px bg-slate-200 border border-slate-200 rounded-md overflow-hidden">

        <!-- Total vendido -->
        <div class="bg-white p-4">
          <span class="text-xs text-slate-600 block">Total vendido</span>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            R$ {{ formatarMoeda(totais.totalVendido) }}
          </p>
          <span class="text-xs text-slate-500 block mt-0.5">Soma líquida das vendas do período</span>
        </div>

        <!-- Total recebido -->
        <div class="bg-white p-4">
          <span class="text-xs text-slate-600 block">Total recebido</span>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            R$ {{ formatarMoeda(totais.totalRecebido) }}
          </p>
          <span class="text-xs text-slate-500 block mt-0.5">Entradas e saldos quitados no período (deve bater com a gaveta)</span>
        </div>

        <!-- Total a receber -->
        <div class="bg-white p-4">
          <span class="text-xs text-slate-600 block">A receber</span>
          <p class="text-2xl font-semibold text-amber-700 mt-1 tabular-nums">
            R$ {{ formatarMoeda(totais.totalAReceber) }}
          </p>
          <span class="text-xs text-slate-500 block mt-0.5">Saldos pendentes das vendas 1/2</span>
        </div>

      </div>

      <!-- Por forma de pagamento -->
      <div v-if="totais.quebraFormas && totais.quebraFormas.length > 0" class="bg-white p-4 rounded-md border border-slate-200">
        <h2 class="text-base font-semibold text-slate-900 mb-3">Recebido por forma de pagamento</h2>
        <div class="grid grid-cols-2 sm:grid-cols-5 gap-x-6 gap-y-3">
          <div v-for="item in totais.quebraFormas" :key="item.forma || item.Forma">
            <span class="text-xs text-slate-600 block">{{ formatarNomeForma(item.forma || item.Forma) }}</span>
            <p class="text-sm font-semibold text-slate-900 tabular-nums mt-0.5">R$ {{ formatarMoeda(item.totalForma ?? item.TotalForma) }}</p>
          </div>
        </div>
      </div>

      <!-- Vendas -->
      <div class="bg-white rounded-md border border-slate-200 overflow-hidden">
        <div class="flex items-center justify-between px-4 py-3 border-b border-slate-200">
          <h2 class="text-base font-semibold text-slate-900">Vendas e lançamentos</h2>
          <span class="text-xs text-slate-600 tabular-nums">{{ listaVendas.length }} registro(s)</span>
        </div>

        <div v-if="listaVendas.length === 0" class="text-center py-10 text-slate-500 text-sm">
          Nenhuma venda encontrada para os filtros selecionados.
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium text-left">Cliente / OS</th>
                <th class="py-2 px-3 font-medium text-center">Data da compra</th>
                <th class="py-2 px-3 font-medium text-left">Armação</th>
                <th class="py-2 px-3 font-medium text-right">Valor da compra</th>
                <th class="py-2 px-3 font-medium text-right">Entrada</th>
                <th class="py-2 px-3 font-medium text-right">Saldo restante</th>
                <th class="py-2 px-3 font-medium text-center">Situação</th>
                <th class="py-2 px-3 font-medium text-left">Forma de pagamento</th>
                <th class="py-2 px-3 font-medium text-right">Receber</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-for="v in listaVendas" :key="v.id || v.Id" class="hover:bg-slate-50">
                <!-- Cliente / nº OS -->
                <td class="py-2 px-3 text-left">
                  <p class="font-medium text-slate-900">{{ v.clienteNome || v.ClienteNome }}</p>
                  <p class="text-xs text-slate-600 tabular-nums">
                    OS {{ v.numeroOS || v.NumeroOS }} · <span>{{ v.lojaVenda || v.LojaVenda || 'Matriz' }}</span>
                  </p>
                </td>

                <!-- Data da compra -->
                <td class="py-2 px-3 text-center text-slate-700 tabular-nums">
                  {{ formatarData(v.dataEntrada || v.DataEntrada) }}
                </td>

                <!-- Armação -->
                <td class="py-2 px-3 text-left text-slate-700">
                  {{ v.armacaoDescricao || v.ArmacaoDescricao || '—' }}
                </td>

                <!-- Valor da compra -->
                <td class="py-2 px-3 text-right text-slate-900 tabular-nums">
                  R$ {{ formatarMoeda(v.valorTotalLiquido ?? v.ValorTotalLiquido) }}
                </td>

                <!-- Entrada -->
                <td class="py-2 px-3 text-right text-slate-900 tabular-nums">
                  R$ {{ formatarMoeda(v.valorEntrada ?? v.ValorEntrada) }}
                </td>

                <!-- Saldo restante -->
                <td class="py-2 px-3 text-right tabular-nums" :class="(v.valorRestante ?? v.ValorRestante) > 0 ? 'text-amber-700 font-medium' : 'text-slate-500'">
                  R$ {{ formatarMoeda(v.valorRestante ?? v.ValorRestante) }}
                </td>

                <!-- Situação (1/1 ou 1/2) -->
                <td class="py-2 px-3 text-center whitespace-nowrap">
                  <span
                    v-if="(v.situacao || v.Situacao) === '1/1'"
                    class="bg-emerald-50 text-emerald-800 px-1.5 py-0.5 rounded font-medium tabular-nums text-xs"
                  >
                    1/1 quitada
                  </span>
                  <span
                    v-else
                    class="px-1.5 py-0.5 rounded font-medium tabular-nums text-xs"
                    :class="(v.isAtrasada12 || v.IsAtrasada12) ? 'bg-red-50 text-red-800' : 'bg-amber-50 text-amber-800'"
                    :title="(v.isAtrasada12 || v.IsAtrasada12) ? 'Prazo de entrega vencido com saldo pendente' : 'Entrada paga, saldo a receber na retirada'"
                  >
                    1/2 {{ (v.isAtrasada12 || v.IsAtrasada12) ? 'atrasada' : 'pendente' }}
                  </span>
                </td>

                <!-- Forma de pagamento -->
                <td class="py-2 px-3 text-left text-slate-700">
                  {{ v.formaPagamentoFormatada || v.FormaPagamentoFormatada }}
                </td>

                <!-- Receber: cobrança eletrônica (Pix / link / maquininha) ou baixa manual -->
                <td class="py-2 px-3 text-right align-top">
                  <div v-if="parcelasAbertas(v).length > 0" class="space-y-1.5">
                    <div v-for="p in parcelasAbertas(v)" :key="p.id || p.Id" class="flex items-center justify-end gap-2 whitespace-nowrap">
                      <span class="text-xs text-slate-600 tabular-nums">
                        Parcela {{ p.numeroParcela ?? p.NumeroParcela }} · R$ {{ formatarMoeda(p.valor ?? p.Valor) }}
                      </span>
                      <button
                        type="button"
                        class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded"
                        @click="abrirCobrancaParcela(v, p)"
                      >
                        Cobrar parcela
                      </button>
                      <button
                        type="button"
                        class="text-sm text-marca-700 hover:underline"
                        @click="confirmarBaixaManual(p.id || p.Id)"
                      >
                        Baixa manual
                      </button>
                    </div>
                  </div>
                  <button
                    v-else-if="(v.valorRestante ?? v.ValorRestante) > 0"
                    type="button"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded whitespace-nowrap"
                    @click="abrirCobrancaSaldo(v)"
                  >
                    Cobrar saldo
                  </button>
                  <span v-else class="text-xs text-slate-400">—</span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

    </div>

    <ModalCobranca
      :aberto="cobrancaAberta"
      v-bind="cobrancaAlvo"
      @fechar="aoFecharCobranca"
      @aprovada="aoAprovarCobranca"
    />
  </AuthenticatedLayout>
</template>


<script setup>
import { ref, reactive, computed } from 'vue'
import { router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  vendas: Array, Vendas: Array,
  totais: Object, Totais: Object,
  situacaoFiltro: String, SituacaoFiltro: String,
  formaPagamentoFiltro: String, FormaPagamentoFiltro: String
})

const filtros = reactive({
  situacao: props.SituacaoFiltro ?? props.situacaoFiltro ?? 'todas',
  formaPagamento: props.FormaPagamentoFiltro ?? props.formaPagamentoFiltro ?? ''
})

const listaVendas = computed(() => props.Vendas ?? props.vendas ?? [])
const totais = computed(() => props.Totais ?? props.totais ?? { totalVendido: 0, totalRecebido: 0, totalAReceber: 0, quebraFormas: [] })

const filtrarCaixa = () => {
  router.get('/caixa', {
    situacao: filtros.situacao,
    formaPagamento: filtros.formaPagamento
  }, { preserveState: true })
}

// Cobrança eletrônica (Mercado Pago ou Pix pela chave da loja) via ModalCobranca
const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'PARCELA', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })
let cobrancaFoiAprovada = false

const parcelasAbertas = (venda) =>
  (venda.parcelas ?? venda.Parcelas ?? []).filter(p => !(p.paga ?? p.Paga))

const abrirCobrancaParcela = (venda, parcela) => {
  const osId = venda.id ?? venda.Id
  cobrancaAlvo.value = {
    alvo: 'PARCELA',
    ordemServicoId: osId ? String(osId) : null,
    parcelaId: String(parcela.id ?? parcela.Id),
    valor: Number(parcela.valor ?? parcela.Valor ?? 0),
    descricao: `Parcela ${parcela.numeroParcela ?? parcela.NumeroParcela} da OS ${venda.numeroOS ?? venda.NumeroOS}`
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

const abrirCobrancaSaldo = (venda) => {
  const osId = venda.id ?? venda.Id
  cobrancaAlvo.value = {
    alvo: 'SALDO_OS',
    ordemServicoId: osId ? String(osId) : null,
    parcelaId: null,
    valor: Number(venda.valorRestante ?? venda.ValorRestante ?? 0),
    descricao: `Saldo da OS ${venda.numeroOS ?? venda.NumeroOS}`
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

const aoAprovarCobranca = () => {
  cobrancaFoiAprovada = true
}

const aoFecharCobranca = (cobranca) => {
  cobrancaAberta.value = false
  if (cobrancaFoiAprovada || cobranca?.status === 'APROVADA') {
    cobrancaFoiAprovada = false
    router.reload({ preserveScroll: true })
  }
}

const confirmarBaixaManual = (idParcela) => {
  if (confirm('Confirmar recebimento manual via Dinheiro ou Cartão Físico?')) {
    router.post(`/caixa/baixar/${idParcela}`, {}, { preserveScroll: true })
  }
}

const formatarMoeda = (valor) => {
  if (valor === undefined || valor === null) return '0,00'
  return Number(valor).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const formatarData = (dataRaw) => {
  if (!dataRaw) return '--/--/----'
  return new Date(dataRaw).toLocaleDateString('pt-BR')
}

const formatarNomeForma = (forma) => {
  if (!forma) return 'Outro'
  switch (forma.toUpperCase()) {
    case 'CARTAO_CREDITO': return 'Cartão de crédito'
    case 'CARTAO_DEBITO': return 'Cartão de débito'
    case 'DINHEIRO': return 'Dinheiro'
    case 'PIX': return 'PIX'
    case 'BOLETO': return 'Boleto'
    default: return forma
  }
}
</script>
