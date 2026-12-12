<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-5xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Nova ordem de serviço</h1>
          <p class="text-sm text-slate-600">Preencha cliente, receita, produtos e pagamento.</p>
        </div>

        <div class="flex items-center gap-3 text-sm">
          <span class="text-slate-600">
            Nº da OS: <b class="font-semibold text-slate-900 tabular-nums">{{ form.numeroOS }}</b>
          </span>
          <Link href="/ordens" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
            Cancelar
          </Link>
        </div>
      </div>

      <!-- Alerta de Erro de Validação -->
      <div v-if="mensagemErro" class="px-4 py-3 rounded border border-red-200 bg-red-50 text-red-800 text-sm flex items-center justify-between gap-3">
        <span>{{ mensagemErro }}</span>
        <button type="button" @click="limparErro" class="text-red-700 hover:text-red-900 text-lg leading-none" title="Fechar">&times;</button>
      </div>

      <!-- Etapas -->
      <div class="grid grid-cols-4 bg-white border border-slate-200 rounded-md text-sm overflow-hidden">
        <button
          type="button"
          @click="etapaAtual = 1"
          :class="etapaAtual === 1 ? 'bg-marca-50 text-marca-800 font-semibold border-b-2 border-marca-700' : (etapaAtual > 1 ? 'text-slate-700 border-b-2 border-transparent' : 'text-slate-500 hover:text-slate-800 border-b-2 border-transparent')"
          class="py-2.5 px-3 transition-colors flex items-center justify-center gap-2 text-center"
        >
          <span class="tabular-nums">1</span>
          <span class="hidden sm:inline">Cliente</span>
        </button>

        <button
          type="button"
          @click="etapaAtual = 2"
          :class="etapaAtual === 2 ? 'bg-marca-50 text-marca-800 font-semibold border-b-2 border-marca-700' : (etapaAtual > 2 ? 'text-slate-700 border-b-2 border-transparent' : 'text-slate-500 hover:text-slate-800 border-b-2 border-transparent')"
          class="py-2.5 px-3 transition-colors flex items-center justify-center gap-2 text-center border-l border-slate-200"
        >
          <span class="tabular-nums">2</span>
          <span class="hidden sm:inline">Receita</span>
        </button>

        <button
          type="button"
          @click="etapaAtual = 3"
          :class="etapaAtual === 3 ? 'bg-marca-50 text-marca-800 font-semibold border-b-2 border-marca-700' : (etapaAtual > 3 ? 'text-slate-700 border-b-2 border-transparent' : 'text-slate-500 hover:text-slate-800 border-b-2 border-transparent')"
          class="py-2.5 px-3 transition-colors flex items-center justify-center gap-2 text-center border-l border-slate-200"
        >
          <span class="tabular-nums">3</span>
          <span class="hidden sm:inline">Produtos</span>
        </button>

        <button
          type="button"
          @click="etapaAtual = 4"
          :class="etapaAtual === 4 ? 'bg-marca-50 text-marca-800 font-semibold border-b-2 border-marca-700' : (etapaAtual > 4 ? 'text-slate-700 border-b-2 border-transparent' : 'text-slate-500 hover:text-slate-800 border-b-2 border-transparent')"
          class="py-2.5 px-3 transition-colors flex items-center justify-center gap-2 text-center border-l border-slate-200"
        >
          <span class="tabular-nums">4</span>
          <span class="hidden sm:inline">Pagamento</span>
        </button>
      </div>

      <!-- Formulário -->
      <form @submit.prevent="salvarOrdemServico" class="space-y-5" novalidate>

        <!-- ETAPA 1: CLIENTE E ATENDIMENTO -->
        <div v-show="etapaAtual === 1" class="bg-white p-5 rounded-md border border-slate-200 space-y-5">
          <div class="border-b border-slate-200 pb-2">
            <h2 class="text-base font-semibold text-slate-900">1. Cliente e atendimento</h2>
            <p class="text-xs text-slate-600">Busque pelo CPF para carregar um cliente já cadastrado.</p>
          </div>

          <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <!-- Número da OS -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Número da OS *</label>
              <input
                v-model="form.numeroOS"
                type="text"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
                required
              />
            </div>

            <!-- Vendedora / Atendente -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Atendente</label>
              <select v-model="form.vendedorId" class="w-full rounded border-slate-300 text-sm">
                <option v-for="v in (vendedores || Vendedores || [])" :key="v.id || v.Id" :value="v.id || v.Id">
                  {{ v.nome || v.Nome }}
                </option>
              </select>
            </div>

            <!-- Busca por CPF -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">CPF</label>
              <div class="flex gap-2">
                <input
                  v-model="form.cpf"
                  type="text"
                  placeholder="000.000.000-00"
                  class="w-full rounded border-slate-300 text-sm tabular-nums"
                />
                <button
                  type="button"
                  @click="consultarCpf"
                  :disabled="buscandoCpf"
                  class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-2 rounded transition-colors whitespace-nowrap disabled:opacity-50"
                >
                  {{ buscandoCpf ? 'Buscando...' : 'Buscar' }}
                </button>
              </div>
            </div>
          </div>

          <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <!-- Nome do Cliente -->
            <div class="md:col-span-2">
              <label class="block text-xs font-medium text-slate-600 mb-1">Nome do cliente *</label>
              <input
                v-model="form.nome"
                type="text"
                placeholder="Ex.: Maria das Graças Silva"
                class="w-full rounded border-slate-300 text-sm"
                required
              />
            </div>

            <!-- WhatsApp / Telefone -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">WhatsApp / telefone *</label>
              <input
                v-model="form.telefone"
                type="text"
                placeholder="(00) 00000-0000"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
                required
              />
            </div>
          </div>

          <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Data de nascimento</label>
              <input
                v-model="form.dataNascimento"
                type="date"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
              <input
                v-model="form.email"
                type="email"
                placeholder="cliente@email.com"
                class="w-full rounded border-slate-300 text-sm"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Convênio</label>
              <input
                v-model="form.convenio"
                type="text"
                placeholder="Ex.: Unimed, sindicato"
                class="w-full rounded border-slate-300 text-sm"
              />
            </div>
          </div>

          <div class="flex justify-end pt-4 border-t border-slate-200">
            <button
              type="button"
              @click="etapaAtual = 2"
              class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span>Próximo: receita →</span>
            </button>
          </div>
        </div>

        <!-- ETAPA 2: RECEITA E MEDIDAS -->
        <div v-show="etapaAtual === 2" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
          <div class="border-b border-slate-200 pb-2">
            <h2 class="text-base font-semibold text-slate-900">2. Receita</h2>
            <p class="text-xs text-slate-600">Graus para longe e perto. Informando a adição, o esférico de perto é calculado.</p>
          </div>

          <!-- Grade de receita -->
          <div class="overflow-x-auto">
            <table class="w-full min-w-[640px] border-collapse border border-slate-300 text-sm text-center tabular-nums">
              <thead>
                <tr class="bg-slate-50 text-xs font-medium text-slate-600">
                  <th class="border border-slate-300 py-2 px-3 text-left font-medium">Visão</th>
                  <th class="border border-slate-300 py-2 px-3 font-medium">Olho</th>
                  <th class="border border-slate-300 py-2 px-3 font-medium">Esférico</th>
                  <th class="border border-slate-300 py-2 px-3 font-medium">Cilíndrico</th>
                  <th class="border border-slate-300 py-2 px-3 font-medium">Eixo (0° a 180°)</th>
                  <th class="border border-slate-300 py-2 px-3 font-medium">DNP (mm)</th>
                </tr>
              </thead>
              <tbody>
                <!-- Para Longe - OD -->
                <tr>
                  <td rowspan="2" class="border border-slate-300 py-2 px-3 text-left font-medium text-slate-800 bg-slate-50">
                    Longe
                  </td>
                  <td class="border border-slate-300 py-2 px-3 font-semibold text-slate-900">OD</td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.odEsferico" @input="recalcularPerto" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.odCilindrico" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.odEixo" type="number" min="0" max="180" placeholder="0" class="w-full min-w-[4.5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.dnpOd" @input="onDnpInput" type="number" step="0.5" placeholder="32" class="w-full min-w-[4.5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                </tr>

                <!-- Para Longe - OE -->
                <tr>
                  <td class="border border-slate-300 py-2 px-3 font-semibold text-slate-900">OE</td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.oeEsferico" @input="recalcularPerto" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.oeCilindrico" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.oeEixo" type="number" min="0" max="180" placeholder="0" class="w-full min-w-[4.5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.dnpOe" @input="onDnpInput" type="number" step="0.5" placeholder="32" class="w-full min-w-[4.5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                </tr>

                <!-- Para Perto - OD -->
                <tr>
                  <td rowspan="2" class="border border-slate-300 py-2 px-3 text-left font-medium text-slate-800 bg-slate-50">
                    Perto
                  </td>
                  <td class="border border-slate-300 py-2 px-3 font-semibold text-slate-900">OD</td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.odEsfericoPerto" @input="onPertoOdInput" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.odCilindrico" disabled placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="Cilíndrico de perto é igual ao de longe" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.odEixo" disabled placeholder="0" class="w-full min-w-[4.5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="Eixo de perto é igual ao de longe" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.dnpOd ? Math.max(0, form.dnpOd - 2) : ''" disabled placeholder="30" class="w-full min-w-[4.5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="DNP de perto (convergência)" />
                  </td>
                </tr>

                <!-- Para Perto - OE -->
                <tr>
                  <td class="border border-slate-300 py-2 px-3 font-semibold text-slate-900">OE</td>
                  <td class="border border-slate-300 p-1.5">
                    <input v-model.number="form.oeEsfericoPerto" @input="onPertoOeInput" type="number" step="0.25" placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-300 text-sm py-1.5 tabular-nums" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.oeCilindrico" disabled placeholder="0.00" class="w-full min-w-[5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="Cilíndrico de perto é igual ao de longe" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.oeEixo" disabled placeholder="0" class="w-full min-w-[4.5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="Eixo de perto é igual ao de longe" />
                  </td>
                  <td class="border border-slate-300 p-1.5 bg-slate-50">
                    <input :value="form.dnpOe ? Math.max(0, form.dnpOe - 2) : ''" disabled placeholder="30" class="w-full min-w-[4.5rem] text-center rounded border-slate-200 bg-slate-100 text-slate-500 text-sm py-1.5 tabular-nums" title="DNP de perto (convergência)" />
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <!-- Adição, DP e Alturas -->
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">
                Adição (perto − longe)
              </label>
              <input
                v-model.number="form.adicao"
                @input="onAdicaoInput"
                type="number"
                step="0.25"
                min="0"
                max="4.00"
                placeholder="+2.00"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1 flex items-center justify-between">
                <span>DP total (mm)</span>
                <span v-if="dpTotalBloqueado" class="text-xs text-slate-500 font-normal">soma de OD + OE</span>
              </label>
              <input
                v-model.number="form.dpTotal"
                @input="onDpTotalInput"
                :readonly="dpTotalBloqueado"
                :class="dpTotalBloqueado ? 'bg-slate-100 text-slate-600 cursor-not-allowed' : 'bg-white text-slate-900'"
                type="number"
                step="0.5"
                placeholder="Ex.: 64"
                class="w-full rounded border-slate-300 text-sm tabular-nums"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Altura de montagem OD / OE (mm)</label>
              <div class="grid grid-cols-2 gap-2">
                <input v-model.number="form.alturaMontagemOd" type="number" step="0.5" placeholder="OD" class="w-full rounded border-slate-300 text-sm tabular-nums" />
                <input v-model.number="form.alturaMontagemOe" type="number" step="0.5" placeholder="OE" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>
          </div>

          <!-- Medidas da armação -->
          <div class="space-y-3">
            <div class="border-b border-slate-200 pb-2">
              <h3 class="text-sm font-semibold text-slate-900">Medidas da armação</h3>
            </div>

            <div class="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-7 gap-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Aro horizontal (A)</label>
                <input v-model.number="form.aro" type="number" step="0.5" placeholder="54" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Ponte (DBL)</label>
                <input v-model.number="form.po" type="number" step="0.5" placeholder="18" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Diagonal maior (DM)</label>
                <input v-model.number="form.dm" type="number" step="0.5" placeholder="58" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Vertical</label>
                <input v-model.number="form.vert" type="number" step="0.5" placeholder="38" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Haste (mm)</label>
                <input v-model.number="form.haste" type="number" step="1" placeholder="140" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CO OD (mm)</label>
                <input v-model.number="form.coOd" type="number" step="0.5" placeholder="OD" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CO OE (mm)</label>
                <input v-model.number="form.coOe" type="number" step="0.5" placeholder="OE" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>

            <!-- Observações da Receita -->
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Observações da receita / montagem</label>
              <textarea v-model="form.obsReceita" rows="2" placeholder="Observações para o laboratório ou sobre a receita" class="w-full rounded border-slate-300 text-sm"></textarea>
            </div>
          </div>

          <!-- Profissional -->
          <div class="space-y-3">
            <div class="border-b border-slate-200 pb-2">
              <h3 class="text-sm font-semibold text-slate-900">Profissional que prescreveu</h3>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-4 gap-4">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Nome</label>
                <input v-model="form.medicoNome" type="text" placeholder="Dr(a). Nome" class="w-full rounded border-slate-300 text-sm" />
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">CRM / CROO</label>
                <input v-model="form.medicoCrm" type="text" placeholder="CRM 12345 / SP" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Tipo de profissional</label>
                <select v-model="form.medicoTipo" class="w-full rounded border-slate-300 text-sm">
                  <option value="OFTALMOLOGISTA">Oftalmologista</option>
                  <option value="OPTOMETRISTA">Optometrista</option>
                  <option value="NAO_ESPECIFICADO">Outro</option>
                </select>
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Data do exame</label>
                <input v-model="form.receitaDataExame" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>
          </div>

          <div class="flex justify-between pt-4 border-t border-slate-200">
            <button type="button" @click="etapaAtual = 1" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
              Voltar
            </button>
            <button type="button" @click="etapaAtual = 3" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors">
              Próximo: produtos →
            </button>
          </div>
        </div>

        <!-- ETAPA 3: ARMAÇÃO E LENTES -->
        <div v-show="etapaAtual === 3" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
          <div class="border-b border-slate-200 pb-2">
            <h2 class="text-base font-semibold text-slate-900">3. Armação e lentes</h2>
            <p class="text-xs text-slate-600">Selecione do estoque ou descreva itens sob encomenda.</p>
          </div>

          <!-- Armação -->
          <div class="space-y-3">
            <div class="flex items-center justify-between border-b border-slate-200 pb-2">
              <h3 class="text-sm font-semibold text-slate-900">Armação</h3>
              <label class="flex items-center gap-2 text-sm cursor-pointer text-slate-700">
                <input v-model="form.armacaoPropria" type="checkbox" class="rounded border-slate-300 text-marca-700 focus:ring-marca-600" />
                <span>Armação do cliente</span>
              </label>
            </div>

            <div v-if="!form.armacaoPropria" class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div class="sm:col-span-2">
                <label class="block text-xs font-medium text-slate-600 mb-1">Armação do estoque</label>
                <select v-model="form.armacaoId" @change="onArmacaoSelecionada" class="w-full rounded border-slate-300 text-sm">
                  <option value="">Selecione uma armação</option>
                  <option v-for="a in (armacoes || Armacoes || [])" :key="a.id || a.Id" :value="a.id || a.Id">
                    {{ a.marcaNome || a.MarcaNome }} - {{ a.modeloReferencia || a.ModeloReferencia }} ({{ a.cor || a.Cor }}) - R$ {{ formatarMoeda(a.precoVenda || a.PrecoVenda) }}
                  </option>
                </select>
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Valor da armação (R$)</label>
                <input v-model.number="form.valorArmacao" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>

            <div v-else class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div class="sm:col-span-2">
                <label class="block text-xs font-medium text-slate-600 mb-1">Descrição da armação do cliente</label>
                <input v-model="form.armacaoDescricaoManual" type="text" placeholder="Ex.: Ray-Ban tartaruga trazida pelo cliente" class="w-full rounded border-slate-300 text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Taxa de montagem (R$)</label>
                <input v-model.number="form.valorArmacao" type="number" step="0.01" placeholder="0.00" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>
          </div>

          <!-- Lente -->
          <div class="space-y-3">
            <div class="border-b border-slate-200 pb-2">
              <h3 class="text-sm font-semibold text-slate-900">Lentes</h3>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div class="sm:col-span-2">
                <label class="block text-xs font-medium text-slate-600 mb-1">Tabela de lentes</label>
                <select v-model="form.lentePrecoId" @change="onLenteSelecionada" class="w-full rounded border-slate-300 text-sm">
                  <option value="">Selecione da tabela ou descreva abaixo</option>
                  <option v-for="l in (lentes || Lentes || [])" :key="l.id || l.Id" :value="l.id || l.Id">
                    {{ l.laboratorio || l.Laboratorio }} • {{ l.tipo || l.Tipo }} ({{ l.tratamento || l.Tratamento }}) - R$ {{ formatarMoeda(l.precoVenda || l.PrecoVenda) }}
                  </option>
                </select>
              </div>

              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Valor das lentes (R$)</label>
                <input v-model.number="form.valorLente" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
              </div>
            </div>

            <!-- Meio par: cliente leva só UMA lente; preço = % do valor de tabela configurado pela gestão -->
            <label class="flex items-start gap-3 p-3 rounded border cursor-pointer select-none transition-colors"
                   :class="form.meioPar ? 'bg-marca-50 border-marca-200' : 'bg-white border-slate-200 hover:border-slate-300'">
              <input type="checkbox" v-model="form.meioPar" @change="aplicarPrecoLenteSelecionada" class="mt-0.5 rounded border-slate-300 text-marca-700 focus:ring-marca-600" />
              <span class="text-sm leading-snug">
                <span class="font-medium text-slate-900">Meio par (apenas 1 lente)</span>
                <span v-if="lenteSelecionada" class="block text-xs text-slate-600 mt-0.5 tabular-nums">
                  Par: R$ {{ formatarMoeda(precoParSelecionado) }} •
                  Meio par ({{ percentualMeioParSelecionado }}%): <b class="font-semibold text-slate-900">R$ {{ formatarMoeda(precoMeioParSelecionado) }}</b>
                </span>
                <span v-else class="block text-xs text-slate-500 mt-0.5">Selecione uma lente da tabela para calcular o valor.</span>
              </span>
            </label>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div class="sm:col-span-2">
                <label class="block text-xs font-medium text-slate-600 mb-1">Descrição da lente</label>
                <input v-model="form.lenteDescricaoManual" type="text" placeholder="Ex.: Multifocal digital antirreflexo Crizal" class="w-full rounded border-slate-300 text-sm" />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">Laboratório</label>
                <select v-model="form.laboratorioParceiro" class="w-full rounded border-slate-300 text-sm">
                  <option value="Essilor">Essilor (Varilux / Crizal)</option>
                  <option value="Hoya">Hoya (MiyoSmart / BlueControl)</option>
                  <option value="Zeiss">Zeiss (DuraVision)</option>
                  <option value="Local">Laboratório local</option>
                  <option value="Outro">Outro fornecedor</option>
                </select>
              </div>
            </div>
          </div>

          <div class="flex justify-between pt-4 border-t border-slate-200">
            <button type="button" @click="etapaAtual = 2" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
              Voltar
            </button>
            <button type="button" @click="etapaAtual = 4" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors">
              Próximo: pagamento →
            </button>
          </div>
        </div>

        <!-- ETAPA 4: PAGAMENTO -->
        <div v-show="etapaAtual === 4" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
          <div class="border-b border-slate-200 pb-2">
            <h2 class="text-base font-semibold text-slate-900">4. Pagamento</h2>
            <p class="text-xs text-slate-600">Desconto, entrada e parcelamento do saldo.</p>
          </div>

          <!-- Resumo de valores -->
          <dl class="grid grid-cols-2 sm:grid-cols-4 border border-slate-200 rounded divide-x divide-slate-200 tabular-nums">
            <div class="px-4 py-3">
              <dt class="text-xs text-slate-600">Armação</dt>
              <dd class="text-base font-semibold text-slate-900">R$ {{ formatarMoeda(form.valorArmacao) }}</dd>
            </div>
            <div class="px-4 py-3">
              <dt class="text-xs text-slate-600">Lentes</dt>
              <dd class="text-base font-semibold text-slate-900">R$ {{ formatarMoeda(form.valorLente) }}</dd>
            </div>
            <div class="px-4 py-3 border-t sm:border-t-0 border-slate-200">
              <dt class="text-xs text-slate-600">Desconto</dt>
              <dd class="text-base font-semibold text-slate-900">R$ {{ formatarMoeda(form.descontoReais) }}</dd>
            </div>
            <div class="px-4 py-3 border-t sm:border-t-0 border-slate-200 bg-slate-50">
              <dt class="text-xs text-slate-600">Total</dt>
              <dd class="text-xl font-semibold text-slate-900">R$ {{ formatarMoeda(totalLiquidoCalculado) }}</dd>
            </div>
          </dl>

          <!-- Desconto e Entrada -->
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Desconto (R$)</label>
              <input v-model.number="form.descontoReais" type="number" step="0.01" min="0" placeholder="0.00" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>

            <div>
              <div class="flex items-center justify-between mb-1">
                <label class="block text-xs font-medium text-slate-600">Entrada (R$)</label>
                <button
                  type="button"
                  v-if="totalLiquidoCalculado > 0 && form.valorEntrada !== totalLiquidoCalculado"
                  @click="form.valorEntrada = totalLiquidoCalculado; form.parcelas = 1"
                  class="text-xs text-marca-700 hover:text-marca-800 hover:underline"
                >
                  Pagar total à vista
                </button>
              </div>
              <input v-model.number="form.valorEntrada" type="number" step="0.01" min="0" :max="totalLiquidoCalculado" placeholder="0.00" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Saldo a pagar na entrega</label>
              <div class="h-[38px] px-3 rounded border border-slate-200 bg-slate-50 flex items-center justify-between tabular-nums font-semibold text-sm" :class="saldoRestanteCalculado > 0 ? 'text-red-700' : 'text-emerald-700'">
                <span>R$ {{ formatarMoeda(saldoRestanteCalculado) }}</span>
                <span v-if="saldoRestanteCalculado === 0 && totalLiquidoCalculado > 0" class="rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800">
                  Pago
                </span>
              </div>
            </div>
          </div>

          <!-- Forma de Pagamento e Parcelas -->
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Forma de pagamento</label>
              <select v-model="form.formaPagamento" class="w-full rounded border-slate-300 text-sm">
                <option value="DINHEIRO">Dinheiro</option>
                <option value="PIX">PIX</option>
                <option value="CARTAO_CREDITO">Cartão de crédito</option>
                <option value="CARTAO_DEBITO">Cartão de débito</option>
                <option value="CREDIARIO_PROPRIO">Crediário próprio (carnê)</option>
              </select>
            </div>

            <div v-if="saldoRestanteCalculado > 0">
              <label class="block text-xs font-medium text-slate-600 mb-1">Parcelas do saldo</label>
              <select v-model.number="form.parcelas" class="w-full rounded border-slate-300 text-sm tabular-nums">
                <option v-for="n in 12" :key="n" :value="n">
                  {{ n }}x de R$ {{ formatarMoeda(saldoRestanteCalculado / n) }}
                </option>
              </select>
            </div>
            <div v-else>
              <label class="block text-xs font-medium text-slate-600 mb-1">Condição de pagamento</label>
              <div class="h-[38px] px-3 rounded border border-slate-200 bg-slate-50 flex items-center text-sm text-slate-700">
                À vista (1x)
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Previsão de entrega</label>
              <input v-model="form.dataPrevistaEntrega" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
          </div>

          <!-- Aviso de Carnê -->
          <div v-if="form.formaPagamento === 'CREDIARIO_PROPRIO'" class="px-3 py-2 bg-amber-50 rounded border border-amber-200 text-sm text-amber-900">
            Crediário próprio: o carnê (via do cliente e canhoto da loja) é gerado ao salvar a OS.
          </div>

          <!-- Observações Gerais -->
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Observações internas / laboratório</label>
            <textarea v-model="form.observacoes" rows="2" placeholder="Ex.: cliente sensível à luz; montagem com chanfro fino" class="w-full rounded border-slate-300 text-sm"></textarea>
          </div>

          <!-- Botão Salvar e Emitir -->
          <div class="flex items-center justify-between pt-4 border-t border-slate-200">
            <button type="button" @click="etapaAtual = 3" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
              Voltar
            </button>

            <button
              type="submit"
              :disabled="salvando"
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="salvando">Salvando...</span>
              <span v-else>Emitir OS</span>
            </button>
          </div>
        </div>

      </form>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { router, Link, usePage } from '@inertiajs/vue3'
import axios from 'axios'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'

const props = defineProps({
  ProximoNumeroOS: String, proximoNumeroOS: String,
  Vendedores: Array, vendedores: Array,
  Armacoes: Array, armacoes: Array,
  Lentes: Array, lentes: Array,
  UsuarioLogadoId: String, usuarioLogadoId: String,
  UsuarioLogadoNome: String, usuarioLogadoNome: String
})

const page = usePage()
const etapaAtual = ref(1)
const salvando = ref(false)
const buscandoCpf = ref(false)
const erroLocal = ref('')
const mensagemErro = computed(() => erroLocal.value || page.props.flash?.erro || page.props.erro || '')
const limparErro = () => {
  erroLocal.value = ''
  if (page.props.flash) page.props.flash.erro = null
  if (page.props.erro) page.props.erro = null
}

const form = ref({
  numeroOS: props.ProximoNumeroOS || props.proximoNumeroOS || '',
  vendedorId: props.UsuarioLogadoId || props.usuarioLogadoId || '',
  cpf: '',
  nome: '',
  telefone: '',
  dataNascimento: '',
  email: '',
  convenio: '',

  // Receita
  odEsferico: null,
  odCilindrico: null,
  odEixo: null,
  oeEsferico: null,
  oeCilindrico: null,
  oeEixo: null,
  adicao: null,
  odEsfericoPerto: null,
  oeEsfericoPerto: null,
  dpTotal: null,
  dnpOd: null,
  dnpOe: null,
  alturaMontagemOd: null,
  alturaMontagemOe: null,
  aro: null,
  po: null,
  dm: null,
  vert: null,
  haste: null,
  coOd: null,
  coOe: null,
  obsReceita: '',
  medicoTipo: 'OFTALMOLOGISTA',
  medicoNome: '',
  medicoCrm: '',
  receitaDataExame: new Date().toLocaleDateString('sv-SE'), // AAAA-MM-DD no fuso local

  // Produtos
  armacaoPropria: false,
  armacaoId: '',
  armacaoDescricaoManual: '',
  valorArmacao: 0,

  lentePrecoId: '',
  lenteDescricaoManual: '',
  laboratorioParceiro: 'Essilor',
  valorLente: 0,
  meioPar: false,

  // Financeiro
  descontoReais: 0,
  valorEntrada: 0,
  formaPagamento: 'DINHEIRO',
  parcelas: 1,
  dataPrevistaEntrega: new Date(Date.now() + 7 * 86400000).toISOString().substring(0, 10),
  observacoes: ''
})

// Sincronização Longe <-> Perto <-> Adição
const recalcularPerto = () => {
  if (form.value.adicao !== null && form.value.adicao !== undefined && form.value.adicao !== '') {
    const ad = Number(form.value.adicao || 0)
    form.value.odEsfericoPerto = Number(((form.value.odEsferico || 0) + ad).toFixed(2))
    form.value.oeEsfericoPerto = Number(((form.value.oeEsferico || 0) + ad).toFixed(2))
  }
}

const onAdicaoInput = () => {
  recalcularPerto()
}

const dpTotalBloqueado = computed(() => {
  return (form.value.dnpOd !== null && form.value.dnpOd !== undefined && form.value.dnpOd !== '') ||
         (form.value.dnpOe !== null && form.value.dnpOe !== undefined && form.value.dnpOe !== '')
})

const onDpTotalInput = () => {
  if (!dpTotalBloqueado.value && form.value.dpTotal !== null && form.value.dpTotal !== undefined && form.value.dpTotal !== '') {
    const half = Number((Number(form.value.dpTotal) / 2).toFixed(1))
    form.value.dnpOd = half
    form.value.dnpOe = half
  }
}

const onDnpInput = () => {
  const od = form.value.dnpOd
  const oe = form.value.dnpOe
  const temOd = od !== null && od !== undefined && od !== ''
  const temOe = oe !== null && oe !== undefined && oe !== ''

  if (temOd && temOe) {
    form.value.dpTotal = Number((Number(od) + Number(oe)).toFixed(1))
  } else {
    form.value.dpTotal = null
  }
}

const onPertoOdInput = () => {
  if (form.value.odEsfericoPerto !== null && form.value.odEsfericoPerto !== undefined && form.value.odEsfericoPerto !== '') {
    const longe = Number(form.value.odEsferico || 0)
    const perto = Number(form.value.odEsfericoPerto || 0)
    const adCalculada = Number((perto - longe).toFixed(2))
    if (adCalculada >= 0) {
      form.value.adicao = adCalculada
      form.value.oeEsfericoPerto = Number(((form.value.oeEsferico || 0) + adCalculada).toFixed(2))
    }
  }
}

const onPertoOeInput = () => {
  if (form.value.oeEsfericoPerto !== null && form.value.oeEsfericoPerto !== undefined && form.value.oeEsfericoPerto !== '') {
    const longe = Number(form.value.oeEsferico || 0)
    const perto = Number(form.value.oeEsfericoPerto || 0)
    const adCalculada = Number((perto - longe).toFixed(2))
    if (adCalculada >= 0) {
      form.value.adicao = adCalculada
      form.value.odEsfericoPerto = Number(((form.value.odEsferico || 0) + adCalculada).toFixed(2))
    }
  }
}

// Cálculos Financeiros Dinâmicos
const totalLiquidoCalculado = computed(() => {
  const bruto = Number(form.value.valorArmacao || 0) + Number(form.value.valorLente || 0)
  const desc = Number(form.value.descontoReais || 0)
  return Math.max(0, bruto - desc)
})

const saldoRestanteCalculado = computed(() => {
  const liquido = totalLiquidoCalculado.value
  const entrada = Number(form.value.valorEntrada || 0)
  return Math.max(0, liquido - entrada)
})

// Manipuladores de Seleção de Armação e Lente
const onArmacaoSelecionada = () => {
  const lista = props.armacoes || props.Armacoes || []
  const item = lista.find(a => (a.id || a.Id) === form.value.armacaoId)
  if (item) {
    form.value.valorArmacao = item.precoVenda || item.PrecoVenda || 0
  }
}

const lenteSelecionada = computed(() => {
  const lista = props.lentes || props.Lentes || []
  return lista.find(l => (l.id || l.Id) === form.value.lentePrecoId) || null
})
const precoParSelecionado = computed(() => Number(lenteSelecionada.value?.precoVenda ?? lenteSelecionada.value?.PrecoVenda ?? 0))
const percentualMeioParSelecionado = computed(() => Number(lenteSelecionada.value?.percentualMeioPar ?? lenteSelecionada.value?.PercentualMeioPar ?? 50))
const precoMeioParSelecionado = computed(() => {
  const calculado = lenteSelecionada.value?.precoMeioPar ?? lenteSelecionada.value?.PrecoMeioPar
  return Number(calculado ?? Math.round(precoParSelecionado.value * percentualMeioParSelecionado.value) / 100)
})

// Valor da lente conforme a tabela: par completo ou meio par (o vendedor ainda pode ajustar manualmente)
const aplicarPrecoLenteSelecionada = () => {
  if (!lenteSelecionada.value) return
  form.value.valorLente = form.value.meioPar ? precoMeioParSelecionado.value : precoParSelecionado.value
}

const onLenteSelecionada = () => {
  const item = lenteSelecionada.value
  if (item) {
    aplicarPrecoLenteSelecionada()
    form.value.laboratorioParceiro = item.laboratorio || item.Laboratorio || 'Essilor'
  }
}

// Consulta de CPF
const consultarCpf = async () => {
  const clean = (form.value.cpf || '').replace(/\D/g, '')
  if (clean.length !== 11) {
    alert('Digite um CPF válido com 11 números.')
    return
  }
  buscandoCpf.value = true
  try {
    const { data } = await axios.get(`/api/clientes/buscar-cpf/${clean}`)
    if (data) {
      form.value.nome = data.nome || form.value.nome
      form.value.telefone = data.telefone || form.value.telefone
      form.value.email = data.email || form.value.email
      form.value.convenio = data.convenio || form.value.convenio
      if (data.dataNascimento) {
        form.value.dataNascimento = data.dataNascimento.substring(0, 10)
      }
      alert('Cliente encontrado no cadastro.')
    }
  } catch {
    alert('Cliente não localizado pelo CPF. Continue preenchendo os dados para cadastrá-lo agora.')
  } finally {
    buscandoCpf.value = false
  }
}

// Salvar OS
const salvarOrdemServico = () => {
  if (!form.value.nome || !form.value.telefone) {
    erroLocal.value = 'Preencha o nome e o WhatsApp do cliente na etapa 1.'
    alert('Preencha o nome e o WhatsApp do cliente na etapa 1.')
    etapaAtual.value = 1
    return
  }

  salvando.value = true
  erroLocal.value = ''
  router.post('/ordens', form.value, {
    preserveScroll: true,
    preserveState: true,
    onSuccess: () => {
      salvando.value = false
    },
    onError: (errors) => {
      salvando.value = false
      erroLocal.value = typeof errors === 'string' ? errors : 'Falha ao processar OS. Verifique os campos informados.'
    },
    onFinish: () => {
      salvando.value = false
    }
  })
}

const formatarMoeda = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}
</script>
