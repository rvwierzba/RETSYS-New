<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Resumo da loja</h1>
          <p class="text-sm text-slate-600">Vendas, faturamento, laboratório e entregas da loja ativa.</p>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <select
            v-model="filtros.mes"
            @change="atualizarDashboard"
            class="rounded border-slate-300 text-sm text-slate-700 py-1.5 px-3"
          >
            <option v-for="(nome, index) in meses" :key="index + 1" :value="index + 1">{{ nome }}</option>
          </select>
          <select
            v-model="filtros.ano"
            @change="atualizarDashboard"
            class="rounded border-slate-300 text-sm text-slate-700 py-1.5 px-3 tabular-nums"
          >
            <option v-for="a in [2024, 2025, 2026, 2027, 2028]" :key="a" :value="a">{{ a }}</option>
          </select>
        </div>
      </div>

      <!-- Indicadores do dia -->
      <div class="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-6 gap-px bg-slate-200 border border-slate-200 rounded-md overflow-hidden">

        <!-- 1. OS emitidas hoje -->
        <Link
          href="/ordens"
          class="bg-white p-4 hover:bg-slate-50 transition-colors"
        >
          <span class="text-xs text-slate-600">OS emitidas hoje</span>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            {{ kpisHoje.osHoje }}
          </p>
        </Link>

        <!-- 2. Faturado hoje -->
        <div class="bg-white p-4">
          <span class="text-xs text-slate-600">Faturado hoje</span>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            R$ {{ formatMoeda(kpisHoje.faturadoHoje) }}
          </p>
        </div>

        <!-- 3. Lentes não pedidas ao laboratório -->
        <Link
          href="/laboratorio"
          class="bg-white p-4 hover:bg-slate-50 transition-colors"
          title="Ver lentes aguardando pedido ao laboratório"
        >
          <span class="text-xs text-slate-600">
            Lentes não pedidas
          </span>
          <p class="text-2xl font-semibold mt-1 tabular-nums" :class="kpisHoje.lentesNaoPedidas > 0 ? 'text-amber-700' : 'text-slate-900'">
            {{ kpisHoje.lentesNaoPedidas }}
          </p>
          <span class="text-xs block mt-0.5" :class="kpisHoje.lentesNaoPedidasCriticas > 0 ? 'text-red-700 font-medium' : 'text-slate-500'">
            {{ kpisHoje.lentesNaoPedidasCriticas > 0 ? `${kpisHoje.lentesNaoPedidasCriticas} há mais de 1 dia` : 'Aguardando pedido' }}
          </span>
        </Link>

        <!-- 4. Serviços atrasados -->
        <Link
          href="/ordens?filtroAtraso=true"
          class="bg-white p-4 hover:bg-slate-50 transition-colors"
          title="Ver serviços com prazo vencido"
        >
          <span class="text-xs text-slate-600">
            Atrasadas
          </span>
          <p class="text-2xl font-semibold mt-1 tabular-nums" :class="(kpisHoje.servicosAtrasados ?? kpisHoje.osVencidas) > 0 ? 'text-red-700' : 'text-slate-900'">
            {{ kpisHoje.servicosAtrasados ?? kpisHoje.osVencidas }}
          </p>
          <span class="text-xs text-slate-500 block mt-0.5">Prazo vencido</span>
        </Link>

        <!-- 5. Óculos prontos / aguardando retirada -->
        <Link
          href="/ordens?filtroStatus=PRONTA"
          class="bg-white p-4 hover:bg-slate-50 transition-colors"
          title="Ver óculos prontos para retirada"
        >
          <span class="text-xs text-slate-600">Prontos para retirada</span>
          <p class="text-2xl font-semibold text-slate-900 mt-1 tabular-nums">
            {{ kpisHoje.osProntas }}
          </p>
        </Link>

        <!-- 6. Comissões do mês -->
        <Link
          :href="eAdmin ? '/admin/comissoes' : '/minhas-comissoes'"
          class="bg-white p-4 hover:bg-slate-50 transition-colors"
        >
          <span class="text-xs text-slate-600">
            {{ eAdmin ? 'Comissões da equipe' : 'Minha comissão' }}
          </span>
          <p class="text-2xl font-semibold mt-1 tabular-nums text-slate-900">
            R$ {{ formatMoeda(comissaoMes) }}
          </p>
          <span class="text-xs text-slate-500 block mt-0.5">Acumulado no mês</span>
        </Link>

      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">

        <!-- Coluna esquerda: gráfico e últimas OS -->
        <div class="lg:col-span-2 space-y-5">

          <!-- Faturamento diário -->
          <div class="bg-white p-4 rounded-md border border-slate-200 space-y-3">
            <div class="flex items-start justify-between gap-3">
              <div>
                <h2 class="text-base font-semibold text-slate-900">Faturamento diário</h2>
                <p class="text-xs text-slate-600">Recebimentos da loja nos últimos 30 dias.</p>
              </div>
              <div class="text-right">
                <span class="text-xs text-slate-600 block">Total do mês</span>
                <span class="text-sm font-semibold text-slate-900 tabular-nums">R$ {{ formatMoeda(TotalFaturadoMensal ?? totalFaturadoMensal ?? 0) }}</span>
              </div>
            </div>

            <div class="relative w-full h-48 pt-4 border-b border-slate-200 flex items-end gap-1">
              <div v-if="graficoDados.length === 0" class="absolute inset-0 flex items-center justify-center text-slate-500 text-sm">
                Nenhum faturamento registrado no período.
              </div>
              <div
                v-else
                v-for="(dia, idx) in graficoDados"
                :key="idx"
                class="flex-1 flex flex-col items-center group relative h-full justify-end"
              >
                <!-- Barra com dica -->
                <div
                  class="w-full bg-marca-600 hover:bg-marca-800 rounded-t-sm transition-colors"
                  :style="{ height: `${Math.max(8, (dia.Valor / valorMaximoGrafico) * 100)}%` }"
                ></div>
                <div class="opacity-0 group-hover:opacity-100 absolute bottom-full mb-2 bg-slate-900 text-white text-xs tabular-nums px-2 py-1 rounded pointer-events-none z-10 whitespace-nowrap shadow">
                  {{ dia.Data }}: R$ {{ formatMoeda(dia.Valor) }}
                </div>
              </div>
            </div>
          </div>

          <!-- Últimas OS emitidas -->
          <div class="bg-white rounded-md border border-slate-200">
            <div class="flex items-center justify-between px-4 py-3 border-b border-slate-200">
              <h2 class="text-base font-semibold text-slate-900">
                Últimas ordens de serviço
              </h2>
              <Link href="/ordens" class="text-sm font-medium text-marca-700 hover:underline tabular-nums">
                Ver todas ({{ TotalOSMensal ?? totalOSMensal ?? 0 }})
              </Link>
            </div>

            <div v-if="ultimasOrdens.length === 0" class="text-center py-8 text-slate-500 text-sm">
              Nenhuma ordem de serviço emitida no período selecionado.
            </div>

            <div v-else class="overflow-x-auto">
              <table class="w-full text-left text-sm border-collapse">
                <thead>
                  <tr class="border-b border-slate-200 text-slate-600 font-medium text-xs">
                    <th class="py-2 px-3 font-medium">Nº OS</th>
                    <th class="py-2 px-3 font-medium">Cliente</th>
                    <th class="py-2 px-3 font-medium text-center">Status</th>
                    <th class="py-2 px-3 font-medium text-center">Data</th>
                    <th class="py-2 px-3 font-medium text-right">Valor líquido</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100">
                  <tr v-for="os in ultimasOrdens" :key="os.NumeroOS" class="hover:bg-slate-50">
                    <td class="py-2 px-3 tabular-nums font-medium text-slate-900">{{ os.NumeroOS }}</td>
                    <td class="py-2 px-3 text-slate-800 truncate max-w-[180px]">{{ os.ClienteNome }}</td>
                    <td class="py-2 px-3 text-center">
                      <span
                        :class="obterCorStatus(os.Status)"
                        class="px-1.5 py-0.5 rounded font-medium text-xs"
                      >
                        {{ rotuloStatus(os.Status) }}
                      </span>
                    </td>
                    <td class="py-2 px-3 text-center text-slate-600 tabular-nums">{{ os.DataEntrada }}</td>
                    <td class="py-2 px-3 text-right text-slate-900 tabular-nums">
                      R$ {{ formatMoeda(os.Valor) }}
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

        </div>

        <!-- Coluna direita: atalhos e alertas -->
        <div class="space-y-5">

          <!-- Atalhos -->
          <div class="bg-white p-4 rounded-md border border-slate-200 space-y-3">
            <h2 class="text-base font-semibold text-slate-900">Atalhos</h2>
            <div class="flex flex-col gap-2 text-sm font-medium">
              <Link
                href="/ordens/nova"
                class="w-full px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-center transition-colors"
              >
                Nova OS
              </Link>
              <Link
                href="/vendas/pdv"
                class="w-full px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-center transition-colors"
              >
                Venda no balcão
              </Link>
              <Link
                href="/crm"
                class="w-full px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-center transition-colors"
              >
                Clientes para retorno (1 ano)
              </Link>
            </div>
          </div>

          <!-- Entregas atrasadas -->
          <div class="bg-white rounded-md border border-slate-200">
            <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">
              Entregas atrasadas
            </h2>

            <div v-if="entregasAtrasadas.length === 0" class="px-4 py-3 text-sm text-slate-600">
              <span>Nenhuma ordem fora do prazo.</span>
            </div>

            <div v-else class="divide-y divide-slate-100 max-h-56 overflow-y-auto">
              <div
                v-for="alerta in entregasAtrasadas"
                :key="alerta.NumeroOS"
                class="px-4 py-2 flex items-center justify-between text-sm"
              >
                <div class="min-w-0">
                  <p class="tabular-nums font-medium text-slate-900">OS {{ alerta.NumeroOS }}</p>
                  <p class="text-xs text-slate-600 truncate max-w-[160px]">{{ alerta.ClienteNome }}</p>
                </div>
                <span class="tabular-nums font-medium text-red-800 bg-red-50 px-1.5 py-0.5 rounded text-xs">
                  {{ alerta.DiasAtraso }} dia(s)
                </span>
              </div>
            </div>
          </div>

          <!-- Estoque baixo de armações -->
          <div v-if="eAdmin" class="bg-white rounded-md border border-slate-200">
            <h2 class="text-base font-semibold text-slate-900 px-4 py-3 border-b border-slate-200">
              Armações com estoque baixo
            </h2>

            <div v-if="estoqueVencendo.length === 0" class="px-4 py-3 text-sm text-slate-600">
              <span>Nenhuma armação abaixo do estoque mínimo.</span>
            </div>

            <div v-else class="divide-y divide-slate-100 max-h-56 overflow-y-auto">
              <div
                v-for="prod in estoqueVencendo"
                :key="prod.ModeloReferencia"
                class="px-4 py-2 flex items-center justify-between text-sm"
              >
                <div>
                  <p class="font-medium text-slate-900">{{ prod.ModeloReferencia }}</p>
                  <p class="text-xs text-slate-600">Armação</p>
                </div>
                <span class="tabular-nums font-medium text-amber-800 bg-amber-50 px-1.5 py-0.5 rounded text-xs">
                  {{ prod.QuantidadeEstoque }} un
                </span>
              </div>
            </div>
          </div>

        </div>

      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { rotuloStatus } from '../../utils/status.js'
import { ref, computed } from 'vue'
import { router, Link, usePage } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  PerfilUsuario: String, perfilUsuario: String,
  IsAdmin: Boolean, isAdmin: Boolean,
  ResumoHoje: Object, resumoHoje: Object,
  MinhaComissaoMes: Number, minhaComissaoMes: Number,
  FaturamentoGrafico: Array, faturamentoGrafico: Array,
  UltimasOS: Array, ultimasOS: Array,
  AlertasEstoque: Array, alertasEstoque: Array,
  AlertasEntregasVencidas: Array, alertasEntregasVencidas: Array,
  MesFiltro: Number, mesFiltro: Number,
  AnoFiltro: Number, anoFiltro: Number,
  TotalFaturadoMensal: Number, totalFaturadoMensal: Number,
  TotalOSMensal: Number, totalOSMensal: Number,
  RankingVendedores: Array, rankingVendedores: Array
})

const page = usePage()
const eAdmin = computed(() => {
  const p = (props.PerfilUsuario || props.perfilUsuario || page.props.auth?.usuarioPerfil || '').toLowerCase()
  return ['admin', 'sistema', 'gerente', 'dono'].includes(p)
})

const meses = [
  'Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho',
  'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'
]

const filtros = ref({
  mes: props.MesFiltro ?? props.mesFiltro ?? new Date().getMonth() + 1,
  ano: props.AnoFiltro ?? props.anoFiltro ?? new Date().getFullYear()
})

const kpisHoje = computed(() => {
  const r = props.ResumoHoje || props.resumoHoje || {}
  return {
    osHoje: r.osHoje ?? r.OsHoje ?? 0,
    faturadoHoje: r.faturadoHoje ?? r.FaturadoHoje ?? 0,
    osProntas: r.osProntas ?? r.OsProntas ?? 0,
    servicosAtrasados: r.servicosAtrasados ?? r.ServicosAtrasados ?? 0,
    osVencidas: r.osVencidas ?? r.OsVencidas ?? 0,
    lentesNaoPedidas: r.lentesNaoPedidas ?? r.LentesNaoPedidas ?? 0,
    lentesNaoPedidasCriticas: r.lentesNaoPedidasCriticas ?? r.LentesNaoPedidasCriticas ?? 0
  }
})

const comissaoMes = computed(() => {
  return props.MinhaComissaoMes ?? props.minhaComissaoMes ?? (props.ResumoHoje?.comissaoMesTotal ?? 0)
})

// O servidor serializa as chaves em camelCase (numeroOS, clienteNome...); o template usa PascalCase.
// Aceita as duas grafias para as listas não aparecerem vazias.
const comAmbasGrafias = (lista) => (lista || []).map(o => ({
  ...Object.fromEntries(Object.entries(o || {}).map(([k, v]) => [k.charAt(0).toUpperCase() + k.slice(1), v])),
  ...o
}))
const graficoDados = computed(() => comAmbasGrafias(props.FaturamentoGrafico ?? props.faturamentoGrafico))
const valorMaximoGrafico = computed(() => {
  const valores = graficoDados.value.map(d => d.Valor || 0)
  return Math.max(...valores, 100)
})

const ultimasOrdens = computed(() => comAmbasGrafias(props.UltimasOS ?? props.ultimasOS))
const entregasAtrasadas = computed(() => comAmbasGrafias(props.AlertasEntregasVencidas ?? props.alertasEntregasVencidas))
const estoqueVencendo = computed(() => comAmbasGrafias(props.AlertasEstoque ?? props.alertasEstoque))

const atualizarDashboard = () => {
  router.get('/dashboard', { mes: filtros.value.mes, ano: filtros.value.ano }, { preserveState: true })
}

const formatMoeda = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const obterCorStatus = (st) => {
  switch (st) {
    case 'ENTREGUE': return 'bg-emerald-50 text-emerald-800'
    case 'PRONTA':
    case 'PRONTO': return 'bg-sky-50 text-sky-800'
    case 'EM_MONTAGEM':
    case 'EM_LABORATORIO': return 'bg-slate-100 text-slate-700'
    case 'AGUARDANDO_LENTE': return 'bg-amber-50 text-amber-800'
    default: return 'bg-slate-100 text-slate-700'
  }
}
</script>
