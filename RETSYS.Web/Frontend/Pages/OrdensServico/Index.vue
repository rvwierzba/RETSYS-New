<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-7xl mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Ordens de serviço</h1>
          <p class="text-sm text-slate-600">Receitas, pedidos de lente ao laboratório, carnês e entregas.</p>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <!-- Alternância de visão -->
          <div class="inline-flex rounded border border-slate-300 bg-white text-sm overflow-hidden">
            <span class="px-3 py-1.5 bg-slate-100 font-medium text-slate-900">
Lista
            </span>
            <Link
              href="/laboratorio"
              class="px-3 py-1.5 border-l border-slate-300 text-slate-600 hover:bg-slate-50 hover:text-slate-900 transition-colors"
              title="Acompanhamento do laboratório"
            >
Laboratório
            </Link>
            <Link
              href="/ordens/kanban"
              class="px-3 py-1.5 border-l border-slate-300 text-slate-600 hover:bg-slate-50 hover:text-slate-900 transition-colors"
              title="Quadro por status"
            >
Quadro
            </Link>
          </div>

          <Link
            href="/ordens/nova"
            class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Nova OS
          </Link>
        </div>
      </div>

      <!-- Indicadores (também filtram por status) -->
      <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3">
        <button
          @click="filtrarPorStatusRapido('')"
          :class="filtroStatusSelecionado === '' ? 'border-marca-600 ring-1 ring-marca-600' : 'border-slate-200 hover:border-slate-300'"
          class="bg-white p-3 rounded-md border text-left transition-colors"
        >
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ contadores.todas }}</p>
          <span class="text-xs text-slate-600">Todas</span>
        </button>

        <button
          @click="filtrarPorStatusRapido('AGUARDANDO_LENTE')"
          :class="filtroStatusSelecionado === 'AGUARDANDO_LENTE' ? 'border-marca-600 ring-1 ring-marca-600' : 'border-slate-200 hover:border-slate-300'"
          class="bg-white p-3 rounded-md border text-left transition-colors"
        >
          <p class="text-2xl font-semibold text-amber-700 tabular-nums">{{ contadores.aguardandoLente }}</p>
          <span class="text-xs text-slate-600">Aguardando lente</span>
        </button>

        <button
          @click="filtrarPorStatusRapido('EM_MONTAGEM')"
          :class="filtroStatusSelecionado === 'EM_MONTAGEM' ? 'border-marca-600 ring-1 ring-marca-600' : 'border-slate-200 hover:border-slate-300'"
          class="bg-white p-3 rounded-md border text-left transition-colors"
        >
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ contadores.emMontagem }}</p>
          <span class="text-xs text-slate-600">Em montagem</span>
        </button>

        <button
          @click="filtrarPorStatusRapido('PRONTA')"
          :class="filtroStatusSelecionado === 'PRONTA' ? 'border-marca-600 ring-1 ring-marca-600' : 'border-slate-200 hover:border-slate-300'"
          class="bg-white p-3 rounded-md border text-left transition-colors"
        >
          <p class="text-2xl font-semibold text-emerald-700 tabular-nums">{{ contadores.prontas }}</p>
          <span class="text-xs text-slate-600">Prontas para retirada</span>
        </button>

        <button
          @click="filtrarPorStatusRapido('ENTREGUE')"
          :class="filtroStatusSelecionado === 'ENTREGUE' ? 'border-marca-600 ring-1 ring-marca-600' : 'border-slate-200 hover:border-slate-300'"
          class="bg-white p-3 rounded-md border text-left transition-colors"
        >
          <p class="text-2xl font-semibold text-slate-900 tabular-nums">{{ contadores.entregues }}</p>
          <span class="text-xs text-slate-600">Entregues</span>
        </button>

        <div class="bg-white p-3 rounded-md border border-slate-200">
          <p class="text-2xl font-semibold text-slate-900 tabular-nums truncate">
            R$ {{ formatarMoeda(totalExibido) }}
          </p>
          <span class="text-xs text-slate-600">Faturamento do filtro</span>
        </div>
      </div>

      <!-- Filtros e busca -->
      <div class="bg-white p-4 rounded-md border border-slate-200 space-y-3">
        <div class="grid grid-cols-1 md:grid-cols-4 gap-3 items-center">

          <!-- Busca por nº da OS ou nome do cliente -->
          <div class="md:col-span-2 relative">
            <input
              v-model="termoBusca"
              @input="onInputBusca"
              type="text"
              placeholder="Nº da OS ou nome do cliente (mín. 3 letras)"
              class="w-full pl-3 pr-24 py-2 rounded border-slate-300 text-sm text-slate-900 focus:border-marca-600 focus:ring-marca-600"
            />
            <div class="absolute inset-y-0 right-0 pr-2.5 flex items-center gap-1">
              <span v-if="tipoBuscaDetectado" class="px-1.5 py-0.5 rounded text-xs font-medium" :class="tipoBuscaDetectado === 'NUMERO' ? 'bg-slate-100 text-slate-700' : 'bg-slate-100 text-slate-700'">
                {{ tipoBuscaDetectado === 'NUMERO' ? 'Nº OS' : 'Cliente' }}
              </span>
              <button
                v-if="termoBusca"
                type="button"
                @click="limparBusca"
                class="text-slate-500 hover:text-slate-800 px-1 text-base leading-none"
                title="Limpar busca"
              >
                ×
              </button>
            </div>
          </div>

          <!-- Filtro por loja (somente para quem enxerga mais de uma loja: Dono/Sistema) -->
          <div v-if="(Lojas ?? lojas ?? []).length > 1">
            <select
              v-model="lojaSelecionada"
              @change="aplicarFiltros()"
              class="w-full rounded border-slate-300 text-sm text-slate-700 focus:border-marca-600 focus:ring-marca-600 py-2 px-3"
            >
              <option value="">Todas as lojas</option>
              <option v-for="l in (Lojas ?? lojas)" :key="l.id || l.Id" :value="l.id || l.Id">
                {{ l.nome || l.Nome }}
              </option>
            </select>
          </div>

          <!-- Filtro por vendedora -->
          <div>
            <select
              v-model="vendedorSelecionado"
              @change="aplicarFiltros()"
              class="w-full rounded border-slate-300 text-sm text-slate-700 focus:border-marca-600 focus:ring-marca-600 py-2 px-3"
            >
              <option value="">Todas as vendedoras</option>
              <option v-for="v in (Vendedores ?? vendedores)" :key="v.id || v.Id" :value="v.id || v.Id">
                {{ v.nome || v.Nome }}
              </option>
            </select>
          </div>

        </div>

        <!-- Composição do pedido -->
        <div class="flex flex-wrap items-center justify-between gap-3 pt-3 border-t border-slate-100 text-sm">
          <div class="flex flex-wrap items-center gap-1.5">
            <span class="text-slate-600 mr-1">Composição:</span>
            <button
              @click="filtrarPorComposicao('total')"
              :class="filtroAtivoComp === 'total' ? 'bg-marca-50 text-marca-800 border-marca-300 font-medium' : 'bg-white text-slate-600 border-slate-300 hover:bg-slate-50'"
              class="px-3 py-1 rounded border transition-colors"
            >
              Todas
            </button>
            <button
              @click="filtrarPorComposicao('armacao')"
              :class="filtroAtivoComp === 'armacao' ? 'bg-marca-50 text-marca-800 border-marca-300 font-medium' : 'bg-white text-slate-600 border-slate-300 hover:bg-slate-50'"
              class="px-3 py-1 rounded border transition-colors"
            >
              Armação
            </button>
            <button
              @click="filtrarPorComposicao('lente')"
              :class="filtroAtivoComp === 'lente' ? 'bg-marca-50 text-marca-800 border-marca-300 font-medium' : 'bg-white text-slate-600 border-slate-300 hover:bg-slate-50'"
              class="px-3 py-1 rounded border transition-colors"
            >
              Lente
            </button>
            <button
              @click="filtrarPorComposicao('completo')"
              :class="filtroAtivoComp === 'completo' ? 'bg-marca-50 text-marca-800 border-marca-300 font-medium' : 'bg-white text-slate-600 border-slate-300 hover:bg-slate-50'"
              class="px-3 py-1 rounded border transition-colors"
            >
              Armação + lente
            </button>
          </div>

          <span class="text-slate-600 text-xs tabular-nums">
            {{ (Ordens ?? ordens ?? []).length }} ordens de serviço
          </span>
        </div>
      </div>

      <!-- Tabela de ordens de serviço -->
      <div class="bg-white rounded-md border border-slate-200 overflow-hidden">

        <div v-if="!(Ordens ?? ordens) || (Ordens ?? ordens).length === 0" class="text-center py-12 px-4 space-y-3">
          <h3 class="text-base font-semibold text-slate-900">Nenhuma OS encontrada</h3>
          <p class="text-sm text-slate-600 max-w-sm mx-auto">
            Nenhuma ordem de serviço corresponde aos filtros ou à busca.
          </p>
          <button
            @click="limparTodosFiltros"
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Limpar filtros
          </button>
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm border-collapse">
            <thead>
              <tr class="border-b border-slate-200 bg-slate-50 text-slate-600 font-medium text-xs">
                <th class="py-2 px-3 font-medium">Nº OS / data</th>
                <th class="py-2 px-3 font-medium">Cliente</th>
                <th class="py-2 px-3 font-medium">Lente / laboratório</th>
                <th class="py-2 px-3 font-medium text-center">Status</th>
                <th class="py-2 px-3 font-medium text-right">Valor / saldo</th>
                <th class="py-2 px-3 font-medium text-right">Ações</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="os in (Ordens ?? ordens)"
                :key="os.id || os.Id"
                class="hover:bg-slate-50 transition-colors align-top"
              >
                <!-- 1. Documento e datas -->
                <td class="py-2 px-3 tabular-nums">
                  <span class="font-semibold text-slate-900">
                    #{{ os.numeroOS || os.NumeroOS }}
                  </span>
                  <p class="text-xs text-slate-500 mt-0.5">
                    {{ formatarData(os.dataVenda || os.DataVenda || os.dataEntrada || os.DataEntrada) }}
                  </p>
                  <span v-if="os.lojaVenda || os.LojaVenda" class="text-xs text-slate-500 block mt-0.5">
                    {{ os.lojaVenda || os.LojaVenda }}
                  </span>
                </td>

                <!-- 2. Cliente e contato -->
                <td class="py-2 px-3">
                  <p class="font-medium text-slate-900 leading-tight">{{ os.clienteNome || os.ClienteNome }}</p>
                  <p class="text-xs text-slate-500 mt-0.5 tabular-nums">
                    <span>{{ os.clienteTelefone || os.ClienteTelefone || 'Sem telefone' }}</span>
                  </p>
                  <p class="text-xs text-slate-500 mt-0.5">
                    Atendente: <span class="text-slate-700">{{ os.vendedorNome || os.VendedorNome || 'Não atribuído' }}</span>
                  </p>
                </td>

                <!-- 3. Lente e laboratório -->
                <td class="py-2 px-3">
                  <div class="space-y-1">
                    <p class="text-slate-700 truncate max-w-[220px]" :title="os.lenteDescricao || os.LenteDescricao">
                      {{ os.lenteDescricao || os.LenteDescricao || 'Só armação' }}
                    </p>
                    <div v-if="temLente(os)">
                      <span
                        v-if="os.lentePedida || os.LentePedida"
                        class="inline-block rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800"
                      >
                        Lente pedida
                      </span>
                      <button
                        v-else-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA'"
                        @click="marcarLentePedida(os.id || os.Id)"
                        class="text-xs font-medium text-marca-700 hover:text-marca-800 hover:underline"
                        title="Marcar lente como pedida ao laboratório"
                      >
                        Marcar lente pedida
                      </button>
                    </div>
                  </div>
                </td>

                <!-- 4. Status -->
                <td class="py-2 px-3 text-center">
                  <select
                    :value="os.status === 'CANCELADA' ? 'CANCELADO' : (os.status || 'EM_ABERTO')"
                    @change="alterarStatusOS(os.id || os.Id, $event.target.value)"
                    :disabled="os.status === 'CANCELADO' || os.status === 'CANCELADA'"
                    :class="obterCorStatus(os.status)"
                    class="pl-2 pr-7 py-1 rounded text-xs font-medium border cursor-pointer focus:ring-1 focus:ring-marca-600 transition-colors"
                  >
                    <option value="EM_ABERTO">Em aberto</option>
                    <option value="LANCADA">Lançada</option>
                    <option value="CONFIRMADA">Confirmada</option>
                    <option value="AGUARDANDO_LENTE">Aguardando lente</option>
                    <option value="EM_MONTAGEM">Em montagem</option>
                    <option value="PRONTA">Pronta</option>
                    <option value="ENTREGUE">Entregue</option>
                    <option value="CANCELADO" disabled>Cancelada</option>
                  </select>
                </td>

                <!-- 5. Financeiro e saldo -->
                <td class="py-2 px-3 text-right tabular-nums">
                  <p class="font-medium text-slate-900">
                    R$ {{ formatarMoeda(os.valorTotal ?? os.ValorTotal) }}
                  </p>
                  <p v-if="obterValorRestante(os) > 0" class="text-xs font-medium text-red-700 mt-0.5">
                    A receber: R$ {{ formatarMoeda(obterValorRestante(os)) }}
                  </p>
                  <p v-else-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA'" class="text-xs text-emerald-700 mt-0.5">
                    Quitado
                  </p>
                </td>

                <!-- 6. Ações -->
                <td class="py-2 px-3 text-right">
                  <div class="flex items-center justify-end gap-x-3 gap-y-1 flex-wrap text-xs font-medium">

                    <!-- Entregar e quitar -->
                    <button
                      v-if="os.status !== 'ENTREGUE' && os.status !== 'CANCELADO' && os.status !== 'CANCELADA'"
                      @click="abrirModalEntrega(os)"
                      class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 px-2.5 py-1 rounded transition-colors"
                      title="Registrar entrega ao cliente"
                    >Entregar</button>

                    <!-- Cobrança eletrônica do saldo (Pix / link / maquininha) -->
                    <button
                      v-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA' && obterValorRestante(os) > 0"
                      @click="abrirCobrancaSaldo(os)"
                      class="text-marca-700 hover:underline"
                      title="Cobrar o saldo por Pix ou cartão"
                    >Cobrar</button>

                    <!-- Detalhes -->
                    <button
                      @click="abrirPranchetaClinica(os)"
                      class="text-marca-700 hover:text-marca-800 hover:underline"
                      title="Ver detalhes da OS"
                    >
                      Detalhes
                    </button>

                    <!-- WhatsApp com mensagem pronta -->
                    <button
                      v-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA'"
                      @click="abrirWhatsAppOS(os)"
                      class="text-slate-600 hover:text-slate-900 hover:underline"
                      title="Enviar WhatsApp ao cliente"
                    >WhatsApp</button>

                    <!-- Imprimir carnê -->
                    <a
                      :href="`/ordens/${os.id || os.Id}/carne`"
                      target="_blank"
                      class="text-slate-600 hover:text-slate-900 hover:underline"
                      title="Imprimir carnê de pagamento"
                    >Carnê</a>

                    <!-- Editar -->
                    <a
                      v-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA'"
                      :href="`/ordens/${os.id || os.Id}/editar`"
                      class="text-slate-600 hover:text-slate-900 hover:underline"
                      title="Editar OS"
                    >
                      Editar
                    </a>

                    <!-- Cancelar OS -->
                    <button
                      v-if="os.status !== 'CANCELADO' && os.status !== 'CANCELADA'"
                      @click="cancelarOS(os.id || os.Id, os.numeroOS || os.NumeroOS)"
                      class="text-red-700 hover:text-red-800 hover:underline"
                      title="Cancelar OS"
                    >Cancelar</button>

                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

      </div>

      <!-- MODAL: DETALHES DA OS -->
      <div v-if="osSelecionada" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md border border-slate-200 shadow-lg max-w-3xl w-full max-h-[90vh] overflow-y-auto p-5 space-y-5">

          <div class="flex items-start justify-between border-b border-slate-200 pb-3">
            <div>
              <span class="text-xs text-slate-600">Detalhes da OS</span>
              <h2 class="text-lg font-semibold text-slate-900 tabular-nums">
                OS #{{ osSelecionada.numeroOS || osSelecionada.NumeroOS }}
              </h2>
            </div>
            <button @click="osSelecionada = null" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-2 py-1" title="Fechar">×</button>
          </div>

          <!-- Cliente -->
          <div class="grid grid-cols-2 sm:grid-cols-4 gap-3 text-sm">
            <div>
              <span class="text-xs text-slate-600 block">Cliente</span>
              <span class="font-medium text-slate-900">{{ osSelecionada.clienteNome || osSelecionada.ClienteNome }}</span>
            </div>
            <div>
              <span class="text-xs text-slate-600 block">Telefone</span>
              <span class="text-slate-900 tabular-nums">{{ osSelecionada.clienteTelefone || osSelecionada.ClienteTelefone || 'Não informado' }}</span>
            </div>
            <div>
              <span class="text-xs text-slate-600 block">Atendente</span>
              <span class="text-slate-900">{{ osSelecionada.vendedorNome || osSelecionada.VendedorNome }}</span>
            </div>
            <div>
              <span class="text-xs text-slate-600 block">Status</span>
              <span class="text-slate-900">{{ rotuloStatus(osSelecionada.status) }}</span>
            </div>
          </div>

          <!-- Receita (longe e perto) -->
          <div v-if="osSelecionada.receita || osSelecionada.Receita" class="space-y-2 pt-4 border-t border-slate-200">
            <h4 class="text-sm font-semibold text-slate-900">Receita</h4>

            <div class="overflow-x-auto border border-slate-200 rounded">
              <table class="w-full text-sm text-center border-collapse">
                <thead>
                  <tr class="bg-slate-50 text-slate-600 text-xs border-b border-slate-200">
                    <th class="py-2 px-3 text-left font-medium">Visão</th>
                    <th class="py-2 font-medium">Olho</th>
                    <th class="py-2 font-medium">Esférico</th>
                    <th class="py-2 font-medium">Cilíndrico</th>
                    <th class="py-2 font-medium">Eixo</th>
                    <th class="py-2 font-medium">DNP</th>
                    <th class="py-2 font-medium">Altura</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100 tabular-nums text-slate-900">
                  <!-- Longe OD -->
                  <tr>
                    <td rowspan="2" class="py-2 px-3 text-left text-slate-700 border-r border-slate-100">Longe</td>
                    <td class="py-2 font-medium">OD</td>
                    <td class="py-2">{{ (osSelecionada.receita || osSelecionada.Receita).odEsferico ?? '--' }}</td>
                    <td class="py-2">{{ (osSelecionada.receita || osSelecionada.Receita).odCilindrico ?? '--' }}</td>
                    <td class="py-2">{{ (osSelecionada.receita || osSelecionada.Receita).odEixo ? (osSelecionada.receita || osSelecionada.Receita).odEixo + '°' : '--' }}</td>
                    <td class="py-2">{{ (osSelecionada.receita || osSelecionada.Receita).dnpOd ?? '--' }} mm</td>
                    <td class="py-2">{{ (osSelecionada.receita || osSelecionada.Receita).alturaMontagemOd ?? '--' }} mm</td>
                  </tr>
                  <!-- Longe OE -->
                  <tr>
                    <td class="py-2 font-medium border-t border-slate-100">OE</td>
                    <td class="py-2 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).oeEsferico ?? '--' }}</td>
                    <td class="py-2 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).oeCilindrico ?? '--' }}</td>
                    <td class="py-2 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).oeEixo ? (osSelecionada.receita || osSelecionada.Receita).oeEixo + '°' : '--' }}</td>
                    <td class="py-2 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).dnpOe ?? '--' }} mm</td>
                    <td class="py-2 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).alturaMontagemOe ?? '--' }} mm</td>
                  </tr>
                  <!-- Perto OD -->
                  <tr>
                    <td rowspan="2" class="py-2 px-3 text-left text-slate-700 border-r border-slate-100">Perto</td>
                    <td class="py-2 font-medium">OD</td>
                    <td class="py-2">
                      {{ Number(((osSelecionada.receita || osSelecionada.Receita).odEsferico ?? 0) + ((osSelecionada.receita || osSelecionada.Receita).adicao ?? 0)).toFixed(2) }}
                    </td>
                    <td class="py-2 text-slate-500">{{ (osSelecionada.receita || osSelecionada.Receita).odCilindrico ?? '--' }}</td>
                    <td class="py-2 text-slate-500">{{ (osSelecionada.receita || osSelecionada.Receita).odEixo ? (osSelecionada.receita || osSelecionada.Receita).odEixo + '°' : '--' }}</td>
                    <td class="py-2 text-slate-500">{{ (osSelecionada.receita || osSelecionada.Receita).dnpOd ? ((osSelecionada.receita || osSelecionada.Receita).dnpOd - 2) + ' mm' : '--' }}</td>
                    <td class="py-2 text-slate-500">--</td>
                  </tr>
                  <!-- Perto OE -->
                  <tr>
                    <td class="py-2 font-medium border-t border-slate-100">OE</td>
                    <td class="py-2 border-t border-slate-100">
                      {{ Number(((osSelecionada.receita || osSelecionada.Receita).oeEsferico ?? 0) + ((osSelecionada.receita || osSelecionada.Receita).adicao ?? 0)).toFixed(2) }}
                    </td>
                    <td class="py-2 text-slate-500 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).oeCilindrico ?? '--' }}</td>
                    <td class="py-2 text-slate-500 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).oeEixo ? (osSelecionada.receita || osSelecionada.Receita).oeEixo + '°' : '--' }}</td>
                    <td class="py-2 text-slate-500 border-t border-slate-100">{{ (osSelecionada.receita || osSelecionada.Receita).dnpOe ? ((osSelecionada.receita || osSelecionada.Receita).dnpOe - 2) + ' mm' : '--' }}</td>
                    <td class="py-2 text-slate-500 border-t border-slate-100">--</td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="flex flex-wrap items-center justify-between gap-2 text-sm tabular-nums text-slate-600">
              <span>Adição: <span class="font-medium text-slate-900">+{{ (osSelecionada.receita || osSelecionada.Receita).adicao ?? '0.00' }}</span></span>
              <span v-if="osSelecionada.medicoNome">Médico: <span class="font-medium text-slate-900">{{ osSelecionada.medicoNome }}</span> (CRM {{ osSelecionada.medicoCrm || '--' }})</span>
            </div>
          </div>

          <!-- Itens e valores -->
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-5 text-sm pt-4 border-t border-slate-200">
            <div class="space-y-1.5">
              <h4 class="text-sm font-semibold text-slate-900">Itens</h4>
              <p><span class="text-slate-600">Armação:</span> {{ osSelecionada.armacaoDescricao || osSelecionada.ArmacaoDescricao || 'Armação própria' }}</p>
              <p><span class="text-slate-600">Lente:</span> {{ osSelecionada.lenteDescricao || osSelecionada.LenteDescricao || 'Sem lente' }}</p>
            </div>
            <div class="space-y-1.5 tabular-nums">
              <h4 class="text-sm font-semibold text-slate-900">Valores</h4>
              <p class="flex justify-between"><span class="text-slate-600">Valor total</span> <span class="font-medium text-slate-900">R$ {{ formatarMoeda(osSelecionada.valorTotal ?? osSelecionada.ValorTotal) }}</span></p>
              <p class="flex justify-between"><span class="text-slate-600">Saldo a pagar</span> <span class="font-medium text-red-700">R$ {{ formatarMoeda(obterValorRestante(osSelecionada)) }}</span></p>
            </div>
          </div>

          <!-- Pagamentos eletrônicos (Mercado Pago / Pix) -->
          <div class="space-y-2 pt-4 border-t border-slate-200 text-sm">
            <h4 class="text-sm font-semibold text-slate-900">Pagamentos eletrônicos</h4>
            <p v-if="erroEstorno" class="p-2 rounded border border-red-200 bg-red-50 text-red-800">{{ erroEstorno }}</p>
            <p v-if="carregandoPagamentos" class="text-slate-500">Carregando…</p>
            <p v-else-if="erroPagamentos" class="p-2 rounded border border-red-200 bg-red-50 text-red-800">{{ erroPagamentos }}</p>
            <p v-else-if="pagamentosOS.length === 0" class="text-slate-500">Nenhum pagamento eletrônico nesta OS.</p>
            <div v-else class="overflow-x-auto border border-slate-200 rounded">
              <table class="w-full text-sm text-left border-collapse">
                <thead>
                  <tr class="bg-slate-50 text-slate-600 text-xs border-b border-slate-200">
                    <th class="py-2 px-3 font-medium">Data</th>
                    <th class="py-2 px-3 font-medium">Forma</th>
                    <th class="py-2 px-3 font-medium text-right">Valor</th>
                    <th class="py-2 px-3 font-medium">Status</th>
                    <th class="py-2 px-3 font-medium">Autorização / NSU</th>
                    <th class="py-2 px-3 font-medium"></th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100 tabular-nums text-slate-900">
                  <tr v-for="c in pagamentosOS" :key="c.id">
                    <td class="py-2 px-3">{{ formatarDataHora(c.aprovadaEm || c.criadoEm) }}</td>
                    <td class="py-2 px-3">{{ descreverFormaCobranca(c) }}</td>
                    <td class="py-2 px-3 text-right">R$ {{ formatarMoeda(c.valorPago ?? c.valor) }}</td>
                    <td class="py-2 px-3">{{ rotuloStatus(c.status) }}</td>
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

          <!-- Rodapé -->
          <div class="flex flex-wrap items-center justify-between gap-3 pt-4 border-t border-slate-200 text-sm">
            <div class="flex flex-wrap items-center gap-2">
              <a
                :href="`/ordens/${osSelecionada.id || osSelecionada.Id}/editar`"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 font-medium px-4 py-2 rounded transition-colors"
              >
                Editar OS
              </a>

              <button
                @click="abrirWhatsAppOS(osSelecionada)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 font-medium px-4 py-2 rounded transition-colors"
              >
Enviar WhatsApp
              </button>

              <a
                :href="`/ordens/${osSelecionada.id || osSelecionada.Id}/carne`"
                target="_blank"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 font-medium px-4 py-2 rounded transition-colors"
              >
Imprimir carnê
              </a>
            </div>

            <button
              @click="osSelecionada = null"
              class="bg-marca-700 hover:bg-marca-800 text-white font-medium px-4 py-2 rounded transition-colors"
            >
              Fechar
            </button>
          </div>

        </div>
      </div>

      <!-- MODAL: ENTREGA E QUITAÇÃO DO SALDO -->
      <div v-if="modalEntregaAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md border border-slate-200 shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">
Confirmar entrega
            </h3>
            <button @click="modalEntregaAberta = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div v-if="osParaEntrega" class="space-y-4 text-sm">
            <div class="space-y-1">
              <p><span class="text-slate-600">OS:</span> <span class="tabular-nums">#{{ osParaEntrega.numeroOS || osParaEntrega.NumeroOS }}</span></p>
              <p><span class="text-slate-600">Cliente:</span> {{ osParaEntrega.clienteNome || osParaEntrega.ClienteNome }}</p>
              <p class="tabular-nums pt-2 border-t border-slate-100 mt-2">
                <span class="text-slate-600">Saldo restante:</span> <span class="font-semibold text-red-700">R$ {{ formatarMoeda(obterValorRestante(osParaEntrega)) }}</span>
              </p>
            </div>

            <div v-if="obterValorRestante(osParaEntrega) > 0">
              <label class="block text-xs font-medium text-slate-600 mb-1">Forma de pagamento do saldo</label>
              <select v-model="formEntrega.formaPagamentoRetirada" class="w-full rounded border-slate-300 text-sm focus:border-marca-600 focus:ring-marca-600">
                <option value="DINHEIRO">Dinheiro</option>
                <option value="PIX">PIX</option>
                <option value="CARTAO_DEBITO">Cartão de débito</option>
                <option value="CARTAO_CREDITO">Cartão de crédito</option>
              </select>
              <button
                type="button"
                @click="abrirCobrancaSaldo(osParaEntrega)"
                class="mt-2 bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded"
              >Cobrar saldo por Pix ou cartão</button>
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button @click="modalEntregaAberta = false" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 font-medium px-4 py-2 rounded transition-colors">
                Cancelar
              </button>
              <button
                @click="confirmarEntrega"
                :disabled="processandoEntrega"
                class="bg-marca-700 hover:bg-marca-800 disabled:opacity-60 text-white font-medium px-4 py-2 rounded transition-colors"
              >
                {{ processandoEntrega ? 'Confirmando...' : 'Confirmar entrega' }}
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- MODAL: AVISO DE ÓCULOS PRONTO PELO WHATSAPP -->
      <div v-if="modalProntoZapAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md border border-slate-200 shadow-lg max-w-md w-full p-5 space-y-4">
          <div class="flex items-center justify-between border-b border-slate-200 pb-3">
            <h3 class="text-base font-semibold text-slate-900">
Avisar cliente pelo WhatsApp
            </h3>
            <button @click="modalProntoZapAberta = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div v-if="osProntoZap" class="space-y-3 text-sm">
            <div class="space-y-1">
              <p><span class="text-slate-600">OS:</span> <span class="tabular-nums">#{{ osProntoZap.numeroOS || osProntoZap.NumeroOS }}</span></p>
              <p><span class="text-slate-600">Cliente:</span> {{ osProntoZap.clienteNome || osProntoZap.ClienteNome }}</p>
              <p><span class="text-slate-600">WhatsApp:</span> <span class="tabular-nums">{{ osProntoZap.clienteTelefone || osProntoZap.ClienteTelefone || 'Sem telefone' }}</span></p>
            </div>

            <p class="text-slate-700">
              A OS foi marcada como pronta. Deseja avisar o cliente pelo WhatsApp que os óculos já podem ser retirados?
            </p>

            <div class="p-3 bg-slate-50 rounded border border-slate-200 text-slate-600 italic">
              "Olá {{ (osProntoZap.clienteNome || '').split(' ')[0] }}! Seus óculos da OS #{{ osProntoZap.numeroOS }} ficaram prontos com muito carinho! Você já pode passar na loja para experimentá-los e fazer os ajustes finais..."
            </div>

            <div class="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button @click="modalProntoZapAberta = false" class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 font-medium px-4 py-2 rounded transition-colors">
                Agora não
              </button>
              <button
                @click="dispararZapProntoConfirmado"
                class="bg-marca-700 hover:bg-marca-800 text-white font-medium px-4 py-2 rounded transition-colors"
              >
                <span>Abrir WhatsApp</span>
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

    </div>
  </AuthenticatedLayout>
</template>

<script setup>
import { rotuloStatus } from '../../utils/status.js'
import { ref, computed } from 'vue'
import { router, usePage, Link } from '@inertiajs/vue3'
import axios from 'axios'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  Ordens: Array, ordens: Array,
  Vendedores: Array, vendedores: Array,
  Lojas: Array, lojas: Array,
  FiltroComposicao: String, filtroComposicao: String,
  FiltroVendedorId: String, filtroVendedorId: String,
  FiltroLojaId: String, filtroLojaId: String,
  LojaId: String, lojaId: String,
  Busca: String, busca: String,
  TotalFaturamento: Number, totalFaturamento: Number,
  FiltroAtivo: String, filtroAtivo: String,
  VendedorFiltro: String, vendedorFiltro: String,
  TotalFiltroAtivo: Number, totalFiltroAtivo: Number
})

const page = usePage()
const eAdmin = computed(() => {
  const perfil = (page.props.auth?.usuarioPerfil || '').toLowerCase()
  return ['admin', 'sistema', 'gerente', 'dono'].includes(perfil)
})

const termoBusca = ref(props.Busca ?? props.busca ?? '')
const lojaSelecionada = ref(props.LojaId ?? props.lojaId ?? props.FiltroLojaId ?? props.filtroLojaId ?? '')
const vendedorSelecionado = ref(props.FiltroVendedorId ?? props.filtroVendedorId ?? props.VendedorFiltro ?? props.vendedorFiltro ?? '')
const filtroAtivoComp = computed(() => props.FiltroComposicao ?? props.filtroComposicao ?? props.FiltroAtivo ?? props.filtroAtivo ?? 'total')
const totalExibido = computed(() => props.TotalFaturamento ?? props.totalFaturamento ?? props.TotalFiltroAtivo ?? props.totalFiltroAtivo ?? 0)
const filtroStatusSelecionado = ref('')

const listaOrdens = computed(() => props.Ordens ?? props.ordens ?? [])

// Contadores de Status para os Cards do Topo
const contadores = computed(() => {
  const lista = listaOrdens.value
  return {
    todas: lista.length,
    aguardandoLente: lista.filter(o => o.status === 'AGUARDANDO_LENTE' || (!o.lentePedida && !o.LentePedida && temLente(o))).length,
    emMontagem: lista.filter(o => o.status === 'EM_MONTAGEM' || o.status === 'EM_LABORATORIO').length,
    prontas: lista.filter(o => o.status === 'PRONTA' || o.status === 'PRONTO').length,
    entregues: lista.filter(o => o.status === 'ENTREGUE').length
  }
})

const tipoBuscaDetectado = computed(() => {
  const val = (termoBusca.value || '').trim()
  if (!val) return null
  return /^\d+$/.test(val) ? 'NUMERO' : 'CLIENTE'
})

let timerBusca = null
const onInputBusca = () => {
  if (timerBusca) clearTimeout(timerBusca)
  timerBusca = setTimeout(() => {
    const val = (termoBusca.value || '').trim()
    const ehNumero = /^\d+$/.test(val)
    if (ehNumero || val.length >= 3 || val.length === 0) {
      aplicarFiltros()
    }
  }, 300)
}

const limparBusca = () => {
  termoBusca.value = ''
  aplicarFiltros()
}

const limparTodosFiltros = () => {
  termoBusca.value = ''
  lojaSelecionada.value = ''
  vendedorSelecionado.value = ''
  filtroStatusSelecionado.value = ''
  router.get('/ordens')
}

const aplicarFiltros = (tipoComposicao = null) => {
  const comp = tipoComposicao !== null ? tipoComposicao : filtroAtivoComp.value
  const params = {}
  if (comp && comp !== 'total') params.filtroComposicao = comp
  if (vendedorSelecionado.value) params.vendedorId = vendedorSelecionado.value
  if (lojaSelecionada.value) params.lojaId = lojaSelecionada.value
  if (filtroStatusSelecionado.value) params.filtroStatus = filtroStatusSelecionado.value
  if (termoBusca.value && termoBusca.value.trim().length > 0) params.busca = termoBusca.value.trim()

  router.get('/ordens', params, { preserveState: true, replace: true })
}

const filtrarPorComposicao = (tipo) => aplicarFiltros(tipo)
const filtrarPorStatusRapido = (st) => {
  filtroStatusSelecionado.value = st
  aplicarFiltros()
}

// Prancheta Lateral
const osSelecionada = ref(null)
const abrirPranchetaClinica = (ordem) => {
  osSelecionada.value = { ...ordem }
  pagamentosOS.value = []
  erroEstorno.value = ''
  carregarPagamentosOS(ordem.id || ordem.Id)
}

// Cobrança eletrônica (Mercado Pago / Pix). Ver docs/pagamentos.md
const ehGestao = computed(() => !!page.props.auth?.permissoes?.gestao)
const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'SALDO_OS', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })
let cobrancaFoiAprovada = false

const abrirCobrancaSaldo = (os) => {
  if (!os) return
  cobrancaAlvo.value = {
    alvo: 'SALDO_OS',
    ordemServicoId: String(os.id || os.Id),
    parcelaId: null,
    valor: Number(obterValorRestante(os)),
    descricao: `Saldo da OS ${os.numeroOS || os.NumeroOS}`,
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

// Após a recarga, troca os objetos abertos nos modais pelos novos (saldo atualizado)
const atualizarModaisAposRecarga = () => {
  const lista = props.Ordens || props.ordens || []
  const achar = (o) => o && lista.find(x => String(x.id || x.Id) === String(o.id || o.Id))
  if (osParaEntrega.value) {
    const nova = achar(osParaEntrega.value)
    if (nova) osParaEntrega.value = nova
  }
  if (osSelecionada.value) {
    const nova = achar(osSelecionada.value)
    if (nova) osSelecionada.value = { ...nova }
    carregarPagamentosOS(osSelecionada.value.id || osSelecionada.value.Id)
  }
}

const recarregarPagina = () => {
  router.reload({ preserveScroll: true, onSuccess: atualizarModaisAposRecarga })
}

const aoAprovarCobranca = () => {
  cobrancaFoiAprovada = true
  recarregarPagina()
}

const aoFecharCobranca = (cobranca) => {
  cobrancaAberta.value = false
  if (cobranca?.status === 'APROVADA' && !cobrancaFoiAprovada) recarregarPagina()
  else if (osSelecionada.value) carregarPagamentosOS(osSelecionada.value.id || osSelecionada.value.Id)
}

// Lista de pagamentos eletrônicos da OS no modal de detalhes
const pagamentosOS = ref([])
const carregandoPagamentos = ref(false)
const erroPagamentos = ref('')
const estornandoId = ref(null)
const erroEstorno = ref('')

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

const carregarPagamentosOS = async (osId) => {
  if (!osId) return
  carregandoPagamentos.value = true
  erroPagamentos.value = ''
  try {
    const lista = await apiCobrancas(`/api/cobrancas?ordemServicoId=${encodeURIComponent(String(osId))}`)
    if (osSelecionada.value && String(osSelecionada.value.id || osSelecionada.value.Id) === String(osId)) {
      pagamentosOS.value = Array.isArray(lista) ? lista : []
    }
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

// Entrega de OS
const modalEntregaAberta = ref(false)
const osParaEntrega = ref(null)
const processandoEntrega = ref(false)
const formEntrega = ref({
  formaPagamentoRetirada: 'DINHEIRO'
})

const abrirModalEntrega = (ordem) => {
  osParaEntrega.value = ordem
  modalEntregaAberta.value = true
}

const confirmarEntrega = async () => {
  if (!osParaEntrega.value) return
  processandoEntrega.value = true
  try {
    const id = osParaEntrega.value.id || osParaEntrega.value.Id
    await router.post(`/ordens/${id}/entregar`, {
      formaPagamentoRetirada: formEntrega.value.formaPagamentoRetirada
    }, {
      preserveScroll: true,
      onSuccess: () => {
        modalEntregaAberta.value = false
        processandoEntrega.value = false
      },
      onError: () => {
        processandoEntrega.value = false
      }
    })
  } catch {
    processandoEntrega.value = false
  }
}

// WhatsApp Direto
const abrirWhatsAppOS = (os) => {
  const tel = (os.clienteTelefone || os.ClienteTelefone || '').replace(/\D/g, '')
  if (!tel) {
    alert('Cliente sem telefone cadastrado.')
    return
  }
  const nome = (os.clienteNome || os.ClienteNome || '').split(' ')[0]
  const num = os.numeroOS || os.NumeroOS
  const nomeLoja = os.lojaVenda || os.LojaVenda || 'sua Ótica'
  let msg = `Olá ${nome}! Aqui é da ${nomeLoja} referente à sua Ordem de Serviço #${num}. `
  if (os.status === 'PRONTA' || os.status === 'PRONTO') {
    msg += `Seus óculos ficaram prontos com muito carinho! Você já pode passar na loja para experimentá-los e fazer os ajustes finais. Te aguardamos!`
  } else {
    msg += `Estamos acompanhando a confecção dos seus óculos no laboratório e avisaremos assim que estiverem prontos!`
  }
  window.open(`https://api.whatsapp.com/send?phone=55${tel}&text=${encodeURIComponent(msg)}`, '_blank')
}

// Modal de Disparo de Óculos Pronto
const modalProntoZapAberta = ref(false)
const osProntoZap = ref(null)

const abrirModalProntoZap = (os) => {
  osProntoZap.value = os
  modalProntoZapAberta.value = true
}

const dispararZapProntoConfirmado = () => {
  if (osProntoZap.value) {
    abrirWhatsAppOS(osProntoZap.value)
    modalProntoZapAberta.value = false
  }
}

// Alterar Status com Gatilho Automático de WhatsApp
const alterarStatusOS = (id, novoStatus) => {
  router.post(`/ordens/${id}/status`, { status: novoStatus, novoStatus: novoStatus }, { 
    preserveScroll: true,
    onSuccess: () => {
      if (novoStatus === 'PRONTA' || novoStatus === 'PRONTO') {
        const lista = props.Ordens || props.ordens || []
        const osObj = lista.find(o => (o.id || o.Id) === id)
        if (osObj) {
          abrirModalProntoZap(osObj)
        }
      }
    }
  })
}

const marcarLentePedida = (id) => {
  router.post(`/ordens/${id}/marcar-lente-pedida`, {}, { preserveScroll: true })
}

const cancelarOS = (id, num) => {
  if (confirm(`Tem certeza que deseja cancelar a Ordem de Serviço #${num}?`)) {
    router.post(`/ordens/${id}/cancelar`, {}, { preserveScroll: true })
  }
}

// Helpers
const temLente = (os) => {
  const f = os.financeiro || os.Financeiro
  return (f && f.valorLente > 0) || !!os.lenteDescricao || !!os.LenteDescricao
}

const obterValorRestante = (os) => {
  const f = os.financeiro || os.Financeiro
  if (!f) return 0
  return f.valorRestante ?? f.ValorRestante ?? 0
}

const formatarMoeda = (val) => {
  return Number(val || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

const formatarData = (dt) => {
  if (!dt) return '--'
  try {
    const d = new Date(dt)
    return d.toLocaleDateString('pt-BR')
  } catch {
    return dt
  }
}

const obterCorStatus = (st) => {
  switch (st) {
    case 'ENTREGUE': return 'bg-emerald-50 text-emerald-800 border-emerald-200'
    case 'PRONTA':
    case 'PRONTO': return 'bg-sky-50 text-sky-800 border-sky-200'
    case 'EM_MONTAGEM':
    case 'EM_LABORATORIO': return 'bg-slate-50 text-slate-800 border-slate-200'
    case 'AGUARDANDO_LENTE': return 'bg-amber-50 text-amber-800 border-amber-200'
    case 'CONFIRMADA': return 'bg-marca-50 text-marca-800 border-marca-200'
    case 'CANCELADO':
    case 'CANCELADA': return 'bg-rose-50 text-rose-800 border-rose-200'
    default: return 'bg-white text-slate-800 border-slate-300'
  }
}
</script>
