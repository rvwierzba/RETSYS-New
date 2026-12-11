<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Laboratório e montagem</h1>
          <p class="text-sm text-slate-600">Pedidos ao laboratório, montagem, conferência no lensômetro e liberação para retirada.</p>
        </div>

        <div class="flex items-center gap-3">
          <span class="text-sm text-slate-600 tabular-nums">
            {{ ordensFiltradas.length }} ordens nesta lista
          </span>
          <Link
            href="/ordens/kanban"
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-2 px-4 rounded transition-colors"
          >
            Quadro de OS
          </Link>
        </div>
      </div>

      <!-- Filtros por etapa -->
      <div class="flex flex-wrap items-center gap-1 border-b border-slate-200 text-sm">
        <button
          v-for="aba in abasEtapa"
          :key="aba.id"
          @click="filtroEtapa = aba.id"
          :class="filtroEtapa === aba.id ? 'border-marca-700 text-marca-800 font-medium' : 'border-transparent text-slate-600 hover:text-slate-900'"
          class="px-3 py-2 -mb-px border-b-2 transition-colors flex items-center"
        >
          <span>{{ aba.icone }}</span>
          <span>{{ aba.nome }}</span>
          <span
            :class="filtroEtapa === aba.id ? 'bg-marca-50 text-marca-800' : 'bg-slate-100 text-slate-600'"
            class="text-xs px-1.5 py-0.5 rounded font-medium ml-2 tabular-nums"
          >
            {{ contarOrdensPorEtapa(aba.id) }}
          </span>
        </button>
      </div>

      <!-- Lista vazia -->
      <div v-if="ordensFiltradas.length === 0" class="text-center py-12 bg-white rounded-md border border-slate-200 space-y-1">
        <h3 class="text-base font-semibold text-slate-800">Nenhuma ordem nesta etapa</h3>
        <p class="text-sm text-slate-600 max-w-md mx-auto">
          As ordens de serviço deste filtro já foram concluídas ou ainda não foram emitidas.
        </p>
      </div>

      <!-- Ordens no laboratório -->
      <div v-else class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        <div
          v-for="os in ordensFiltradas"
          :key="os.id || os.Id"
          class="bg-white rounded-md border border-slate-200 overflow-hidden flex flex-col justify-between"
        >
          <!-- Topo -->
          <div class="px-4 py-3 border-b border-slate-200 space-y-1">
            <div class="flex items-center justify-between">
              <span class="tabular-nums text-sm font-semibold text-slate-900">
                OS {{ os.numeroOS || os.NumeroOS }}
              </span>
              <span
                :class="obterCorEtapa(os.etapaLaboratorio || os.EtapaLaboratorio)"
                class="text-xs font-medium px-1.5 py-0.5 rounded"
              >
                {{ formatarEtapa(os.etapaLaboratorio || os.EtapaLaboratorio) }}
              </span>
            </div>

            <div class="flex items-center justify-between text-sm">
              <p class="text-slate-800 truncate max-w-[200px]" :title="os.clienteNome || os.ClienteNome">
                {{ os.clienteNome || os.ClienteNome }}
              </p>
              <span class="text-xs text-slate-600 tabular-nums">
                Entrega: {{ os.dataPrevistaEntrega || os.DataPrevistaEntrega }}
              </span>
            </div>
          </div>

          <!-- Armação e lente -->
          <div class="p-4 space-y-4 flex-1 text-sm">

            <dl class="space-y-1">
              <div class="flex items-center justify-between gap-2">
                <dt class="text-xs text-slate-600">Armação</dt>
                <dd class="text-slate-800 truncate max-w-[180px]">{{ os.armacaoNome || os.ArmacaoNome || 'Armação própria' }}</dd>
              </div>
              <div class="flex items-center justify-between gap-2">
                <dt class="text-xs text-slate-600">Lente</dt>
                <dd class="text-slate-800 truncate max-w-[180px]">{{ os.tipoLente || os.TipoLente }}</dd>
              </div>
              <div v-if="os.laboratorioParceiro || os.LaboratorioParceiro" class="flex items-center justify-between gap-2 pt-1 border-t border-slate-100">
                <dt class="text-xs text-slate-600">Laboratório</dt>
                <dd class="text-slate-800 tabular-nums">{{ os.laboratorioParceiro || os.LaboratorioParceiro }} (pedido {{ os.numeroPedidoLaboratorio || os.NumeroPedidoLaboratorio || 's/n' }})</dd>
              </div>
            </dl>

            <!-- Receita -->
            <div class="space-y-1.5">
              <div class="flex items-center justify-between">
                <span class="text-xs font-medium text-slate-600">Receita</span>
                <span v-if="(os.especificacoes || os.Especificacoes)?.adicao" class="text-xs text-slate-700 tabular-nums">
                  Adição +{{ formatGrau((os.especificacoes || os.Especificacoes)?.adicao) }}
                </span>
              </div>

              <!-- Longe -->
              <table class="w-full text-center border-collapse tabular-nums text-sm border border-slate-200">
                <thead class="bg-slate-50 text-slate-600 text-xs">
                  <tr class="border-b border-slate-200">
                    <th class="py-1 font-medium">Olho</th>
                    <th class="py-1 font-medium">Esf.</th>
                    <th class="py-1 font-medium">Cil.</th>
                    <th class="py-1 font-medium">Eixo</th>
                    <th class="py-1 font-medium">DNP</th>
                    <th class="py-1 font-medium">Alt.</th>
                  </tr>
                </thead>
                <tbody>
                  <tr class="border-b border-slate-100">
                    <td class="py-1.5 font-medium text-slate-900">OD</td>
                    <td class="py-1.5 text-slate-800">{{ formatGrau((os.especificacoes || os.Especificacoes)?.esfericoLongeDireito) }}</td>
                    <td class="py-1.5 text-slate-800">{{ formatGrau((os.especificacoes || os.Especificacoes)?.cilindricoLongeDireito) }}</td>
                    <td class="py-1.5 text-slate-800">{{ (os.especificacoes || os.Especificacoes)?.eixoLongeDireito }}°</td>
                    <td class="py-1.5 text-slate-600">{{ (os.especificacoes || os.Especificacoes)?.dnpOd || '--' }}</td>
                    <td class="py-1.5 text-slate-600">{{ (os.especificacoes || os.Especificacoes)?.alturaOd || '--' }}</td>
                  </tr>
                  <tr>
                    <td class="py-1.5 font-medium text-slate-900">OE</td>
                    <td class="py-1.5 text-slate-800">{{ formatGrau((os.especificacoes || os.Especificacoes)?.esfericoLongeEsquerdo) }}</td>
                    <td class="py-1.5 text-slate-800">{{ formatGrau((os.especificacoes || os.Especificacoes)?.cilindricoLongeEsquerdo) }}</td>
                    <td class="py-1.5 text-slate-800">{{ (os.especificacoes || os.Especificacoes)?.eixoLongeEsquerdo }}°</td>
                    <td class="py-1.5 text-slate-600">{{ (os.especificacoes || os.Especificacoes)?.dnpOe || '--' }}</td>
                    <td class="py-1.5 text-slate-600">{{ (os.especificacoes || os.Especificacoes)?.alturaOe || '--' }}</td>
                  </tr>
                </tbody>
              </table>

              <!-- Perto, se houver adição -->
              <div v-if="(os.especificacoes || os.Especificacoes)?.adicao" class="text-xs text-slate-700 tabular-nums flex items-center justify-between">
                <span>Perto OD: <b class="font-medium">{{ formatGrau((os.especificacoes || os.Especificacoes)?.esfericoPertoDireito) }}</b></span>
                <span>OE: <b class="font-medium">{{ formatGrau((os.especificacoes || os.Especificacoes)?.esfericoPertoEsquerdo) }}</b></span>
              </div>
            </div>

            <!-- Conferência no lensômetro -->
            <div class="flex items-center justify-between gap-2 pt-3 border-t border-slate-100">
              <div class="flex items-center gap-2">
                <span class="text-sm">{{ (os.conferidoLensometro || os.ConferidoLensometro) ? '' : '' }}</span>
                <div>
                  <span class="text-xs text-slate-600 block">Conferência no lensômetro</span>
                  <span class="text-xs font-medium px-1.5 py-0.5 rounded" :class="(os.conferidoLensometro || os.ConferidoLensometro) ? 'bg-emerald-50 text-emerald-800' : 'bg-amber-50 text-amber-800'">{{ (os.conferidoLensometro || os.ConferidoLensometro) ? 'Conferido' : 'Aguardando conferência' }}</span>
                </div>
              </div>
              <button
                v-if="!(os.conferidoLensometro || os.ConferidoLensometro)"
                @click="marcarLensometriaOk(os.id || os.Id)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-xs font-medium px-2.5 py-1 rounded transition-colors"
              >
                Marcar conferido
              </button>
            </div>

          </div>

          <!-- Ações -->
          <div class="p-4 border-t border-slate-200 space-y-2">

            <div class="grid grid-cols-2 gap-2">
              <button
                @click="abrirModalLabExterno(os)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-1.5 px-3 rounded transition-colors"
                title="Informar o pedido feito ao laboratório externo"
              >
                Pedido ao laboratório
              </button>

              <button
                @click="avancarEtapa(os.id || os.Id, 'EM_MONTAGEM')"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-1.5 px-3 rounded transition-colors"
                title="Marcar lente como recebida e em montagem"
              >
                Em montagem
              </button>
            </div>

            <button
              @click="avancarEtapa(os.id || os.Id, 'PRONTO_RETIRADA', true)"
              class="w-full bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium py-2 rounded transition-colors"
            >
              Liberar para retirada
            </button>

            <div class="flex items-center justify-between pt-1 text-sm">
              <Link :href="`/ordens?busca=${os.numeroOS || os.NumeroOS}`" class="text-marca-700 hover:underline">
                Ver OS
              </Link>
              <a :href="`/ordens/${os.id || os.Id}/carne`" target="_blank" class="text-marca-700 hover:underline">
                Carnê
              </a>
            </div>

          </div>
        </div>
      </div>

      <!-- Modal: pedido ao laboratório externo -->
      <div v-if="modalLabAberto && osSelecionadaLab" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md border border-slate-200 shadow-lg max-w-md w-full p-5 space-y-4 animate-fadeIn">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900 tabular-nums">Pedido ao laboratório — OS {{ osSelecionadaLab.numeroOS || osSelecionadaLab.NumeroOS }}</h3>
              <p class="text-xs text-slate-600">Surfaçagem ou tratamento externo</p>
            </div>
            <button @click="modalLabAberto = false" class="text-slate-500 hover:text-slate-800 text-lg">×</button>
          </div>

          <div class="space-y-4 text-sm">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório *</label>
              <select v-model="formLab.laboratorio" class="w-full rounded border-slate-300 text-sm">
                <option value="Essilor">Essilor (Varilux / Crizal)</option>
                <option value="Hoya">Hoya (MiyoSmart / BlueControl)</option>
                <option value="Zeiss">Carl Zeiss Vision</option>
                <option value="Rodenstock">Rodenstock</option>
                <option value="Laboratório Regional / Local">Laboratório Regional / Local</option>
                <option value="Laboratório Próprio">Laboratório Próprio</option>
              </select>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nº do pedido no laboratório *</label>
              <input
                v-model="formLab.numeroPedido"
                type="text"
                placeholder="Ex.: 8847291"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
              />
            </div>
          </div>

          <div class="flex justify-end gap-2 border-t border-slate-200 pt-4">
            <button @click="modalLabAberto = false" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
              Cancelar
            </button>
            <button
              @click="salvarPedidoLabExterno"
              class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Salvar pedido
            </button>
          </div>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { router, Link } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  Ordens: Array,
  ordens: Array,
  FilaMontagem: Array,
  filaMontagem: Array
})

const listaTotalOrdens = computed(() => {
  return props.Ordens ?? props.ordens ?? props.FilaMontagem ?? props.filaMontagem ?? []
})

const filtroEtapa = ref('TODAS')

const abasEtapa = [
  { id: 'TODAS', nome: 'Todas', icone: '' },
  { id: 'BALCAO', nome: 'Aguardando', icone: '' },
  { id: 'LABORATORIO_EXTERNO', nome: 'Laboratório externo', icone: '' },
  { id: 'EM_MONTAGEM', nome: 'Em montagem', icone: '' },
  { id: 'PRONTO_RETIRADA', nome: 'Pronto para retirada', icone: '' }
]

const contarOrdensPorEtapa = (etapaId) => {
  if (etapaId === 'TODAS') return listaTotalOrdens.value.length
  return listaTotalOrdens.value.filter(o => {
    const e = (o.etapaLaboratorio || o.EtapaLaboratorio || 'BALCAO').toUpperCase()
    if (etapaId === 'PRONTO_RETIRADA') return e === 'PRONTO_RETIRADA' || e === 'PRONTA'
    return e === etapaId
  }).length
}

const ordensFiltradas = computed(() => {
  if (filtroEtapa.value === 'TODAS') return listaTotalOrdens.value
  return listaTotalOrdens.value.filter(o => {
    const e = (o.etapaLaboratorio || o.EtapaLaboratorio || 'BALCAO').toUpperCase()
    if (filtroEtapa.value === 'PRONTO_RETIRADA') return e === 'PRONTO_RETIRADA' || e === 'PRONTA'
    return e === filtroEtapa.value
  })
})

const formatGrau = (valor) => {
  if (valor === undefined || valor === null || valor === '') return '0.00'
  const num = Number(valor)
  return isNaN(num) ? '0.00' : num.toFixed(2)
}

const formatarEtapa = (etapa) => {
  const e = (etapa || 'BALCAO').toUpperCase()
  if (e === 'BALCAO') return 'Aguardando início'
  if (e === 'LABORATORIO_EXTERNO') return 'Laboratório externo'
  if (e === 'EM_MONTAGEM') return 'Em montagem'
  if (e === 'PRONTO_RETIRADA' || e === 'PRONTA') return 'Pronto para retirada'
  return etapa
}

const obterCorEtapa = (etapa) => {
  const e = (etapa || 'BALCAO').toUpperCase()
  if (e === 'LABORATORIO_EXTERNO') return 'bg-sky-50 text-sky-800'
  if (e === 'EM_MONTAGEM') return 'bg-slate-100 text-slate-700'
  if (e === 'PRONTO_RETIRADA' || e === 'PRONTA') return 'bg-emerald-50 text-emerald-800'
  return 'bg-amber-50 text-amber-800'
}

// Modal Lab Externo
const modalLabAberto = ref(false)
const osSelecionadaLab = ref(null)
const formLab = ref({
  laboratorio: 'Essilor',
  numeroPedido: ''
})

const abrirModalLabExterno = (os) => {
  osSelecionadaLab.value = os
  formLab.value.laboratorio = os.laboratorioParceiro || os.LaboratorioParceiro || 'Essilor'
  formLab.value.numeroPedido = os.numeroPedidoLaboratorio || os.NumeroPedidoLaboratorio || ''
  modalLabAberto.value = true
}

const salvarPedidoLabExterno = async () => {
  if (!osSelecionadaLab.value) return
  const id = osSelecionadaLab.value.id || osSelecionadaLab.value.Id
  
  try {
    const res = await fetch(`/laboratorio/${id}/avancar-etapa`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        novaEtapa: 'LABORATORIO_EXTERNO',
        laboratorioParceiro: formLab.value.laboratorio,
        numeroPedidoLab: formLab.value.numeroPedido
      })
    })
    if (res.ok) {
      modalLabAberto.value = false
      router.reload({ preserveScroll: true })
    }
  } catch (e) {
    alert('Erro ao registrar envio ao laboratório: ' + e)
  }
}

const avancarEtapa = async (id, novaEtapa, conferirLensometro = false) => {
  try {
    const res = await fetch(`/laboratorio/${id}/avancar-etapa`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        novaEtapa,
        conferidoLensometro: conferirLensometro
      })
    })
    if (res.ok) {
      router.reload({ preserveScroll: true })
    }
  } catch (e) {
    alert('Erro ao atualizar etapa: ' + e)
  }
}

const marcarLensometriaOk = async (id) => {
  try {
    const res = await fetch(`/laboratorio/${id}/avancar-etapa`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        novaEtapa: 'EM_MONTAGEM',
        conferidoLensometro: true
      })
    })
    if (res.ok) {
      router.reload({ preserveScroll: true })
    }
  } catch (e) {
    alert('Erro ao validar lensometria: ' + e)
  }
}
</script>
