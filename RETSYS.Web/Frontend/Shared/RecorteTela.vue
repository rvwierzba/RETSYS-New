<template>
  <!-- Mostra só um trecho de uma captura de tela, mantendo a proporção do recorte em qualquer largura.
       A posição do <figure> fica livre para quem usa (ex.: absolute para sobrepor a outro recorte). -->
  <figure class="overflow-hidden bg-white">
    <div class="relative w-full" :style="{ aspectRatio: `${w} / ${h}` }">
      <img
        :src="src"
        :alt="alt"
        :loading="carregarJa ? 'eager' : 'lazy'"
        class="absolute block max-w-none h-auto select-none"
        :style="{ width: `${(larguraOriginal / w) * 100}%`, left: `${(-x / w) * 100}%`, top: `${(-y / h) * 100}%` }"
      />
    </div>
  </figure>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  src: { type: String, required: true },
  alt: { type: String, required: true },
  /** Área da captura em pixels da imagem original: [x, y, largura, altura]. */
  recorte: { type: Array, required: true },
  larguraOriginal: { type: Number, default: 2160 },
  carregarJa: { type: Boolean, default: false },
})

const x = computed(() => props.recorte[0])
const y = computed(() => props.recorte[1])
const w = computed(() => props.recorte[2])
const h = computed(() => props.recorte[3])
</script>
