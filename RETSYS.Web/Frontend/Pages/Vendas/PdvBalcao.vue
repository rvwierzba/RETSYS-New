<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">
      
      <!-- CABEÇALHO -->
      <div class="flex flex-col md:flex-row md:items-end justify-between gap-4">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Venda de balcão</h1>
          <p class="text-sm text-slate-600">Óculos de sol, armações avulsas, lentes de contato e acessórios.</p>
        </div>

        <div class="flex items-center gap-2">
          <Link 
            href="/vendas" 
            class="px-4 py-2 bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium rounded transition-colors"
          >
            Histórico de vendas
          </Link>
        </div>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-12 gap-5">
        
        <!-- COLUNA ESQUERDA: CATÁLOGO DE PRODUTOS & BUSCA (7 COLUNAS) -->
        <div class="lg:col-span-7 space-y-4">
          
          <!-- Seleção Rápida de Atendente e Cliente -->
          <div class="bg-white p-4 rounded-md border border-slate-200 grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Cliente</label>
              <select v-model="venda.clienteId" class="w-full rounded text-sm">
                <option :value="null">Consumidor não identificado</option>
                <option v-for="c in (Clientes || clientes || [])" :key="c.id || c.Id" :value="c.id || c.Id">
                  {{ c.nome || c.Nome }} ({{ c.telefone || c.Telefone || 'sem telefone' }})
                </option>
              </select>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Vendedor</label>
              <select v-model="venda.vendedorId" class="w-full rounded text-sm">
                <option :value="null">Usuário do caixa</option>
                <option v-for="v in (Vendedores || vendedores || [])" :key="v.id || v.Id" :value="v.id || v.Id">
                  {{ v.nome || v.Nome }}
                </option>
              </select>
            </div>
          </div>

          <!-- Busca de Produtos no Estoque -->
          <div class="bg-white p-4 rounded-md border border-slate-200 space-y-3">
            <div class="flex items-center justify-between">
              <span class="text-base font-semibold text-slate-900">Produtos em estoque</span>
              <button 
                type="button" 
                @click="abrirItemPersonalizado" 
                class="text-sm text-marca-700 hover:underline"
              >
                Adicionar item avulso
              </button>
            </div>

            <div class="relative">
              <input
                v-model="filtroProduto"
                type="text"
                placeholder="Buscar por marca, modelo, cor ou código"
                class="w-full rounded text-sm"
              />
            </div>

            <!-- Grade de Cards de Produtos com Clique Rápido -->
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-2 max-h-[460px] overflow-y-auto pr-1 custom-scrollbar">
              <div
                v-for="p in produtosFiltrados"
                :key="p.id || p.Id"
                @click="adicionarArmacao(p)"
                class="p-3 rounded border border-slate-200 hover:border-marca-600 hover:bg-slate-50 cursor-pointer transition-colors flex flex-col justify-between space-y-2"
              >
                <div>
                  <div class="flex items-center justify-between">
                    <span class="text-xs text-slate-600">
                      {{ p.marca || p.Marca || 'Marca' }}
                    </span>
                    <span class="text-xs tabular-nums text-slate-600">
                      Estoque: <span class="font-medium text-slate-900">{{ p.quantidadeEstoque || p.QuantidadeEstoque }}</span>
                    </span>
                  </div>
                  <h4 class="font-medium text-slate-900 text-sm mt-1">
                    {{ p.modeloReferencia || p.ModeloReferencia }}
                  </h4>
                  <p class="text-xs text-slate-600">{{ p.cor || p.Cor }}</p>
                </div>

                <div class="flex items-center justify-between pt-2 border-t border-slate-100 tabular-nums">
                  <p class="font-medium text-slate-900 text-sm">
                    R$ {{ formatMoney(p.precoVenda || p.PrecoVenda) }}
                  </p>
                  <span class="text-sm text-marca-700">
                    Adicionar
                  </span>
                </div>
              </div>
            </div>
          </div>

        </div>

        <!-- COLUNA DIREITA: CARRINHO DE COMPRAS & FECHAMENTO (5 COLUNAS) -->
        <div class="lg:col-span-5 space-y-4">
          <div class="bg-white p-4 rounded-md border border-slate-200 space-y-4">
            <div class="flex items-center justify-between border-b border-slate-100 pb-3">
              <h3 class="text-base font-semibold text-slate-900 tabular-nums">
                Itens da venda ({{ venda.itens.length }})
              </h3>
              <button 
                v-if="venda.itens.length > 0"
                @click="venda.itens = []"
                class="text-sm text-red-700 hover:underline"
              >
                Remover todos
              </button>
            </div>

            <!-- Lista de Itens no Carrinho -->
            <div v-if="venda.itens.length === 0" class="text-center py-10 text-slate-600 text-sm">
              <p>Nenhum item. Clique em um produto para adicionar.</p>
            </div>

            <div v-else class="divide-y divide-slate-100 max-h-[260px] overflow-y-auto pr-1 custom-scrollbar">
              <div 
                v-for="(item, idx) in venda.itens" 
                :key="idx" 
                class="py-2 flex items-center justify-between text-sm"
              >
                <div class="flex-1 truncate mr-2">
                  <p class="font-medium text-slate-900 truncate">{{ item.descricao }}</p>
                  <p class="text-xs text-slate-600 tabular-nums">
                    {{ item.quantidade }}x de R$ {{ formatMoney(item.precoUnitario) }}
                  </p>
                </div>

                <div class="flex items-center gap-2 tabular-nums">
                  <span class="text-slate-900">
                    R$ {{ formatMoney(item.quantidade * item.precoUnitario) }}
                  </span>
                  <button 
                    @click="removerItem(idx)" 
                    class="text-slate-500 hover:text-red-700 px-1"
                    title="Remover item"
                  >
                    ×
                  </button>
                </div>
              </div>
            </div>

            <!-- Totalizadores -->
            <div class="border-t border-slate-200 pt-3 space-y-2 tabular-nums text-sm">
              <div class="flex justify-between text-slate-600">
                <span>Subtotal</span>
                <span class="text-slate-900">R$ {{ formatMoney(subtotal) }}</span>
              </div>

              <div class="flex items-center justify-between text-slate-600">
                <span>Desconto (R$)</span>
                <input 
                  v-model.number="venda.desconto" 
                  type="number" 
                  step="0.01" 
                  min="0" 
                  placeholder="0.00" 
                  class="w-28 text-right rounded text-sm tabular-nums py-1"
                />
              </div>

              <div class="flex justify-between text-base font-semibold text-slate-900 pt-2 border-t border-slate-200">
                <span>Total</span>
                <span>R$ {{ formatMoney(totalFinal) }}</span>
              </div>
            </div>

            <!-- Formas de Pagamento Expressa -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Forma de pagamento</label>
              <div class="grid grid-cols-2 gap-2">
                <button 
                  type="button" 
                  v-for="fp in formasPagamento" 
                  :key="fp.id"
                  @click="venda.formaPagamento = fp.id"
                  :class="venda.formaPagamento === fp.id ? 'bg-marca-50 border-marca-600 text-marca-800' : 'bg-white border-slate-300 text-slate-700 hover:bg-slate-50'"
                  class="px-3 py-2 rounded border text-sm font-medium transition-colors flex items-center gap-1.5 justify-center"
                >
                  <span>{{ fp.icone }}</span>
                  <span>{{ fp.nome }}</span>
                </button>
              </div>
            </div>

            <!-- Botão de Finalizar Venda -->
            <button
              @click="finalizarVenda"
              :disabled="venda.itens.length === 0 || processando"
              class="w-full px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium transition-colors"
            >
              <span v-if="processando">Finalizando...</span>
              <span v-else>Finalizar venda e emitir cupom</span>
            </button>

            <!-- Cobrança eletrônica: ao aprovar, a venda é finalizada sozinha -->
            <button
              type="button"
              @click="abrirCobrancaVenda"
              :disabled="venda.itens.length === 0 || totalFinal <= 0 || processando"
              class="w-full bg-white border border-slate-300 hover:bg-slate-50 disabled:opacity-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors"
            >
              Cobrar no Pix ou na maquininha
            </button>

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
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { router, Link } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  Clientes: Array, clientes: Array,
  Armacoes: Array, armacoes: Array,
  Vendedores: Array, vendedores: Array,
  NomeLoja: String, nomeLoja: String
})

const filtroProduto = ref('')
const processando = ref(false)

const venda = ref({
  clienteId: null,
  vendedorId: null,
  formaPagamento: 'DINHEIRO',
  desconto: 0,
  itens: []
})

const formasPagamento = [
  { id: 'DINHEIRO', nome: 'Dinheiro', icone: '' },
  { id: 'PIX', nome: 'PIX', icone: '' },
  { id: 'CARTAO_DEBITO', nome: 'Débito', icone: '' },
  { id: 'CARTAO_CREDITO', nome: 'Crédito', icone: '' }
]

const produtosFiltrados = computed(() => {
  const lista = props.Armacoes || props.armacoes || []
  const busca = filtroProduto.value.toLowerCase().trim()
  if (!busca) return lista
  return lista.filter(p => {
    const mod = (p.modeloReferencia || p.ModeloReferencia || '').toLowerCase()
    const mar = (p.marca || p.Marca || '').toLowerCase()
    const cor = (p.cor || p.Cor || '').toLowerCase()
    const sku = (p.codigoSku || p.CodigoSku || '').toLowerCase()
    return mod.includes(busca) || mar.includes(busca) || cor.includes(busca) || sku.includes(busca)
  })
})

const subtotal = computed(() => {
  return venda.value.itens.reduce((acc, it) => acc + (it.quantidade * it.precoUnitario), 0)
})

const totalFinal = computed(() => {
  return Math.max(0, subtotal.value - (Number(venda.value.desconto) || 0))
})

const adicionarArmacao = (p) => {
  venda.value.itens.push({
    armacaoId: p.id || p.Id,
    descricao: `${p.marca || p.Marca || ''} - ${p.modeloReferencia || p.ModeloReferencia} (${p.cor || p.Cor})`,
    quantidade: 1,
    precoUnitario: p.precoVenda || p.PrecoVenda || 0
  })
}

const removerItem = (idx) => {
  venda.value.itens.splice(idx, 1)
}

const abrirItemPersonalizado = () => {
  const desc = prompt('Descrição do item (ex.: flanela, estojo, cordão):')
  if (!desc) return
  // Aceita o formato brasileiro (25,90 ou 1.025,90)
  const digitado = (prompt('Valor do item (R$):', '25,00') || '').trim()
  const normalizado = digitado.includes(',') ? digitado.replace(/\./g, '').replace(',', '.') : digitado
  const preco = Math.round((parseFloat(normalizado) || 0) * 100) / 100
  if (preco <= 0) {
    alert('Informe um valor maior que zero.')
    return
  }
  venda.value.itens.push({
    armacaoId: null,
    descricao: desc,
    quantidade: 1,
    precoUnitario: preco
  })
}

const finalizarVenda = () => enviarVenda({})

// extras: campos adicionais do payload (ex.: cobrancaId quando a venda foi paga por cobrança eletrônica)
const enviarVenda = (extras) => {
  if (venda.value.itens.length === 0) return
  processando.value = true

  // O backend espera "descontoReais" (VendaBalcaoInputDto)
  const { desconto, ...dadosVenda } = venda.value
  router.post('/vendas/finalizar', { ...dadosVenda, descontoReais: Number(desconto) || 0, ...extras }, {
    preserveScroll: true,
    onSuccess: () => {
      venda.value.itens = []
      venda.value.desconto = 0
    },
    onFinish: () => {
      processando.value = false
    }
  })
}

// Cobrança eletrônica avulsa (Pix / link / maquininha) via ModalCobranca
const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'AVULSA', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })

const abrirCobrancaVenda = () => {
  if (venda.value.itens.length === 0 || totalFinal.value <= 0) return
  cobrancaAlvo.value = {
    alvo: 'AVULSA',
    ordemServicoId: null,
    parcelaId: null,
    valor: Math.round(totalFinal.value * 100) / 100,
    descricao: 'Venda no balcão'
  }
  cobrancaAberta.value = true
}

// Pagamento aprovado: finaliza a venda pelo mesmo fluxo, vinculando a cobrança
const aoAprovarCobranca = (cobranca) => {
  if (!cobranca?.id || processando.value) return
  enviarVenda({ cobrancaId: String(cobranca.id) })
}

const aoFecharCobranca = () => {
  cobrancaAberta.value = false
}

const formatMoney = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}
</script>
