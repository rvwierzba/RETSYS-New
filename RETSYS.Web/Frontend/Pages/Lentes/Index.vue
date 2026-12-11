<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">
      
      <!-- Cabeçalho Principal da Tabela de Preço da Ótica -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-4">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">
            Tabela de lentes
          </h1>
          <p class="text-sm text-slate-600">
            Lentes da ótica, preços de custo e venda, tratamentos e meio par.
          </p>
        </div>

        <!-- Abas -->
        <div class="inline-flex rounded border border-slate-300 bg-white overflow-hidden self-start md:self-auto">
          <button 
            @click="abaAtiva = 'precos'" 
            :class="[abaAtiva === 'precos' ? 'bg-marca-50 text-marca-800 font-medium' : 'text-slate-600 hover:bg-slate-50']"
            class="px-3 py-1.5 text-sm border-r border-slate-200 transition-colors"
          >
            Preços
          </button>
          <button 
            @click="abaAtiva = 'catalogo'" 
            :class="[abaAtiva === 'catalogo' ? 'bg-marca-50 text-marca-800 font-medium' : 'text-slate-600 hover:bg-slate-50']"
            class="px-3 py-1.5 text-sm border-r border-slate-200 transition-colors"
          >
            Lentes cadastradas
          </button>
          <button 
            @click="abaAtiva = 'importar'" 
            :class="[abaAtiva === 'importar' ? 'bg-marca-50 text-marca-800 font-medium' : 'text-slate-600 hover:bg-slate-50']"
            class="px-3 py-1.5 text-sm transition-colors"
          >
            Importar tabela
          </button>
        </div>
      </div>

      <!-- =========================================================================
           ABA 1: TABELA DE PREÇOS DE VENDAS
           ========================================================================= -->
      <div v-if="abaAtiva === 'precos'" class="grid grid-cols-1 lg:grid-cols-3 gap-5">
        
        <!-- Listagem e Filtro de Preços Configurados (Duas Colunas) -->
        <div class="lg:col-span-2 bg-white p-5 rounded-md border border-slate-200 space-y-4">
          <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
            <h3 class="text-base font-semibold text-slate-900">Preços cadastrados</h3>
            <input 
              v-model="filtroBusca"
              type="text" 
              placeholder="Filtrar por fabricante, bloco ou tratamento" 
              class="rounded text-sm w-full sm:max-w-xs"
            />
          </div>

          <div v-if="precosFiltrados.length === 0" class="text-center py-10 text-slate-600 text-sm">
            Nenhum preço encontrado para este filtro.
          </div>

          <div v-else class="overflow-x-auto">
            <table class="w-full text-left text-sm border-collapse">
              <thead>
                <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                  <th class="py-2 px-3">Laboratório / bloco</th>
                  <th class="py-2 px-3">Tipo / tratamento</th>
                  <th class="py-2 px-3 text-center">Índice</th>
                  <th class="py-2 px-3 text-right">Custo</th>
                  <th class="py-2 px-3 text-right">Venda (par)</th>
                  <th class="py-2 px-3 text-right" title="Preço de uma lente: % do valor do par">Meio par</th>
                  <th v-if="podeGerir" class="py-2 px-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="preco in precosFiltrados" :key="preco.id" class="hover:bg-slate-50 transition-colors">
                  <td class="py-2 px-3">
                    <p class="font-medium text-slate-900">{{ preco.laboratorio }}</p>
                    <p class="text-xs text-slate-600">{{ preco.blocoTipo }}</p>
                  </td>
                  <td class="py-2 px-3 text-slate-700">
                    <span>{{ preco.tipo }}</span>
                    <p class="text-xs text-slate-600" v-if="preco.tratamento">
                      {{ preco.tratamento }}
                    </p>
                  </td>
                  <td class="py-2 px-3 text-center tabular-nums text-slate-700">{{ preco.indiceRefracao }}</td>
                  <td class="py-2 px-3 text-right tabular-nums text-slate-600">R$ {{ formatMoeda(preco.precoCusto) }}</td>
                  <td class="py-2 px-3 text-right font-medium text-slate-900 tabular-nums">R$ {{ formatMoeda(preco.precoVenda) }}</td>
                  <td class="py-2 px-3 text-right tabular-nums">
                    <span class="text-slate-900">R$ {{ formatMoeda(preco.precoMeioPar) }}</span>
                    <span class="block text-xs text-slate-600">{{ formatPercentual(preco.percentualMeioParEfetivo) }}%{{ preco.percentualMeioPar ? ' (linha)' : ' (padrão)' }}</span>
                  </td>
                  <td v-if="podeGerir" class="py-2 px-3 text-right">
                   <div v-if="preco.editavel" class="flex items-center justify-end gap-1">
                    <button @click="abrirModalEdicaoPreco(preco)" class="text-marca-700 hover:bg-slate-100 px-2 py-1 text-sm rounded transition-colors">
                      Editar
                    </button>
                    <button @click="removerPreco(preco.id)" class="text-red-700 hover:bg-red-50 px-2 py-1 text-sm rounded transition-colors">
                      Remover
                    </button>
                   </div>
                   <span v-else class="text-xs text-slate-600" title="Linha herdada da tabela da matriz">Matriz</span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Painel Lateral Direto: Cadastros Operacionais Unificados (Uma Coluna) -->
        <div v-if="podeGerir" class="space-y-5 h-fit">

          <!-- CONFIGURAÇÃO DO MEIO PAR (gestão) -->
          <div class="bg-white p-5 rounded-md border border-slate-200 space-y-3">
            <h3 class="text-base font-semibold text-slate-900">Meio par (1 lente)</h3>
            <p class="text-xs text-slate-600">
              Quando o cliente leva só uma lente, a OS cobra este percentual do valor de tabela do par.
              Para uma lente específica, informe o % na própria linha (editar preço).
            </p>
            <form @submit.prevent="salvarMeioPar" class="flex items-end gap-2">
              <div class="flex-1">
                <label class="block text-xs font-medium text-slate-600 mb-1">% do valor do par</label>
                <input v-model.number="percentualMeioPar" type="number" min="1" max="100" step="0.5" class="w-full rounded tabular-nums text-sm" required />
              </div>
              <button type="submit" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">Salvar</button>
            </form>
            <p class="text-xs text-slate-600 tabular-nums">Ex.: par de R$ 400,00 → meio par R$ {{ formatMoeda(400 * (Number(percentualMeioPar) || 0) / 100) }}</p>
          </div>
          
          <!-- FORMULÁRIO RÁPIDO: NOVO PREÇO NA TABELA -->
          <div class="bg-white p-5 rounded-md border border-slate-200 space-y-4">
            <h3 class="text-base font-semibold text-slate-900">Novo preço</h3>
            
            <form @submit.prevent="cadastrarPreco" class="space-y-4">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Lente *</label>
                <select v-model="formPreco.LenteId" class="w-full rounded text-sm" required>
                  <option value="NOVA">Nova lente (cadastrar agora)</option>
                  <option v-for="l in LentesMapeadas" :key="l.id" :value="l.id">
                    [{{ l.laboratorio }}] {{ l.tipo }} {{ l.surfacada ? '(surfaçada)' : '' }}
                  </option>
                </select>
              </div>

              <!-- Campos de Nova Lente se selecionado NOVA -->
              <div v-if="formPreco.LenteId === 'NOVA'" class="space-y-3 pl-3 border-l-2 border-slate-200">
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório / fabricante *</label>
                  <input v-model="formPreco.Laboratorio" type="text" placeholder="Ex.: Essilor, Hoya, Zeiss" class="w-full rounded text-sm" required />
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Bloco / modelo *</label>
                  <input v-model="formPreco.NomeBloco" type="text" placeholder="Ex.: Varilux Comfort, Orma" class="w-full rounded text-sm" required />
                </div>
                <div class="flex items-center justify-between">
                  <span class="text-sm text-slate-700">Lente surfaçada</span>
                  <input type="checkbox" v-model="formPreco.Surfacada" class="rounded border-slate-300 text-marca-700 h-4 w-4" />
                </div>
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Tipo *</label>
                <select v-model="formPreco.Tipo" class="w-full rounded text-sm" required>
                  <option value="MONOFOCAL">Monofocal</option>
                  <option value="BIFOCAL">Bifocal</option>
                  <option value="PROGRESSIVA">Progressiva</option>
                  <option value="OCUPACIONAL">Ocupacional</option>
                </select>
              </div>

              <div class="grid grid-cols-1 gap-3">
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Índice de refração *</label>
                  <input v-model.number="formPreco.IndiceRefracao" type="number" step="0.01" placeholder="Ex.: 1.56" class="w-full rounded text-sm tabular-nums" required />
                </div>
                
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Tratamento *</label>
                  <input 
                    v-model="formPreco.Tratamento" 
                    type="text" 
                    list="tratamentos-sugeridos" 
                    placeholder="Ex.: Antirreflexo Premium, BlueCut" 
                    class="w-full rounded text-sm" 
                    required 
                  />
                  <datalist id="tratamentos-sugeridos">
                    <option v-for="t in tratamentosLista" :key="t" :value="t" />
                  </datalist>
                </div>
              </div>

              <div class="grid grid-cols-2 gap-3">
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Preço de custo (R$) *</label>
                  <input v-model.number="formPreco.PrecoCusto" type="number" step="0.01" class="w-full rounded text-sm tabular-nums" required />
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-600 mb-1">Preço de venda (R$) *</label>
                  <input v-model.number="formPreco.PrecoVenda" type="number" step="0.01" class="w-full rounded text-sm tabular-nums" required />
                </div>
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">% de meio par desta linha (opcional)</label>
                <input v-model.number="formPreco.PercentualMeioPar" type="number" min="1" max="100" step="0.5" :placeholder="`Padrão da loja: ${formatPercentual(percentualMeioParPadrao)}%`" class="w-full rounded text-sm tabular-nums" />
              </div>

              <button type="submit" :disabled="formPreco.processing" class="w-full bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors">
                <span v-if="formPreco.processing">Salvando...</span>
                <span v-else>Salvar preço</span>
              </button>
            </form>
          </div>
        </div>
      </div>

      <!-- =========================================================================
           ABA 2: CATÁLOGO DE LENTES CADASTRADAS (CRUD BASE)
           ========================================================================= -->
      <div v-if="abaAtiva === 'catalogo'" class="bg-white p-5 rounded-md border border-slate-200 space-y-4">
        <div class="flex items-center justify-between border-b border-slate-200 pb-3">
          <div>
            <h3 class="text-base font-semibold text-slate-900">Lentes cadastradas</h3>
            <p class="text-xs text-slate-600">Blocos e laboratórios usados nos preços.</p>
          </div>
          <button 
            @click="abrirModalNovaLente" 
            class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            <span>Nova lente</span>
          </button>
        </div>

        <div v-if="LentesMapeadas.length === 0" class="text-center py-10 text-slate-600 text-sm">
          Nenhuma lente cadastrada.
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 text-slate-600 text-xs font-medium">
                <th class="py-2 px-3">Laboratório / fornecedor</th>
                <th class="py-2 px-3">Bloco / design</th>
                <th class="py-2 px-3">Tipo</th>
                <th class="py-2 px-3 text-right">Ações</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-for="lente in LentesMapeadas" :key="lente.id" class="hover:bg-slate-50 transition-colors">
                <td class="py-2 px-3 font-medium text-slate-900">{{ lente.laboratorio }}</td>
                <td class="py-2 px-3 text-slate-700">{{ lente.tipo }}</td>
                <td class="py-2 px-3">
                  <span :class="lente.surfacada ? 'text-slate-900' : 'text-slate-700'" class="text-sm">
                    {{ lente.surfacada ? 'Surfaçada' : 'Pronta' }}
                  </span>
                </td>
                <td class="py-2 px-3 text-right whitespace-nowrap">
                  <button @click="abrirModalEdicaoLente(lente)" class="text-marca-700 hover:bg-slate-100 px-2 py-1 text-sm rounded transition-colors">
                    Editar
                  </button>
                  <button @click="removerLenteBase(lente.id)" class="text-red-700 hover:bg-red-50 px-2 py-1 text-sm rounded transition-colors">
                    Excluir
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- =========================================================================
           ABA 3: IMPORTADOR INTELIGENTE POR IA (OLLAMA LOCAL)
           ========================================================================= -->
      <div v-if="abaAtiva === 'importar'" class="bg-white p-5 rounded-md border border-slate-200 space-y-4 max-w-3xl">
        <div>
          <h3 class="text-base font-semibold text-slate-900">
            Importar tabela do fornecedor
          </h3>
          <p class="text-sm text-slate-600 mt-1">
            Cole uma variação por linha com o tipo (Monofocal, Bifocal, Progressiva ou Ocupacional), o índice (ex.: 1.56), o tratamento e os valores de custo e venda.
            Ex.: <span class="tabular-nums">Monofocal 1.56 Antirreflexo - Custo 45,00 Venda 135,00</span>
          </p>
        </div>

        <div class="space-y-4">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório / fornecedor *</label>
            <input v-model="formImportacao.Laboratorio" type="text" placeholder="Ex.: Laboratório Regional Ltda" class="w-full rounded text-sm" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Linhas da tabela do fornecedor *</label>
            <textarea v-model="formImportacao.TextoBruto" rows="10" placeholder="Cole as linhas aqui (ex.: Monofocal 1.56 AR - Custo 45.00)" class="w-full rounded text-sm tabular-nums"></textarea>
          </div>

          <div class="flex justify-end">
            <button 
              @click="processarTabelaPorIA" 
              :disabled="carregandoImportacao || !formImportacao.Laboratorio || !formImportacao.TextoBruto" 
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="carregandoImportacao">Importando...</span>
              <span v-else>Importar e salvar</span>
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL DE EDIÇÃO DE PREÇO DE LENTE -->
      <div v-if="modalEdicaoPrecoAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">Editar preço</h3>
            <button @click="modalEdicaoPrecoAberta = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarEdicaoPreco" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Lente *</label>
              <select v-model="formEdicaoPreco.LenteId" class="w-full rounded text-sm" required>
                <option v-for="l in LentesMapeadas" :key="l.id" :value="l.id">
                  [{{ l.laboratorio }}] {{ l.tipo }}
                </option>
              </select>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Tipo *</label>
              <select v-model="formEdicaoPreco.Tipo" class="w-full rounded text-sm" required>
                <option value="MONOFOCAL">Monofocal</option>
                <option value="BIFOCAL">Bifocal</option>
                <option value="PROGRESSIVA">Progressiva</option>
                <option value="OCUPACIONAL">Ocupacional</option>
              </select>
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Índice de refração *</label>
                <input v-model.number="formEdicaoPreco.IndiceRefracao" type="number" step="0.01" class="w-full rounded text-sm tabular-nums" required />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Tratamento *</label>
                <input v-model="formEdicaoPreco.Tratamento" type="text" class="w-full rounded text-sm" required />
              </div>
            </div>

            <div class="grid grid-cols-2 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Preço de custo (R$) *</label>
                <input v-model.number="formEdicaoPreco.PrecoCusto" type="number" step="0.01" class="w-full rounded text-sm tabular-nums" required />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Preço de venda (R$) *</label>
                <input v-model.number="formEdicaoPreco.PrecoVenda" type="number" step="0.01" class="w-full rounded text-sm tabular-nums" required />
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">% de meio par desta linha (vazio = padrão da loja)</label>
              <input v-model.number="formEdicaoPreco.PercentualMeioPar" type="number" min="1" max="100" step="0.5" :placeholder="`Padrão: ${formatPercentual(percentualMeioParPadrao)}%`" class="w-full rounded text-sm tabular-nums" />
              <p class="text-xs text-slate-600 mt-1">Meio par atual: R$ {{ formatMoeda((Number(formEdicaoPreco.PrecoVenda) || 0) * (Number(formEdicaoPreco.PercentualMeioPar) || percentualMeioParPadrao) / 100) }}</p>
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button type="button" @click="modalEdicaoPrecoAberta = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">Cancelar</button>
              <button type="submit" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium transition-colors">Salvar preço</button>
            </div>
          </form>
        </div>
      </div>

      <!-- MODAL DE EDIÇÃO DE LENTE BASE -->
      <div v-if="modalEdicaoLenteAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">Editar lente</h3>
            <button @click="modalEdicaoLenteAberta = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarEdicaoLente" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório / fornecedor *</label>
              <input v-model="formEdicaoLente.Laboratorio" type="text" class="w-full rounded text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Bloco / design *</label>
              <input v-model="formEdicaoLente.Tipo" type="text" class="w-full rounded text-sm" required />
            </div>

            <div class="flex items-center justify-between">
              <div>
                <span class="block text-sm text-slate-900">Lente surfaçada</span>
                <span class="text-xs text-slate-600">Marque se for bloco feito sob medida para a receita</span>
              </div>
              <input type="checkbox" v-model="formEdicaoLente.Surfacada" class="rounded border-slate-300 text-marca-700 h-4 w-4" />
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button type="button" @click="modalEdicaoLenteAberta = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">Cancelar</button>
              <button type="submit" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium transition-colors">Salvar lente</button>
            </div>
          </form>
        </div>
      </div>

      <!-- MODAL DE CADASTRO DE NOVA LENTE BASE -->
      <div v-if="modalNovaLenteAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">Nova lente</h3>
            <button @click="modalNovaLenteAberta = false" class="text-slate-500 hover:text-slate-900 text-lg leading-none">×</button>
          </div>

          <form @submit.prevent="salvarNovaLente" class="space-y-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório / fabricante *</label>
              <input v-model="formNovaLente.Laboratorio" type="text" placeholder="Ex.: Essilor, Hoya, Zeiss" class="w-full rounded text-sm" required />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Bloco / design *</label>
              <input v-model="formNovaLente.Tipo" type="text" placeholder="Ex.: Varilux Comfort, Orma" class="w-full rounded text-sm" required />
            </div>

            <div class="flex items-center justify-between">
              <div>
                <span class="block text-sm text-slate-900">Lente surfaçada</span>
                <span class="text-xs text-slate-600">Marque se for bloco feito sob medida para a receita</span>
              </div>
              <input type="checkbox" v-model="formNovaLente.Surfacada" class="rounded border-slate-300 text-marca-700 h-4 w-4" />
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button type="button" @click="modalNovaLenteAberta = false" class="px-4 py-2 rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium">Cancelar</button>
              <button type="submit" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium transition-colors">Cadastrar lente</button>
            </div>
          </form>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { router, useForm, usePage } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const page = usePage()

const props = defineProps({
  Lentes: { type: Array, default: () => [] },
  lentes: { type: Array, default: () => [] },
  precos: { type: Array, default: () => [] },
  Precos: { type: Array, default: () => [] },
  TratamentosSugeridos: { type: Array, default: () => [] },
  tratamentosSugeridos: { type: Array, default: () => [] },
  IsAdmin: { type: Boolean, default: true },
  isAdmin: { type: Boolean, default: true },
  PercentualMeioParPadrao: { type: Number, default: null },
  percentualMeioParPadrao: { type: Number, default: null }
})

// Somente a gestão (Admin/Dono/Sistema) altera preços; o backend também bloqueia
const podeGerir = computed(() => !!(page.props.auth?.permissoes?.precos ?? (props.IsAdmin && props.isAdmin)))

// MEIO PAR: % padrão da loja sobre o valor de tabela do par
const percentualMeioParPadrao = computed(() => Number(props.PercentualMeioParPadrao ?? props.percentualMeioParPadrao ?? 50))
const percentualMeioPar = ref(percentualMeioParPadrao.value)
const formatPercentual = (v) => Number(v || 0).toLocaleString('pt-BR', { maximumFractionDigits: 2 })
const salvarMeioPar = () => {
  router.post('/lentes/meio-par', { percentual: Number(percentualMeioPar.value) || 0 }, { preserveScroll: true })
}

const abaAtiva = ref('precos')
const filtroBusca = ref('')
const carregandoImportacao = ref(false)

const modalEdicaoPrecoAberta = ref(false)
const modalEdicaoLenteAberta = ref(false)
const modalNovaLenteAberta = ref(false)

const formNovaLente = ref({
  Laboratorio: '',
  Tipo: '',
  Surfacada: false
})

const abrirModalNovaLente = () => {
  formNovaLente.value = {
    Laboratorio: '',
    Tipo: '',
    Surfacada: false
  }
  modalNovaLenteAberta.value = true
}

const salvarNovaLente = () => {
  router.post('/lentes', {
    laboratorio: formNovaLente.value.Laboratorio,
    tipo: formNovaLente.value.Tipo,
    surfacada: formNovaLente.value.Surfacada
  }, {
    preserveScroll: true,
    onSuccess: () => {
      modalNovaLenteAberta.value = false
      alert('Lente cadastrada.')
    }
  })
}

// Normalização defensiva do payload JSON vindo do back-end
const listaPrecosNormalizada = computed(() => {
  const bruta = (props.Precos && props.Precos.length > 0) ? props.Precos : (props.precos ?? [])
  return bruta.map(p => ({
    id: p.Id ?? p.id,
    lenteId: p.LenteId ?? p.lenteId,
    laboratorio: p.Lente?.Laboratorio ?? p.lente?.laboratorio ?? p.Laboratorio ?? p.laboratorio ?? 'Genérico',
    blocoTipo: p.Lente?.Tipo ?? p.lente?.tipo ?? p.Tipo ?? p.tipo ?? 'Lente Base',
    tipo: p.Tipo ?? p.tipo,
    indiceRefracao: p.IndiceRefracao ?? p.indiceRefracao,
    tratamento: p.Tratamento ?? p.tratamento,
    precoCusto: p.PrecoCusto ?? p.precoCusto ?? 0,
    precoVenda: p.PrecoVenda ?? p.precoVenda ?? 0,
    percentualMeioPar: p.PercentualMeioPar ?? p.percentualMeioPar ?? null,
    percentualMeioParEfetivo: p.PercentualMeioParEfetivo ?? p.percentualMeioParEfetivo ?? 50,
    precoMeioPar: p.PrecoMeioPar ?? p.precoMeioPar ?? 0,
    editavel: p.Editavel ?? p.editavel ?? true
  }))
})

const LentesMapeadas = computed(() => {
  const bruta = (props.Lentes && props.Lentes.length > 0) ? props.Lentes : (props.lentes ?? [])
  return bruta.map(l => ({
    id: l.Id ?? l.id,
    laboratorio: l.Laboratorio ?? l.laboratorio ?? 'Genérico',
    tipo: l.Tipo ?? l.tipo ?? 'Lente Base',
    surfacada: l.Surfacada ?? l.surfacada ?? false
  }))
})

const tratamentosLista = computed(() => {
  const lista = (props.TratamentosSugeridos && props.TratamentosSugeridos.length > 0) 
    ? props.TratamentosSugeridos 
    : (props.tratamentosSugeridos ?? [])
  return lista.length > 0 ? lista : ['Antirreflexo Comum', 'Antirreflexo Premium', 'Filtro Azul (BlueCut)', 'Fotossensível (Transitions)', 'Resina Incolor']
})

// Filtro em tempo real digitado pelo operador
const precosFiltrados = computed(() => {
  const t = filtroBusca.value.toLowerCase().trim()
  if (!t) return listaPrecosNormalizada.value

  return listaPrecosNormalizada.value.filter(p => 
    p.laboratorio.toLowerCase().includes(t) ||
    p.blocoTipo.toLowerCase().includes(t) ||
    p.tipo.toLowerCase().includes(t) ||
    (p.tratamento || '').toLowerCase().includes(t)
  )
})

// FORMULÁRIO: Atribuição de preço na Matriz (Com suporte a Lente Base existente ou Nova)
const formPreco = useForm({
  LenteId: 'NOVA',
  Laboratorio: '',
  NomeBloco: '',
  Surfacada: false,
  Tipo: 'MONOFOCAL',
  IndiceRefracao: 1.56,
  Tratamento: '', 
  PrecoCusto: 0,
  PrecoVenda: 0,
  PercentualMeioPar: null
})

const formEdicaoPreco = ref({
  id: null,
  LenteId: '',
  Tipo: 'MONOFOCAL',
  IndiceRefracao: 1.56,
  Tratamento: '',
  PrecoCusto: 0,
  PrecoVenda: 0
})

const formEdicaoLente = ref({
  id: null,
  Laboratorio: '',
  Tipo: '',
  Surfacada: false
})

const formImportacao = ref({
  Laboratorio: '',
  TextoBruto: ''
})

const formatMoeda = (valor) => {
  if (valor === undefined || valor === null) return '0,00'
  return Number(valor).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const abrirModalEdicaoLente = (lente) => {
  formEdicaoLente.value = {
    id: lente.id,
    Laboratorio: lente.laboratorio,
    Tipo: lente.tipo,
    Surfacada: lente.surfacada
  }
  modalEdicaoLenteAberta.value = true
}

const salvarEdicaoLente = () => {
  router.post(`/lentes/editar/${formEdicaoLente.value.id}`, {
    laboratorio: formEdicaoLente.value.Laboratorio,
    tipo: formEdicaoLente.value.Tipo,
    surfacada: formEdicaoLente.value.Surfacada
  }, {
    preserveScroll: true,
    onSuccess: () => {
      modalEdicaoLenteAberta.value = false
      alert('Lente atualizada.')
    }
  })
}

const removerLenteBase = (id) => {
  if (confirm('Excluir esta lente do catálogo?')) {
    router.post(`/lentes/excluir/${id}`, {}, { preserveScroll: true })
  }
}

const cadastrarPreco = () => {
  const isNovaLente = formPreco.LenteId === 'NOVA'
  
  router.post('/lentes/precos', {
    lenteId: isNovaLente ? null : formPreco.LenteId,
    laboratorio: isNovaLente ? formPreco.Laboratorio : '',
    nomeBloco: isNovaLente ? formPreco.NomeBloco : '',
    surfacada: isNovaLente ? formPreco.Surfacada : false,
    tipo: formPreco.Tipo,
    indiceRefracao: parseFloat(formPreco.IndiceRefracao) || 0,
    tratamento: formPreco.Tratamento || "",
    precoCusto: parseFloat(formPreco.PrecoCusto) || 0,
    precoVenda: parseFloat(formPreco.PrecoVenda) || 0,
    percentualMeioPar: parseFloat(formPreco.PercentualMeioPar) || null
  }, {
    preserveScroll: true,
    onSuccess: () => {
      formPreco.reset()
      formPreco.LenteId = 'NOVA'
      alert('Preço cadastrado.')
    }
  })
}

const abrirModalEdicaoPreco = (preco) => {
  formEdicaoPreco.value = {
    id: preco.id,
    LenteId: preco.lenteId,
    Tipo: preco.tipo,
    IndiceRefracao: preco.indiceRefracao,
    Tratamento: preco.tratamento || '',
    PrecoCusto: preco.precoCusto,
    PrecoVenda: preco.precoVenda,
    PercentualMeioPar: preco.percentualMeioPar
  }
  modalEdicaoPrecoAberta.value = true
}

const salvarEdicaoPreco = () => {
  router.post(`/lentes/precos/editar/${formEdicaoPreco.value.id}`, {
    lenteId: formEdicaoPreco.value.LenteId,
    tipo: formEdicaoPreco.value.Tipo,
    indiceRefracao: parseFloat(formEdicaoPreco.value.IndiceRefracao) || 0,
    tratamento: formEdicaoPreco.value.Tratamento || "",
    precoCusto: parseFloat(formEdicaoPreco.value.PrecoCusto) || 0,
    precoVenda: parseFloat(formEdicaoPreco.value.PrecoVenda) || 0,
    percentualMeioPar: parseFloat(formEdicaoPreco.value.PercentualMeioPar) || null
  }, {
    preserveScroll: true,
    onSuccess: () => {
      modalEdicaoPrecoAberta.value = false
      alert('Preço atualizado.')
    }
  })
}

const removerPreco = (id) => {
  if (confirm('Remover este preço da tabela?')) {
    router.delete(`/lentes/precos/${id}`, { preserveScroll: true })
  }
}

const processarTabelaPorIA = async () => {
  carregandoImportacao.value = true
  try {
    const resposta = await fetch('/api/admin/lentes/importar-ia', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        laboratorio: formImportacao.value.Laboratorio,
        textoBruto: formImportacao.value.TextoBruto
      })
    })

    const resultado = await resposta.json()
    if (resposta.ok) {
      alert(resultado.mensagem)
      formImportacao.value.TextoBruto = ''
      router.reload() 
    } else {
      alert('Erro na importação: ' + (resultado.erro || 'Falha desconhecida.'))
    }
  } catch (err) {
    console.error(err)
    alert('Não foi possível importar a tabela. Verifique a conexão e tente novamente.')
  } finally {
    carregandoImportacao.value = false
  }
}
</script>