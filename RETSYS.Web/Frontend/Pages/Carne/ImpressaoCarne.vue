<template>
  <div class="min-h-screen bg-slate-100 p-4 md:p-6 text-slate-900 print:bg-white print:p-0">
    
    <!-- Barra Superior de Controle (Oculta na Impressão) -->
    <div class="max-w-4xl mx-auto mb-5 flex flex-wrap justify-between items-center gap-3 print:hidden">
      <div class="flex items-center gap-3">
        <a href="/ordens" class="text-sm text-marca-700 hover:underline">
          ← Ordens de serviço
        </a>
        <span class="text-slate-300">|</span>
        <span class="text-sm font-semibold text-slate-900">
          Carnê da OS {{ (Ordem || ordem)?.numeroOS || (Ordem || ordem)?.NumeroOS }}
        </span>
      </div>
      
      <div class="flex items-center gap-2">
        <button
          @click="imprimir"
          class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
        >
          <span>Imprimir carnê</span>
        </button>
      </div>
    </div>

    <!-- Lista de Lâminas do Carnê (Impressão A4) -->
    <div class="max-w-4xl mx-auto space-y-4 print:space-y-4 print:max-w-full">
      
      <div
        v-for="(p, index) in parcelasLista"
        :key="p.id || p.Id || index"
        class="bg-white p-5 rounded-md border border-slate-300 print:border-slate-800 print:rounded-none page-break-inside-avoid"
      >
        <div class="grid grid-cols-1 md:grid-cols-12 gap-4">
          
          <!-- Canhoto da Ótica (4 Colunas) -->
          <div class="md:col-span-4 border-r-0 md:border-r-2 border-dashed border-slate-300 md:pr-4 space-y-2 text-xs">
            <div class="pb-2 border-b border-slate-200">
              <p class="font-semibold text-xs">{{ (Loja || loja)?.Nome || (Loja || loja)?.nome || 'RETSYS Ótica' }}</p>
              <p class="text-xs text-slate-600 font-bold">Canhoto da ótica</p>
            </div>

            <div class="space-y-1 text-xs">
              <p><span class="font-bold">OS:</span> {{ (Ordem || ordem)?.numeroOS || (Ordem || ordem)?.NumeroOS }}</p>
              <p><span class="font-bold">Parcela:</span> {{ p.numeroParcela || p.NumeroParcela }} / {{ p.totalParcelas || p.TotalParcelas || parcelasLista.length }}</p>
              <p><span class="font-bold">Vencimento:</span> <span class="font-semibold text-slate-900">{{ p.dataVencimento || p.DataVencimento }}</span></p>
              <p><span class="font-bold">Valor:</span> <span class="font-semibold text-slate-900">R$ {{ formatMoney(p.valor || p.Valor) }}</span></p>
              <p class="truncate"><span class="font-bold">Cliente:</span> {{ (Ordem || ordem)?.cliente?.nome || (Ordem || ordem)?.Cliente?.Nome }}</p>
            </div>

            <div class="pt-3 border-t border-slate-200 text-xs space-y-1">
              <p>Autenticação / visto:</p>
            </div>
          </div>

          <!-- Lâmina do Cliente / Carnê Principal (8 Colunas) -->
          <div class="md:col-span-8 md:pl-2 space-y-3 text-xs">
            
            <div class="flex justify-between items-start pb-2 border-b border-slate-200">
              <div>
                <h3 class="font-semibold text-sm text-slate-900">{{ (Loja || loja)?.Nome || (Loja || loja)?.nome || 'RETSYS Ótica' }}</h3>
                <p class="text-xs text-slate-600">
                  CNPJ: {{ (Loja || loja)?.Cnpj || (Loja || loja)?.cnpj || '00.000.000/0001-00' }} | Tel: {{ (Loja || loja)?.Telefone || (Loja || loja)?.telefone }}
                </p>
              </div>
              <div class="text-right">
                <span class="border border-slate-800 tabular-nums font-bold text-xs px-2 py-0.5 rounded">
                  Parcela {{ p.numeroParcela || p.NumeroParcela }} / {{ p.totalParcelas || p.TotalParcelas || parcelasLista.length }}
                </span>
              </div>
            </div>

            <!-- Dados da Parcela -->
            <div class="grid grid-cols-2 md:grid-cols-4 gap-2 p-2 rounded border border-slate-300 text-center tabular-nums">
              <div>
                <p class="text-xs font-bold text-slate-600">Nº do documento</p>
                <p class="font-bold text-xs">{{ (Ordem || ordem)?.numeroOS || (Ordem || ordem)?.NumeroOS }}-{{ p.numeroParcela || p.NumeroParcela }}</p>
              </div>
              <div>
                <p class="text-xs font-bold text-slate-600">Emissão</p>
                <p class="font-bold text-xs">{{ (Ordem || ordem)?.dataEntrada || (Ordem || ordem)?.DataEntrada }}</p>
              </div>
              <div>
                <p class="text-xs font-bold text-slate-600">Vencimento</p>
                <p class="font-bold text-xs">{{ p.dataVencimento || p.DataVencimento }}</p>
              </div>
              <div>
                <p class="text-xs font-bold text-slate-600">Valor da parcela</p>
                <p class="font-bold text-xs">R$ {{ formatMoney(p.valor || p.Valor) }}</p>
              </div>
            </div>

            <!-- Dados do Pagador -->
            <div class="text-xs space-y-0.5">
              <p><span class="font-bold">Pagador:</span> {{ (Ordem || ordem)?.cliente?.nome || (Ordem || ordem)?.Cliente?.Nome }} - CPF: {{ (Ordem || ordem)?.cliente?.cpf || (Ordem || ordem)?.Cliente?.CPF }}</p>
              <p><span class="font-bold">Endereço:</span> {{ (Ordem || ordem)?.cliente?.endereco || (Ordem || ordem)?.Cliente?.Endereco }}</p>
            </div>

            <!-- Instruções de Pagamento -->
            <div class="p-2 rounded border border-slate-300 text-xs text-slate-800 space-y-0.5">
              <p class="font-bold">Instruções de pagamento</p>
              <p>• Pagável no caixa da ótica até o vencimento.</p>
              <p>• Após o vencimento, incidirão juros de mora de 1% ao mês e multa por atraso.</p>
              <p>• Mantenha seus pagamentos em dia para preservar seu limite de crediário.</p>
            </div>

            <!-- Botão de Quitação Rápida no Balcão (Oculto na Impressão) -->
            <div v-if="!p.paga && !p.Paga" class="pt-2 flex justify-end gap-2 print:hidden">
              <button
                type="button"
                @click="abrirCobrancaParcela(p)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors"
              >
                Cobrar por Pix ou cartão
              </button>
              <button
                @click="quitarParcela(p.id || p.Id, p.valor || p.Valor)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors"
              >
                <span>Receber esta parcela</span>
              </button>
            </div>
            <div v-else class="pt-2 flex justify-end print:hidden">
              <span class="text-xs font-medium text-emerald-800 bg-emerald-50 px-1.5 py-0.5 rounded">
                Paga em {{ p.dataPagamento || p.DataPagamento }}
              </span>
            </div>

          </div>

        </div>
      </div>

    </div>

    <ModalCobranca
      :aberto="cobrancaAberta"
      v-bind="cobrancaAlvo"
      @fechar="aoFecharCobranca"
      @aprovada="aoAprovarCobranca"
    />

  </div>
</template>

<script setup>
import { computed, ref } from 'vue'
import { router } from '@inertiajs/vue3'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  Ordem: Object,
  ordem: Object,
  Loja: Object,
  loja: Object
})

const parcelasLista = computed(() => {
  return (props.Ordem?.Parcelas || props.Ordem?.parcelas || props.ordem?.Parcelas || props.ordem?.parcelas || [])
})

const imprimir = () => {
  window.print()
}

const quitarParcela = (parcelaId, valor) => {
  if (confirm(`Confirmar recebimento de R$ ${formatMoney(valor)} para quitação desta parcela?`)) {
    router.post(`/parcelas/${parcelaId}/quitar`, {
      valorPago: valor,
      formaPagamento: 'DINHEIRO',
      observacao: 'Quitação efetuada no balcão'
    }, {
      preserveScroll: true
    })
  }
}

// Cobrança eletrônica da parcela (Pix / link / maquininha) via ModalCobranca
const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'PARCELA', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })
let cobrancaFoiAprovada = false

const abrirCobrancaParcela = (p) => {
  const os = props.Ordem || props.ordem || {}
  const osId = os.id || os.Id
  const numeroOS = os.numeroOS || os.NumeroOS
  cobrancaAlvo.value = {
    alvo: 'PARCELA',
    ordemServicoId: osId ? String(osId) : null,
    parcelaId: String(p.id || p.Id),
    valor: Number(p.valor || p.Valor || 0),
    descricao: `Parcela ${p.numeroParcela || p.NumeroParcela} da OS ${numeroOS}`
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

const aoAprovarCobranca = () => {
  cobrancaFoiAprovada = true
}

const aoFecharCobranca = (cobranca) => {
  cobrancaAberta.value = false
  if (cobrancaFoiAprovada || cobranca?.status === 'APROVADA') {
    cobrancaFoiAprovada = false
    router.reload({ preserveScroll: true })
  }
}

const formatMoney = (val) => {
  if (val === undefined || val === null) return '0,00'
  return Number(val).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}
</script>

<style>
@media print {
  .page-break-inside-avoid {
    break-inside: avoid;
    page-break-inside: avoid;
  }
}
</style>

