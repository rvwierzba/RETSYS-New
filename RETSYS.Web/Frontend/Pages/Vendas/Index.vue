<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">
      
      <!-- Cabeçalho Principal -->
      <div class="flex flex-col md:flex-row md:items-end justify-between gap-4">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Vendas</h1>
          <p class="text-sm text-slate-600">
            Vendas de balcão e ordens de serviço faturadas.
          </p>
        </div>

        <div class="flex items-center gap-2">
          <a
            href="/vendas/pdv"
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Venda de balcão
          </a>
          <a
            href="/ordens/nova"
            class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Nova OS
          </a>
        </div>
      </div>

      <!-- Indicadores -->
      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div class="bg-white p-4 rounded-md border border-slate-200">
          <p class="text-xs text-slate-600">Faturamento (filtro atual)</p>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            R$ {{ formatMoney(totalFaturamentoCalculado) }}
          </p>
        </div>
        <div class="bg-white p-4 rounded-md border border-slate-200">
          <p class="text-xs text-slate-600">Operações</p>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            {{ listaVendasFiltradas.length }}
          </p>
        </div>
        <div class="bg-white p-4 rounded-md border border-slate-200">
          <p class="text-xs text-slate-600">Vendas de balcão</p>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            {{ countBalcao }}
          </p>
        </div>
        <div class="bg-white p-4 rounded-md border border-slate-200">
          <p class="text-xs text-slate-600">Ordens de serviço</p>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            {{ countOs }}
          </p>
        </div>
      </div>

      <!-- Filtros e Barra de Busca -->
      <div class="flex flex-col md:flex-row md:items-center justify-between gap-3">
        <div class="flex flex-wrap items-center gap-2">
          <div class="inline-flex rounded border border-slate-300 bg-white overflow-hidden">
            <button
              v-for="aba in abas"
              :key="aba.id"
              @click="abaAtiva = aba.id"
              :class="[
                'px-3 py-1.5 text-sm transition-colors border-r border-slate-200 last:border-r-0',
                abaAtiva === aba.id
                  ? 'bg-marca-50 text-marca-800 font-medium'
                  : 'text-slate-600 hover:bg-slate-50'
              ]"
            >
              {{ aba.nome }}
            </button>
          </div>

          <div v-if="props.EhAdmin || props.ehAdmin" class="flex items-center gap-2">
            <select
              v-model="vendedorSelecionado"
              @change="mudarFiltroVendedor"
              class="rounded text-sm py-1.5"
            >
              <option value="">Todos os vendedores</option>
              <option 
                v-for="vend in (props.Vendedores || props.vendedores || [])" 
                :key="vend.id || vend.Id" 
                :value="vend.id || vend.Id"
              >
                {{ vend.nome || vend.Nome }}
              </option>
            </select>
          </div>
        </div>

        <div class="flex items-center gap-2 flex-1 max-w-md">
          <div class="relative w-full">
            <input
              v-model="termoBusca"
              type="text"
              placeholder="Buscar por número (VB-, OS-), cliente ou vendedor"
              class="w-full rounded text-sm"
            />
          </div>
          <button
            v-if="termoBusca"
            @click="termoBusca = ''"
            class="text-sm text-slate-600 hover:text-slate-900 px-2 py-1"
          >
            Limpar
          </button>
        </div>
      </div>

      <!-- Tabela de Vendas -->
      <div class="bg-white rounded-md border border-slate-200 overflow-hidden">
        <div v-if="listaVendasFiltradas.length === 0" class="text-center py-12 px-4">
          <h3 class="text-sm font-medium text-slate-900">Nenhuma venda encontrada</h3>
          <p class="text-sm text-slate-600 mt-1">
            Nenhuma venda corresponde aos filtros selecionados.
          </p>
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left border-collapse text-sm">
            <thead class="text-slate-600 text-xs font-medium border-b border-slate-200">
              <tr>
                <th class="py-2 px-3">Tipo</th>
                <th class="py-2 px-3">Número</th>
                <th class="py-2 px-3">Data</th>
                <th class="py-2 px-3">Cliente</th>
                <th class="py-2 px-3">Vendedor</th>
                <th class="py-2 px-3">Pagamento</th>
                <th class="py-2 px-3 text-right">Valor líquido</th>
                <th class="py-2 px-3 text-right">Ações</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100 text-slate-700">
              <tr 
                v-for="v in listaVendasFiltradas" 
                :key="v.id || v.Id" 
                class="hover:bg-slate-50 transition-colors"
              >
                <!-- Canal -->
                <td class="py-2 px-3">
                  <span
                    v-if="(v.tipo || v.Tipo) === 'BALCAO'"
                    class="text-slate-700"
                  >
                    Balcão
                  </span>
                  <span
                    v-else
                    class="text-slate-700"
                  >
                    OS
                  </span>
                </td>

                <!-- Identificador -->
                <td class="py-2 px-3 tabular-nums font-medium text-slate-900">
                  {{ v.numeroVenda || v.NumeroVenda }}
                </td>

                <!-- Data / Hora -->
                <td class="py-2 px-3 text-slate-500 tabular-nums">
                  {{ v.dataVenda || v.DataVenda }}
                </td>

                <!-- Cliente -->
                <td class="py-2 px-3 text-slate-900">
                  {{ v.clienteNome || v.ClienteNome }}
                </td>

                <!-- Atendente / Vendedor -->
                <td class="py-2 px-3 text-slate-600">
                  {{ v.vendedorNome || v.VendedorNome }}
                </td>

                <!-- Forma Pagamento -->
                <td class="py-2 px-3">
                  <span class="text-slate-700">
                    {{ v.formaPagamento || v.FormaPagamento || 'A combinar' }}
                  </span>
                </td>

                <!-- Valor Líquido -->
                <td class="py-2 px-3 text-right tabular-nums font-semibold text-slate-900">
                  R$ {{ formatMoney(v.valorTotalLiquido || v.ValorTotalLiquido) }}
                </td>

                <!-- Ações -->
                <td class="py-2 px-3 text-right">
                  <a
                    v-if="(v.tipo || v.Tipo) === 'BALCAO'"
                    :href="`/vendas/${v.id || v.Id}/comprovante`"
                    target="_blank"
                    class="text-marca-700 hover:underline"
                  >
                    <span>Cupom</span>
                  </a>
                  <a
                    v-else
                    :href="`/ordens/${v.id || v.Id}`"
                    class="text-marca-700 hover:underline"
                  >
                    <span>Ver OS</span>
                  </a>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  Vendas: Array,
  vendas: Array,
  TotalFaturamento: Number,
  totalFaturamento: Number,
  TotalVendasBalcao: Number,
  totalVendasBalcao: Number,
  TotalVendasOs: Number,
  totalVendasOs: Number,
  Busca: String,
  busca: String,
  EhAdmin: Boolean,
  ehAdmin: Boolean,
  Vendedores: Array,
  vendedores: Array,
  VendedorId: String,
  vendedorId: String,
  LojaId: String,
  lojaId: String
})

const termoBusca = ref(props.Busca || props.busca || '')
const abaAtiva = ref('todas')
const vendedorSelecionado = ref(props.VendedorId || props.vendedorId || '')

const mudarFiltroVendedor = () => {
  router.get('/vendas', {
    busca: termoBusca.value,
    vendedorId: vendedorSelecionado.value || undefined,
    lojaId: props.LojaId || props.lojaId || undefined
  }, {
    preserveState: true,
    preserveScroll: true
  })
}

const abas = [
  { id: 'todas', nome: 'Todas' },
  { id: 'balcao', nome: 'Balcão' },
  { id: 'os', nome: 'Ordens de serviço' }
]

const todasVendas = computed(() => props.Vendas || props.vendas || [])

const countBalcao = computed(() => {
  return todasVendas.value.filter(v => (v.tipo || v.Tipo) === 'BALCAO').length
})

const countOs = computed(() => {
  return todasVendas.value.filter(v => (v.tipo || v.Tipo) !== 'BALCAO').length
})

const listaVendasFiltradas = computed(() => {
  let lista = todasVendas.value

  // Filtro de aba
  if (abaAtiva.value === 'balcao') {
    lista = lista.filter(v => (v.tipo || v.Tipo) === 'BALCAO')
  } else if (abaAtiva.value === 'os') {
    lista = lista.filter(v => (v.tipo || v.Tipo) !== 'BALCAO')
  }

  // Filtro de termo de busca
  if (termoBusca.value.trim()) {
    const t = termoBusca.value.trim().toLowerCase()
    lista = lista.filter(v => {
      const num = (v.numeroVenda || v.NumeroVenda || '').toLowerCase()
      const cli = (v.clienteNome || v.ClienteNome || '').toLowerCase()
      const vend = (v.vendedorNome || v.VendedorNome || '').toLowerCase()
      const forma = (v.formaPagamento || v.FormaPagamento || '').toLowerCase()
      return num.includes(t) || cli.includes(t) || vend.includes(t) || forma.includes(t)
    })
  }

  return lista
})

const totalFaturamentoCalculado = computed(() => {
  return listaVendasFiltradas.value.reduce((acc, v) => {
    const val = Number(v.valorTotalLiquido || v.ValorTotalLiquido || 0)
    return acc + val
  }, 0)
})

const formatMoney = (val) => {
  if (val === undefined || val === null || isNaN(val)) return '0,00'
  return Number(val).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}
</script>
