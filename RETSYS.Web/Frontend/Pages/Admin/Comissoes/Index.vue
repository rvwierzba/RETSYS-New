<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">
      <!-- Cabeçalho -->
      <div>
        <h1 class="text-xl font-semibold text-slate-900">
          Comissões da equipe
        </h1>

        <p class="text-sm text-slate-600">
          Taxas por vendedora, fechamento mensal e confirmação de pagamento.
        </p>
      </div>

      <!-- Fechamento mensal -->
      <div class="bg-white p-4 rounded-md border border-slate-200 space-y-4">
        <div>
          <h2 class="text-base font-semibold text-slate-900">
            Fechamento mensal
          </h2>

          <p class="text-sm text-slate-600">
            Consolida as comissões pendentes da vendedora no período selecionado.
          </p>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-3 gap-4 items-end">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">
              Vendedora *
            </label>

            <select
              v-model="vendedorFechamentoId"
              class="w-full rounded border-slate-300 text-sm"
            >
              <option value="">Selecione a vendedora</option>

              <option
                v-for="vendedor in vendedoresMapeados"
                :key="vendedor.id"
                :value="vendedor.id"
              >
                {{ vendedor.nome }} — {{ vendedor.taxaEdicao }}%
              </option>
            </select>
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">
              Mês de referência *
            </label>

            <input
              v-model="periodoFechamento"
              type="month"
              class="w-full rounded border-slate-300 text-sm tabular-nums"
            />
          </div>

          <button
            type="button"
            :disabled="fechandoMes || !vendedorFechamentoId || !periodoFechamento"
            @click="fecharMes"
            class="bg-marca-700 hover:bg-marca-800 disabled:bg-slate-300 disabled:text-slate-600 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            <span v-if="fechandoMes">Fechando...</span>
            <span v-else>Fechar comissão do mês</span>
          </button>
        </div>

        <p class="text-xs text-slate-600">
          <strong class="font-medium text-slate-800">Atenção:</strong>
          o fechamento considera apenas comissões com status
          <span class="font-medium text-slate-800">pendente</span>.
          Depois de fechado, o período fica disponível para a confirmação de pagamento.
        </p>
      </div>

      <!-- Taxas por vendedora -->
      <div class="bg-white rounded-md border border-slate-200">
        <div class="px-4 py-3 border-b border-slate-200">
          <h2 class="text-base font-semibold text-slate-900">
            <span>Taxa de comissão por vendedora</span>
          </h2>

          <p class="text-xs text-slate-600">
            Percentual individual de cada funcionário.
          </p>
        </div>

        <div
          v-if="vendedoresMapeados.length === 0"
          class="text-center py-6 text-slate-500 text-sm"
        >
          Nenhuma vendedora ativa encontrada.
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">Vendedora</th>
                <th class="py-2 px-3 font-medium">E-mail</th>
                <th class="py-2 px-3 font-medium">Loja</th>
                <th class="py-2 px-3 font-medium w-40">Comissão (%)</th>
                <th class="py-2 px-3 font-medium w-24"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="vendedor in vendedoresMapeados"
                :key="vendedor.id"
              >
                <td class="py-2 px-3 font-medium text-slate-900">
                  {{ vendedor.nome }}
                </td>

                <td class="py-2 px-3 text-slate-600">
                  {{ vendedor.email }}
                </td>

                <td class="py-2 px-3 text-slate-700">
                  {{ vendedor.filialLoja || 'Matriz' }}
                </td>

                <td class="py-2 px-3">
                  <input
                    v-model.number="vendedor.taxaEdicao"
                    type="number"
                    step="0.1"
                    min="0"
                    max="100"
                    aria-label="Comissão (%)"
                    class="w-28 rounded border-slate-300 text-sm tabular-nums py-1 px-2"
                  />
                </td>

                <td class="py-2 px-3 text-right">
                  <button
                    type="button"
                    @click="salvarTaxaIndividual(vendedor.id, vendedor.taxaEdicao)"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1 rounded transition-colors"
                    title="Salvar percentual de comissão"
                  >
                    Salvar
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Fechamentos realizados -->
      <div class="bg-white rounded-md border border-slate-200">
        <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 px-4 py-3 border-b border-slate-200">
          <div>
            <h2 class="text-base font-semibold text-slate-900">
              Fechamentos realizados
            </h2>

            <p class="text-xs text-slate-600">
              Histórico dos períodos já fechados.
            </p>
          </div>

          <span class="text-xs text-slate-600 tabular-nums">
            {{ fechamentosMapeados.length }} registro(s)
          </span>
        </div>

        <div
          v-if="fechamentosMapeados.length === 0"
          class="text-center py-8 text-slate-500 text-sm"
        >
          Nenhum fechamento registrado.
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse min-w-[920px]">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">Vendedora</th>
                <th class="py-2 px-3 font-medium text-center">Período</th>
                <th class="py-2 px-3 font-medium text-center">Ordens</th>
                <th class="py-2 px-3 font-medium text-right">Vendas líquidas</th>
                <th class="py-2 px-3 font-medium text-right">Comissão devida</th>
                <th class="py-2 px-3 font-medium text-center">Status</th>
                <th class="py-2 px-3 font-medium text-center">Fechamento</th>
                <th class="py-2 px-3 font-medium text-right">Ações</th>
              </tr>
            </thead>

            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="fechamento in fechamentosMapeados"
                :key="fechamento.id"
                class="hover:bg-slate-50"
              >
                <td class="py-2 px-3 font-medium text-slate-900">
                  {{ fechamento.vendedorNome }}
                </td>

                <td class="py-2 px-3 text-center tabular-nums text-slate-700">
                  {{ fechamento.periodoReferencia }}
                </td>

                <td class="py-2 px-3 text-center tabular-nums text-slate-700">
                  {{ fechamento.qtdOs }}
                </td>

                <td class="py-2 px-3 text-right tabular-nums text-slate-700">
                  R$ {{ formatarMoeda(fechamento.totalVendasBrutas) }}
                </td>

                <td class="py-2 px-3 text-right font-medium text-slate-900 tabular-nums">
                  R$ {{ formatarMoeda(fechamento.totalComissao) }}
                </td>

                <td class="py-2 px-3 text-center">
                  <span
                    :class="[
                      fechamento.status === 'PAGO'
                        ? 'bg-emerald-50 text-emerald-800'
                        : fechamento.status === 'FECHADO'
                          ? 'bg-amber-50 text-amber-800'
                          : 'bg-slate-100 text-slate-700'
                    ]"
                    class="inline-block px-1.5 py-0.5 rounded font-medium text-xs lowercase first-letter:capitalize"
                  >
                    {{ rotuloStatus(fechamento.status) }}
                  </span>
                </td>

                <td class="py-2 px-3 text-center text-slate-600 tabular-nums">
                  {{ fechamento.dataFechamento || '—' }}
                </td>

                <td class="py-2 px-3 text-right">
                  <button
                    v-if="fechamento.status === 'FECHADO'"
                    type="button"
                    @click="efetuarBaixaPagamento(fechamento.id)"
                    class="text-sm font-medium bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 px-3 py-1 rounded transition-colors whitespace-nowrap"
                  >
                    Confirmar pagamento
                  </button>

                  <span
                    v-else-if="fechamento.status === 'PAGO'"
                    class="text-xs text-slate-600 tabular-nums whitespace-nowrap"
                  >
                    Pago em {{ fechamento.dataPagamento || '—' }}
                  </span>

                  <span v-else class="text-xs text-slate-500">
                    Aguardando fechamento
                  </span>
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
import { rotuloStatus } from '../../../utils/status.js'
import { ref, computed, watch } from 'vue'
import { router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  Fechamentos: Array,
  fechamentos: Array,
  Vendedores: Array,
  vendedores: Array
})

const criarPeriodoAtual = () => {
  const dataAtual = new Date()
  const ano = dataAtual.getFullYear()
  const mes = String(dataAtual.getMonth() + 1).padStart(2, '0')

  return `${ano}-${mes}`
}

const vendedorFechamentoId = ref('')
const periodoFechamento = ref(criarPeriodoAtual())
const fechandoMes = ref(false)

const listaVendedoresRaw = computed(() => {
  return props.Vendedores ?? props.vendedores ?? []
})

const vendedoresMapeados = ref([])

watch(
  listaVendedoresRaw,
  (novos) => {
    vendedoresMapeados.value = novos.map((vendedor) => ({
      id: vendedor.id || vendedor.Id,
      nome: vendedor.nome || vendedor.Nome,
      email: vendedor.email || vendedor.Email,
      filialLoja: vendedor.filialLoja || vendedor.FilialLoja,
      percentualComissao:
        vendedor.percentualComissao ??
        vendedor.PercentualComissao ??
        3.0,
      taxaEdicao:
        vendedor.percentualComissao ??
        vendedor.PercentualComissao ??
        3.0
    }))
  },
  { immediate: true }
)

const fechamentosMapeados = computed(() => {
  const lista = props.Fechamentos ?? props.fechamentos ?? []

  return lista.map((item) => ({
    id: item.Id ?? item.id,
    vendedorNome: item.VendedorNome ?? item.vendedorNome ?? 'Não informado',
    periodoReferencia: item.PeriodoReferencia ?? item.periodoReferencia ?? '—',
    totalVendasBrutas: item.TotalVendasBrutas ?? item.totalVendasBrutas ?? 0,
    totalComissao: item.TotalComissao ?? item.totalComissao ?? 0,
    qtdOs: item.QtdOs ?? item.qtdOs ?? 0,
    status: item.Status ?? item.status ?? 'ABERTO',
    dataFechamento: formatarData(item.DataFechamento ?? item.dataFechamento),
    dataPagamento: formatarData(item.DataPagamento ?? item.dataPagamento)
  }))
})

const salvarTaxaIndividual = (vendedorId, novaTaxa) => {
  if (!vendedorId || novaTaxa === undefined || novaTaxa === null) {
    return
  }

  const percentualNormalizado = Math.min(
    100,
    Math.max(0, Number(novaTaxa) || 0)
  )

  router.post(
    `/admin/comissoes/atualizar-taxa/${vendedorId}`,
    {
      PercentualComissao: percentualNormalizado
    },
    {
      preserveScroll: true,
      onSuccess: () => {
        alert('Percentual de comissão atualizado.')
      }
    }
  )
}

const fecharMes = () => {
  if (!vendedorFechamentoId.value || !periodoFechamento.value) {
    alert('Selecione a vendedora e o período para realizar o fechamento.')
    return
  }

  const vendedoraSelecionada = vendedoresMapeados.value.find(
    (vendedor) => vendedor.id === vendedorFechamentoId.value
  )

  const nomeVendedora = vendedoraSelecionada?.nome || 'a vendedora selecionada'

  const confirmar = confirm(
    `Confirmar o fechamento das comissões de ${nomeVendedora} para o período ${periodoFechamento.value}?\n\nSomente comissões pendentes serão consolidadas.`
  )

  if (!confirmar) {
    return
  }

  fechandoMes.value = true

  router.post(
    `/admin/comissoes/fechar-mes?vendedorId=${vendedorFechamentoId.value}&periodo=${periodoFechamento.value}`,
    {},
    {
      preserveScroll: true,
      onSuccess: () => {
        alert('Fechamento de comissão realizado.')
      },
      onFinish: () => {
        fechandoMes.value = false
      }
    }
  )
}

const efetuarBaixaPagamento = (id) => {
  if (!id) {
    return
  }

  const confirmar = confirm(
    'Confirmar o pagamento físico da comissão e dar baixa definitiva no sistema?'
  )

  if (!confirmar) {
    return
  }

  router.post(
    `/admin/comissoes/pagar/${id}`,
    {},
    {
      preserveScroll: true,
      onSuccess: () => {
        alert('Pagamento da comissão confirmado.')
      }
    }
  )
}

const formatarMoeda = (valor) => {
  const numero = Number(valor)

  if (!Number.isFinite(numero)) {
    return '0,00'
  }

  return numero.toLocaleString('pt-BR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  })
}

const formatarData = (dataRaw) => {
  if (!dataRaw) {
    return null
  }

  const data = new Date(dataRaw)

  if (Number.isNaN(data.getTime())) {
    return null
  }

  return data.toLocaleDateString('pt-BR')
}
</script>
