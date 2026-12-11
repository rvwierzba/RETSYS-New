<template>
  <div class="min-h-screen bg-slate-100 flex items-center justify-center p-4">
    <div class="w-full max-w-sm bg-white rounded-md border border-slate-200 shadow-sm p-6 space-y-5">

      <div class="space-y-1">
        <span class="text-2xl font-semibold text-slate-900">RETSYS</span>
        <p class="text-sm text-slate-600">Acesse com seu e-mail e senha.</p>
      </div>

      <div v-if="$page.props.erro" class="p-3 bg-red-50 border border-red-200 text-red-800 rounded text-sm">
        {{ $page.props.erro }}
      </div>

      <form @submit.prevent="executarLogin" class="space-y-4">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
          <input 
            v-model="form.Email" 
            type="email" 
            placeholder="nome@otica.com" 
            class="w-full rounded text-sm"
            required 
          />
        </div>

        <div>
          <div class="flex items-center justify-between mb-1">
            <label class="block text-xs font-medium text-slate-600">Senha</label>
            <a href="#" class="text-xs text-marca-700 hover:underline">Esqueceu a senha?</a>
          </div>
          <input 
            v-model="form.Senha" 
            type="password" 
            class="w-full rounded text-sm"
            required 
          />
        </div>

        <div class="flex items-center gap-2">
          <input type="checkbox" id="lembrar" class="rounded border-slate-300 text-marca-700 focus:ring-marca-600" />
          <label for="lembrar" class="text-sm text-slate-600 cursor-pointer select-none">Lembrar deste computador</label>
        </div>

        <button 
          type="submit" 
          :disabled="form.processing"
          class="w-full bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors disabled:opacity-50"
        >
          <span v-if="form.processing">Entrando...</span>
          <span v-else>Entrar</span>
        </button>

        <p class="text-center text-sm text-slate-600">
          Não tem conta?
          <Link href="/cadastro" class="text-marca-700 hover:underline ml-1">
            Criar conta
          </Link>
        </p>
      </form>

    </div>
  </div>
</template>

<script setup>
import { Link, useForm } from '@inertiajs/vue3'

// CORRIGIDO: Utilizando useForm para gerenciar dados e estados de envio automaticamente
const form = useForm({
  Email: '',
  Senha: ''
})

// CORRIGIDO: De 'ejecutarLogin' para 'executarLogin' (com X)
const executarLogin = () => {
  // Dispara o formulário reativo direto para o endpoint do C#
  form.post('/login', {
    onError: () => {
      form.reset('Senha')
    }
  })
}
</script>