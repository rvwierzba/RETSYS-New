<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">

      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-4">
        <div>
          <p class="text-sm text-slate-600">Histórico do cliente</p>
          <h1 class="text-xl font-semibold text-slate-900">
            {{ infoCliente.nome }}
          </h1>
          <p class="text-sm text-slate-600 mt-1 tabular-nums">
            CPF: {{ infoCliente.cpf }} · WhatsApp: {{ infoCliente.telefone || 'Não informado' }} · Convênio: {{ infoCliente.convenio || 'Particular' }}
          </p>
        </div>
        
        <div class="flex items-end gap-4">
          <div class="text-left md:text-right">
            <span class="text-xs text-slate-600 block">Total comprado (ficha antiga + sistema)</span>
            <p class="text-2xl font-semibold text-slate-900 tabular-nums">
              R$ {{ formatarMoeda(props.totalGasto ?? props.TotalGasto) }}
            </p>
          </div>
          <Link :href="`/clientes/${infoCliente.id}/receitas`" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">Ficha clínica</Link>
        </div>
      </div>

      <div v-if="infoCliente.dataUltimaCompra || infoCliente.valorGasto || infoCliente.numeroOsAntiga" class="bg-white border border-slate-200 rounded-md p-5 space-y-4">
        <div class="flex items-center justify-between border-b border-slate-200 pb-2">
          <h3 class="text-base font-semibold text-slate-900">Ficha antiga (papel)</h3>
          <span v-if="infoCliente.numeroOsAntiga" class="text-sm tabular-nums text-slate-600">
            OS antiga nº {{ infoCliente.numeroOsAntiga }}
          </span>
        </div>
        
        <dl class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 text-sm">
          <div>
            <dt class="text-xs text-slate-600">Nº da OS / ficha</dt>
            <dd class="font-medium text-slate-900 tabular-nums">{{ infoCliente.numeroOsAntiga || 'Não informado' }}</dd>
          </div>
          <div>
            <dt class="text-xs text-slate-600">Último produto</dt>
            <dd class="font-medium text-slate-900">{{ infoCliente.produtoAdquirido || 'Não informado' }}</dd>
          </div>
          <div>
            <dt class="text-xs text-slate-600">Valor gasto</dt>
            <dd class="font-medium text-slate-900 tabular-nums">R$ {{ formatarMoeda(infoCliente.valorGasto) }}</dd>
          </div>
          <div>
            <dt class="text-xs text-slate-600">Data da última compra</dt>
            <dd class="font-medium text-slate-900 tabular-nums">{{ formatarData(infoCliente.dataUltimaCompra) }}</dd>
          </div>
        </dl>

        <div class="border-t border-slate-200 pt-4 space-y-2">
          <p class="text-sm font-medium text-slate-900">Último grau registrado na ficha</p>
          <div class="grid grid-cols-2 gap-4 tabular-nums text-sm text-slate-700">
            <div>
              <p class="text-xs font-medium text-slate-600 mb-1">Olho direito (OD)</p>
              <p>Esférico: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOdEsferico?.toFixed(2) ?? '0.00' }}</span></p>
              <p>Cilíndrico: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOdCilindrico?.toFixed(2) ?? '0.00' }}</span></p>
              <p>Eixo: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOdEixo ?? '0' }}°</span></p>
              <p class="text-xs text-slate-600 mt-1">DNP OD: {{ infoCliente.ultimaDnpOd ?? 0 }} mm</p>
            </div>
            <div>
              <p class="text-xs font-medium text-slate-600 mb-1">Olho esquerdo (OE)</p>
              <p>Esférico: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOeEsferico?.toFixed(2) ?? '0.00' }}</span></p>
              <p>Cilíndrico: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOeCilindrico?.toFixed(2) ?? '0.00' }}</span></p>
              <p>Eixo: <span class="font-medium text-slate-900">{{ infoCliente.ultimaOeEixo ?? '0' }}°</span></p>
              <p class="text-xs text-slate-600 mt-1">DNP OE: {{ infoCliente.ultimaDnpOe ?? 0 }} mm</p>
            </div>
          </div>
          <p v-if="infoCliente.ultimaAdicao" class="text-sm text-slate-700 tabular-nums">
            Adição: +{{ infoCliente.ultimaAdicao.toFixed(2) }}
          </p>
        </div>
      </div>

      <div class="space-y-3">
        <h3 class="text-base font-semibold text-slate-900">Ordens de serviço</h3>

        <div v-if="listaOsMapeada.length === 0" class="text-center py-10 bg-white rounded-md border border-slate-200 text-slate-600 text-sm">
          Nenhuma ordem de serviço emitida no sistema para este cliente.
        </div>

        <div v-else class="space-y-3">
          <div 
            v-for="os in listaOsMapeada" 
            :key="os.numeroOS" 
            class="bg-white p-5 rounded-md border border-slate-200 space-y-3"
          >

            <div class="flex flex-col sm:flex-row sm:items-start sm:justify-between gap-2 border-b border-slate-200 pb-3">
              <div>
                <span class="text-sm font-semibold text-slate-900 tabular-nums">
                  {{ os.numeroOS }}
                </span>
                <p class="text-sm text-slate-700">
                  Lente: {{ os.tipoLente || 'Não informada' }}
                </p>
              </div>
              
              <div class="text-sm sm:text-right">
                <p class="text-xs text-slate-600 tabular-nums">{{ os.dataVenda }}</p>
                <p class="font-semibold text-slate-900 tabular-nums">R$ {{ formatarMoeda(os.valorTotal) }}</p>
              </div>
            </div>

            <div class="space-y-2">
              <div class="flex items-center justify-between">
                <p class="text-xs font-medium text-slate-600">Receita registrada na OS</p>
                <span class="text-xs bg-slate-100 text-slate-700 px-1.5 py-0.5 rounded font-medium">
                  {{ rotuloStatus(os.status) }}
                </span>
              </div>
              
              <div class="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm tabular-nums text-slate-700">
                <div class="space-y-0.5">
                  <p class="text-xs font-medium text-slate-600">Longe</p>
                  <p>OD (esf/cil): <span class="font-medium text-slate-900">{{ os.odEsferico }} / {{ os.odCilindrico }}</span></p>
                  <p>OE (esf/cil): <span class="font-medium text-slate-900">{{ os.oeEsferico }} / {{ os.oeCilindrico }}</span></p>
                </div>

                <div class="space-y-0.5">
                  <p class="text-xs font-medium text-slate-600">Perto <span class="font-normal">(adição +{{ os.adicao }})</span></p>
                  <p>OD (esférico): <span class="font-medium text-slate-900">{{ os.esfericoPertoDireito }}</span></p>
                  <p>OE (esférico): <span class="font-medium text-slate-900">{{ os.esfericoPertoEsquerdo }}</span></p>
                </div>
              </div>
            </div>

            <p class="text-xs text-slate-600">
              Responsável técnico: {{ os.medico ? 'Dr(a). ' + os.medico : 'Não informado' }}
            </p>
          </div>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { rotuloStatus } from '../../utils/status.js'
import { computed } from 'vue'
import { Link } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  cliente: Object, Cliente: Object,
  historico: Array, Historico: Array,
  TotalGasto: Number, totalGasto: Number // Prop consolidada oficial enviada pelo controlador
})

// Normalizações defensivas contra flutuações de propriedades no payload JSON
const infoCliente = computed(() => props.Cliente ?? props.cliente ?? {})
const listaOsMapeada = computed(() => {
  const bruta = props.Historico ?? props.historico ?? []
  return bruta.map(os => ({
    numeroOS: os.NumeroOS ?? os.numeroOS,
    dataVenda: formatarData(os.DataVenda ?? os.dataVenda),
    medico: os.Medico ?? os.medico,
    valorTotal: os.ValorTotal ?? os.valorTotal ?? 0,
    status: os.Status ?? os.status,
    tipoLente: os.TipoLente ?? os.tipoLente,
    odEsferico: Number(os.odEsferico ?? 0).toFixed(2),
    odCilindrico: Number(os.odCilindrico ?? 0).toFixed(2),
    oeEsferico: Number(os.oeEsferico ?? 0).toFixed(2),
    oeCilindrico: Number(os.oeCilindrico ?? 0).toFixed(2),
    adicao: Number(os.adicao ?? 0).toFixed(2),
    esfericoPertoDireito: Number(os.odEsfericoPerto ?? (Number(os.odEsferico ?? 0) + Number(os.adicao ?? 0))).toFixed(2),
    esfericoPertoEsquerdo: Number(os.oeEsfericoPerto ?? (Number(os.oeEsferico ?? 0) + Number(os.adicao ?? 0))).toFixed(2)
  }))
})

const formatarMoeda = (valor) => {
  if (valor === undefined || valor === null) return '0,00'
  return Number(valor).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const formatarData = (dataRaw) => {
  if (!dataRaw) return '--/--/----'
  return new Date(dataRaw).toLocaleDateString('pt-BR')
}
</script>