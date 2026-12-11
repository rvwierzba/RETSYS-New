<template>
  <!-- Marca oficial: símbolo WO + "RET" + "SYS" em turquesa (cor do logo). Usar em vez de escrever o nome solto. -->
  <span class="inline-flex items-center gap-2.5 select-none" :aria-label="'RETSYS'">
    <img :src="'/img/logo-wo.png'" alt="" :class="tamanhos[tamanho].simbolo" class="w-auto object-contain" />
    <span :class="[tamanhos[tamanho].texto, escuro ? 'text-white' : 'text-slate-900']" class="font-bold tracking-wide leading-none">
      RET<span :class="escuro ? 'text-logo-400' : 'text-logo-600'">SYS</span>
    </span>
  </span>
</template>

<script setup>
defineProps({
  tamanho: { type: String, default: 'md' }, // sm | md | lg
  escuro: { type: Boolean, default: false } // true sobre fundo escuro
})

const tamanhos = {
  sm: { simbolo: 'h-6', texto: 'text-base' },
  md: { simbolo: 'h-8', texto: 'text-xl' },
  lg: { simbolo: 'h-12', texto: 'text-3xl' }
}
</script>
