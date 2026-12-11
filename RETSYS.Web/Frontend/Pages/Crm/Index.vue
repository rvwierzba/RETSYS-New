<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Retorno de clientes</h1>
          <p class="text-sm text-slate-600">
            Contatos pelo WhatsApp: retorno de 1 ano, acompanhamento de adaptação e aniversariantes do mês.
          </p>
        </div>

        <div class="text-sm text-slate-600">
          Total de contatos: <span class="font-semibold text-slate-900 tabular-nums">{{ totalContatos }}</span>
        </div>
      </div>

      <!-- Abas -->
      <div class="flex items-center gap-1 border-b border-slate-200 overflow-x-auto text-sm">
        <button
          @click="abaAtiva = 'recall'"
          :class="[
            'px-3 py-2 -mb-px border-b-2 transition-colors shrink-0 flex items-center gap-2',
            abaAtiva === 'recall'
              ? 'border-marca-700 text-marca-800 font-medium'
              : 'border-transparent text-slate-600 hover:text-slate-900'
          ]"
        >
          <span>Retorno de 1 ano</span>
          <span class="px-1.5 py-0.5 rounded text-xs font-medium tabular-nums" :class="abaAtiva === 'recall' ? 'bg-marca-50 text-marca-800' : 'bg-slate-100 text-slate-600'">
            {{ recallList.length }}
          </span>
        </button>

        <button
          @click="abaAtiva = 'posvenda'"
          :class="[
            'px-3 py-2 -mb-px border-b-2 transition-colors shrink-0 flex items-center gap-2',
            abaAtiva === 'posvenda'
              ? 'border-marca-700 text-marca-800 font-medium'
              : 'border-transparent text-slate-600 hover:text-slate-900'
          ]"
        >
          <span>Pós-venda (adaptação)</span>
          <span class="px-1.5 py-0.5 rounded text-xs font-medium tabular-nums" :class="abaAtiva === 'posvenda' ? 'bg-marca-50 text-marca-800' : 'bg-slate-100 text-slate-600'">
            {{ posVendaList.length }}
          </span>
        </button>

        <button
          @click="abaAtiva = 'aniversariantes'"
          :class="[
            'px-3 py-2 -mb-px border-b-2 transition-colors shrink-0 flex items-center gap-2',
            abaAtiva === 'aniversariantes'
              ? 'border-marca-700 text-marca-800 font-medium'
              : 'border-transparent text-slate-600 hover:text-slate-900'
          ]"
        >
          <span>Aniversariantes do mês</span>
          <span class="px-1.5 py-0.5 rounded text-xs font-medium tabular-nums" :class="abaAtiva === 'aniversariantes' ? 'bg-marca-50 text-marca-800' : 'bg-slate-100 text-slate-600'">
            {{ aniversariantesList.length }}
          </span>
        </button>
      </div>

      <!-- Aba 1: retorno de 1 ano -->
      <div v-show="abaAtiva === 'recall'" class="space-y-3">
        <p class="text-sm text-slate-600">
          Clientes cujo exame de vista completou ou está completando 1 ano (entre 300 e 480 dias). Envie o convite para uma nova avaliação.
        </p>

        <div v-if="recallList.length === 0" class="text-center py-10 bg-white rounded-md border border-slate-200 text-slate-500 text-sm">
          Nenhum cliente no período de retorno de 1 ano nesta loja.
        </div>

        <div v-else class="bg-white rounded-md border border-slate-200 overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Telefone</th>
                <th class="py-2 px-3 font-medium">Data do exame</th>
                <th class="py-2 px-3 font-medium">Médico</th>
                <th class="py-2 px-3 font-medium">Último grau</th>
                <th class="py-2 px-3 font-medium text-right">Dias</th>
                <th class="py-2 px-3 font-medium text-right"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="cli in recallList"
                :key="cli.id || cli.Id"
                class="hover:bg-slate-50"
              >
                <td class="py-2 px-3 font-medium text-slate-900">{{ cli.nome || cli.Nome }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.telefone || cli.Telefone || 'Sem telefone' }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.dataExame || cli.DataExame }}</td>
                <td class="py-2 px-3 text-slate-700"><span v-if="cli.medicoNome">{{ cli.medicoNome }}</span></td>
                <td class="py-2 px-3 text-slate-700 tabular-nums"><span v-if="cli.ultimoOdEsferico">OD {{ cli.ultimoOdEsferico }} / OE {{ cli.ultimoOeEsferico }}</span></td>
                <td class="py-2 px-3 text-right text-slate-700 tabular-nums">
                  {{ cli.diasPassados || cli.DiasPassados }}
                </td>
                <td class="py-2 px-3 text-right">
                  <button
                    @click="abrirModalDisparo(cli, 'recall')"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-1 px-3 rounded transition-colors whitespace-nowrap"
                  >
                    <span>Enviar convite</span>
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Aba 2: pós-venda / adaptação -->
      <div v-show="abaAtiva === 'posvenda'" class="space-y-3">
        <p class="text-sm text-slate-600">
          Clientes que retiraram os óculos entre 7 e 45 dias atrás. Pergunte sobre o conforto visual e ofereça ajuste de plaquetas e hastes.
        </p>

        <div v-if="posVendaList.length === 0" class="text-center py-10 bg-white rounded-md border border-slate-200 text-slate-500 text-sm">
          Nenhum cliente no período de pós-venda hoje.
        </div>

        <div v-else class="bg-white rounded-md border border-slate-200 overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Telefone</th>
                <th class="py-2 px-3 font-medium">OS</th>
                <th class="py-2 px-3 font-medium">Retirado em</th>
                <th class="py-2 px-3 font-medium text-right">Dias desde a entrega</th>
                <th class="py-2 px-3 font-medium text-right"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="cli in posVendaList"
                :key="cli.id || cli.Id"
                class="hover:bg-slate-50"
              >
                <td class="py-2 px-3 font-medium text-slate-900">{{ cli.nome || cli.Nome }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.telefone || cli.Telefone }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.numeroOS || cli.NumeroOS }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.dataEntrega || cli.DataEntrega }}</td>
                <td class="py-2 px-3 text-right text-slate-700 tabular-nums">{{ cli.diasEntrega || cli.DiasEntrega }}</td>
                <td class="py-2 px-3 text-right">
                  <button
                    @click="abrirModalDisparo(cli, 'posvenda')"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-1 px-3 rounded transition-colors whitespace-nowrap"
                  >
                    <span>Perguntar sobre adaptação</span>
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Aba 3: aniversariantes -->
      <div v-show="abaAtiva === 'aniversariantes'" class="space-y-3">
        <p class="text-sm text-slate-600">
          Aniversariantes do mês atual. Envie os parabéns e, se quiser, ofereça uma condição especial em solares ou lentes.
        </p>

        <div v-if="aniversariantesList.length === 0" class="text-center py-10 bg-white rounded-md border border-slate-200 text-slate-500 text-sm">
          Nenhum aniversariante registrado neste mês.
        </div>

        <div v-else class="bg-white rounded-md border border-slate-200 overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead>
              <tr class="border-b border-slate-200 text-xs text-slate-600">
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Telefone</th>
                <th class="py-2 px-3 font-medium">Nascimento</th>
                <th class="py-2 px-3 font-medium">Aniversário</th>
                <th class="py-2 px-3 font-medium text-right"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="cli in aniversariantesList"
                :key="cli.id || cli.Id"
                class="hover:bg-slate-50"
              >
                <td class="py-2 px-3 font-medium text-slate-900">{{ cli.nome || cli.Nome }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.telefone || cli.Telefone }}</td>
                <td class="py-2 px-3 text-slate-700 tabular-nums">{{ cli.dataNascimento || cli.DataNascimento }}</td>
                <td class="py-2 px-3">
                  <span :class="cli.ehHoje || cli.EhHoje ? 'bg-sky-50 text-sky-800 font-medium px-1.5 py-0.5 rounded' : 'text-slate-700'" class="text-xs tabular-nums">
                    {{ cli.ehHoje || cli.EhHoje ? 'Hoje' : `Dia ${cli.diaAniversario || cli.DiaAniversario}` }}
                  </span>
                </td>
                <td class="py-2 px-3 text-right">
                  <button
                    @click="abrirModalDisparo(cli, 'aniversario')"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium py-1 px-3 rounded transition-colors whitespace-nowrap"
                  >
                    <span>Enviar parabéns</span>
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Modal: conferir e enviar mensagem de WhatsApp -->
      <div v-if="modalDisparoAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4 animate-fadeIn">
        <div class="bg-white rounded-md border border-slate-200 shadow-lg max-w-lg w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">
              Enviar pelo WhatsApp
            </h3>
            <button @click="modalDisparoAberta = false" class="text-slate-500 hover:text-slate-800 text-lg">×</button>
          </div>

          <div v-if="clienteDisparo" class="space-y-4 text-sm">
            <dl class="grid grid-cols-[auto,1fr] gap-x-3 gap-y-1">
              <dt class="text-slate-600">Cliente</dt>
              <dd class="text-slate-900">{{ clienteDisparo.nome || clienteDisparo.Nome }}</dd>
              <dt class="text-slate-600">WhatsApp</dt>
              <dd class="text-slate-900 tabular-nums">{{ clienteDisparo.telefone || clienteDisparo.Telefone || 'Sem telefone informado' }}</dd>
            </dl>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Mensagem (pode ser editada)</label>
              <textarea
                v-model="mensagemDisparoEditavel"
                rows="5"
                class="w-full rounded border-slate-300 text-sm"
              ></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button @click="modalDisparoAberta = false" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
                Cancelar
              </button>
              <button
                @click="confirmarEnvioWhatsApp"
                class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
              >
                <span>Abrir no WhatsApp</span>
              </button>
            </div>
          </div>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  ListaRecall: Array, listaRecall: Array,
  RecallClientes: Array, recallClientes: Array,
  ListaPosVenda: Array, listaPosVenda: Array,
  PosVendaClientes: Array, posVendaClientes: Array,
  ListaAniversariantes: Array, listaAniversariantes: Array,
  Aniversariantes: Array, aniversariantes: Array,
  NomeLoja: String, nomeLoja: String
})

const abaAtiva = ref('recall')

const recallList = computed(() => props.ListaRecall || props.listaRecall || props.RecallClientes || props.recallClientes || [])
const posVendaList = computed(() => props.ListaPosVenda || props.listaPosVenda || props.PosVendaClientes || props.posVendaClientes || [])
const aniversariantesList = computed(() => props.ListaAniversariantes || props.listaAniversariantes || props.Aniversariantes || props.aniversariantes || [])

const totalContatos = computed(() => {
  return recallList.value.length + posVendaList.value.length + aniversariantesList.value.length
})

// Modal de Disparo
const modalDisparoAberta = ref(false)
const clienteDisparo = ref(null)
const tipoDisparo = ref('recall')
const mensagemDisparoEditavel = ref('')

const abrirModalDisparo = (cli, tipo) => {
  clienteDisparo.value = cli
  tipoDisparo.value = tipo

  const primeiroNome = (cli.nome || cli.Nome || '').split(' ')[0]
  const nomeLoja = props.NomeLoja || props.nomeLoja || 'Ótica Retina'

  if (tipo === 'recall') {
    mensagemDisparoEditavel.value = cli.mensagemWhatsapp || cli.MensagemWhatsapp || `Olá, ${primeiroNome}! Tudo bem? Passando para lembrar que já faz cerca de 1 ano desde sua última consulta de vista. Cuidar da sua saúde visual é muito importante! Que tal agendarmos uma nova avaliação na ${nomeLoja}?`
  } else if (tipo === 'posvenda') {
    const numOs = cli.numeroOS || cli.NumeroOS || ''
    mensagemDisparoEditavel.value = cli.mensagemWhatsapp || cli.MensagemWhatsapp || `Olá, ${primeiroNome}! Tudo bem? Aqui é da ${nomeLoja}. Como está sendo sua adaptação com seus novos óculos (OS #${numOs})? Caso precise de qualquer ajuste nas plaquetas ou hastes, estamos à sua inteira disposição!`
  } else if (tipo === 'aniversario') {
    mensagemDisparoEditavel.value = `Parabéns ${primeiroNome}! Toda a equipe da ${nomeLoja} deseja a você um feliz aniversário com muita saúde e alegria! Preparamos um presente especial para comemorar junto com você na sua próxima visita à loja.`
  }

  modalDisparoAberta.value = true
}

const confirmarEnvioWhatsApp = () => {
  if (!clienteDisparo.value) return
  const tel = (clienteDisparo.value.telefone || clienteDisparo.value.Telefone || '').replace(/\D/g, '')
  if (!tel) {
    alert('Cliente sem telefone cadastrado.')
    return
  }

  const url = `https://api.whatsapp.com/send?phone=55${tel}&text=${encodeURIComponent(mensagemDisparoEditavel.value)}`
  window.open(url, '_blank')
  modalDisparoAberta.value = false
}
</script>
