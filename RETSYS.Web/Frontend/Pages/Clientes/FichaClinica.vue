<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">
      
      <!-- Voltar e Cabeçalho do Paciente -->
      <div>
        <a href="/clientes" class="text-sm text-marca-700 hover:underline">
          ← Clientes
        </a>
      </div>

      <div class="flex flex-col md:flex-row justify-between items-start md:items-end gap-4">
        <div>
          <p class="text-sm text-slate-600">Ficha clínica</p>
          <h1 class="text-xl font-semibold text-slate-900">{{ (Cliente || cliente)?.nome }}</h1>
          <p class="text-sm text-slate-600 mt-0.5 flex flex-wrap items-center gap-x-3 tabular-nums">
            <span>CPF: {{ (Cliente || cliente)?.cpf || 'Não informado' }}</span>
            <span>{{ (Cliente || cliente)?.telefone || 'Sem telefone' }}</span>
            <span v-if="(Cliente || cliente)?.idade">{{ (Cliente || cliente)?.idade }} anos ({{ (Cliente || cliente)?.dataNascimento }})</span>
            <span>{{ (Cliente || cliente)?.endereco || 'Endereço não informado' }}</span>
          </p>
        </div>

        <div class="flex items-center gap-3 w-full md:w-auto">
          <button
            @click="abrirModalNovaReceita"
            class="flex-1 md:flex-initial bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Nova receita
          </button>
        </div>
      </div>

      <!-- Histórico de Receitas / Dioptrias -->
      <div class="space-y-3">
        <div class="flex items-center justify-between">
          <h2 class="text-base font-semibold text-slate-900">Receitas ({{ (Receitas || receitas)?.length || 0 }})</h2>
        </div>

        <div v-if="!(Receitas || receitas) || (Receitas || receitas).length === 0" class="text-center py-12 bg-white rounded-md border border-slate-200">
          <p class="text-sm font-medium text-slate-900">Nenhuma receita cadastrada para este cliente.</p>
          <p class="text-sm text-slate-600 mt-1">Use "Nova receita" para registrar a primeira.</p>
        </div>

        <div v-else class="space-y-4">
          <div
            v-for="(rec, index) in (Receitas || receitas)"
            :key="rec.id || rec.Id"
            class="bg-white rounded-md border border-slate-200 overflow-hidden"
          >
            <!-- Topo do Card de Receita -->
            <div class="border-b border-slate-200 px-5 py-3 flex flex-wrap items-center justify-between gap-3">
              <div class="flex items-center gap-3">
                <span class="text-sm font-semibold text-slate-900 tabular-nums">
                  Exame {{ (Receitas || receitas).length - index }}
                </span>
                <div>
                  <p class="text-sm text-slate-900 tabular-nums">Data do exame: {{ rec.dataExame || rec.DataExame }}</p>
                  <p class="text-xs text-slate-600">
                    Profissional: {{ rec.medicoNome || rec.MedicoNome || 'Não informado' }} 
                    <span v-if="rec.medicoCrm || rec.MedicoCrm">({{ rec.medicoCrm || rec.MedicoCrm }})</span>
                  </p>
                </div>
              </div>

              <div class="flex items-center gap-2">
                <span v-if="rec.dataValidade || rec.DataValidade" class="text-xs text-slate-600 tabular-nums">
                  Validade: {{ rec.dataValidade || rec.DataValidade }}
                </span>
                <a
                  :href="`/ordens/nova?clienteId=${(Cliente || cliente)?.id}&receitaId=${rec.id || rec.Id}`"
                  class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-3 py-1.5 rounded transition-colors"
                >
                  Emitir OS com esta receita
                </a>
              </div>
            </div>

            <!-- Tabela Refrativa Óptica Padrão -->
            <div class="p-5">
              <div class="overflow-x-auto">
                <table class="w-full text-center border border-slate-200 text-sm">
                  <thead class="bg-slate-50 text-slate-600 font-medium text-xs">
                    <tr>
                      <th class="py-2 px-3 border-r border-slate-200 text-left">Olho</th>
                      <th class="py-2 px-3 border-r border-slate-200">Esférico (longe)</th>
                      <th class="py-2 px-3 border-r border-slate-200">Cilíndrico</th>
                      <th class="py-2 px-3 border-r border-slate-200">Eixo</th>
                      <th class="py-2 px-3 border-r border-slate-200">Adição</th>
                      <th class="py-2 px-3 border-r border-slate-200">Esf. perto</th>
                      <th class="py-2 px-3 border-r border-slate-200">DNP (mm)</th>
                      <th class="py-2 px-3">Altura (mm)</th>
                    </tr>
                  </thead>
                  <tbody class="divide-y divide-slate-200 tabular-nums text-slate-800">
                    <tr>
                      <td class="py-2 px-3 border-r border-slate-200 font-medium text-left text-slate-900">
                        OD (Direito)
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200 font-medium text-slate-900">
                        {{ formatGrau(rec.odEsferico ?? rec.OdEsferico) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ formatGrau(rec.odCilindrico ?? rec.OdCilindrico) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ (rec.odEixo ?? rec.OdEixo) ? (rec.odEixo ?? rec.OdEixo) + '°' : '-' }}
                      </td>
                      <td rowspan="2" class="py-2 px-3 border-r border-slate-200 font-medium text-slate-900 align-middle">
                        {{ rec.adicao || rec.Adicao ? '+' + formatGrau(rec.adicao || rec.Adicao) : '-' }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200 text-slate-800">
                        {{ formatGrau(rec.odEsfericoPerto ?? rec.OdEsfericoPerto) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ rec.odDnp ?? rec.OdDnp ?? '-' }}
                      </td>
                      <td class="py-2 px-3">
                        {{ rec.odAltura ?? rec.OdAltura ?? '-' }}
                      </td>
                    </tr>
                    <tr>
                      <td class="py-2 px-3 border-r border-slate-200 font-medium text-left text-slate-900">
                        OE (Esquerdo)
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200 font-medium text-slate-900">
                        {{ formatGrau(rec.oeEsferico ?? rec.OeEsferico) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ formatGrau(rec.oeCilindrico ?? rec.OeCilindrico) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ (rec.oeEixo ?? rec.OeEixo) ? (rec.oeEixo ?? rec.OeEixo) + '°' : '-' }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200 text-slate-800">
                        {{ formatGrau(rec.oeEsfericoPerto ?? rec.OeEsfericoPerto) }}
                      </td>
                      <td class="py-2 px-3 border-r border-slate-200">
                        {{ rec.oeDnp ?? rec.OeDnp ?? '-' }}
                      </td>
                      <td class="py-2 px-3">
                        {{ rec.oeAltura ?? rec.OeAltura ?? '-' }}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>

              <!-- Observações / Clínica -->
              <div v-if="rec.observacoes || rec.Observacoes" class="mt-3 text-sm text-slate-700">
                <span class="font-medium text-slate-900">Observações:</span> {{ rec.observacoes || rec.Observacoes }}
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Modal de Nova Receita -->
      <div v-if="modalAberto" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md max-w-4xl w-full p-5 space-y-5 max-h-[90vh] overflow-y-auto shadow-lg">
          <div class="flex justify-between items-center border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900">Nova receita</h3>
              <p class="text-xs text-slate-600">Graus de longe e perto, DNP e altura.</p>
            </div>
            <button @click="modalAberto = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarReceita" class="space-y-5">
            <!-- Dados do Médico / Exame -->
            <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Data da consulta *</label>
                <input v-model="formReceita.dataPrescricao" type="date" required class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Médico / optometrista</label>
                <input v-model="formReceita.medicoOptometrista" type="text" placeholder="Dr(a). Nome" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CRM / CROO</label>
                <input v-model="formReceita.crmCroo" type="text" placeholder="Ex.: CRM-SP 12345" class="w-full rounded text-sm" />
              </div>
            </div>

            <!-- Grade Refrativa (OD e OE) -->
            <div class="space-y-4">
              <h4 class="font-semibold text-slate-900 text-sm">Graus</h4>

              <!-- Olho Direito -->
              <div class="space-y-2">
                <p class="font-medium text-slate-900 text-sm">Olho direito (OD)</p>
                <div class="grid grid-cols-2 md:grid-cols-5 gap-3">
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Esférico longe</label>
                    <input v-model.number="formReceita.odEsferico" type="number" step="0.25" placeholder="0.00" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Cilíndrico</label>
                    <input v-model.number="formReceita.odCilindrico" type="number" step="0.25" placeholder="0.00" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Eixo (°)</label>
                    <input v-model.number="formReceita.odEixo" type="number" min="0" max="180" placeholder="0" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">DNP OD (mm)</label>
                    <input v-model.number="formReceita.dnpOd" type="number" step="0.5" placeholder="31.5" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Altura OD (mm)</label>
                    <input v-model.number="formReceita.alturaOd" type="number" step="0.5" placeholder="18.0" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                </div>
              </div>

              <!-- Olho Esquerdo -->
              <div class="space-y-2">
                <p class="font-medium text-slate-900 text-sm">Olho esquerdo (OE)</p>
                <div class="grid grid-cols-2 md:grid-cols-5 gap-3">
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Esférico longe</label>
                    <input v-model.number="formReceita.oeEsferico" type="number" step="0.25" placeholder="0.00" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Cilíndrico</label>
                    <input v-model.number="formReceita.oeCilindrico" type="number" step="0.25" placeholder="0.00" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Eixo (°)</label>
                    <input v-model.number="formReceita.oeEixo" type="number" min="0" max="180" placeholder="0" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">DNP OE (mm)</label>
                    <input v-model.number="formReceita.dnpOe" type="number" step="0.5" placeholder="31.5" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-slate-600 mb-1">Altura OE (mm)</label>
                    <input v-model.number="formReceita.alturaOe" type="number" step="0.5" placeholder="18.0" class="w-full rounded text-sm tabular-nums text-center" />
                  </div>
                </div>
              </div>

              <!-- Adição e Perto -->
              <div class="border-t border-slate-200 pt-4 grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Adição (perto)</label>
                  <input v-model.number="formReceita.adicao" type="number" step="0.25" placeholder="+2.00" class="w-full rounded text-sm tabular-nums text-center" />
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">OD esférico perto</label>
                  <input v-model.number="formReceita.odEsfericoPerto" type="number" step="0.25" placeholder="Auto ou manual" class="w-full rounded text-sm tabular-nums text-center" />
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">OE esférico perto</label>
                  <input v-model.number="formReceita.oeEsfericoPerto" type="number" step="0.25" placeholder="Auto ou manual" class="w-full rounded text-sm tabular-nums text-center" />
                </div>
              </div>
            </div>

            <!-- Observações -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Observações</label>
              <textarea v-model="formReceita.observacoes" rows="2" placeholder="Ex.: sensível a reflexos, indicado antirreflexo ou filtro azul" class="w-full rounded text-sm"></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-4 border-t border-slate-200">
              <button @click="modalAberto = false" type="button" class="px-4 py-2 rounded bg-white border border-slate-300 text-slate-700 text-sm font-medium hover:bg-slate-50">
                Cancelar
              </button>
              <button type="submit" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium transition-colors">
                Salvar receita
              </button>
            </div>
          </form>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  Cliente: Object,
  cliente: Object,
  Receitas: Array,
  receitas: Array
})

const modalAberto = ref(false)

const formReceita = reactive({
  dataPrescricao: new Date().toISOString().substring(0, 10),
  medicoOptometrista: '',
  crmCroo: '',
  odEsferico: 0,
  odCilindrico: 0,
  odEixo: 0,
  dnpOd: 31,
  alturaOd: 18,
  oeEsferico: 0,
  oeCilindrico: 0,
  oeEixo: 0,
  dnpOe: 31,
  alturaOe: 18,
  adicao: null,
  odEsfericoPerto: null,
  oeEsfericoPerto: null,
  observacoes: ''
})

const abrirModalNovaReceita = () => {
  modalAberto.value = true
}

const salvarReceita = () => {
  const clienteId = props.Cliente?.id || props.Cliente?.Id || props.cliente?.id || props.cliente?.Id
  // Nomes esperados pelo backend (ReceitaInputDto)
  const payload = {
    dataExame: formReceita.dataPrescricao || null,
    medicoNome: formReceita.medicoOptometrista,
    medicoCrm: formReceita.crmCroo,
    odEsferico: formReceita.odEsferico,
    odCilindrico: formReceita.odCilindrico,
    odEixo: formReceita.odEixo,
    odDnp: formReceita.dnpOd,
    odAltura: formReceita.alturaOd,
    oeEsferico: formReceita.oeEsferico,
    oeCilindrico: formReceita.oeCilindrico,
    oeEixo: formReceita.oeEixo,
    oeDnp: formReceita.dnpOe,
    oeAltura: formReceita.alturaOe,
    adicao: formReceita.adicao,
    observacoes: formReceita.observacoes
  }
  router.post(`/clientes/${clienteId}/receitas`, payload, {
    preserveScroll: true,
    onSuccess: () => {
      modalAberto.value = false
    }
  })
}

const formatGrau = (valor) => {
  if (valor === undefined || valor === null || valor === '') return '0.00'
  const num = Number(valor)
  return num > 0 ? `+${num.toFixed(2)}` : num.toFixed(2)
}
</script>

