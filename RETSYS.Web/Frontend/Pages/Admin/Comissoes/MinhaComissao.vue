<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">

      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">
            Minhas comissões
          </h1>
          <p class="text-sm text-slate-600">
            Vendas do mês, comissão acumulada e histórico de fechamentos.
          </p>
        </div>

        <div class="flex items-center gap-2">
          <label class="text-sm text-slate-600">Mês:</label>
          <input
            type="month"
            v-model="periodoSelecionado"
            @change="mudarPeriodoCompetencia"
            class="rounded border-slate-300 text-sm text-slate-700 tabular-nums"
          />
        </div>
      </div>

      <div class="grid grid-cols-1 md:grid-cols-3 gap-px bg-slate-200 border border-slate-200 rounded-md overflow-hidden">

        <div class="bg-white p-4 flex flex-col justify-between">
          <div>
            <span class="text-xs text-slate-600">Comissão estimada do mês</span>
            <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
              R$ {{ formatarMoeda(props.comissaoAcumulada) }}
            </p>
          </div>
          <p class="text-xs text-slate-500 mt-2">
            Calculada a partir das vendas válidas do balcão.
          </p>
        </div>

        <div class="bg-white p-4 flex flex-col justify-between">
          <div>
            <span class="text-xs text-slate-600">Mês de referência</span>
            <p class="text-2xl font-semibold text-slate-900 mt-1">
              {{ formatarPeriodoExtenso(props.periodoFiltro) }}
            </p>
          </div>
          <div class="text-xs text-slate-500 mt-2">
            Vendas estornadas ou canceladas não entram no cálculo.
          </div>
        </div>

        <div class="bg-white p-4 flex flex-col justify-between gap-3">
          <div>
            <span class="text-xs text-slate-600">Nova venda</span>
            <p class="text-sm text-slate-700 mt-1">Emitir uma nova ordem de serviço para um cliente.</p>
          </div>
          <button
            @click="irParaNovaVenda"
            class="w-full bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium py-2 px-4 rounded transition-colors"
          >
            Nova OS
          </button>
        </div>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">

        <div class="lg:col-span-2 bg-white rounded-md border border-slate-200">
          <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">Vendas do período</h2>

          <div v-if="!props.extrato || props.extrato.length === 0" class="text-center py-10 text-slate-500 text-sm">
            Nenhuma venda com comissão no mês selecionado.
          </div>

          <div class="overflow-x-auto" v-else>
            <table class="w-full text-left text-sm border-collapse">
              <thead>
                <tr class="border-b border-slate-200 text-xs text-slate-600">
                  <th class="py-2 px-3 font-medium">Data</th>
                  <th class="py-2 px-3 font-medium">OS</th>
                  <th class="py-2 px-3 font-medium text-right">Valor bruto</th>
                  <th class="py-2 px-3 font-medium text-right">Comissão</th>
                  <th class="py-2 px-3 font-medium text-center">Status</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="item in props.extrato" :key="item.id" class="hover:bg-slate-50">
                  <td class="py-2 px-3 tabular-nums text-slate-700">{{ item.dataLancamento }}</td>
                  <td class="py-2 px-3 tabular-nums font-medium text-slate-900">{{ item.numeroOS }}</td>
                  <td class="py-2 px-3 text-right tabular-nums text-slate-700">R$ {{ formatarMoeda(item.valorBrutoVenda) }}</td>
                  <td class="py-2 px-3 text-right font-medium text-slate-900 tabular-nums">R$ {{ formatarMoeda(item.comissaoGerada) }}</td>
                  <td class="py-2 px-3 text-center">
                    <span
                      :class="[
                        item.status === 'PAGO' ? 'bg-emerald-50 text-emerald-800' :
                        item.status === 'PENDENTE' ? 'bg-amber-50 text-amber-800' :
                        'bg-red-50 text-red-800'
                      ]"
                      class="inline-block px-1.5 py-0.5 rounded font-medium text-xs lowercase first-letter:capitalize"
                    >
                      {{ rotuloStatus(item.status) }}
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div class="bg-white rounded-md border border-slate-200">
          <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">Fechamentos mensais</h2>

          <div v-if="!props.historico || props.historico.length === 0" class="text-center py-8 text-slate-500 text-sm px-4">
            Nenhum fechamento registrado para você.
          </div>

          <div class="divide-y divide-slate-100" v-else>
            <div v-for="f in props.historico" :key="f.id" class="px-4 py-3 flex flex-col gap-1">
              <div class="flex items-center justify-between">
                <span class="tabular-nums font-medium text-slate-900 text-sm">{{ f.periodoReferencia }}</span>
                <span
                  :class="[
                    f.status === 'PAGO' ? 'bg-emerald-50 text-emerald-800' :
                    f.status === 'FECHADO' ? 'bg-amber-50 text-amber-800' :
                    'bg-slate-100 text-slate-700'
                  ]"
                  class="inline-block px-1.5 py-0.5 rounded font-medium text-xs lowercase first-letter:capitalize"
                >
                  {{ rotuloStatus(f.status) }}
                </span>
              </div>

              <div class="flex justify-between items-center text-xs text-slate-600">
                <span>Vendas: <strong class="font-medium text-slate-800 tabular-nums">R$ {{ formatarMoeda(f.totalVendasBrutas) }}</strong></span>
                <span>Comissão: <strong class="font-medium text-slate-800 tabular-nums">R$ {{ formatarMoeda(f.totalComissao) }}</strong></span>
              </div>

              <div v-if="f.dataLiquidacao" class="text-xs text-slate-600 tabular-nums flex items-center justify-between">
                <span>Pago em</span>
                <span>{{ f.dataLiquidacao }}</span>
              </div>
            </div>
          </div>
        </div>

      </div>

    </div>
  </AuthenticatedLayout>
</template>


<script setup>
import { rotuloStatus } from '../../../utils/status.js'
import { ref } from 'vue'
import { router } from '@inertiajs/vue3'
// Correção do nível de pasta efetuada aqui:
import AuthenticatedLayout from '../../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  extrato: Array,
  historico: Array,
  comissaoAcumulada: Number,
  taxaComissao: Number,
  periodoFiltro: String
})

const periodoSelecionado = ref(props.periodoFiltro)

const irParaNovaVenda = () => {
  router.visit('/ordens/nova')
}

const mudarPeriodoCompetencia = () => {
  router.get('/minhas-comissoes', { periodo: periodoSelecionado.value }, { preserveState: true })
}

const formatarMoeda = (valor) => {
  if (valor === undefined || valor === null) return '0,00'
  return Number(valor).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const formatarPeriodoExtenso = (periodoRaw) => {
  if (!periodoRaw || periodoRaw.length !== 7) return 'Período inválido'
  const partes = periodoRaw.split('-')
  const meses = [
    'Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho',
    'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'
  ]
  const indexMes = parseInt(partes[1], 10) - 1
  return `${meses[indexMes]} de ${partes[0]}`
}
</script>