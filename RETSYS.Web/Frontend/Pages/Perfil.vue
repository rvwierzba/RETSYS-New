<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-3xl mx-auto">
      
      <div>
        <h1 class="text-xl font-semibold text-slate-900">Minha conta</h1>
        <p class="text-sm text-slate-600">Nome, foto e senha de acesso.</p>
      </div>

      <div class="bg-white rounded-md border border-slate-200">
        <form @submit.prevent="atualizarPerfil" class="p-5 space-y-5">
          
          <div class="flex flex-col sm:flex-row items-center gap-5">
            <div class="relative w-20 h-20 rounded-full border border-slate-200 overflow-hidden bg-slate-100 shrink-0 flex items-center justify-center">
              <img 
                v-if="urlPreview || (form.FotoAntiga && !fotoFalhou)" 
                :src="urlPreview || form.FotoAntiga" 
                alt="Foto do usuário" 
                class="w-full h-full object-cover" 
                @error="fotoFalhou = true"
              />
              <span v-else class="text-xl font-semibold text-slate-600">
                {{ form.Nome?.substring(0, 2) }}
              </span>
            </div>

            <div class="space-y-2 text-center sm:text-left">
              <h4 class="text-sm font-semibold text-slate-900">Foto</h4>
              <p class="text-xs text-slate-600">Aparece no topo do sistema e nos relatórios.</p>
              
              <div class="flex items-center justify-center sm:justify-start gap-2">
                <input type="file" id="uploadFoto" accept="image/*" @change="processarFoto" class="hidden" />
                <label for="uploadFoto" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors cursor-pointer select-none">
                  Escolher foto
                </label>
                <button v-if="urlPreview" type="button" @click="cancelarNovaFoto" class="text-sm text-red-700 hover:underline px-2 py-1">
                  Cancelar
                </button>
              </div>
            </div>
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 border-t border-slate-200 pt-5">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome completo *</label>
              <input v-model="form.Nome" type="text" class="w-full rounded text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">E-mail de acesso</label>
              <input :value="form.Email" type="email" class="w-full rounded text-sm bg-slate-100 text-slate-500 cursor-not-allowed" readonly />
            </div>
          </div>

          <div class="border-t border-slate-200 pt-5 space-y-3">
            <h3 class="text-base font-semibold text-slate-900">Alterar senha</h3>
            <p class="text-xs text-slate-600">Preencha só se quiser trocar a senha atual.</p>
            
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Nova senha</label>
                <input v-model="form.NovaSenha" type="password" placeholder="Mínimo 6 caracteres" class="w-full rounded text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Confirmar nova senha</label>
                <input v-model="form.ConfirmarSenha" type="password" placeholder="Repita a nova senha" class="w-full rounded text-sm" />
              </div>
            </div>
          </div>

          <div class="flex items-center justify-end gap-3 border-t border-slate-200 pt-4">
            <button 
              type="submit" 
              :disabled="form.processing"
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="form.processing">Salvando...</span>
              <span v-else>Salvar alterações</span>
            </button>
          </div>

        </form>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref } from 'vue'
import { useForm } from '@inertiajs/vue3'
import AuthenticatedLayout from '../Shared/AuthenticatedLayout.vue'

// O controller do C# deve injetar os dados do usuário atual nesta rota
const props = defineProps({
  Colaborador: Object,
  colaborador: Object
})

const dadosIniciais = props.Colaborador ?? props.colaborador ?? {}

const urlPreview = ref(null)
const fotoFalhou = ref(false)

// Utiliza o useForm preparado para upload de arquivos (multipart/form-data automático)
const form = useForm({
  Nome: dadosIniciais.nome || dadosIniciais.Nome || '',
  Email: dadosIniciais.email || dadosIniciais.Email || '',
  FotoAntiga: dadosIniciais.fotoUrl || dadosIniciais.FotoUrl || null,
  FotoNova: null,
  NovaSenha: '',
  ConfirmarSenha: ''
})

// Processa o arquivo de imagem selecionado e gera o preview local em tempo de execução
const processarFoto = (event) => {
  const arquivos = event.target.files
  if (arquivos.length > 0) {
    form.FotoNova = arquivos[0]
    urlPreview.value = URL.createObjectURL(arquivos[0])
  }
}

const cancelarNovaFoto = () => {
  form.FotoNova = null
  if (urlPreview.value) {
    URL.revokeObjectURL(urlPreview.value)
    urlPreview.value = null
  }
}

const atualizarPerfil = () => {
  // Validação preventiva de senha casada antes do disparo HTTP
  if (form.NovaSenha && form.NovaSenha !== form.ConfirmarSenha) {
    alert('A confirmação não confere com a nova senha.')
    return
  }

  // Despacha os dados via POST (padrão seguro para upload de arquivos no .NET)
  // forceFormData: o endpoint é [FromForm]; sem foto o Inertia enviaria JSON e o nome/senha seriam ignorados
  form.post('/perfil', {
    forceFormData: true,
    preserveScroll: true,
    onSuccess: (pagina) => {
      form.NovaSenha = ''
      form.ConfirmarSenha = ''
      // A foto antiga foi apagada no servidor: passa a exibir a recém-salva, vinda da resposta
      const atual = pagina?.props?.Colaborador ?? pagina?.props?.colaborador ?? {}
      form.FotoAntiga = atual.fotoUrl || atual.FotoUrl || null
      fotoFalhou.value = false
      cancelarNovaFoto()
    }
  })
}
</script>