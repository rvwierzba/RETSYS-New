<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-6xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end justify-between gap-3">
        <div>
          <a href="/ordens" class="text-sm text-marca-700 hover:underline">
            ← Ordens de serviço
          </a>
          <div class="flex items-center gap-2 mt-1">
            <h1 class="text-xl font-semibold text-slate-900">
              Editar OS <span class="tabular-nums">{{ form.numeroOS }}</span>
            </h1>
            <span class="rounded px-1.5 py-0.5 text-xs font-medium" :class="obterCorStatus(form.status)">
              {{ rotuloStatus(form.status) }}
            </span>
          </div>
          <p class="text-sm text-slate-600">
            Cliente: <span class="font-medium text-slate-800">{{ form.clienteNome }}</span> • Emissão: <span class="tabular-nums">{{ form.dataEntrada }}</span>
          </p>
        </div>

        <div class="flex items-center gap-2">
          <a
            :href="`/ordens`"
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Cancelar
          </a>
          <button
            @click="salvarEdicao"
            :disabled="salvando"
            class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            <span v-if="salvando">Salvando...</span>
            <span v-else>Salvar alterações</span>
          </button>
        </div>
      </div>

      <!-- Abas -->
      <div class="flex items-center gap-1 border-b border-slate-200 overflow-x-auto text-sm">
        <button
          v-for="aba in abas"
          :key="aba.id"
          @click="abaAtiva = aba.id"
          :class="[
            'px-4 py-2 -mb-px border-b-2 transition-colors shrink-0',
            abaAtiva === aba.id
              ? 'border-marca-700 text-marca-800 font-semibold'
              : 'border-transparent text-slate-600 hover:text-slate-900'
          ]"
        >
          {{ aba.nome }}
        </button>
      </div>

      <!-- ABA 1: CLIENTE E ATENDIMENTO -->
      <div v-show="abaAtiva === 'cliente'" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
        <div class="border-b border-slate-200 pb-2">
          <h2 class="text-base font-semibold text-slate-900">1. Cliente e atendimento</h2>
          <p class="text-xs text-slate-600">Dados de contato do cliente, atendente e situação da OS.</p>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4">
          <div class="sm:col-span-2">
            <label class="block text-xs font-medium text-slate-600 mb-1">Nome do cliente</label>
            <input v-model="form.clienteNome" type="text" class="w-full rounded border-slate-300 text-sm" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">CPF</label>
            <input v-model="form.clienteCpf" type="text" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">WhatsApp / telefone</label>
            <input v-model="form.clienteTelefone" type="text" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Data de nascimento</label>
            <input v-model="form.clienteDataNascimento" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">E-mail</label>
            <input v-model="form.clienteEmail" type="email" class="w-full rounded border-slate-300 text-sm" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Convênio</label>
            <input v-model="form.clienteConvenio" type="text" class="w-full rounded border-slate-300 text-sm" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Atendente</label>
            <select v-model="form.vendedorId" class="w-full rounded border-slate-300 text-sm">
              <option value="">Selecione</option>
              <option v-for="v in (vendedores || Vendedores || [])" :key="v.id || v.Id" :value="v.id || v.Id">
                {{ v.nome || v.Nome }}
              </option>
            </select>
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Situação da OS</label>
            <select v-model="form.status" class="w-full rounded border-slate-300 text-sm" :class="obterCorStatus(form.status)">
              <option value="LANCADA">Lançada</option>
              <option value="EM_ABERTO">Em aberto</option>
              <option value="CONFIRMADA">Confirmada</option>
              <option value="AGUARDANDO_LENTE">Aguardando lente</option>
              <option value="EM_MONTAGEM">Em montagem</option>
              <option value="PRONTA">Pronta</option>
              <option value="ENTREGUE">Entregue</option>
              <option value="CANCELADO">Cancelada</option>
            </select>
          </div>
        </div>

        <!-- Endereço -->
        <div class="space-y-3">
          <div class="border-b border-slate-200 pb-2">
            <h3 class="text-sm font-semibold text-slate-900">Endereço</h3>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-4 gap-4">
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-600 mb-1">Rua</label>
              <input v-model="form.clienteLogradouro" type="text" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Número</label>
              <input v-model="form.clienteNumero" type="text" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Bairro</label>
              <input v-model="form.clienteBairro" type="text" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Cidade</label>
              <input v-model="form.clienteCidade" type="text" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">UF</label>
              <input v-model="form.clienteEstado" type="text" maxlength="2" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">CEP</label>
              <input v-model="form.clienteCep" type="text" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
          </div>
        </div>

        <!-- Datas -->
        <div class="space-y-3">
          <div class="border-b border-slate-200 pb-2">
            <h3 class="text-sm font-semibold text-slate-900">Datas</h3>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Data de emissão</label>
              <input v-model="form.novaDataEntrada" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Previsão de entrega</label>
              <input v-model="form.dataPrevistaEntrega" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Data da entrega</label>
              <input v-model="form.dataEntregaReal" type="date" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
          </div>
        </div>
      </div>

      <!-- ABA 2: RECEITA -->
      <div v-show="abaAtiva === 'receita'" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
        <div class="border-b border-slate-200 pb-2">
          <h2 class="text-base font-semibold text-slate-900">2. Receita</h2>
          <p class="text-xs text-slate-600">Graus para longe e perto. Adição e esférico de perto se recalculam um a partir do outro.</p>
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

          <!-- Observações Técnicas da Receita -->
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
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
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
          </div>
        </div>
      </div>

      <!-- ABA 3: ARMAÇÃO E LENTES -->
      <div v-show="abaAtiva === 'produtos'" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
        <div class="border-b border-slate-200 pb-2">
          <h2 class="text-base font-semibold text-slate-900">3. Armação e lentes</h2>
          <p class="text-xs text-slate-600">Itens da OS e pedido ao laboratório.</p>
        </div>

        <!-- Armação -->
        <div class="space-y-3">
          <div class="border-b border-slate-200 pb-2">
            <h3 class="text-sm font-semibold text-slate-900">Armação</h3>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-600 mb-1">Descrição / modelo</label>
              <input v-model="form.armacaoDescricaoManual" type="text" placeholder="Ex.: Ray-Ban aviador dourado" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Valor da armação (R$)</label>
              <input v-model.number="form.valorArmacao" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
          </div>
        </div>

        <!-- Lente -->
        <div class="space-y-3">
          <div class="border-b border-slate-200 pb-2">
            <h3 class="text-sm font-semibold text-slate-900">Lentes e laboratório</h3>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-600 mb-1">Descrição da lente</label>
              <input v-model="form.lenteDescricaoManual" type="text" placeholder="Ex.: Multifocal Varilux Comfort antirreflexo" class="w-full rounded border-slate-300 text-sm" />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Valor das lentes (R$)</label>
              <input v-model.number="form.valorLente" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
            <label class="sm:col-span-2 flex items-center gap-2 text-sm text-slate-700 cursor-pointer select-none">
              <input type="checkbox" v-model="form.meioPar" class="rounded border-slate-300 text-marca-700 focus:ring-marca-600" />
              Meio par (cliente levou apenas 1 lente)
            </label>
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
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
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">Nº do pedido no laboratório</label>
              <input v-model="form.numeroPedidoLaboratorio" type="text" placeholder="Ex.: LAB-9921" class="w-full rounded border-slate-300 text-sm tabular-nums" />
            </div>
            <div class="flex items-end pb-2">
              <label class="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
                <input v-model="form.lentePedida" type="checkbox" class="rounded border-slate-300 text-marca-700 focus:ring-marca-600" />
                <span>Lente já pedida ao laboratório</span>
              </label>
            </div>
          </div>
        </div>
      </div>

      <!-- ABA 4: FINANCEIRO -->
      <div v-show="abaAtiva === 'financeiro'" class="bg-white p-5 rounded-md border border-slate-200 space-y-6">
        <div class="border-b border-slate-200 pb-2">
          <h2 class="text-base font-semibold text-slate-900">4. Financeiro</h2>
          <p class="text-xs text-slate-600">Valores, desconto, entrada e parcelas.</p>
        </div>

        <!-- Resumo de valores -->
        <dl class="grid grid-cols-2 sm:grid-cols-4 border border-slate-200 rounded divide-x divide-slate-200 tabular-nums">
          <div class="px-4 py-3">
            <dt class="text-xs text-slate-600">Valor bruto</dt>
            <dd class="text-xl font-semibold text-slate-900">R$ {{ formatarMoeda(valorBrutoCalculado) }}</dd>
          </div>
          <div class="px-4 py-3">
            <dt class="text-xs text-slate-600">Desconto</dt>
            <dd class="text-xl font-semibold text-slate-900">R$ {{ formatarMoeda(form.descontoReais) }}</dd>
          </div>
          <div class="px-4 py-3 border-t sm:border-t-0 border-slate-200">
            <dt class="text-xs text-slate-600">Total</dt>
            <dd class="text-xl font-semibold text-slate-900">R$ {{ formatarMoeda(valorLiquidoCalculado) }}</dd>
          </div>
          <div class="px-4 py-3 border-t sm:border-t-0 border-slate-200">
            <dt class="text-xs text-slate-600">Saldo a receber</dt>
            <dd class="text-xl font-semibold" :class="valorRestanteCalculado > 0 ? 'text-red-700' : 'text-slate-900'">R$ {{ formatarMoeda(valorRestanteCalculado) }}</dd>
          </div>
        </dl>

        <div class="grid grid-cols-1 sm:grid-cols-4 gap-4">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Desconto (R$)</label>
            <input v-model.number="form.descontoReais" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Entrada (R$)</label>
            <input v-model.number="form.valorEntrada" type="number" step="0.01" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Forma de pagamento</label>
            <select v-model="form.formaPagamento" class="w-full rounded border-slate-300 text-sm">
              <option value="DINHEIRO">Dinheiro</option>
              <option value="PIX">PIX</option>
              <option value="CARTAO_CREDITO">Cartão de crédito</option>
              <option value="CARTAO_DEBITO">Cartão de débito</option>
              <option value="CARNE">Carnê próprio</option>
              <option value="BOLETO">Boleto</option>
            </select>
          </div>

          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Parcelas</label>
            <input v-model.number="form.parcelas" type="number" min="1" max="12" class="w-full rounded border-slate-300 text-sm tabular-nums" />
          </div>
        </div>

        <!-- Parcelas Geradas -->
        <div v-if="(ordem?.parcelas || ordem?.Parcelas || []).length > 0" class="space-y-3">
          <div class="border-b border-slate-200 pb-2">
            <h3 class="text-sm font-semibold text-slate-900">Parcelas registradas</h3>
          </div>
          <div class="overflow-x-auto border border-slate-200 rounded">
            <table class="w-full text-left text-sm border-collapse">
              <thead class="bg-slate-50 text-xs font-medium text-slate-600 border-b border-slate-200">
                <tr>
                  <th class="py-2 px-3 font-medium">Nº</th>
                  <th class="py-2 px-3 font-medium">Vencimento</th>
                  <th class="py-2 px-3 font-medium text-right">Valor</th>
                  <th class="py-2 px-3 font-medium">Forma</th>
                  <th class="py-2 px-3 font-medium">Situação</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100 tabular-nums">
                <tr v-for="p in (ordem?.parcelas || ordem?.Parcelas || [])" :key="p.id">
                  <td class="py-2 px-3">{{ p.numeroParcela }}ª</td>
                  <td class="py-2 px-3 text-slate-700">{{ p.dataVencimento }}</td>
                  <td class="py-2 px-3 text-right font-medium text-slate-900">R$ {{ formatarMoeda(p.valor) }}</td>
                  <td class="py-2 px-3 text-slate-600">{{ p.formaPagamento }}</td>
                  <td class="py-2 px-3">
                    <span v-if="p.pago" class="rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800">
                      Pago em {{ p.dataPagamento }}
                    </span>
                    <span v-else class="rounded px-1.5 py-0.5 text-xs font-medium bg-amber-50 text-amber-800">
                      Pendente
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Pagamentos eletrônicos (Mercado Pago / Pix) -->
        <div class="space-y-3">
          <div class="border-b border-slate-200 pb-2 flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 class="text-sm font-semibold text-slate-900">Pagamentos eletrônicos</h3>
              <p v-if="saldoAtualOS > 0" class="text-xs text-slate-600 tabular-nums">Saldo registrado na OS: R$ {{ formatarMoeda(saldoAtualOS) }}</p>
            </div>
            <button
              v-if="saldoAtualOS > 0 && !osCancelada"
              type="button"
              @click="abrirCobrancaSaldo"
              class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded"
            >Cobrar saldo</button>
          </div>

          <p v-if="erroEstorno" class="p-2 rounded border border-red-200 bg-red-50 text-sm text-red-800">{{ erroEstorno }}</p>
          <p v-if="carregandoPagamentos" class="text-sm text-slate-500">Carregando…</p>
          <p v-else-if="erroPagamentos" class="p-2 rounded border border-red-200 bg-red-50 text-sm text-red-800">{{ erroPagamentos }}</p>
          <p v-else-if="pagamentosOS.length === 0" class="text-sm text-slate-500">Nenhum pagamento eletrônico nesta OS.</p>
          <div v-else class="overflow-x-auto border border-slate-200 rounded">
            <table class="w-full text-left text-sm border-collapse">
              <thead class="bg-slate-50 text-xs font-medium text-slate-600 border-b border-slate-200">
                <tr>
                  <th class="py-2 px-3 font-medium">Data</th>
                  <th class="py-2 px-3 font-medium">Forma</th>
                  <th class="py-2 px-3 font-medium text-right">Valor</th>
                  <th class="py-2 px-3 font-medium">Status</th>
                  <th class="py-2 px-3 font-medium">Autorização / NSU</th>
                  <th class="py-2 px-3 font-medium"></th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100 tabular-nums">
                <tr v-for="c in pagamentosOS" :key="c.id">
                  <td class="py-2 px-3 text-slate-700">{{ formatarDataHora(c.aprovadaEm || c.criadoEm) }}</td>
                  <td class="py-2 px-3 text-slate-700">{{ descreverFormaCobranca(c) }}</td>
                  <td class="py-2 px-3 text-right font-medium text-slate-900">R$ {{ formatarMoeda(c.valorPago ?? c.valor) }}</td>
                  <td class="py-2 px-3 text-slate-700">{{ rotuloStatus(c.status) }}</td>
                  <td class="py-2 px-3 text-xs text-slate-600">
                    <span v-if="c.codigoAutorizacao">{{ c.codigoAutorizacao }}</span>
                    <span v-if="c.codigoAutorizacao && c.nsu"> / </span>
                    <span v-if="c.nsu">{{ c.nsu }}</span>
                    <span v-if="!c.codigoAutorizacao && !c.nsu">—</span>
                  </td>
                  <td class="py-2 px-3 text-right">
                    <button
                      v-if="ehGestao && c.status === 'APROVADA'"
                      type="button"
                      :disabled="estornandoId === c.id"
                      class="text-xs text-red-700 hover:underline disabled:opacity-50"
                      @click="estornarCobranca(c)"
                    >Estornar</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <ModalCobranca
        :aberto="cobrancaAberta"
        v-bind="cobrancaAlvo"
        @fechar="aoFecharCobranca"
        @aprovada="aoAprovarCobranca"
      />

      <!-- ABA 5: HISTÓRICO DE ALTERAÇÕES -->
      <div v-show="abaAtiva === 'auditoria'" class="bg-white p-5 rounded-md border border-slate-200 space-y-5">
        <div class="border-b border-slate-200 pb-2">
          <h2 class="text-base font-semibold text-slate-900">5. Histórico de alterações</h2>
          <p class="text-xs text-slate-600">Quem alterou o quê nesta OS.</p>
        </div>

        <div v-if="(auditoriaLogs || AuditoriaLogs || []).length === 0" class="text-center py-8 text-slate-500 text-sm">
          Nenhuma alteração registrada.
        </div>

        <div v-else class="divide-y divide-slate-100 border border-slate-200 rounded">
          <div
            v-for="log in (auditoriaLogs || AuditoriaLogs || [])"
            :key="log.id"
            class="px-4 py-3 text-sm space-y-1"
          >
            <div class="flex items-center justify-between">
              <span class="font-medium text-slate-900">{{ log.usuarioNome }}</span>
              <span class="text-xs text-slate-500 tabular-nums">{{ log.dataAlteracao }}</span>
            </div>
            <p class="text-slate-700">{{ log.descricao }}</p>
            <div class="flex flex-wrap items-center gap-2 text-xs text-slate-600">
              <span>Campo: <span class="font-medium text-slate-800">{{ log.campoAlterado }}</span></span>
              <span>•</span>
              <span>De: <s class="text-slate-500">{{ log.valorAntigo }}</s></span>
              <span>→</span>
              <span>Para: <span class="font-medium text-slate-900">{{ log.valorNovo }}</span></span>
            </div>
          </div>
        </div>
      </div>

      <!-- Rodapé de confirmação -->
      <div class="bg-white p-4 rounded-md border border-slate-200 flex flex-col sm:flex-row sm:items-end justify-between gap-4">
        <div class="w-full sm:w-auto">
          <label class="block text-xs font-medium text-slate-600 mb-1">Motivo da alteração (obrigatório)</label>
          <input v-model="motivoEdicao" type="text" placeholder="Ex.: correção de grau conforme receita" class="w-full sm:w-96 rounded border-slate-300 text-sm" />
        </div>

        <div class="flex items-center gap-2">
          <a href="/ordens" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors">
            Voltar
          </a>
          <button
            @click="salvarEdicao"
            :disabled="salvando"
            class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            <span v-if="salvando">Salvando...</span>
            <span v-else>Salvar alterações</span>
          </button>
        </div>
      </div>

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { rotuloStatus } from '../../utils/status.js'
import { ref, computed, onMounted } from 'vue'
import { router, usePage } from '@inertiajs/vue3'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  Ordem: Object,
  ordem: Object,
  Vendedores: Array,
  vendedores: Array,
  Armacoes: Array,
  armacoes: Array,
  Lentes: Array,
  lentes: Array,
  Oticas: Array,
  oticas: Array,
  AuditoriaLogs: Array,
  auditoriaLogs: Array
})

const ordemData = computed(() => props.Ordem || props.ordem || {})
const o = ordemData.value
const rec = o.receita || o.Receita || {}
const cli = o.cliente || o.Cliente || {}
const fin = o.financeiro || o.Financeiro || {}

const abaAtiva = ref('cliente')
const abas = [
  { id: 'cliente', nome: 'Cliente' },
  { id: 'receita', nome: 'Receita' },
  { id: 'produtos', nome: 'Armação e lentes' },
  { id: 'financeiro', nome: 'Financeiro' },
  { id: 'auditoria', nome: 'Histórico de alterações' }
]

const form = ref({
  numeroOS: o.numeroOS || o.NumeroOS || '',
  status: o.status || o.Status || 'EM_ABERTO',
  vendedorId: o.vendedorId || o.VendedorId || '',
  novaDataEntrada: o.dataEntradaFormatada || o.dataEntrada || '',
  dataPrevistaEntrega: o.dataPrevistaEntregaFormatada || o.dataPrevistaEntrega || '',
  dataEntregaReal: o.dataEntregaRealFormatada || o.dataEntregaReal || '',

  // Cliente
  clienteNome: cli.nome || cli.Nome || '',
  clienteCpf: cli.cpf || cli.CPF || '',
  clienteTelefone: cli.telefone || cli.Telefone || '',
  clienteDataNascimento: cli.dataNascimentoFormatada || cli.dataNascimento || '',
  clienteEmail: cli.email || cli.Email || '',
  clienteConvenio: cli.convenio || cli.Convenio || '',
  clienteLogradouro: cli.logradouro || cli.Logradouro || '',
  clienteNumero: cli.numero || cli.Numero || '',
  clienteBairro: cli.bairro || cli.Bairro || '',
  clienteCidade: cli.cidade || cli.Cidade || '',
  clienteEstado: cli.estado || cli.Estado || '',
  clienteCep: cli.cep || cli.Cep || '',

  // Receita
  odEsferico: rec.odEsferico ?? rec.OdEsferico ?? null,
  odCilindrico: rec.odCilindrico ?? rec.OdCilindrico ?? null,
  odEixo: rec.odEixo ?? rec.OdEixo ?? null,
  oeEsferico: rec.oeEsferico ?? rec.OeEsferico ?? null,
  oeCilindrico: rec.oeCilindrico ?? rec.OeCilindrico ?? null,
  oeEixo: rec.oeEixo ?? rec.OeEixo ?? null,
  adicao: rec.adicao ?? rec.Adicao ?? null,
  odEsfericoPerto: rec.odEsfericoPerto ?? ((rec.odEsferico ?? 0) + (rec.adicao ?? 0)),
  oeEsfericoPerto: rec.oeEsfericoPerto ?? ((rec.oeEsferico ?? 0) + (rec.adicao ?? 0)),
  dpTotal: ((rec.dnpOd ?? rec.DnpOd ?? 0) + (rec.dnpOe ?? rec.DnpOe ?? 0)) > 0 ? Number(((rec.dnpOd ?? rec.DnpOd ?? 0) + (rec.dnpOe ?? rec.DnpOe ?? 0)).toFixed(1)) : null,
  dnpOd: rec.dnpOd ?? rec.DnpOd ?? null,
  dnpOe: rec.dnpOe ?? rec.DnpOe ?? null,
  alturaMontagemOd: rec.alturaMontagemOd ?? rec.AlturaMontagemOd ?? null,
  alturaMontagemOe: rec.alturaMontagemOe ?? rec.AlturaMontagemOe ?? null,
  aro: rec.aro ?? rec.Aro ?? null,
  dm: rec.dm ?? rec.Dm ?? null,
  vert: rec.vert ?? rec.Vert ?? null,
  po: rec.po ?? rec.Po ?? null,
  haste: rec.haste ?? rec.Haste ?? null,
  coOd: rec.coOd ?? rec.CoOd ?? null,
  coOe: rec.coOe ?? rec.CoOe ?? null,
  obsReceita: rec.obsReceita || rec.ObsReceita || '',
  medicoNome: o.medicoNome || o.MedicoNome || '',
  medicoCrm: o.medicoCrm || o.MedicoCrm || '',
  medicoTipo: o.medicoTipo || o.MedicoTipo || 'OFTALMOLOGISTA',

  // Produtos
  armacaoDescricaoManual: o.armacaoModeloManual || o.ArmacaoModeloManual || '',
  lenteDescricaoManual: o.lenteDescricaoManual || o.LenteDescricaoManual || '',
  laboratorioParceiro: o.laboratorioParceiro || o.LaboratorioParceiro || 'Essilor',
  numeroPedidoLaboratorio: o.numeroPedidoLaboratorio || o.NumeroPedidoLaboratorio || '',
  lentePedida: o.lentePedida || o.LentePedida || false,
  valorArmacao: fin.valorArmacao ?? fin.ValorArmacao ?? 0,
  valorLente: fin.valorLente ?? fin.ValorLente ?? 0,
  meioPar: fin.meioPar ?? fin.MeioPar ?? false,

  // Financeiro
  descontoReais: fin.descontoReais ?? fin.DescontoReais ?? 0,
  valorEntrada: fin.valorEntrada ?? fin.ValorEntrada ?? 0,
  formaPagamento: fin.formaPagamento || fin.FormaPagamento || 'DINHEIRO',
  parcelas: fin.parcelas || fin.Parcelas || 1
})

const motivoEdicao = ref('')
const salvando = ref(false)

// Sincronização Longe <-> Perto <-> Adição
const recalcularPerto = () => {
  if (form.value.adicao !== null && form.value.adicao !== undefined) {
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
  if (form.value.odEsfericoPerto !== null && form.value.odEsfericoPerto !== undefined) {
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
  if (form.value.oeEsfericoPerto !== null && form.value.oeEsfericoPerto !== undefined) {
    const longe = Number(form.value.oeEsferico || 0)
    const perto = Number(form.value.oeEsfericoPerto || 0)
    const adCalculada = Number((perto - longe).toFixed(2))
    if (adCalculada >= 0) {
      form.value.adicao = adCalculada
      form.value.odEsfericoPerto = Number(((form.value.odEsferico || 0) + adCalculada).toFixed(2))
    }
  }
}

// Totais Financeiros
const valorBrutoCalculado = computed(() => {
  return Number(form.value.valorArmacao || 0) + Number(form.value.valorLente || 0)
})

const valorLiquidoCalculado = computed(() => {
  return Math.max(0, valorBrutoCalculado.value - Number(form.value.descontoReais || 0))
})

const valorRestanteCalculado = computed(() => {
  return Math.max(0, valorLiquidoCalculado.value - Number(form.value.valorEntrada || 0))
})

const salvarEdicao = () => {
  if (!form.value.clienteNome) {
    alert('O nome do cliente é obrigatório.')
    abaAtiva.value = 'cliente'
    return
  }

  salvando.value = true
  const payload = {
    ...form.value,
    motivo: motivoEdicao.value || 'Edição geral de dados da Ordem de Serviço'
  }

  const id = o.id || o.Id
  router.post(`/ordens/${id}/editar`, payload, {
    preserveScroll: true,
    onFinish: () => {
      salvando.value = false
    },
    onError: (err) => {
      salvando.value = false
      alert('Erro ao salvar edições da OS. Verifique os campos informados.')
    }
  })
}

const formatarMoeda = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

// Cobrança eletrônica do saldo (Mercado Pago / Pix). Ver docs/pagamentos.md
// O saldo vem do que está gravado na OS (não do formulário em edição) e acompanha a recarga da página.
const page = usePage()
const ehGestao = computed(() => !!page.props.auth?.permissoes?.gestao)
const idOS = computed(() => String(ordemData.value.id || ordemData.value.Id || ''))
const saldoAtualOS = computed(() => {
  const f = ordemData.value.financeiro || ordemData.value.Financeiro || {}
  return Number(f.valorRestante ?? f.ValorRestante ?? 0)
})
const osCancelada = computed(() => ['CANCELADO', 'CANCELADA'].includes(ordemData.value.status || ordemData.value.Status))

const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'SALDO_OS', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })
let cobrancaFoiAprovada = false

const abrirCobrancaSaldo = () => {
  cobrancaAlvo.value = {
    alvo: 'SALDO_OS',
    ordemServicoId: idOS.value,
    parcelaId: null,
    valor: saldoAtualOS.value,
    descricao: `Saldo da OS ${ordemData.value.numeroOS || ordemData.value.NumeroOS}`,
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

const recarregarPagina = () => {
  router.reload({ preserveScroll: true, onSuccess: () => carregarPagamentosOS() })
}

const aoAprovarCobranca = () => {
  cobrancaFoiAprovada = true
  recarregarPagina()
}

const aoFecharCobranca = (cobranca) => {
  cobrancaAberta.value = false
  if (cobranca?.status === 'APROVADA' && !cobrancaFoiAprovada) recarregarPagina()
  else carregarPagamentosOS()
}

const pagamentosOS = ref([])
const carregandoPagamentos = ref(false)
const erroPagamentos = ref('')
const erroEstorno = ref('')
const estornandoId = ref(null)

const apiCobrancas = async (url, opcoes = {}) => {
  const r = await fetch(url, {
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    credentials: 'same-origin',
    ...opcoes,
  })
  const dados = await r.json().catch(() => ({}))
  if (!r.ok) throw new Error(dados.mensagem || 'Não foi possível concluir. Tente de novo.')
  return dados
}

const carregarPagamentosOS = async () => {
  if (!idOS.value) return
  carregandoPagamentos.value = true
  erroPagamentos.value = ''
  try {
    const lista = await apiCobrancas(`/api/cobrancas?ordemServicoId=${encodeURIComponent(idOS.value)}`)
    pagamentosOS.value = Array.isArray(lista) ? lista : []
  } catch (e) {
    pagamentosOS.value = []
    erroPagamentos.value = e.message
  } finally {
    carregandoPagamentos.value = false
  }
}

const estornarCobranca = async (c) => {
  if (!confirm(`Estornar o pagamento de R$ ${formatarMoeda(c.valorPago ?? c.valor)}? O dinheiro volta para o cliente e a baixa é desfeita.`)) return
  estornandoId.value = c.id
  erroEstorno.value = ''
  try {
    await apiCobrancas(`/api/cobrancas/${c.id}/estornar`, { method: 'POST' })
    recarregarPagina()
  } catch (e) {
    erroEstorno.value = e.message
  } finally {
    estornandoId.value = null
  }
}

const descreverFormaCobranca = (c) => {
  const meio = { PIX: 'Pix', LINK: 'Link de pagamento', MAQUININHA: 'Maquininha' }[c.meio] || c.meio || '—'
  const tipo = { credit_card: 'crédito', debit_card: 'débito', bank_transfer: 'Pix', pix: 'Pix', account_money: 'saldo Mercado Pago' }[c.tipoPagamento]
  const extras = []
  if (tipo && tipo !== meio) extras.push(tipo)
  if (c.bandeira && c.tipoPagamento !== 'pix' && c.tipoPagamento !== 'bank_transfer') extras.push(c.bandeira)
  if (c.parcelas > 1) extras.push(`${c.parcelas}x`)
  return extras.length ? `${meio} (${extras.join(', ')})` : meio
}

const formatarDataHora = (dt) => {
  if (!dt) return '--'
  const d = new Date(dt)
  if (isNaN(d)) return dt
  return d.toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })
}

onMounted(carregarPagamentosOS)

const obterCorStatus = (st) => {
  switch (st) {
    case 'ENTREGUE': return 'bg-emerald-50 text-emerald-800'
    case 'PRONTA':
    case 'PRONTO': return 'bg-sky-50 text-sky-800'
    case 'EM_MONTAGEM': return 'bg-slate-100 text-slate-800'
    case 'AGUARDANDO_LENTE': return 'bg-amber-50 text-amber-800'
    case 'CONFIRMADA': return 'bg-marca-50 text-marca-800'
    case 'CANCELADO':
    case 'CANCELADA': return 'bg-red-50 text-red-800'
    default: return 'bg-slate-100 text-slate-800'
  }
}
</script>

