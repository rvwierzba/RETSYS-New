<template>
  <div class="min-h-screen bg-slate-100 lg:grid lg:grid-cols-2">
    <!-- Painel da marca (telas grandes) -->
    <aside class="hidden lg:flex flex-col justify-between bg-marca-900 text-marca-100 p-12">
      <Link href="/"><MarcaRetsys tamanho="lg" escuro /></Link>
      <div class="max-w-md space-y-4">
        <p class="text-2xl font-semibold text-white leading-snug">Da receita à entrega dos óculos, a ótica inteira em um só lugar.</p>
        <ul class="space-y-2 text-marca-100">
          <li class="flex gap-3"><span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-400 shrink-0"></span>Ordens de serviço, laboratório e entregas</li>
          <li class="flex gap-3"><span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-400 shrink-0"></span>Caixa, carnê, PIX e comissões</li>
          <li class="flex gap-3"><span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-400 shrink-0"></span>Avisos automáticos pelo WhatsApp</li>
        </ul>
      </div>
      <p class="text-sm text-marca-300">Sistema de gestão para óticas</p>
    </aside>

    <div class="flex items-center justify-center p-4 min-h-screen lg:min-h-0">
    <div class="w-full max-w-sm bg-white rounded-md border border-slate-200 shadow-sm p-6 space-y-5">

      <div class="space-y-1">
        <Link href="/" class="lg:hidden"><MarcaRetsys tamanho="lg" /></Link>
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
  </div>
</template>

<script setup>
import { Link, useForm } from '@inertiajs/vue3'
import MarcaRetsys from '../../Shared/MarcaRetsys.vue'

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