<template>
  <div class="min-h-screen bg-slate-100 flex flex-col items-center justify-start p-4 md:p-6 tabular-nums text-slate-900 print:bg-white print:p-0">
    
    <!-- Barra Superior de Controle (Oculta na Impressão) -->
    <div class="w-full max-w-[360px] mb-4 flex justify-between items-center print:hidden">
      <a href="/vendas/pdv" class="text-sm text-marca-700 hover:underline">
        ← Voltar à venda de balcão
      </a>
      <button
        @click="imprimir"
        class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
      >
        Imprimir cupom (80 mm)
      </button>
    </div>

    <!-- Comprovante Térmico (80mm / 300px ~ 340px) -->
    <div class="w-full max-w-[360px] bg-white p-5 rounded-md border border-slate-200 text-xs leading-tight print:rounded-none print:border-none print:p-0 print:max-w-full">
      
      <!-- Cabeçalho da Empresa -->
      <div class="text-center pb-3 border-b border-dashed border-slate-300 space-y-1">
        <h2 class="font-semibold text-sm">{{ Loja?.Nome || loja?.nome || 'RETSYS Ótica' }}</h2>
        <p v-if="Loja?.Cnpj || loja?.cnpj" class="text-xs text-slate-600">CNPJ: {{ Loja?.Cnpj || loja?.cnpj }}</p>
        <p v-if="Loja?.Endereco || loja?.endereco" class="text-xs text-slate-600">{{ Loja?.Endereco || loja?.endereco }}</p>
        <p v-if="Loja?.Telefone || loja?.telefone" class="text-xs text-slate-600">Tel: {{ Loja?.Telefone || loja?.telefone }}</p>
        <div class="pt-1">
          <span class="text-xs font-bold">Comprovante não fiscal</span>
        </div>
      </div>

      <!-- Detalhes do Documento -->
      <div class="py-2.5 border-b border-dashed border-slate-300 space-y-0.5 text-xs">
        <div class="flex justify-between">
          <span>Venda:</span>
          <span class="font-bold">{{ Venda?.NumeroVenda || venda?.numeroVenda }}</span>
        </div>
        <div class="flex justify-between">
          <span>Data/hora:</span>
          <span>{{ Venda?.DataVenda || venda?.dataVenda }}</span>
        </div>
        <div class="flex justify-between">
          <span>Vendedor:</span>
          <span>{{ Venda?.VendedorNome || venda?.vendedorNome }}</span>
        </div>
        <div class="flex justify-between pt-1">
          <span>Cliente:</span>
          <span class="font-bold truncate max-w-[180px]">{{ Venda?.ClienteNome || venda?.clienteNome }}</span>
        </div>
        <div v-if="Venda?.ClienteCpf || venda?.clienteCpf" class="flex justify-between text-xs">
          <span>CPF:</span>
          <span>{{ Venda?.ClienteCpf || venda?.clienteCpf }}</span>
        </div>
      </div>

      <!-- Lista de Itens -->
      <div class="py-3 border-b border-dashed border-slate-300">
        <div class="text-xs font-bold text-slate-700 flex justify-between mb-1.5 pb-1 border-b border-slate-200">
          <span>Qtd. x item</span>
          <span>Total</span>
        </div>

        <div class="space-y-2">
          <div
            v-for="(item, idx) in (Venda?.Itens || venda?.itens)"
            :key="idx"
            class="space-y-0.5"
          >
            <p class="font-bold text-xs">{{ item.descricao || item.Descricao }}</p>
            <div class="flex justify-between text-xs text-slate-600">
              <span>{{ item.quantidade || item.Quantidade }} un x R$ {{ formatMoney(item.precoUnitario || item.PrecoUnitario) }}</span>
              <span class="font-bold text-slate-900">R$ {{ formatMoney(item.total || item.Total) }}</span>
            </div>
          </div>
        </div>
      </div>

      <!-- Totais & Pagamento -->
      <div class="py-3 border-b border-dashed border-slate-300 space-y-1 text-xs">
        <div class="flex justify-between">
          <span>Subtotal:</span>
          <span>R$ {{ formatMoney(Venda?.ValorTotalBruto || venda?.valorTotalBruto) }}</span>
        </div>

        <div v-if="(Venda?.DescontoReais || venda?.descontoReais) > 0" class="flex justify-between">
          <span>Desconto:</span>
          <span>- R$ {{ formatMoney(Venda?.DescontoReais || venda?.descontoReais) }}</span>
        </div>

        <div class="flex justify-between font-bold text-sm pt-1 border-t border-slate-300">
          <span>Total pago:</span>
          <span>R$ {{ formatMoney(Venda?.ValorTotalLiquido || venda?.valorTotalLiquido) }}</span>
        </div>

        <div class="flex justify-between text-xs pt-1">
          <span>Pagamento:</span>
          <span class="font-bold">{{ Venda?.FormaPagamento || venda?.formaPagamento }}</span>
        </div>

        <div v-if="(Venda?.Parcelas || venda?.parcelas) > 1" class="flex justify-between text-xs">
          <span>Parcelamento:</span>
          <span>{{ Venda?.Parcelas || venda?.parcelas }}x</span>
        </div>
      </div>

      <!-- Rodapé / Termo de Garantia -->
      <div class="text-center pt-4 space-y-1.5 text-xs text-slate-700">
        <p class="font-bold text-slate-900">Obrigado pela preferência.</p>
        <p>Apresente este comprovante para ajustes, limpezas periódicas e garantias.</p>
        <p class="text-xs pt-1">Emitido pelo RETSYS</p>
      </div>

    </div>

  </div>
</template>

<script setup>
import { onMounted } from 'vue'

const props = defineProps({
  Venda: Object,
  venda: Object,
  Loja: Object,
  loja: Object
})

const imprimir = () => {
  window.print()
}

onMounted(() => {
  // auto-trigger print dialog if opened in popup
  // window.print()
})

const formatMoney = (val) => {
  if (val === undefined || val === null) return '0,00'
  return Number(val).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}
</script>

<style>
@media print {
  body {
    background: transparent !important;
  }
}
</style>

