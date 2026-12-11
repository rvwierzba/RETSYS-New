<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho e filtros -->
      <div class="flex flex-col lg:flex-row lg:items-end lg:justify-between gap-3 no-print">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">
            <span>Fechamento de caixa</span>
          </h1>
          <p class="text-sm text-slate-600">Resumo do período e conferência dos recebimentos do balcão.</p>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <!-- Filtro por loja (quando houver mais de uma) -->
          <div v-if="listaLojas.length > 1" class="flex items-center">
            <select
              v-model="filtros.lojaId"
              @change="filtrarLoja"
              class="rounded border-slate-300 text-sm py-1.5 px-3 text-slate-700"
            >
              <option value="">Todas as lojas</option>
              <option v-for="l in listaLojas" :key="l.id || l.id" :value="l.id || l.id">
                {{ l.nome || l.nome }}
              </option>
            </select>
          </div>

          <!-- Atalhos de período -->
          <div class="inline-flex rounded border border-slate-300 overflow-hidden divide-x divide-slate-300 text-sm">
            <button
              @click="filtrarAtalho('hoje')"
              :class="filtros.tipoPeriodo === 'hoje' ? 'bg-marca-50 text-marca-800 font-medium' : 'bg-white text-slate-700 hover:bg-slate-50'"
              class="px-3 py-1.5 transition-colors"
            >
              Hoje
            </button>
            <button
              @click="filtrarAtalho('semana')"
              :class="filtros.tipoPeriodo === 'semana' ? 'bg-marca-50 text-marca-800 font-medium' : 'bg-white text-slate-700 hover:bg-slate-50'"
              class="px-3 py-1.5 transition-colors"
            >
              Esta semana
            </button>
            <button
              @click="filtrarAtalho('mes')"
              :class="filtros.tipoPeriodo === 'mes' ? 'bg-marca-50 text-marca-800 font-medium' : 'bg-white text-slate-700 hover:bg-slate-50'"
              class="px-3 py-1.5 transition-colors"
            >
              Este mês
            </button>
          </div>

          <!-- Período personalizado -->
          <div class="flex items-center gap-1.5">
            <input v-model="filtros.dataInicio" type="date" class="rounded border-slate-300 text-sm tabular-nums py-1.5" />
            <span class="text-sm text-slate-600">até</span>
            <input v-model="filtros.dataFim" type="date" class="rounded border-slate-300 text-sm tabular-nums py-1.5" />
            <button @click="filtrarCustomizado" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors">
              Filtrar
            </button>
          </div>

          <!-- Impressão -->
          <button @click="imprimirRelatorio" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-1.5 rounded transition-colors">
            Imprimir fechamento
          </button>
        </div>
      </div>

      <!-- Resumo do período -->
      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-px bg-slate-200 border border-slate-200 rounded-md overflow-hidden no-print">
        <div class="bg-white p-4 space-y-1">
          <span class="text-xs text-slate-600">Total vendido (líquido)</span>
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ formatarMoeda(totais.totalVendidoLiquido) }}</p>
          <p class="text-xs text-slate-500 tabular-nums">{{ totais.qtdOS }} ordens de serviço emitidas</p>
        </div>

        <div class="bg-white p-4 space-y-1">
          <span class="text-xs text-slate-600">Recebido no caixa</span>
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ formatarMoeda(totais.totalRecebidoCaixa) }}</p>
          <p class="text-xs text-slate-500 tabular-nums">Entradas: {{ formatarMoeda(totais.totalEntradasRecebidas) }} · Retiradas: {{ formatarMoeda(totais.totalRetiradasRecebidas) }}</p>
        </div>

        <div class="bg-white p-4 space-y-1">
          <span class="text-xs text-slate-600">Saldo a receber</span>
          <p class="text-2xl font-semibold text-amber-700 tabular-nums">{{ formatarMoeda(totais.totalAReceberRestante) }}</p>
          <p class="text-xs text-slate-500">A ser quitado na retirada dos óculos</p>
        </div>

        <div class="bg-white p-4 space-y-1">
          <span class="text-xs text-slate-600">Ticket médio</span>
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ formatarMoeda(totais.ticketMedio) }}</p>
          <p class="text-xs text-slate-500 tabular-nums">Descontos concedidos: {{ formatarMoeda(totais.totalDescontosReais) }}</p>
        </div>
      </div>

      <!-- Conferência do caixa -->
      <div class="bg-white border border-slate-200 p-4 rounded-md flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-sm no-print">
        <div class="flex items-center gap-3">
          <div>
            <p class="font-medium text-slate-900">Conferência do caixa</p>
            <p class="text-xs text-slate-600">Cada lançamento conferido contra o extrato bancário ou a gaveta</p>
          </div>
        </div>
        <div class="flex items-center gap-6 text-right">
          <div>
            <span class="text-xs text-slate-600 block">Conferido</span>
            <b class="font-semibold text-emerald-700 tabular-nums">{{ formatarMoeda(totais.totalConferido) }}</b>
          </div>
          <div>
            <span class="text-xs text-slate-600 block">Aguardando conferência</span>
            <b class="font-semibold text-amber-700 tabular-nums">{{ formatarMoeda(totais.totalPendenteConferencia) }}</b>
          </div>
        </div>
      </div>

      <!-- Detalhamentos -->
      <div class="grid grid-cols-1 md:grid-cols-3 gap-5 no-print">

        <!-- Por forma de pagamento -->
        <div class="bg-white rounded-md border border-slate-200">
          <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">Por forma de pagamento</h2>
          <div class="divide-y divide-slate-100">
            <div v-for="forma in resumoFormas" :key="forma.forma" class="flex items-center justify-between text-sm px-4 py-2">
              <div>
                <b class="font-medium text-slate-800">{{ forma.forma }}</b>
                <span class="text-xs text-slate-600 block tabular-nums">{{ forma.qtdVendas }} operação(ões)</span>
              </div>
              <b class="tabular-nums font-semibold text-slate-900">{{ formatarMoeda(forma.total) }}</b>
            </div>
          </div>
        </div>

        <!-- Por tipo de venda -->
        <div class="bg-white rounded-md border border-slate-200">
          <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">Por tipo de venda</h2>
          <div class="divide-y divide-slate-100">
            <div v-for="tipo in resumoTipos" :key="tipo.tipo" class="flex items-center justify-between text-sm px-4 py-2">
              <div>
                <b class="font-medium text-slate-800">{{ tipo.tipo }}</b>
                <span class="text-xs text-slate-600 block tabular-nums">{{ tipo.qtd }} OS</span>
              </div>
              <b class="tabular-nums font-semibold text-slate-900">{{ formatarMoeda(tipo.total) }}</b>
            </div>
          </div>
        </div>

        <!-- Por vendedora -->
        <div class="bg-white rounded-md border border-slate-200">
          <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">Por vendedora</h2>
          <div class="divide-y divide-slate-100">
            <div v-for="vendedor in resumoVendedoresList" :key="vendedor.vendedorNome" class="px-4 py-2 text-sm space-y-0.5">
              <div class="flex justify-between items-center">
                <b class="font-medium text-slate-900">{{ vendedor.vendedorNome }}</b>
                <span class="text-xs text-slate-600 tabular-nums">{{ vendedor.qtdOS }} OS</span>
              </div>
              <div class="flex justify-between text-xs tabular-nums text-slate-600">
                <span>Vendido: <b class="font-medium text-slate-800">{{ formatarMoeda(vendedor.totalVendido) }}</b></span>
                <span>Comissão: <b class="font-medium text-slate-800">{{ formatarMoeda(vendedor.comissaoGerada) }}</b></span>
              </div>
            </div>
          </div>
        </div>

      </div>

      <!-- Vendas do período para conferência -->
      <div class="bg-white rounded-md border border-slate-200 no-print">
        <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">
          Vendas do período
        </h2>

        <div v-if="vendasList.length === 0" class="text-center py-8 text-slate-500 text-sm">
          Nenhuma ordem de serviço registrada no período selecionado.
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">OS / data</th>
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Vendedora</th>
                <th class="py-2 px-3 font-medium text-right">Bruto</th>
                <th class="py-2 px-3 font-medium text-right">Desconto</th>
                <th class="py-2 px-3 font-medium text-right">Líquido</th>
                <th class="py-2 px-3 font-medium text-center">Forma de pag.</th>
                <th class="py-2 px-3 font-medium text-center">Conferência</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-for="item in vendasList" :key="item.id" class="hover:bg-slate-50">
                <td class="py-2 px-3 tabular-nums">
                  <b class="font-medium text-slate-900">{{ item.numeroOS }}</b>
                  <span class="block text-xs text-slate-600">{{ formatarData(item.dataEntrada) }}</span>
                </td>
                <td class="py-2 px-3 text-slate-800">{{ item.clienteNome }}</td>
                <td class="py-2 px-3 text-slate-700">{{ item.vendedorNome }}</td>
                <td class="py-2 px-3 text-right tabular-nums text-slate-700">{{ formatarMoeda(item.valorBruto) }}</td>
                <td class="py-2 px-3 text-right tabular-nums text-slate-700">{{ formatarMoeda(item.descontoReais) }}</td>
                <td class="py-2 px-3 text-right tabular-nums font-medium text-slate-900">{{ formatarMoeda(item.valorLiquido) }}</td>
                <td class="py-2 px-3 text-center text-slate-700">{{ item.formaPagamento }}</td>
                <td class="py-2 px-3 text-center">
                  <button
                    @click="alternarConferencia(item.id)"
                    :class="item.pagamentoConferido ? 'bg-emerald-50 text-emerald-800 border-emerald-200' : 'bg-white text-slate-700 hover:bg-slate-50 border-slate-300'"
                    class="px-2 py-0.5 rounded text-xs font-medium border transition-colors"
                  >
                    {{ item.pagamentoConferido ? '✓ Conferido' : 'Conferir' }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Ordens de serviço canceladas -->
      <div v-if="canceladasList.length > 0" class="bg-white rounded-md border border-slate-200 no-print">
        <div class="px-4 py-3 border-b border-slate-200">
          <h2 class="text-base font-semibold text-slate-900">
            <span>OS canceladas no período</span>
          </h2>
          <p class="text-xs text-slate-600">Não entram no faturamento líquido; ficam listadas para controle da gerência.</p>
        </div>

        <div class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">OS</th>
                <th class="py-2 px-3 font-medium">Data de emissão</th>
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Vendedora</th>
                <th class="py-2 px-3 font-medium text-right">Valor cancelado</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-for="c in canceladasList" :key="c.id" class="text-slate-700">
                <td class="py-2 px-3 tabular-nums font-medium text-slate-900">{{ c.numeroOS }}</td>
                <td class="py-2 px-3 tabular-nums">{{ formatarData(c.dataEntrada) }}</td>
                <td class="py-2 px-3">{{ c.clienteNome }}</td>
                <td class="py-2 px-3">{{ c.vendedorNome }}</td>
                <td class="py-2 px-3 text-right tabular-nums text-red-700">{{ formatarMoeda(c.valorTotalLiquido) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Relatório impresso (A4) -->
      <div class="only-print p-8 space-y-6 text-slate-900 font-sans">
        <div class="border-b-2 border-slate-900 pb-4 flex justify-between items-end">
          <div>
            <h1 class="text-xl font-semibold">RETSYS</h1>
            <p class="text-sm font-medium text-slate-700">Fechamento de caixa</p>
          </div>
          <div class="text-right text-xs tabular-nums">
            <p><b>Período:</b> {{ formatarDataBR(filtros.dataInicio) }} até {{ formatarDataBR(filtros.dataFim) }}</p>
            <p><b>Emissão:</b> {{ new Date().toLocaleString('pt-BR') }}</p>
          </div>
        </div>

        <div class="grid grid-cols-4 gap-4 p-4 border border-slate-300 rounded tabular-nums text-sm">
          <div><span class="block text-xs text-slate-600">Total vendido</span><b>{{ formatarMoeda(totais.totalVendidoLiquido) }}</b></div>
          <div><span class="block text-xs text-slate-600">Total recebido</span><b>{{ formatarMoeda(totais.totalRecebidoCaixa) }}</b></div>
          <div><span class="block text-xs text-slate-600">A receber</span><b>{{ formatarMoeda(totais.totalAReceberRestante) }}</b></div>
          <div><span class="block text-xs text-slate-600">Conferido</span><b>{{ formatarMoeda(totais.totalConferido) }}</b></div>
        </div>

        <div class="space-y-2">
          <h3 class="text-sm font-semibold border-b pb-1">Vendas do período</h3>
          <table class="w-full text-left text-xs tabular-nums border-collapse">
            <thead>
              <tr class="border-b text-slate-600">
                <th class="pb-1 font-medium">OS</th>
                <th class="pb-1 font-medium">Data</th>
                <th class="pb-1 font-medium">Cliente</th>
                <th class="pb-1 font-medium">Vendedora</th>
                <th class="pb-1 font-medium text-right">Líquido</th>
                <th class="pb-1 font-medium text-center">Forma</th>
                <th class="pb-1 font-medium text-center">Conferido</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in vendasList" :key="item.id" class="border-b border-slate-200">
                <td class="py-1.5 font-medium">{{ item.numeroOS }}</td>
                <td class="py-1.5">{{ formatarData(item.dataEntrada) }}</td>
                <td class="py-1.5 truncate max-w-[150px]">{{ item.clienteNome }}</td>
                <td class="py-1.5">{{ item.vendedorNome }}</td>
                <td class="py-1.5 text-right font-medium">{{ formatarMoeda(item.valorLiquido) }}</td>
                <td class="py-1.5 text-center">{{ item.formaPagamento }}</td>
                <td class="py-1.5 text-center">{{ item.pagamentoConferido ? 'Sim' : 'Não' }}</td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="pt-16 grid grid-cols-2 gap-12 text-center text-xs">
          <div class="border-t border-slate-900 pt-2">
            Assinatura do gerente
          </div>
          <div class="border-t border-slate-900 pt-2">
            Visto da administração
          </div>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>


<script setup>
import { reactive, computed, watch } from 'vue'
import { router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  DataInicio: String, dataInicio: String,
  DataFim: String, dataFim: String,
  TipoPeriodo: String, tipoPeriodo: String,
  LojaIdSelecionada: [String, Object], lojaIdSelecionada: [String, Object],
  Lojas: Array, lojas: Array,
  Totais: Object, totais: Object,
  ResumoFormasPagamento: Array, resumoFormasPagamento: Array,
  ResumoTiposVenda: Array, resumoTiposVenda: Array,
  ResumoVendedores: Array, resumoVendedores: Array,
  ListaVendas: Array, listaVendas: Array,
  OrdensCanceladas: Array, ordensCanceladas: Array
})

const filtros = reactive({
  dataInicio: props.DataInicio ?? props.dataInicio ?? new Date().toISOString().split('T')[0],
  dataFim: props.DataFim ?? props.dataFim ?? new Date().toISOString().split('T')[0],
  tipoPeriodo: props.TipoPeriodo ?? props.tipoPeriodo ?? 'hoje',
  lojaId: props.LojaIdSelecionada ?? props.lojaIdSelecionada ?? ''
})

const listaLojas = computed(() => props.Lojas ?? props.lojas ?? [])

watch(() => [props.DataInicio, props.dataInicio, props.DataFim, props.dataFim, props.TipoPeriodo, props.tipoPeriodo, props.LojaIdSelecionada, props.lojaIdSelecionada], () => {
  filtros.dataInicio = props.DataInicio ?? props.dataInicio ?? filtros.dataInicio
  filtros.dataFim = props.DataFim ?? props.dataFim ?? filtros.dataFim
  filtros.tipoPeriodo = props.TipoPeriodo ?? props.tipoPeriodo ?? filtros.tipoPeriodo
  filtros.lojaId = props.LojaIdSelecionada ?? props.lojaIdSelecionada ?? filtros.lojaId
})

const totais = computed(() => ({
  totalVendidoLiquido: 0,
  totalRecebidoCaixa: 0,
  totalEntradasRecebidas: 0,
  totalRetiradasRecebidas: 0,
  totalAReceberRestante: 0,
  totalDescontosReais: 0,
  qtdOS: 0,
  ticketMedio: 0,
  totalConferido: 0,
  totalPendenteConferencia: 0,
  ...(props.Totais ?? props.totais ?? {})
}))

const resumoFormas = computed(() => props.ResumoFormasPagamento ?? props.resumoFormasPagamento ?? [])
const resumoTipos = computed(() => props.ResumoTiposVenda ?? props.resumoTiposVenda ?? [])
const resumoVendedoresList = computed(() => props.ResumoVendedores ?? props.resumoVendedores ?? [])
const vendasList = computed(() => props.ListaVendas ?? props.listaVendas ?? [])
const canceladasList = computed(() => props.OrdensCanceladas ?? props.ordensCanceladas ?? [])

const filtrarAtalho = (tipo) => {
  filtros.tipoPeriodo = tipo
  const params = { tipoPeriodo: tipo }
  if (filtros.lojaId) params.lojaId = filtros.lojaId
  router.get('/caixa/fechamento', params, { preserveState: true })
}

const filtrarCustomizado = () => {
  filtros.tipoPeriodo = 'custom'
  const params = { dataInicio: filtros.dataInicio, dataFim: filtros.dataFim }
  if (filtros.lojaId) params.lojaId = filtros.lojaId
  router.get('/caixa/fechamento', params, { preserveState: true })
}

const filtrarLoja = () => {
  const params = { 
    tipoPeriodo: filtros.tipoPeriodo,
    dataInicio: filtros.dataInicio,
    dataFim: filtros.dataFim
  }
  if (filtros.lojaId) params.lojaId = filtros.lojaId
  router.get('/caixa/fechamento', params, { preserveState: true })
}

const alternarConferencia = (osId) => {
  router.post(`/caixa/conferir-pagamento/${osId}`, {}, { preserveScroll: true })
}

const imprimirRelatorio = () => {
  window.print()
}

const formatarMoeda = (valor) => {
  return Number(valor || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

const formatarData = (dataRaw) => {
  if (!dataRaw) return '--/--/----'
  return new Date(dataRaw).toLocaleDateString('pt-BR')
}

const formatarDataBR = (dataRaw) => {
  if (!dataRaw) return '--/--/----'
  const partes = dataRaw.split('-')
  if (partes.length === 3) return `${partes[2]}/${partes[1]}/${partes[0]}`
  return new Date(dataRaw).toLocaleDateString('pt-BR')
}
</script>

<style>
@media print {
  .no-print {
    display: none !important;
  }
  .only-print {
    display: block !important;
  }
}
@media screen {
  .only-print {
    display: none !important;
  }
}
</style>