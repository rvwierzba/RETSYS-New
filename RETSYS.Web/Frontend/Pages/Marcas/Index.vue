<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">
      
      <!-- Cabeçalho -->
      <div>
        <h1 class="text-xl font-semibold text-slate-900">Marcas</h1>
        <p class="text-sm text-slate-600">Marcas de armação usadas no estoque.</p>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
        
        <!-- Formulário de Cadastro / Edição -->
        <div v-if="$page.props.auth?.permissoes?.catalogo" class="bg-white p-5 rounded-md border border-slate-200 h-fit space-y-4">
          <div class="flex items-center justify-between">
            <h3 class="text-base font-semibold text-slate-900">
              {{ modoEdicao ? 'Editar marca' : 'Nova marca' }}
            </h3>
            <button 
              v-if="modoEdicao" 
              @click="cancelarEdicao" 
              class="text-sm text-slate-600 hover:text-slate-900 hover:underline"
            >
              Cancelar
            </button>
          </div>
          
          <form @submit.prevent="submeterFormulario" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome da marca *</label>
              <input 
                v-model="form.Nome" 
                type="text" 
                placeholder="Ex.: Ray-Ban, Oakley" 
                class="w-full rounded border-slate-300 text-sm"
                required 
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Observações</label>
              <textarea 
                v-model="form.Descricao" 
                rows="3" 
                placeholder="Notas sobre o fabricante" 
                class="w-full rounded border-slate-300 text-sm"
              ></textarea>
            </div>

            <div v-if="modoEdicao" class="flex items-center gap-2 pt-1">
              <input 
                v-model="form.Ativo" 
                type="checkbox" 
                id="ativoCheckbox" 
                class="rounded border-slate-300 text-marca-700 focus:ring-marca-500" 
              />
              <label for="ativoCheckbox" class="text-sm text-slate-700">Marca ativa</label>
            </div>

            <button 
              type="submit" 
              :disabled="form.processing"
              class="w-full bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="form.processing">{{ modoEdicao ? 'Atualizando...' : 'Salvando...' }}</span>
              <span v-else>{{ modoEdicao ? 'Salvar alterações' : 'Salvar marca' }}</span>
            </button>
          </form>
        </div>

        <!-- Tabela de Marcas Cadastradas -->
        <div :class="$page.props.auth?.permissoes?.catalogo ? 'lg:col-span-2' : 'lg:col-span-3'" class="bg-white p-5 rounded-md border border-slate-200">
          <h3 class="text-base font-semibold text-slate-900 mb-3">Marcas cadastradas</h3>

          <div v-if="!(Marcas ?? marcas) || (Marcas ?? marcas).length === 0" class="text-center py-10">
            <p class="text-slate-600 text-sm">Nenhuma marca cadastrada.</p>
          </div>

          <div v-else class="overflow-x-auto">
            <table class="w-full text-left border-collapse">
              <thead>
                <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                  <th class="py-2 px-3">Nome</th>
                  <th class="py-2 px-3">Observações</th>
                  <th class="py-2 px-3 text-center">Armações</th>
                  <th class="py-2 px-3 text-center">Status</th>
                  <th v-if="$page.props.auth?.permissoes?.catalogo" class="py-2 px-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="marca in (Marcas ?? marcas)" :key="marca.id || marca.Id" class="hover:bg-slate-50 transition-colors text-sm">
                  <td class="py-2 px-3 font-medium text-slate-900">{{ marca.nome || marca.Nome }}</td>
                  <td class="py-2 px-3 text-slate-600 max-w-xs truncate">{{ marca.descricao || marca.Descricao || '—' }}</td>
                  <td class="py-2 px-3 text-center">
                    <span class="tabular-nums text-slate-700">
                      {{ marca.totalArmacoes ?? marca.TotalArmacoes ?? 0 }}
                    </span>
                  </td>
                  <td class="py-2 px-3 text-center">
                    <span :class="(marca.ativo ?? marca.Ativo) ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'" class="px-1.5 py-0.5 rounded text-xs font-medium">
                      {{ (marca.ativo ?? marca.Ativo) ? 'Ativo' : 'Inativo' }}
                    </span>
                  </td>
                  <td v-if="$page.props.auth?.permissoes?.catalogo" class="py-2 px-3 text-right">
                    <div class="flex items-center justify-end gap-1">
                      <button 
                        @click="prepararEdicao(marca)"
                        class="px-2 py-1 text-sm text-marca-700 hover:bg-slate-100 rounded transition-colors"
                      >
                        Editar
                      </button>
                      
                      <button 
                        @click="alterarStatus(marca.id || marca.Id)"
                        :class="(marca.ativo ?? marca.Ativo) ? 'text-slate-700' : 'text-marca-700'"
                        class="px-2 py-1 text-sm hover:bg-slate-100 rounded transition-colors"
                      >
                        {{ (marca.ativo ?? marca.Ativo) ? 'Inativar' : 'Ativar' }}
                      </button>

                      <button 
                        @click="excluirMarca(marca.id || marca.Id)"
                        class="px-2 py-1 text-sm text-red-700 hover:bg-red-50 rounded transition-colors"
                      >
                        Excluir
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

      </div>
    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref } from 'vue'
import { useForm, router } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

defineProps({
  Marcas: Array,
  marcas: Array
})

const modoEdicao = ref(false)
const marcaIdEdicao = ref(null)

const form = useForm({
  Nome: '',
  Descricao: '',
  Ativo: true
})

const submeterFormulario = () => {
  if (modoEdicao.value && marcaIdEdicao.value) {
    form.post(`/marcas/editar/${marcaIdEdicao.value}`, {
      preserveScroll: true,
      onSuccess: () => {
        cancelarEdicao()
      }
    })
  } else {
    form.post('/marcas', {
      preserveScroll: true,
      onSuccess: () => {
        form.reset()
      }
    })
  }
}

const prepararEdicao = (marca) => {
  modoEdicao.value = true
  marcaIdEdicao.value = marca.id || marca.Id
  form.Nome = marca.nome || marca.Nome
  form.Descricao = marca.descricao || marca.Descricao || ''
  form.Ativo = marca.ativo ?? marca.Ativo ?? true
}

const cancelarEdicao = () => {
  modoEdicao.value = false
  marcaIdEdicao.value = null
  form.reset()
  form.Ativo = true
}

const alterarStatus = (id) => {
  if (!id) return
  router.post(`/marcas/alternar-status/${id}`, {}, { preserveScroll: true })
}

const excluirMarca = (id) => {
  if (!id) return
  if (confirm('Tem certeza que deseja excluir esta marca?')) {
    router.post(`/marcas/excluir/${id}`, {}, { preserveScroll: true })
  }
}
</script>