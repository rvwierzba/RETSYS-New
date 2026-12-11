<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">
      
      <div>
        <h1 class="text-xl font-semibold text-slate-900">Usuários</h1>
        <p class="text-sm text-slate-600">Acessos, loja de cada funcionário e percentual de comissão.</p>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
        
        <!-- Formulário de Cadastro -->
        <div class="bg-white p-5 rounded-md border border-slate-200 h-fit space-y-4">
          <h3 class="text-base font-semibold text-slate-900">Novo usuário</h3>
          
          <form @submit.prevent="cadastrarColaborador" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome completo *</label>
              <input v-model="form.Nome" type="text" placeholder="Ex.: Carlos Souza" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">E-mail *</label>
              <input v-model="form.Email" type="email" placeholder="carlos@otica.com" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Senha *</label>
              <input v-model="form.Senha" type="password" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Perfil *</label>
                <select v-model="form.Perfil" class="w-full rounded border-slate-300 text-sm">
                  <option :value="2">Vendedor</option>
                  <option :value="1">Administrador</option>
                  <option v-if="ehDono || ehSistema" :value="4">Dono (Rede)</option>
                  <option v-if="ehSistema" :value="3">Sistema</option>
                </select>
              </div>

              <!-- Novo Campo: Porcentagem de Comissão Individual -->
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Comissão (%) *</label>
                <input v-model.number="form.PercentualComissao" type="number" step="0.1" min="0" max="100" placeholder="3.0" class="w-full rounded border-slate-300 text-sm tabular-nums" required />
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Loja *</label>
              <select 
                v-if="listaLojas.length > 0" 
                v-model="form.OticaId" 
                @change="atualizarNomeLojaForm"
                class="w-full rounded border-slate-300 text-sm"
              >
                <option v-for="loja in listaLojas" :key="loja.id || loja.Id" :value="loja.id || loja.Id">
                  {{ loja.nome || loja.Nome }}
                </option>
              </select>
              <input v-else v-model="form.FilialLoja" type="text" placeholder="Ex.: Ótica Matriz" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <button 
              type="submit" 
              :disabled="form.processing"
              class="w-full bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="form.processing">Cadastrando...</span>
              <span v-else>Cadastrar usuário</span>
            </button>
          </form>
        </div>

        <!-- Tabela da Equipe -->
        <div class="lg:col-span-2 bg-white p-5 rounded-md border border-slate-200">
          <h3 class="text-base font-semibold text-slate-900 mb-3">Usuários cadastrados</h3>

          <div v-if="!listaEquipe || listaEquipe.length === 0" class="text-center py-10 text-slate-600 text-sm">
            Nenhum usuário cadastrado.
          </div>

          <div v-else class="overflow-x-auto">
            <table class="w-full text-left text-sm border-collapse">
              <thead>
                <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                  <th class="py-2 px-3">Nome</th>
                  <th class="py-2 px-3">Loja</th>
                  <th class="py-2 px-3">Perfil</th>
                  <th class="py-2 px-3 text-right">Comissão</th>
                  <th class="py-2 px-3">Último acesso</th>
                  <th class="py-2 px-3">Status</th>
                  <th class="py-2 px-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="user in listaEquipe" :key="user.id || user.Id" class="hover:bg-slate-50 transition-colors">
                  <td class="py-2 px-3">
                    <p class="font-medium text-slate-900">{{ user.nome || user.Nome }}</p>
                    <p class="text-xs text-slate-600">{{ user.email || user.Email }}</p>
                  </td>
                  <td class="py-2 px-3 text-slate-700">
                    {{ user.oticaNome || user.OticaNome || user.filialLoja || user.FilialLoja || 'Matriz' }}
                  </td>
                  <td class="py-2 px-3">
                    <span 
                      :class="[
                        (user.perfil === 3 || user.perfilNome === 'Sistema')
                          ? 'text-slate-900'
                          : (user.perfil === 4 || user.perfilNome === 'Dono')
                            ? 'text-slate-900'
                            : (user.perfil === 1 || user.perfilNome === 'Administrador' || user.perfilNome === 'Admin')
                              ? 'text-slate-800'
                              : 'text-slate-700'
                      ]"
                      class="text-sm"
                    >
                      {{ user.perfilNome || user.PerfilNome || (user.perfil === 3 ? 'Sistema' : (user.perfil === 4 ? 'Dono' : (user.perfil === 1 ? 'Admin' : 'Vendedor'))) }}
                    </span>
                  </td>
                  <!-- Coluna do % Individual de Comissão -->
                  <td class="py-2 px-3 text-right tabular-nums text-slate-900">
                    {{ (user.percentualComissao ?? user.PercentualComissao ?? 3).toFixed(2) }}%
                  </td>
                  <td class="py-2 px-3 tabular-nums text-xs text-slate-600">
                    {{ formatarDataAcesso(user.ultimoAcesso || user.UltimoAcesso) }}
                  </td>
                  <td class="py-2 px-3">
                    <span :class="(user.ativo ?? user.Ativo) ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'" class="px-1.5 py-0.5 rounded text-xs font-medium">
                      {{ (user.ativo ?? user.Ativo) ? 'Ativo' : 'Inativo' }}
                    </span>
                  </td>
                  <td class="py-2 px-3 text-right whitespace-nowrap">
                    <button 
                      @click="abrirModalEdicao(user)"
                      class="text-marca-700 hover:bg-slate-100 text-sm px-2 py-1 rounded transition-colors"
                      title="Editar usuário ou transferir de loja"
                    >
                      Editar
                    </button>
                    <button 
                      @click="alterarStatusUsuario(user.id || user.Id)"
                      :class="(user.ativo ?? user.Ativo) ? 'text-red-700 hover:bg-red-50' : 'text-marca-700 hover:bg-slate-100'"
                      class="text-sm px-2 py-1 rounded transition-colors whitespace-nowrap"
                    >
                      {{ (user.ativo ?? user.Ativo) ? 'Desativar' : 'Reativar' }}
                    </button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

      </div>

      <!-- MODAL DE EDIÇÃO DE COLABORADOR E TRANSFERÊNCIA DE LOJA -->
      <div v-if="modalEdicaoAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">Editar usuário</h3>
            <button @click="modalEdicaoAberta = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarEdicao" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome completo *</label>
              <input v-model="formEdicao.Nome" type="text" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">E-mail *</label>
              <input v-model="formEdicao.Email" type="email" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Perfil *</label>
                <select v-model="formEdicao.Perfil" class="w-full rounded border-slate-300 text-sm">
                  <option :value="2">Vendedor</option>
                  <option :value="1">Administrador</option>
                  <option v-if="ehDono || ehSistema" :value="4">Dono (Rede)</option>
                  <option v-if="ehSistema" :value="3">Sistema</option>
                </select>
              </div>

              <!-- Edição de Comissão Individual -->
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Comissão (%) *</label>
                <input v-model.number="formEdicao.PercentualComissao" type="number" step="0.1" min="0" max="100" class="w-full rounded border-slate-300 text-sm tabular-nums" required />
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Loja *</label>
              <select 
                v-if="listaLojas.length > 0" 
                v-model="formEdicao.OticaId" 
                @change="atualizarNomeLojaEdicao"
                class="w-full rounded border-slate-300 text-sm"
              >
                <option v-for="loja in listaLojas" :key="loja.id || loja.Id" :value="loja.id || loja.Id">
                  {{ loja.nome || loja.Nome }}
                </option>
              </select>
              <input v-else v-model="formEdicao.FilialLoja" type="text" class="w-full rounded border-slate-300 text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nova senha (deixe em branco para manter a atual)</label>
              <input v-model="formEdicao.NovaSenha" type="password" class="w-full rounded border-slate-300 text-sm" />
            </div>

            <div class="flex items-center gap-2 pt-1">
              <input v-model="formEdicao.Ativo" type="checkbox" id="editAtivo" class="rounded border-slate-300 text-marca-700" />
              <label for="editAtivo" class="text-sm text-slate-700">Usuário ativo</label>
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button type="button" @click="modalEdicaoAberta = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">Cancelar</button>
              <button type="submit" :disabled="formEdicao.processing" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium transition-colors">Salvar alterações</button>
            </div>
          </form>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { useForm, router, usePage } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  Equipe: Array,
  equipe: Array,
  Lojas: Array,
  lojas: Array,
  EhSistema: Boolean,
  ehSistema: Boolean,
  EhDono: Boolean,
  ehDono: Boolean
})

const page = usePage()
// Props Boolean ausentes viram false (não undefined), por isso || em vez de ??
const ehSistema = computed(() => props.EhSistema || props.ehSistema || !!page.props.auth?.ehSistema || page.props.auth?.usuarioPerfil === 'Sistema')
const ehDono = computed(() => props.EhDono || props.ehDono || !!page.props.auth?.ehDono || page.props.auth?.usuarioPerfil === 'Dono')
const listaEquipe = computed(() => props.Equipe ?? props.equipe ?? [])
const listaLojas = computed(() => props.Lojas ?? props.lojas ?? [])

const modalEdicaoAberta = ref(false)

const form = useForm({
  Nome: '',
  Email: '',
  Senha: '',
  Perfil: 2, // Padrão: Vendedor (2)
  OticaId: null,
  FilialLoja: 'Ótica Matriz',
  PercentualComissao: 3.00
})

const formEdicao = useForm({
  id: null,
  Nome: '',
  Email: '',
  OticaId: null,
  FilialLoja: '',
  Perfil: 2,
  Ativo: true,
  PercentualComissao: 3.00,
  NovaSenha: ''
})

// Inicializa loja padrão no formulário de cadastro
watch(listaLojas, (lojas) => {
  if (lojas && lojas.length > 0 && !form.OticaId) {
    form.OticaId = lojas[0].id || lojas[0].Id
    form.FilialLoja = lojas[0].nome || lojas[0].Nome
  }
}, { immediate: true })

const atualizarNomeLojaForm = () => {
  const loja = listaLojas.value.find(l => (l.id || l.Id) === form.OticaId)
  if (loja) {
    form.FilialLoja = loja.nome || loja.Nome
  }
}

const atualizarNomeLojaEdicao = () => {
  const loja = listaLojas.value.find(l => (l.id || l.Id) === formEdicao.OticaId)
  if (loja) {
    formEdicao.FilialLoja = loja.nome || loja.Nome
  }
}

const cadastrarColaborador = () => {
  form.post('/equipe', {
    preserveScroll: true,
    onSuccess: () => {
      form.reset('Senha')
      form.Nome = ''
      form.Email = ''
      form.PercentualComissao = 3.00
    }
  })
}

const abrirModalEdicao = (user) => {
  formEdicao.id = user.id || user.Id
  formEdicao.Nome = user.nome || user.Nome || ''
  formEdicao.Email = user.email || user.Email || ''
  formEdicao.OticaId = user.oticaId || user.OticaId || null
  formEdicao.FilialLoja = user.oticaNome || user.OticaNome || user.filialLoja || user.FilialLoja || 'Ótica Matriz'
  formEdicao.Perfil = user.perfil ?? user.Perfil ?? 2
  formEdicao.Ativo = user.ativo ?? user.Ativo ?? true
  formEdicao.PercentualComissao = user.percentualComissao ?? user.PercentualComissao ?? 3.00
  formEdicao.NovaSenha = ''
  modalEdicaoAberta.value = true
}

const salvarEdicao = () => {
  formEdicao.post(`/equipe/editar/${formEdicao.id}`, {
    preserveScroll: true,
    onSuccess: () => {
      modalEdicaoAberta.value = false
    }
  })
}

const alterarStatusUsuario = (id) => {
  if (!id) return
  router.post(`/equipe/alternar-status/${id}`, {}, { preserveScroll: true })
}

const formatarDataAcesso = (dataRaw) => {
  if (!dataRaw) return 'Nunca acessou'
  const data = new Date(dataRaw)
  return data.toLocaleDateString('pt-BR') + ' às ' + data.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
}
</script>