<template>
  <div class="min-h-screen bg-slate-100 flex items-center justify-center p-4">
    <div class="w-full max-w-sm bg-white rounded-md border border-slate-200 shadow-sm p-6 space-y-5">

      <div class="space-y-1">
        <span class="text-2xl font-semibold text-slate-900">RETSYS</span>
        <h2 class="text-base font-semibold text-slate-900">Criar conta</h2>
        <p class="text-sm text-slate-600">Cadastre a ótica e o usuário administrador.</p>
      </div>

      <div v-if="$page.props.erro" class="p-3 bg-red-50 border border-red-200 text-red-800 rounded text-sm">
        {{ $page.props.erro }}
      </div>

      <form @submit.prevent="executarCadastro" class="space-y-4">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Seu nome</label>
          <input v-model="form.Nome" type="text" placeholder="Ex.: Carlos Silva" class="w-full rounded text-sm" required />
        </div>

        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Nome da ótica</label>
          <input v-model="form.NomeDaOtica" type="text" placeholder="Ex.: Ótica Visão Central" class="w-full rounded text-sm" required />
        </div>

        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
          <input v-model="form.Email" type="email" placeholder="nome@suaotica.com" class="w-full rounded text-sm" required />
        </div>

        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Senha</label>
          <input v-model="form.Senha" type="password" placeholder="Mínimo 6 caracteres" class="w-full rounded text-sm" required />
        </div>

        <button 
          type="submit" 
          :disabled="form.processing"
          class="w-full bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors disabled:opacity-50"
        >
          <span v-if="form.processing">Criando conta...</span>
          <span v-else>Criar conta</span>
        </button>
      </form>

      <div class="text-center pt-4 border-t border-slate-200">
        <p class="text-sm text-slate-600">
          Já tem conta?
          <Link href="/login" class="text-marca-700 hover:underline ml-1">
            Entrar
          </Link>
        </p>
      </div>

    </div>
  </div>
</template>

<script setup>
import { Link, useForm } from '@inertiajs/vue3'

// Mantido em PascalCase para conversar perfeitamente com o DtoRegistro do C#
const form = useForm({
  Nome: '',
  NomeDaOtica: '',
  Email: '',
  Senha: ''
})

// CORRIGIDO: De 'ejecutarCadastro' para 'executarCadastro' (com X)
const executarCadastro = () => {
  form.post('/cadastro', {
    // CORRIGIDO: Evento correto do useForm para capturar falhas de validação
    onError: () => {
      form.reset('Senha')
    }
  })
}
</script>