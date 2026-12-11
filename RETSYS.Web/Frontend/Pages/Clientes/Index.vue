<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">
      
      <!-- CABEÇALHO -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-4">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Clientes</h1>
          <p class="text-sm text-slate-600">Cadastro, ficha clínica, histórico de compras e contato.</p>
        </div>

        <div class="flex items-center gap-2">
          <Link 
            href="/crm" 
            class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium transition-colors"
          >
            Recall
          </Link>
          <button 
            @click="exibirModalNovoCliente = true"
            class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium transition-colors"
          >
            Novo cliente
          </button>
        </div>
      </div>

      <!-- BUSCA -->
      <div class="flex flex-col md:flex-row md:items-center gap-3">
        <div class="relative w-full md:max-w-md">
          <input 
            v-model="termoBusca" 
            @input="onInputBusca"
            type="text" 
            placeholder="Buscar por nome, CPF ou telefone" 
            class="w-full pr-8 rounded text-sm"
          />
          <button 
            v-if="termoBusca" 
            @click="termoBusca = ''; aplicarFiltros()"
            class="absolute inset-y-0 right-0 pr-3 text-slate-500 hover:text-slate-900"
            title="Limpar busca"
          >
            ×
          </button>
        </div>

        <span class="text-sm text-slate-600 tabular-nums">{{ listaClientes.length }} clientes</span>
      </div>

      <!-- LISTAGEM -->
      <div class="bg-white rounded-md border border-slate-200 overflow-hidden">
        
        <div v-if="listaClientes.length === 0" class="text-center py-12 px-4 space-y-1">
          <h3 class="text-sm font-medium text-slate-900">Nenhum cliente encontrado</h3>
          <p class="text-sm text-slate-600">
            Nenhum cliente corresponde à busca.
          </p>
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 text-slate-600 font-medium text-xs">
                <th class="py-2 px-3">Cliente</th>
                <th class="py-2 px-3">CPF</th>
                <th class="py-2 px-3">WhatsApp</th>
                <th class="py-2 px-3">Última OS</th>
                <th class="py-2 px-3 text-right">Total comprado</th>
                <th class="py-2 px-3 text-right">Ações</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr 
                v-for="c in listaClientes" 
                :key="c.id" 
                class="hover:bg-slate-50 transition-colors"
              >
                <!-- Cliente -->
                <td class="py-2 px-3">
                  <p class="font-medium text-slate-900">{{ c.nome }}</p>
                  <span v-if="c.convenio" class="text-xs text-slate-600">
                    {{ c.convenio }}
                  </span>
                </td>

                <!-- CPF -->
                <td class="py-2 px-3 tabular-nums text-slate-700">
                  {{ c.cpf || '—' }}
                </td>

                <!-- WhatsApp -->
                <td class="py-2 px-3 tabular-nums">
                  <a 
                    v-if="c.telefone"
                    :href="gerarLinkWhatsApp(c.telefone, c.nome)"
                    target="_blank"
                    class="text-marca-700 hover:underline"
                    title="Abrir conversa no WhatsApp"
                  >
                    {{ c.telefone }}
                  </a>
                  <span v-else class="text-slate-500">—</span>
                </td>

                <!-- Última OS -->
                <td class="py-2 px-3 tabular-nums text-slate-700">
                  {{ c.ultimaOs || 'Nenhuma OS' }}
                </td>

                <!-- Total -->
                <td class="py-2 px-3 text-right tabular-nums text-slate-900">
                  R$ {{ formatarMoeda(c.totalGasto) }}
                </td>

                <!-- Ações -->
                <td class="py-2 px-3 text-right">
                  <div class="flex items-center justify-end gap-1 whitespace-nowrap">
                    <Link 
                      :href="`/clientes/${c.id}/receitas`" 
                      class="px-2 py-1 rounded text-marca-700 hover:bg-slate-100 transition-colors"
                      title="Receitas e ficha clínica"
                    >
                      Ficha
                    </Link>

                    <Link 
                      :href="`/clientes/${c.id}/historico`" 
                      class="px-2 py-1 rounded text-marca-700 hover:bg-slate-100 transition-colors"
                      title="Ordens de serviço e compras"
                    >
                      Histórico
                    </Link>

                    <button 
                      @click="abrirEdicaoCliente(c)" 
                      class="px-2 py-1 rounded text-marca-700 hover:bg-slate-100 transition-colors"
                      title="Editar cadastro"
                    >
                      Editar
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

      </div>

      <!-- MODAL: CADASTRAR NOVO CLIENTE -->
      <div v-if="exibirModalNovoCliente" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-xl w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">
              Novo cliente
            </h3>
            <button @click="exibirModalNovoCliente = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarNovoCliente" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome completo *</label>
              <input v-model="formNovo.Nome" type="text" placeholder="Ex.: Roberto Carlos Silva" class="w-full rounded text-sm" required />
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CPF</label>
                <input v-model="formNovo.CPF" type="text" placeholder="000.000.000-00" class="w-full rounded text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Telefone / WhatsApp *</label>
                <input v-model="formNovo.Telefone" type="text" placeholder="(00) 00000-0000" class="w-full rounded text-sm tabular-nums" required />
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
                <input v-model="formNovo.Email" type="email" placeholder="cliente@email.com" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Convênio</label>
                <input v-model="formNovo.Convenio" type="text" placeholder="Ex.: Unimed, Aposentados" class="w-full rounded text-sm" />
              </div>
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button type="button" @click="exibirModalNovoCliente = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">
                Cancelar
              </button>
              <button type="submit" :disabled="salvando" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium transition-colors">
                {{ salvando ? 'Salvando...' : 'Salvar cliente' }}
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- MODAL: EDITAR CLIENTE -->
      <div v-if="exibirModalEditarCliente" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-xl w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">
              Editar cliente
            </h3>
            <button @click="exibirModalEditarCliente = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarEdicaoCliente" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome completo *</label>
              <input v-model="formEditar.Nome" type="text" placeholder="Ex.: Roberto Carlos Silva" class="w-full rounded text-sm" required />
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CPF</label>
                <input v-model="formEditar.CPF" type="text" placeholder="000.000.000-00" class="w-full rounded text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Telefone / WhatsApp *</label>
                <input v-model="formEditar.Telefone" type="text" placeholder="(00) 00000-0000" class="w-full rounded text-sm tabular-nums" required />
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
                <input v-model="formEditar.Email" type="email" placeholder="cliente@email.com" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Convênio</label>
                <input v-model="formEditar.Convenio" type="text" placeholder="Ex.: Unimed, Aposentados" class="w-full rounded text-sm" />
              </div>
            </div>

            <div class="flex items-center justify-between pt-3 border-t border-slate-200">
              <button v-if="$page.props.auth?.permissoes?.excluirClientes"
                type="button" 
                @click="excluirClienteAtual" 
                class="px-3 py-2 rounded text-red-700 text-sm font-medium hover:bg-red-50 transition-colors"
              >
                Excluir cliente
              </button>

              <div class="flex gap-2 ml-auto">
                <button type="button" @click="exibirModalEditarCliente = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">
                  Cancelar
                </button>
                <button type="submit" :disabled="salvando" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium transition-colors">
                  {{ salvando ? 'Salvando...' : 'Salvar alterações' }}
                </button>
              </div>
            </div>
          </form>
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
  Clientes: Array, clientes: Array,
  FiltroBusca: String, filtroBusca: String
})

const termoBusca = ref(props.FiltroBusca ?? props.filtroBusca ?? '')
const exibirModalNovoCliente = ref(false)
const exibirModalEditarCliente = ref(false)
const salvando = ref(false)

const formNovo = ref({
  Nome: '',
  CPF: '',
  Telefone: '',
  Email: '',
  Convenio: ''
})

const formEditar = ref({
  id: '',
  Nome: '',
  CPF: '',
  Telefone: '',
  Email: '',
  Convenio: ''
})

const abrirEdicaoCliente = (c) => {
  formEditar.value = {
    id: c.id,
    Nome: c.nome,
    CPF: c.cpf,
    Telefone: c.telefone,
    Email: c.email,
    Convenio: c.convenio
  }
  exibirModalEditarCliente.value = true
}

const salvarEdicaoCliente = () => {
  if (!formEditar.value.Nome || !formEditar.value.Telefone) {
    alert('Preencha Nome e Telefone.')
    return
  }
  salvando.value = true
  router.post(`/clientes/editar/${formEditar.value.id}`, formEditar.value, {
    preserveScroll: true,
    onSuccess: () => {
      exibirModalEditarCliente.value = false
      salvando.value = false
    },
    onError: () => {
      salvando.value = false
    }
  })
}

const excluirClienteAtual = () => {
  if (confirm(`Deseja realmente excluir o cliente ${formEditar.value.Nome}?`)) {
    salvando.value = true
    router.post(`/clientes/excluir/${formEditar.value.id}`, {}, {
      preserveScroll: true,
      onSuccess: () => {
        exibirModalEditarCliente.value = false
        salvando.value = false
      },
      onError: () => {
        salvando.value = false
      }
    })
  }
}

const listaClientes = computed(() => {
  const bruta = props.Clientes ?? props.clientes ?? []
  return bruta.map(c => ({
    id: c.Id ?? c.id,
    nome: c.Nome ?? c.nome ?? '',
    cpf: c.CPF ?? c.cpf ?? '',
    telefone: c.Telefone ?? c.telefone ?? '',
    email: c.Email ?? c.email ?? '',
    convenio: c.Convenio ?? c.convenio ?? '',
    ultimaOs: c.UltimaOs ?? c.ultimaOs ?? '',
    totalGasto: c.TotalGasto ?? c.totalGasto ?? 0
  }))
})

let timerBusca = null
const onInputBusca = () => {
  if (timerBusca) clearTimeout(timerBusca)
  timerBusca = setTimeout(() => {
    aplicarFiltros()
  }, 300)
}

const aplicarFiltros = () => {
  router.get('/clientes', { busca: termoBusca.value }, { preserveState: true, replace: true })
}

const salvarNovoCliente = () => {
  if (!formNovo.value.Nome || !formNovo.value.Telefone) {
    alert('Preencha Nome e Telefone.')
    return
  }
  salvando.value = true
  router.post('/clientes', formNovo.value, {
    preserveScroll: true,
    onSuccess: () => {
      exibirModalNovoCliente.value = false
      salvando.value = false
      formNovo.value = { Nome: '', CPF: '', Telefone: '', Email: '', Convenio: '' }
    },
    onError: () => {
      salvando.value = false
    }
  })
}

const formatarMoeda = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const gerarLinkWhatsApp = (tel, nome) => {
  const clean = (tel || '').replace(/\D/g, '')
  const primeiroNome = (nome || '').split(' ')[0]
  const msg = `Olá ${primeiroNome}, tudo bem? Aqui é da Ótica Retina. Como estão seus óculos? Estamos à disposição se precisar de qualquer ajuste gratuito!`
  return `https://api.whatsapp.com/send?phone=55${clean}&text=${encodeURIComponent(msg)}`
}
</script>
