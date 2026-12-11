<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">
      
      <!-- Cabeçalho -->
      <div>
        <h1 class="text-xl font-semibold text-slate-900">Estoque de armações</h1>
        <p class="text-sm text-slate-600">Quantidades e preços das armações.</p>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
        
        <!-- Formulário de Cadastro / Edição -->
        <div v-if="$page.props.auth?.permissoes?.catalogo" class="bg-white p-5 rounded-md border border-slate-200 h-fit space-y-4">
          <div class="flex items-center justify-between">
            <h3 class="text-base font-semibold text-slate-900">
              {{ modoEdicao ? 'Editar armação' : 'Nova armação' }}
            </h3>
            <button v-if="modoEdicao" @click="cancelarEdicao" class="text-sm text-slate-600 hover:text-slate-900 hover:underline">
              Cancelar
            </button>
          </div>

          <form @submit.prevent="submeterFormulario" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Marca *</label>
              <select v-model="form.MarcaId" class="w-full rounded border-slate-300 text-sm" required>
                <option value="" disabled>Selecione a marca</option>
                <option v-for="m in (Marcas ?? marcas)" :key="m.id || m.Id" :value="m.id || m.Id">
                  {{ m.nome || m.Nome }}
                </option>
              </select>
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Código *</label>
                <input v-model="form.Codigo" type="text" placeholder="Ex.: RB3025" class="w-full rounded border-slate-300 text-sm" required />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Modelo *</label>
                <input v-model="form.Modelo" type="text" placeholder="Aviador" class="w-full rounded border-slate-300 text-sm" required />
              </div>
            </div>

            <div class="grid grid-cols-3 gap-2">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Cor</label>
                <input v-model="form.Cor" type="text" placeholder="Dourado" class="w-full rounded border-slate-300 text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Tamanho</label>
                <input v-model="form.Tamanho" type="text" placeholder="58" class="w-full rounded border-slate-300 text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Material</label>
                <input v-model="form.Material" type="text" placeholder="Metal" class="w-full rounded border-slate-300 text-sm" />
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Fornecedor</label>
              <input v-model="form.Fornecedor" type="text" placeholder="Ex.: Luxottica" class="w-full rounded border-slate-300 text-sm" />
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Qtd. em estoque</label>
                <input v-model.number="form.QuantidadeEstoque" type="number" min="0" class="w-full rounded border-slate-300 text-sm" required />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Qtd. mínima</label>
                <input v-model.number="form.QuantidadeMinima" type="number" min="0" class="w-full rounded border-slate-300 text-sm" />
              </div>
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Preço de custo (R$)</label>
                <input v-model.number="form.PrecoCusto" type="number" step="0.01" min="0" class="w-full rounded border-slate-300 text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Preço de venda (R$)</label>
                <input v-model.number="form.PrecoFinal" type="number" step="0.01" min="0" class="w-full rounded border-slate-300 text-sm" required />
              </div>
            </div>

            <button 
              type="submit" 
              :disabled="form.processing"
              class="w-full bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="form.processing">{{ modoEdicao ? 'Atualizando...' : 'Cadastrando...' }}</span>
              <span v-else>{{ modoEdicao ? 'Salvar alterações' : 'Cadastrar armação' }}</span>
            </button>
          </form>
        </div>

        <!-- Tabela do Estoque -->
        <div :class="$page.props.auth?.permissoes?.catalogo ? 'lg:col-span-2' : 'lg:col-span-3'" class="bg-white p-5 rounded-md border border-slate-200">
          <h3 class="text-base font-semibold text-slate-900 mb-3">Armações em estoque</h3>

          <div v-if="!(Armacoes ?? armacoes) || (Armacoes ?? armacoes).length === 0" class="text-center py-10">
            <p class="text-slate-600 text-sm">Nenhuma armação cadastrada.</p>
          </div>

          <div v-else class="overflow-x-auto">
            <table class="w-full text-left border-collapse">
              <thead>
                <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                  <th class="py-2 px-3">Código / modelo</th>
                  <th class="py-2 px-3">Marca</th>
                  <th class="py-2 px-3 text-center">Estoque</th>
                  <th class="py-2 px-3 text-right">Preço de venda</th>
                  <th v-if="$page.props.auth?.permissoes?.catalogo" class="py-2 px-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="item in (Armacoes ?? armacoes)" :key="item.id || item.Id" class="hover:bg-slate-50 transition-colors text-sm">
                  <td class="py-2 px-3">
                    <p class="font-medium text-slate-900 tabular-nums">{{ item.codigo || item.Codigo }}</p>
                    <p class="text-xs text-slate-600">{{ item.modelo || item.Modelo }} {{ (item.cor || item.Cor) ? `- ${item.cor || item.Cor}` : '' }}</p>
                  </td>
                  <td class="py-2 px-3 text-slate-700">
                    {{ item.marcaNome || item.MarcaNome || 'Sem marca' }}
                  </td>
                  <td class="py-2 px-3 text-center">
                    <span :class="(item.quantidadeEstoque ?? item.QuantidadeEstoque) > 0 ? 'bg-emerald-50 text-emerald-800' : 'bg-red-50 text-red-800'" class="px-1.5 py-0.5 rounded text-xs font-medium tabular-nums">
                      {{ item.quantidadeEstoque ?? item.QuantidadeEstoque }} un
                    </span>
                  </td>
                  <td class="py-2 px-3 text-right font-medium text-slate-900 tabular-nums">
                    R$ {{ Number(item.precoFinal ?? item.PrecoFinal ?? 0).toFixed(2) }}
                  </td>
                  <td v-if="$page.props.auth?.permissoes?.catalogo" class="py-2 px-3 text-right">
                    <div class="flex items-center justify-end gap-1">
                      <button @click="prepararEdicao(item)" class="px-2 py-1 text-sm text-marca-700 hover:bg-slate-100 rounded transition-colors">
                        Editar
                      </button>
                      <button @click="excluirArmacao(item.id || item.Id)" class="px-2 py-1 text-sm text-red-700 hover:bg-red-50 rounded transition-colors">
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
  Armacoes: Array,
  armacoes: Array,
  Marcas: Array,
  marcas: Array
})

const modoEdicao = ref(false)
const armacaoIdEdicao = ref(null)

const form = useForm({
  Codigo: '',
  MarcaId: '',
  Modelo: '',
  Cor: '',
  Tamanho: '',
  Material: '',
  Fornecedor: '',
  QuantidadeEstoque: 1,
  QuantidadeMinima: 0,
  PrecoCusto: 0.00,
  PrecoFinal: 0.00
})

const submeterFormulario = () => {
  if (modoEdicao.value && armacaoIdEdicao.value) {
    form.post(`/armacoes/editar/${armacaoIdEdicao.value}`, {
      preserveScroll: true,
      onSuccess: () => cancelarEdicao()
    })
  } else {
    form.post('/armacoes', {
      preserveScroll: true,
      onSuccess: () => form.reset('Codigo', 'Modelo', 'Cor', 'Tamanho', 'Material', 'Fornecedor')
    })
  }
}

const prepararEdicao = (item) => {
  modoEdicao.value = true
  armacaoIdEdicao.value = item.id || item.Id
  form.Codigo = item.codigo || item.Codigo
  form.MarcaId = item.marcaId || item.MarcaId
  form.Modelo = item.modelo || item.Modelo
  form.Cor = item.cor || item.Cor || ''
  form.Tamanho = item.tamanho || item.Tamanho || ''
  form.Material = item.material || item.Material || ''
  form.Fornecedor = item.fornecedor || item.Fornecedor || ''
  form.QuantidadeEstoque = item.quantidadeEstoque ?? item.QuantidadeEstoque ?? 0
  form.QuantidadeMinima = item.quantidadeMinima ?? item.QuantidadeMinima ?? 0
  form.PrecoCusto = item.precoCusto ?? item.PrecoCusto ?? 0
  form.PrecoFinal = item.precoFinal ?? item.PrecoFinal ?? 0
}

const cancelarEdicao = () => {
  modoEdicao.value = false
  armacaoIdEdicao.value = null
  form.reset()
}

const excluirArmacao = (id) => {
  if (!id) return
  if (confirm('Tem certeza que deseja remover esta armação do estoque?')) {
    router.post(`/armacoes/excluir/${id}`, {}, { preserveScroll: true })
  }
}
</script>