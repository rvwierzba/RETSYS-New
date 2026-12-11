<template>
  <div class="min-h-screen bg-slate-100 flex items-center justify-center p-4">
    <div class="w-full max-w-md bg-white border border-slate-200 rounded-md p-6 space-y-4 text-center">
      <div class="flex justify-center"><MarcaRetsys /></div>
      <template v-if="situacao === 'aprovado'">
        <h1 class="text-xl font-semibold text-emerald-800">Pagamento recebido</h1>
        <p class="text-slate-600">Obrigado! A ótica já foi avisada e o pagamento aparece no sistema em instantes. Você pode fechar esta página.</p>
      </template>
      <template v-else-if="situacao === 'pendente'">
        <h1 class="text-xl font-semibold text-amber-800">Pagamento em análise</h1>
        <p class="text-slate-600">Assim que o Mercado Pago aprovar, a ótica é avisada automaticamente. Você pode fechar esta página.</p>
      </template>
      <template v-else>
        <h1 class="text-xl font-semibold text-red-800">Pagamento não concluído</h1>
        <p class="text-slate-600">O pagamento não foi aprovado. Você pode tentar de novo pelo mesmo link ou falar com a ótica.</p>
      </template>
    </div>
  </div>
</template>

<script setup>
import MarcaRetsys from '../../Shared/MarcaRetsys.vue'
defineProps({ situacao: { type: String, default: 'aprovado' } })
</script>
