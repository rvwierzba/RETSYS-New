<template>
  <AuthenticatedLayout>
    <div class="p-4 md:p-6 space-y-5 max-w-[1700px] mx-auto">

      <!-- Cabeçalho -->
      <div class="flex flex-col md:flex-row md:items-end md:justify-between gap-3">
        <div>
          <h1 class="text-xl font-semibold text-slate-900">Quadro de ordens de serviço</h1>
          <p class="text-sm text-slate-600">
            Arraste os cartões entre as colunas para mudar o status da OS.
          </p>
        </div>

        <div class="flex items-center gap-2">
          <Link
            href="/ordens"
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
          >
Ver lista
          </Link>
          <Link
            href="/ordens/nova"
            class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
          >
            Nova OS
          </Link>
        </div>
      </div>

      <!-- Seletor de ótica (mais de uma ótica ou perfil admin/sistema) -->
      <div v-if="(OticasDisponiveis || oticasDisponiveis || []).length > 1 || ehAdminOuSistema || EhAdminOuSistema" class="bg-white p-3 rounded-md border border-slate-200 flex flex-col md:flex-row md:items-center justify-between gap-3">
        <div>
          <span class="text-xs text-slate-600">Ótica</span>
          <h3 class="text-sm font-semibold text-slate-900">
            {{ NomeOticaAtual || nomeOticaAtual || 'Matriz' }}
          </h3>
        </div>

        <!-- Lista de óticas para alternar -->
        <div class="flex flex-wrap items-center gap-1.5">
          <button
            v-for="otica in (OticasDisponiveis || oticasDisponiveis || [])"
            :key="otica.id || otica.Id"
            @click="trocarOticaKanban(otica.id || otica.Id)"
            :class="(otica.id || otica.Id) === (OticaIdAtual || oticaIdAtual) ? 'bg-marca-50 text-marca-800 border-marca-300 font-medium' : 'bg-white hover:bg-slate-50 text-slate-700 border-slate-300'"
            class="px-3 py-1 rounded border text-sm transition-colors flex items-center gap-1.5"
          >
            <span>{{ otica.nome || otica.Nome }}</span>
            <span v-if="(otica.id || otica.Id) === (OticaIdAtual || oticaIdAtual)" class="text-xs">✓</span>
          </button>
        </div>
      </div>

      <!-- Avisos de lentes e filtros -->
      <div class="space-y-3">

        <!-- Avisos de previsão de lente -->
        <div v-if="(Estatisticas?.lentesChegamHoje || estatisticas?.LentesChegamHoje || 0) > 0 || (Estatisticas?.lentesAtrasadas || estatisticas?.LentesAtrasadas || 0) > 0" class="grid grid-cols-1 md:grid-cols-2 gap-3">

          <!-- Lentes previstas para hoje -->
          <div v-if="(Estatisticas?.lentesChegamHoje || estatisticas?.LentesChegamHoje || 0) > 0" class="bg-white border border-slate-200 border-l-4 border-l-amber-500 rounded-md p-3 flex items-center justify-between gap-3">
            <div>
              <h4 class="text-sm font-medium text-slate-900">
                Lentes previstas para hoje: <span class="tabular-nums text-amber-800">{{ Estatisticas?.lentesChegamHoje || estatisticas?.LentesChegamHoje }}</span>
              </h4>
              <p class="text-xs text-slate-600 mt-0.5">
                Confira a entrega do laboratório e mova as OS para Em montagem.
              </p>
            </div>
            <button
              @click="filtrarApenasLentesHoje"
              class="shrink-0 bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors"
            >
              Ver lentes de hoje
            </button>
          </div>

          <!-- Lentes com previsão vencida -->
          <div v-if="(Estatisticas?.lentesAtrasadas || estatisticas?.LentesAtrasadas || 0) > 0" class="bg-white border border-slate-200 border-l-4 border-l-red-600 rounded-md p-3 flex items-center justify-between gap-3">
            <div>
              <h4 class="text-sm font-medium text-slate-900">
                Lentes atrasadas: <span class="tabular-nums text-red-700">{{ Estatisticas?.lentesAtrasadas || estatisticas?.LentesAtrasadas }}</span>
              </h4>
              <p class="text-xs text-slate-600 mt-0.5">
                Entre em contato com o laboratório para verificar o envio.
              </p>
            </div>
            <button
              @click="filtrarApenasLentesAtrasadas"
              class="shrink-0 bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded transition-colors"
            >
              Ver atrasadas
            </button>
          </div>
        </div>

        <!-- Filtros de vendedora e busca -->
        <div class="bg-white p-3 rounded-md border border-slate-200 flex flex-col md:flex-row items-center justify-between gap-3">
          <div class="flex flex-wrap items-center gap-2 w-full md:w-auto">
            <!-- Vendedora -->
            <div class="min-w-[200px]">
              <select
                v-model="filtroVendedor"
                @change="aplicarFiltros"
                class="w-full rounded border-slate-300 text-sm text-slate-700 focus:border-marca-600 focus:ring-marca-600 py-2 px-3"
              >
                <option value="">Todas as vendedoras</option>
                <option v-for="v in (Vendedores || vendedores || [])" :key="v.id || v.Id" :value="v.id || v.Id">
                  {{ v.nome || v.Nome }}
                </option>
              </select>
            </div>

            <!-- Busca -->
            <div class="relative w-full md:w-72">
              <input
                v-model="filtroBusca"
                @keyup.enter="aplicarFiltros"
                type="text"
                placeholder="Nº da OS, cliente ou CPF"
                class="w-full rounded border-slate-300 text-sm focus:border-marca-600 focus:ring-marca-600 px-3 py-2"
              />
            </div>

            <button
              @click="aplicarFiltros"
              class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Filtrar
            </button>

            <button
              v-if="filtroVendedor || filtroBusca"
              @click="limparFiltros"
              class="text-sm text-slate-600 hover:text-slate-900 hover:underline"
            >
              Limpar
            </button>
          </div>

          <!-- Totais -->
          <div class="flex items-center gap-3 text-sm tabular-nums text-slate-600">
            <span>Em andamento: <span class="font-semibold text-slate-900">{{ totalAtivasComputado }}</span></span>
            <span class="text-slate-300">|</span>
            <span>Entregues: <span class="font-semibold text-slate-900">{{ listaEntregues.length }}</span></span>
          </div>
        </div>

      </div>

      <!-- Quadro com arrastar e soltar (6 colunas) -->
      <div class="flex gap-3 items-start overflow-x-auto pb-6">

        <!-- COLUNA 1: LANÇADA -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('LANCADA', $event)"
          @dragleave="aoSairColuna('LANCADA')"
          @drop="aoSoltarNaColuna('LANCADA')"
          :class="colunaArrastandoSobre === 'LANCADA' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-slate-400 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Lançadas</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaLancadas.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaLancadas.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Arraste ou emita uma OS para cá
            </div>

            <div
              v-for="os in listaLancadas"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'LANCADA', $event)"
              @dragend="finalizarArrasto"
              :class="cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100'"
              class="bg-white rounded p-3 border border-slate-200 shadow-sm hover:border-slate-300 transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-900">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>
                <span class="text-xs text-slate-500 tabular-nums">{{ formatarDataCurta(os.dataEntrada || os.DataEntrada) }}</span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-900 truncate" :title="os.clienteNome || os.ClienteNome">
                  {{ os.clienteNome || os.ClienteNome }}
                </p>
                <p class="text-xs text-slate-500 truncate">
                  Atendente: {{ os.vendedorNome || os.VendedorNome }}
                </p>
              </div>

              <div class="text-xs text-slate-600 space-y-0.5">
                <p v-if="os.armacaoDescricao || os.ArmacaoDescricao" class="truncate">
                   <span>{{ os.armacaoDescricao || os.ArmacaoDescricao }}</span>
                </p>
                <p v-if="os.lenteDescricao || os.LenteDescricao" class="truncate">
                   <span>{{ os.lenteDescricao || os.LenteDescricao }}</span>
                </p>
              </div>

              <div class="flex items-center justify-between text-xs pt-2 border-t border-slate-100">
                <span class="font-medium tabular-nums text-slate-900">
                  {{ formatarMoeda(os.valorTotal || os.ValorTotal) }}
                </span>
                <span class="rounded px-1.5 py-0.5 text-xs font-medium bg-amber-50 text-amber-800">
                  A confirmar
                </span>
              </div>

              <!-- Ações da coluna 1 -->
              <div class="pt-1 space-y-1.5">
                <button
                  @click="confirmarOS(os.id || os.Id)"
                  class="w-full bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-3 rounded transition-colors"
                >
                  Confirmar pedido
                </button>
                <div class="flex items-center justify-end gap-3 text-xs font-medium">
                  <button
                    @click="abrirModalWhatsApp(os, 'cadastro')"
                    class="text-slate-600 hover:text-slate-900 hover:underline"
                    title="Enviar mensagem de boas-vindas"
                  >
WhatsApp
                  </button>
                  <button
                    @click="abrirDetalhesOS(os)"
                    class="text-marca-700 hover:text-marca-800 hover:underline"
                    title="Ver detalhes"
                  >Detalhes</button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- COLUNA 2: CONFIRMADA -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('CONFIRMADA', $event)"
          @dragleave="aoSairColuna('CONFIRMADA')"
          @drop="aoSoltarNaColuna('CONFIRMADA')"
          :class="colunaArrastandoSobre === 'CONFIRMADA' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-sky-500 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Confirmadas</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaConfirmadas.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaConfirmadas.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Nenhuma OS nesta etapa
            </div>

            <div
              v-for="os in listaConfirmadas"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'CONFIRMADA', $event)"
              @dragend="finalizarArrasto"
              :class="cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100'"
              class="bg-white rounded p-3 border border-slate-200 shadow-sm hover:border-slate-300 transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-900">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>
                <span class="text-xs text-slate-500 tabular-nums">{{ formatarDataCurta(os.dataEntrada || os.DataEntrada) }}</span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-900 truncate">{{ os.clienteNome || os.ClienteNome }}</p>
                <p class="text-xs text-slate-500 truncate">Vendedora: {{ os.vendedorNome || os.VendedorNome }}</p>
              </div>

              <div class="text-xs text-slate-600 space-y-0.5">
                <p v-if="os.armacaoDescricao || os.ArmacaoDescricao" class="truncate">
                   <span>{{ os.armacaoDescricao || os.ArmacaoDescricao }}</span>
                </p>
                <p v-if="os.lenteDescricao || os.LenteDescricao" class="truncate">
                   <span>{{ os.lenteDescricao || os.LenteDescricao }}</span>
                </p>
              </div>

              <!-- Ações da coluna 2 -->
              <div class="pt-1 space-y-1.5">
                <button
                  @click="abrirModalPedirLente(os)"
                  class="w-full bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-3 rounded transition-colors"
                >
Pedir lente ao laboratório
                </button>
                <div class="flex items-center justify-end flex-wrap gap-x-3 gap-y-1 text-xs font-medium">
                  <button
                    @click="moverDiretoMontagem(os.id || os.Id)"
                    class="text-slate-600 hover:text-slate-900 hover:underline"
                    title="Mover direto para montagem, sem pedido de lente"
                  >
Direto para montagem
                  </button>
                  <button
                    @click="abrirModalWhatsApp(os, 'cadastro')"
                    class="text-slate-600 hover:text-slate-900 hover:underline"
                  >
WhatsApp
                  </button>
                  <button
                    @click="abrirDetalhesOS(os)"
                    class="text-marca-700 hover:text-marca-800 hover:underline"
                  >Detalhes</button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- COLUNA 3: AGUARDANDO LENTE -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('AGUARDANDO_LENTE', $event)"
          @dragleave="aoSairColuna('AGUARDANDO_LENTE')"
          @drop="aoSoltarNaColuna('AGUARDANDO_LENTE')"
          :class="colunaArrastandoSobre === 'AGUARDANDO_LENTE' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-amber-500 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Aguardando lente</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaAguardandoLente.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaAguardandoLente.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Nenhuma OS aguardando lente
            </div>

            <div
              v-for="os in listaAguardandoLente"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'AGUARDANDO_LENTE', $event)"
              @dragend="finalizarArrasto"
              :class="[
                cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100',
                obterStatusPrevisaoLente(os.dataPrevisaoLente || os.DataPrevisaoLente) === 'HOJE' ? 'border-amber-400' : (obterStatusPrevisaoLente(os.dataPrevisaoLente || os.DataPrevisaoLente) === 'ATRASADA' ? 'border-red-400' : 'border-slate-200 hover:border-slate-300')
              ]"
              class="bg-white rounded p-3 border shadow-sm transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-900">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>

                <!-- Previsão da lente -->
                <span
                  :class="obterClasseBadgePrevisao(os.dataPrevisaoLente || os.DataPrevisaoLente)"
                  class="text-xs font-medium px-1.5 py-0.5 rounded tabular-nums"
                >
                  {{ obterTextoBadgePrevisao(os.dataPrevisaoLente || os.DataPrevisaoLente) }}
                </span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-900 truncate">{{ os.clienteNome || os.ClienteNome }}</p>
                <p class="text-xs text-slate-500 truncate">Vendedora: {{ os.vendedorNome || os.VendedorNome }}</p>
              </div>

              <div class="text-xs text-slate-600 space-y-0.5">
                <p class="truncate">{{ os.lenteDescricao || os.LenteDescricao || 'Lente de laboratório' }}</p>
                <p class="tabular-nums">
                  Previsão: <span class="font-medium text-slate-900">{{ formatarPrevisao(os.dataPrevisaoLente || os.DataPrevisaoLente) }}</span>
                </p>
              </div>

              <!-- Ações da coluna 3 -->
              <div class="pt-1 space-y-1.5">
                <button
                  @click="marcarLenteChegou(os.id || os.Id)"
                  class="w-full bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-3 rounded transition-colors"
                >
                  Lente chegou
                </button>
                <div class="flex items-center justify-end flex-wrap gap-x-3 gap-y-1 text-xs font-medium">
                  <button
                    @click="abrirModalPedirLente(os)"
                    class="text-slate-600 hover:text-slate-900 hover:underline"
                    title="Alterar data prevista"
                  >
                    Alterar previsão
                  </button>
                  <button
                    @click="abrirModalWhatsApp(os, 'cadastro')"
                    class="text-slate-600 hover:text-slate-900 hover:underline"
                  >
WhatsApp
                  </button>
                  <button
                    @click="abrirDetalhesOS(os)"
                    class="text-marca-700 hover:text-marca-800 hover:underline"
                  >Detalhes</button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- COLUNA 4: EM MONTAGEM -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('EM_MONTAGEM', $event)"
          @dragleave="aoSairColuna('EM_MONTAGEM')"
          @drop="aoSoltarNaColuna('EM_MONTAGEM')"
          :class="colunaArrastandoSobre === 'EM_MONTAGEM' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-slate-600 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Em montagem</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaEmMontagem.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaEmMontagem.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Nenhuma OS em montagem
            </div>

            <div
              v-for="os in listaEmMontagem"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'EM_MONTAGEM', $event)"
              @dragend="finalizarArrasto"
              :class="cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100'"
              class="bg-white rounded p-3 border border-slate-200 shadow-sm hover:border-slate-300 transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-900">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>
                <span class="text-xs text-slate-500">
                  Na bancada
                </span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-900 truncate">{{ os.clienteNome || os.ClienteNome }}</p>
                <p class="text-xs text-slate-500 truncate">Vendedora: {{ os.vendedorNome || os.VendedorNome }}</p>
              </div>

              <!-- Resumo da receita para o montador -->
              <div v-if="os.receita || os.Receita" class="text-xs bg-slate-50 border border-slate-200 text-slate-800 p-2 rounded tabular-nums space-y-0.5">
                <div class="flex justify-between">
                  <span>OD: {{ os.receita?.odEsferico || os.Receita?.odEsferico || 0 }} {{ os.receita?.odCilindrico || os.Receita?.odCilindrico || '' }}</span>
                  <span v-if="os.receita?.odEixo || os.Receita?.odEixo">Eixo: {{ os.receita?.odEixo || os.Receita?.odEixo }}°</span>
                </div>
                <div class="flex justify-between">
                  <span>OE: {{ os.receita?.oeEsferico || os.Receita?.oeEsferico || 0 }} {{ os.receita?.oeCilindrico || os.Receita?.oeCilindrico || '' }}</span>
                  <span v-if="os.receita?.oeEixo || os.Receita?.oeEixo">Eixo: {{ os.receita?.oeEixo || os.Receita?.oeEixo }}°</span>
                </div>
                <div v-if="os.receita?.adicao || os.Receita?.adicao" class="font-medium text-slate-900">
                  Adição: +{{ os.receita?.adicao || os.Receita?.adicao }}
                </div>
              </div>

              <!-- Ações da coluna 4 -->
              <div class="pt-1 space-y-1.5">
                <button
                  @click="concluirMontagem(os.id || os.Id)"
                  class="w-full bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-3 rounded transition-colors"
                >
Pronta para retirada
                </button>
                <div class="flex items-center justify-end text-xs font-medium">
                  <button
                    @click="abrirDetalhesOS(os)"
                    class="text-marca-700 hover:text-marca-800 hover:underline"
                  >
Ver receita completa
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- COLUNA 5: PRONTA (AVISO PELO WHATSAPP) -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('PRONTA', $event)"
          @dragleave="aoSairColuna('PRONTA')"
          @drop="aoSoltarNaColuna('PRONTA')"
          :class="colunaArrastandoSobre === 'PRONTA' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-emerald-500 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Prontas</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaProntas.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaProntas.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Nenhuma OS aguardando retirada
            </div>

            <div
              v-for="os in listaProntas"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'PRONTA', $event)"
              @dragend="finalizarArrasto"
              :class="cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100'"
              class="bg-white rounded p-3 border border-slate-200 shadow-sm hover:border-slate-300 transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-900">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>

                <!-- Situação do aviso pelo WhatsApp -->
                <span
                  v-if="os.whatsAppNotificadoPronto || os.WhatsAppNotificadoPronto"
                  class="rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800"
                  title="Cliente já foi avisado pelo WhatsApp"
                >
                  Cliente avisado
                </span>
                <span
                  v-else
                  class="rounded px-1.5 py-0.5 text-xs font-medium bg-amber-50 text-amber-800"
                  title="Cliente ainda não foi avisado pelo WhatsApp"
                >
                  Não avisado
                </span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-900 truncate">{{ os.clienteNome || os.ClienteNome }}</p>
                <p class="text-xs text-slate-500 truncate tabular-nums">Telefone: {{ os.clienteTelefone || os.ClienteTelefone || 'Sem telefone' }}</p>
              </div>

              <!-- Situação financeira da retirada -->
              <div
                :class="(os.valorRestante || os.ValorRestante || 0) > 0 ? 'border-slate-100 text-slate-800' : 'border-slate-100 text-slate-800'"
                class="pt-2 border-t text-xs tabular-nums space-y-0.5"
              >
                <div class="flex justify-between items-center text-slate-600">
                  <span>Situação</span>
                  <span :class="(os.valorRestante || os.ValorRestante || 0) > 0 ? 'text-amber-800 font-medium' : 'text-emerald-700 font-medium'">
                    {{ (os.valorRestante || os.ValorRestante || 0) > 0 ? 'Saldo pendente' : 'Quitado' }}
                  </span>
                </div>
                <div class="flex justify-between items-center">
                  <span>Total: {{ formatarMoeda(os.valorTotal || os.ValorTotal) }}</span>
                  <span :class="(os.valorRestante || os.ValorRestante || 0) > 0 ? 'text-red-700 font-medium' : 'text-emerald-700'">
                    {{ (os.valorRestante || os.ValorRestante || 0) > 0 ? `A receber: ${formatarMoeda(os.valorRestante || os.ValorRestante)}` : 'R$ 0,00' }}
                  </span>
                </div>
              </div>

              <!-- Ações da coluna 5 -->
              <div class="pt-1 space-y-1.5">
                <div class="grid grid-cols-2 gap-1.5">
                  <!-- Aviso pelo WhatsApp -->
                  <button
                    @click="abrirModalWhatsApp(os, 'pronto')"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-2 rounded transition-colors"
                    title="Avisar o cliente pelo WhatsApp"
                  >
Avisar cliente
                  </button>

                  <!-- Entregar e quitar -->
                  <button
                    @click="abrirModalEntrega(os)"
                    class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-800 text-xs font-medium py-1.5 px-2 rounded transition-colors"
                    title="Registrar entrega ao cliente"
                  >
Entregar
                  </button>
                </div>

                <div class="flex items-center justify-end gap-3 text-xs font-medium">
                  <button
                    v-if="saldoOS(os) > 0"
                    @click="abrirCobrancaSaldo(os)"
                    class="text-marca-700 hover:underline"
                    title="Cobrar o saldo por Pix ou cartão"
                  >Cobrar saldo</button>
                  <button
                    @click="abrirDetalhesOS(os)"
                    class="text-marca-700 hover:text-marca-800 hover:underline"
                  >
                    Detalhes
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- COLUNA 6: ENTREGUE -->
        <div
          @dragover.prevent="aoArrastarSobreColuna('ENTREGUE', $event)"
          @dragleave="aoSairColuna('ENTREGUE')"
          @drop="aoSoltarNaColuna('ENTREGUE')"
          :class="colunaArrastandoSobre === 'ENTREGUE' ? 'bg-marca-50 border-marca-400 border-dashed' : 'bg-slate-50 border-slate-200'"
          class="rounded-md p-3 border border-t-2 border-t-slate-300 space-y-3 w-[272px] shrink-0 transition-colors"
        >
          <div class="flex items-center justify-between pb-2 border-b border-slate-200">
            <h3 class="text-sm font-semibold text-slate-900">Entregues</h3>
            <span class="rounded bg-slate-200 px-1.5 py-0.5 text-xs font-medium text-slate-700 tabular-nums">
              {{ listaEntregues.length }}
            </span>
          </div>

          <div class="space-y-2 min-h-[150px] max-h-[75vh] overflow-y-auto pr-1 custom-scrollbar">
            <div v-if="listaEntregues.length === 0" class="text-center py-8 text-slate-500 text-xs border border-dashed border-slate-300 rounded">
              Nenhuma OS entregue recentemente
            </div>

            <div
              v-for="os in listaEntregues"
              :key="os.id || os.Id"
              draggable="true"
              @dragstart="iniciarArrasto(os, 'ENTREGUE', $event)"
              @dragend="finalizarArrasto"
              :class="cardSendoArrastado?.id === (os.id || os.Id) ? 'opacity-40' : 'opacity-100'"
              class="bg-white rounded p-3 border border-slate-200 hover:border-slate-300 transition-colors cursor-grab active:cursor-grabbing space-y-2 select-none"
            >
              <div class="flex items-start justify-between gap-1">
                <span class="tabular-nums text-sm font-semibold text-slate-700">
                  #{{ os.numeroOS || os.NumeroOS }}
                </span>
                <span class="rounded px-1.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-800">
                  Entregue
                </span>
              </div>

              <div>
                <p class="text-sm font-medium text-slate-800 truncate">{{ os.clienteNome || os.ClienteNome }}</p>
                <p class="text-xs text-slate-500 truncate tabular-nums">
                  Retirada em: {{ formatarDataBR(os.dataEntregaReal || os.DataEntregaReal || os.dataQuitacao || os.DataQuitacao) }}
                </p>
              </div>

              <div class="flex items-center justify-between text-xs pt-2 border-t border-slate-100 tabular-nums">
                <span class="text-slate-500">Total</span>
                <span class="font-medium text-slate-900">{{ formatarMoeda(os.valorTotal || os.ValorTotal) }}</span>
              </div>

              <div class="flex items-center justify-end text-xs font-medium">
                <button
                  @click="abrirDetalhesOS(os)"
                  class="text-marca-700 hover:text-marca-800 hover:underline"
                >
                  Detalhes
                </button>
              </div>
            </div>
          </div>
        </div>

      </div>

      <!-- ========================================================================= -->
      <!-- MODAL: PEDIDO DE LENTE / DATA PREVISTA -->
      <!-- ========================================================================= -->
      <div v-if="modalPedirLenteAberto" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md max-w-md w-full p-5 space-y-4 shadow-lg border border-slate-200">
          <div class="flex items-start justify-between border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900">Pedido de lente ao laboratório</h3>
              <p class="text-xs text-slate-600 tabular-nums">OS #{{ osSelecionada?.numeroOS || osSelecionada?.NumeroOS }} · {{ osSelecionada?.clienteNome || osSelecionada?.ClienteNome }}</p>
            </div>
            <button @click="modalPedirLenteAberto = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div class="space-y-4 text-sm">
            <div>
              <span class="block text-xs font-medium text-slate-600 mb-1">Lente</span>
              <p class="text-slate-900">{{ osSelecionada?.lenteDescricao || osSelecionada?.LenteDescricao || 'Lentes de grau' }}</p>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">
                Previsão de chegada na ótica *
              </label>
              <input
                v-model="dataPrevisaoInput"
                type="date"
                class="w-full rounded border-slate-300 text-sm focus:border-marca-600 focus:ring-marca-600 tabular-nums"
                required
              />
            </div>

            <!-- Atalhos de data -->
            <div>
              <p class="text-xs font-medium text-slate-600 mb-1">Atalhos</p>
              <div class="flex flex-wrap gap-1.5">
                <button
                  type="button"
                  @click="definirAtalhoData(2)"
                  class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-xs font-medium px-2.5 py-1 rounded tabular-nums transition-colors"
                >
                  +2 dias
                </button>
                <button
                  type="button"
                  @click="definirAtalhoData(3)"
                  class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-xs font-medium px-2.5 py-1 rounded tabular-nums transition-colors"
                >
                  +3 dias
                </button>
                <button
                  type="button"
                  @click="definirAtalhoData(5)"
                  class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-xs font-medium px-2.5 py-1 rounded tabular-nums transition-colors"
                >
                  +5 dias
                </button>
                <button
                  type="button"
                  @click="definirAtalhoData(7)"
                  class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-xs font-medium px-2.5 py-1 rounded tabular-nums transition-colors"
                >
                  +7 dias
                </button>
              </div>
            </div>
          </div>

          <div class="flex items-center justify-end gap-2 pt-3 border-t border-slate-200">
            <button
              @click="modalPedirLenteAberto = false"
              class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Cancelar
            </button>
            <button
              @click="salvarPedidoLente"
              :disabled="salvandoFluxo || !dataPrevisaoInput"
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="salvandoFluxo">Salvando...</span>
              <span v-else>Confirmar pedido</span>
            </button>
          </div>
        </div>
      </div>

      <!-- ========================================================================= -->
      <!-- MODAL: MENSAGEM DE WHATSAPP -->
      <!-- ========================================================================= -->
      <div v-if="modalWhatsAppAberto" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md max-w-lg w-full p-5 space-y-4 shadow-lg border border-slate-200">
          <div class="flex items-start justify-between border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900">
                {{ tipoWhatsAppAtual === 'pronto' ? 'Avisar cliente: óculos pronto' : 'Mensagem de boas-vindas' }}
              </h3>
              <p class="text-xs text-slate-600 tabular-nums">OS #{{ infoWhatsApp?.numeroOS }} · {{ infoWhatsApp?.clienteNome }}</p>
            </div>
            <button @click="modalWhatsAppAberto = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div v-if="carregandoWhatsApp" class="py-12 text-center text-slate-500 text-sm">
            Gerando mensagem...
          </div>

          <div v-else class="space-y-3">
            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">
                WhatsApp do cliente
              </label>
              <div class="flex items-center gap-2">
                <input
                  v-model="infoWhatsApp.telefone"
                  type="text"
                  class="w-full rounded border-slate-300 text-sm tabular-nums focus:border-marca-600 focus:ring-marca-600"
                  placeholder="DDI + DDD + número (ex.: 5511999999999)"
                />
              </div>
            </div>

            <div>
              <label class="block text-xs font-medium text-slate-600 mb-1">
                Mensagem
              </label>
              <textarea
                v-model="infoWhatsApp.mensagem"
                rows="7"
                class="w-full rounded border-slate-300 text-sm leading-relaxed focus:border-marca-600 focus:ring-marca-600 p-3"
              ></textarea>
            </div>
          </div>

          <div class="flex flex-col sm:flex-row items-center justify-between gap-2 pt-3 border-t border-slate-200">
            <button
              @click="copiarTextoWhatsApp"
              class="w-full sm:w-auto bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Copiar texto
            </button>

            <div class="flex items-center gap-2 w-full sm:w-auto justify-end">
              <button
                @click="modalWhatsAppAberto = false"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
              >
                Fechar
              </button>
              <a
                :href="gerarLinkWhatsAppAtual()"
                target="_blank"
                @click="registrarEnvioWhatsApp"
                class="w-full sm:w-auto bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors text-center"
              >
Abrir no WhatsApp
              </a>
            </div>
          </div>
        </div>
      </div>

      <!-- ========================================================================= -->
      <!-- MODAL: QUITAÇÃO NA RETIRADA E ENTREGA -->
      <!-- ========================================================================= -->
      <div v-if="modalEntregaAberto" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md max-w-md w-full p-5 space-y-4 shadow-lg border border-slate-200">
          <div class="flex items-start justify-between border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900">Entregar óculos ao cliente</h3>
              <p class="text-xs text-slate-600 tabular-nums">OS #{{ osSelecionada?.numeroOS || osSelecionada?.NumeroOS }} · {{ osSelecionada?.clienteNome || osSelecionada?.ClienteNome }}</p>
            </div>
            <button @click="modalEntregaAberto = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div class="space-y-4">

            <!-- Valores -->
            <div class="space-y-1.5 text-sm">
              <div class="flex justify-between">
                <span class="text-slate-600">Valor total da OS</span>
                <span class="font-medium text-slate-900 tabular-nums">{{ formatarMoeda(osSelecionada?.valorTotal || osSelecionada?.ValorTotal) }}</span>
              </div>
              <div class="flex justify-between">
                <span class="text-slate-600">Já pago</span>
                <span class="font-medium text-slate-900 tabular-nums">{{ formatarMoeda((osSelecionada?.valorTotal || osSelecionada?.ValorTotal || 0) - (osSelecionada?.valorRestante || osSelecionada?.ValorRestante || 0)) }}</span>
              </div>
              <div class="flex justify-between pt-2 border-t border-slate-200">
                <span class="font-medium text-slate-900">Saldo a receber agora</span>
                <span :class="(osSelecionada?.valorRestante || osSelecionada?.ValorRestante || 0) > 0 ? 'text-red-700 font-semibold tabular-nums' : 'text-emerald-700 font-semibold tabular-nums'">
                  {{ formatarMoeda(osSelecionada?.valorRestante || osSelecionada?.ValorRestante || 0) }}
                </span>
              </div>
            </div>

            <!-- Se houver saldo a pagar -->
            <div v-if="(osSelecionada?.valorRestante || osSelecionada?.ValorRestante || 0) > 0" class="space-y-3">
              <div>
                <label class="block text-xs font-medium text-slate-600 mb-1">
                  Forma de pagamento *
                </label>
                <select
                  v-model="formaPagamentoRetirada"
                  class="w-full rounded border-slate-300 text-sm text-slate-700 focus:border-marca-600 focus:ring-marca-600 py-2 px-3"
                >
                  <option value="DINHEIRO">Dinheiro</option>
                  <option value="PIX">PIX</option>
                  <option value="CARTAO_DEBITO">Cartão de débito</option>
                  <option value="CARTAO_CREDITO">Cartão de crédito</option>
                </select>
              </div>

              <div v-if="formaPagamentoRetirada === 'CARTAO_CREDITO'">
                <label class="block text-xs font-medium text-slate-600 mb-1">
                  Parcelas no crédito
                </label>
                <select
                  v-model="parcelasRetirada"
                  class="w-full rounded border-slate-300 text-sm focus:border-marca-600 focus:ring-marca-600"
                >
                  <option :value="1">1x à vista</option>
                  <option :value="2">2x</option>
                  <option :value="3">3x</option>
                  <option :value="4">4x</option>
                  <option :value="5">5x</option>
                  <option :value="6">6x</option>
                </select>
              </div>

              <button
                type="button"
                @click="abrirCobrancaSaldo(osSelecionada)"
                class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded"
              >Cobrar saldo por Pix ou cartão</button>
            </div>

            <div v-else class="p-3 bg-emerald-50 rounded text-sm text-emerald-800">
              Esta OS já está quitada.
            </div>
          </div>

          <div class="flex items-center justify-end gap-2 pt-3 border-t border-slate-200">
            <button
              @click="modalEntregaAberto = false"
              class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Cancelar
            </button>
            <button
              @click="confirmarEntrega"
              :disabled="salvandoFluxo"
              class="bg-marca-700 hover:bg-marca-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              <span v-if="salvandoFluxo">Processando...</span>
              <span v-else>Confirmar entrega</span>
            </button>
          </div>
        </div>
      </div>

      <!-- ========================================================================= -->
      <!-- MODAL: DETALHES DA OS -->
      <!-- ========================================================================= -->
      <div v-if="modalDetalhesAberto" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
        <div class="bg-white rounded-md max-w-2xl w-full p-5 space-y-4 shadow-lg border border-slate-200 max-h-[90vh] overflow-y-auto">
          <div class="flex items-start justify-between border-b border-slate-200 pb-3">
            <div>
              <h3 class="text-base font-semibold text-slate-900 tabular-nums">OS #{{ osDetalhe?.numeroOS || osDetalhe?.NumeroOS }}</h3>
              <p class="text-xs text-slate-600">Cadastrada em {{ formatarDataBR(osDetalhe?.dataEntrada || osDetalhe?.DataEntrada) }} · Loja {{ osDetalhe?.lojaVenda || osDetalhe?.LojaVenda || 'Matriz' }}</p>
            </div>
            <button @click="modalDetalhesAberto = false" class="text-slate-500 hover:text-slate-900 text-xl leading-none px-1" title="Fechar">×</button>
          </div>

          <div class="space-y-4 text-sm">

            <!-- Cliente -->
            <div>
              <h4 class="font-semibold text-slate-900 mb-1.5">Cliente</h4>
              <div class="grid grid-cols-2 gap-x-4 gap-y-1">
                <p><span class="text-slate-600">Nome:</span> {{ osDetalhe?.clienteNome || osDetalhe?.ClienteNome }}</p>
                <p><span class="text-slate-600">Telefone:</span> <span class="tabular-nums">{{ osDetalhe?.clienteTelefone || osDetalhe?.ClienteTelefone || 'Não informado' }}</span></p>
                <p><span class="text-slate-600">CPF:</span> <span class="tabular-nums">{{ osDetalhe?.clienteCpf || osDetalhe?.ClienteCpf || 'Não informado' }}</span></p>
                <p><span class="text-slate-600">Vendedora:</span> {{ osDetalhe?.vendedorNome || osDetalhe?.VendedorNome }}</p>
              </div>
            </div>

            <!-- Itens -->
            <div class="pt-4 border-t border-slate-200 space-y-1">
              <h4 class="font-semibold text-slate-900 mb-1.5">Itens</h4>
              <p><span class="text-slate-600">Armação:</span> {{ osDetalhe?.armacaoDescricao || osDetalhe?.ArmacaoDescricao || 'Armação do cliente' }}</p>
              <p><span class="text-slate-600">Lente:</span> {{ osDetalhe?.lenteDescricao || osDetalhe?.LenteDescricao || 'Lentes de grau' }}</p>
              <p v-if="osDetalhe?.observacoes || osDetalhe?.Observacoes"><span class="text-slate-600">Observações:</span> {{ osDetalhe?.observacoes || osDetalhe?.Observacoes }}</p>
            </div>

            <!-- Receita -->
            <div v-if="osDetalhe?.receita || osDetalhe?.Receita" class="pt-4 border-t border-slate-200 tabular-nums space-y-2">
              <h4 class="font-semibold text-slate-900">Receita</h4>
              <div class="grid grid-cols-2 gap-4">
                <div class="space-y-0.5">
                  <p class="font-medium text-slate-700 border-b border-slate-100 pb-1 mb-1">Olho direito (OD)</p>
                  <p><span class="text-slate-600">Esférico:</span> {{ osDetalhe.receita?.odEsferico || osDetalhe.Receita?.odEsferico || '0.00' }}</p>
                  <p><span class="text-slate-600">Cilíndrico:</span> {{ osDetalhe.receita?.odCilindrico || osDetalhe.Receita?.odCilindrico || '0.00' }}</p>
                  <p><span class="text-slate-600">Eixo:</span> {{ osDetalhe.receita?.odEixo || osDetalhe.Receita?.odEixo || '0' }}°</p>
                </div>
                <div class="space-y-0.5">
                  <p class="font-medium text-slate-700 border-b border-slate-100 pb-1 mb-1">Olho esquerdo (OE)</p>
                  <p><span class="text-slate-600">Esférico:</span> {{ osDetalhe.receita?.oeEsferico || osDetalhe.Receita?.oeEsferico || '0.00' }}</p>
                  <p><span class="text-slate-600">Cilíndrico:</span> {{ osDetalhe.receita?.oeCilindrico || osDetalhe.Receita?.oeCilindrico || '0.00' }}</p>
                  <p><span class="text-slate-600">Eixo:</span> {{ osDetalhe.receita?.oeEixo || osDetalhe.Receita?.oeEixo || '0' }}°</p>
                </div>
              </div>
              <p v-if="osDetalhe.receita?.adicao || osDetalhe.Receita?.adicao" class="text-slate-900">
                <span class="text-slate-600">Adição:</span> +{{ osDetalhe.receita?.adicao || osDetalhe.Receita?.adicao }}
              </p>
            </div>

            <!-- Valores -->
            <div class="pt-4 border-t border-slate-200 flex items-center justify-between tabular-nums">
              <div>
                <span class="text-xs text-slate-600">Total</span>
                <p class="text-base font-semibold text-slate-900">{{ formatarMoeda(osDetalhe?.valorTotal || osDetalhe?.ValorTotal) }}</p>
              </div>
              <div class="text-right">
                <span class="text-xs text-slate-600">Saldo restante</span>
                <p :class="(osDetalhe?.valorRestante || osDetalhe?.ValorRestante || 0) > 0 ? 'text-red-700 font-semibold' : 'text-emerald-700 font-semibold'" class="text-base">
                  {{ formatarMoeda(osDetalhe?.valorRestante || osDetalhe?.ValorRestante || 0) }}
                </p>
              </div>
            </div>

          </div>

          <div class="flex justify-end pt-3 border-t border-slate-200">
            <button
              @click="modalDetalhesAberto = false"
              class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded transition-colors"
            >
              Fechar
            </button>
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
import { ref, computed, watch } from 'vue'
import { router, Link } from '@inertiajs/vue3'
import axios from 'axios'
import AuthenticatedLayout from '../../Shared/AuthenticatedLayout.vue'
import ModalCobranca from '../../Shared/ModalCobranca.vue'

const props = defineProps({
  lancadas: Array,
  Lancadas: Array,
  confirmadas: Array,
  Confirmadas: Array,
  aguardandoLente: Array,
  AguardandoLente: Array,
  emMontagem: Array,
  EmMontagem: Array,
  prontas: Array,
  Prontas: Array,
  entregues: Array,
  Entregues: Array,
  estatisticas: Object,
  Estatisticas: Object,
  vendedores: Array,
  Vendedores: Array,
  vendedorFiltro: String,
  VendedorFiltro: String,
  buscaFiltro: String,
  BuscaFiltro: String,
  lojaWhatsapp: String,
  LojaWhatsapp: String,
  oticasDisponiveis: Array,
  OticasDisponiveis: Array,
  oticaIdAtual: String,
  OticaIdAtual: String,
  nomeOticaAtual: String,
  NomeOticaAtual: String,
  ehAdminOuSistema: Boolean,
  EhAdminOuSistema: Boolean
})

// Listas reativas locais para suporte imediato e suave a Drag and Drop
const listaLancadas = ref([...(props.Lancadas || props.lancadas || [])])
const listaConfirmadas = ref([...(props.Confirmadas || props.confirmadas || [])])
const listaAguardandoLente = ref([...(props.AguardandoLente || props.aguardandoLente || [])])
const listaEmMontagem = ref([...(props.EmMontagem || props.emMontagem || [])])
const listaProntas = ref([...(props.Prontas || props.prontas || [])])
const listaEntregues = ref([...(props.Entregues || props.entregues || [])])

watch(() => props.Lancadas ?? props.lancadas, (val) => { listaLancadas.value = [...(val || [])] })
watch(() => props.Confirmadas ?? props.confirmadas, (val) => { listaConfirmadas.value = [...(val || [])] })
watch(() => props.AguardandoLente ?? props.aguardandoLente, (val) => { listaAguardandoLente.value = [...(val || [])] })
watch(() => props.EmMontagem ?? props.emMontagem, (val) => { listaEmMontagem.value = [...(val || [])] })
watch(() => props.Prontas ?? props.prontas, (val) => { listaProntas.value = [...(val || [])] })
watch(() => props.Entregues ?? props.entregues, (val) => { listaEntregues.value = [...(val || [])] })

const filtroVendedor = ref(props.VendedorFiltro || props.vendedorFiltro || '')
const filtroBusca = ref(props.BuscaFiltro || props.buscaFiltro || '')
const salvandoFluxo = ref(false)

const totalAtivasComputado = computed(() => {
  return listaLancadas.value.length +
         listaConfirmadas.value.length +
         listaAguardandoLente.value.length +
         listaEmMontagem.value.length +
         listaProntas.value.length
})

// =========================================================================
// DRAG AND DROP LOGIC
// =========================================================================
const cardSendoArrastado = ref(null)
const colunaOrigemArrasto = ref(null)
const colunaArrastandoSobre = ref(null)

const iniciarArrasto = (os, colunaOrigem, evento) => {
  cardSendoArrastado.value = os
  colunaOrigemArrasto.value = colunaOrigem
  if (evento?.dataTransfer) {
    evento.dataTransfer.effectAllowed = 'move'
    evento.dataTransfer.setData('text/plain', JSON.stringify({ id: os.id || os.Id, origem: colunaOrigem }))
  }
}

const finalizarArrasto = () => {
  cardSendoArrastado.value = null
  colunaOrigemArrasto.value = null
  colunaArrastandoSobre.value = null
}

const aoArrastarSobreColuna = (chaveColuna, evento) => {
  if (colunaArrastandoSobre.value !== chaveColuna) {
    colunaArrastandoSobre.value = chaveColuna
  }
}

const aoSairColuna = (chaveColuna) => {
  if (colunaArrastandoSobre.value === chaveColuna) {
    colunaArrastandoSobre.value = null
  }
}

const aoSoltarNaColuna = async (colunaDestino) => {
  const os = cardSendoArrastado.value
  const origem = colunaOrigemArrasto.value
  colunaArrastandoSobre.value = null

  if (!os || origem === colunaDestino) {
    finalizarArrasto()
    return
  }

  // 1. Se for para AGUARDANDO_LENTE -> abre modal de data da lente
  if (colunaDestino === 'AGUARDANDO_LENTE') {
    abrirModalPedirLente(os)
    finalizarArrasto()
    return
  }

  // 2. Se for para ENTREGUE -> abre modal de quitação/entrega
  if (colunaDestino === 'ENTREGUE') {
    abrirModalEntrega(os)
    finalizarArrasto()
    return
  }

  // 3. Para outras colunas (LANCADA, CONFIRMADA, EM_MONTAGEM, PRONTA)
  // Efetua a transição de status
  const id = os.id || os.Id
  try {
    removerDeColunaLocal(origem, id)
    adicionarEmColunaLocal(colunaDestino, { ...os, status: colunaDestino })

    await axios.post(`/ordens/alterar-status/${id}?novoStatus=${colunaDestino}`)
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao mover a ordem de serviço.')
    router.reload({ preserveScroll: true })
  } finally {
    finalizarArrasto()
  }
}

const removerDeColunaLocal = (coluna, id) => {
  const filtrar = (lista) => lista.filter(item => (item.id || item.Id) !== id)
  if (coluna === 'LANCADA') listaLancadas.value = filtrar(listaLancadas.value)
  else if (coluna === 'CONFIRMADA') listaConfirmadas.value = filtrar(listaConfirmadas.value)
  else if (coluna === 'AGUARDANDO_LENTE') listaAguardandoLente.value = filtrar(listaAguardandoLente.value)
  else if (coluna === 'EM_MONTAGEM') listaEmMontagem.value = filtrar(listaEmMontagem.value)
  else if (coluna === 'PRONTA') listaProntas.value = filtrar(listaProntas.value)
  else if (coluna === 'ENTREGUE') listaEntregues.value = filtrar(listaEntregues.value)
}

const adicionarEmColunaLocal = (coluna, os) => {
  if (coluna === 'LANCADA') listaLancadas.value.unshift(os)
  else if (coluna === 'CONFIRMADA') listaConfirmadas.value.unshift(os)
  else if (coluna === 'AGUARDANDO_LENTE') listaAguardandoLente.value.unshift(os)
  else if (coluna === 'EM_MONTAGEM') listaEmMontagem.value.unshift(os)
  else if (coluna === 'PRONTA') listaProntas.value.unshift(os)
  else if (coluna === 'ENTREGUE') listaEntregues.value.unshift(os)
}

// Modais State
const modalPedirLenteAberto = ref(false)
const modalWhatsAppAberto = ref(false)
const modalEntregaAberto = ref(false)
const modalDetalhesAberto = ref(false)

const osSelecionada = ref(null)
const osDetalhe = ref(null)
const dataPrevisaoInput = ref('')
const formaPagamentoRetirada = ref('DINHEIRO')
const parcelasRetirada = ref(1)

const infoWhatsApp = ref({
  telefone: '',
  mensagem: '',
  numeroOS: '',
  clienteNome: '',
  urlWhatsApp: ''
})
const tipoWhatsAppAtual = ref('cadastro')
const carregandoWhatsApp = ref(false)

const formatarMoeda = (val) => {
  const num = Number(val) || 0
  return num.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

const formatarDataCurta = (dataStr) => {
  if (!dataStr) return ''
  const d = new Date(dataStr)
  return isNaN(d.getTime()) ? '' : d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })
}

const formatarDataBR = (dataStr) => {
  if (!dataStr) return '--'
  const d = new Date(dataStr)
  return isNaN(d.getTime()) ? '--' : d.toLocaleDateString('pt-BR')
}

// Previsão da lente é uma data sem hora (gravada como 00:00 UTC). Lida com new Date() no fuso de Brasília
// ela virava o dia anterior; aqui usa só a parte AAAA-MM-DD, como data local.
const dataSemHora = (valor) => {
  if (!valor) return null
  const m = String(valor).match(/^(\d{4})-(\d{2})-(\d{2})/)
  if (!m) return null
  return new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]))
}

const formatarPrevisao = (valor, curta = false) => {
  const d = dataSemHora(valor)
  if (!d) return curta ? '' : '--'
  return curta ? d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' }) : d.toLocaleDateString('pt-BR')
}

// AAAA-MM-DD no fuso local (toISOString usa UTC e, depois das 21h, já mostrava o dia seguinte)
const isoLocal = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`

const obterStatusPrevisaoLente = (dataPrevisaoStr) => {
  if (!dataPrevisaoStr) return 'SEM_DATA'
  const dataPrevisao = dataSemHora(dataPrevisaoStr)
  if (!dataPrevisao) return 'SEM_DATA'
  const hoje = new Date()
  
  dataPrevisao.setHours(0, 0, 0, 0)
  hoje.setHours(0, 0, 0, 0)

  const diffDias = Math.floor((dataPrevisao - hoje) / (1000 * 60 * 60 * 24))
  if (diffDias < 0) return 'ATRASADA'
  if (diffDias === 0) return 'HOJE'
  return 'NO_PRAZO'
}

const obterClasseBadgePrevisao = (dataPrevisaoStr) => {
  const status = obterStatusPrevisaoLente(dataPrevisaoStr)
  if (status === 'HOJE') return 'bg-amber-50 text-amber-800'
  if (status === 'ATRASADA') return 'bg-red-50 text-red-800'
  return 'bg-slate-100 text-slate-700'
}

const obterTextoBadgePrevisao = (dataPrevisaoStr) => {
  const status = obterStatusPrevisaoLente(dataPrevisaoStr)
  if (status === 'HOJE') return 'Chega hoje'
  if (status === 'ATRASADA') return 'Atrasada'
  return formatarPrevisao(dataPrevisaoStr, true)
}

const trocarOticaKanban = (oticaId) => {
  router.get('/ordens/kanban', {
    oticaId: oticaId,
    vendedorId: filtroVendedor.value || undefined,
    busca: filtroBusca.value || undefined
  }, {
    preserveState: false,
    preserveScroll: true
  })
}

const aplicarFiltros = () => {
  router.get('/ordens/kanban', {
    oticaId: props.OticaIdAtual || props.oticaIdAtual || undefined,
    vendedorId: filtroVendedor.value || undefined,
    busca: filtroBusca.value || undefined
  }, {
    preserveState: true,
    preserveScroll: true
  })
}

const limparFiltros = () => {
  filtroVendedor.value = ''
  filtroBusca.value = ''
  router.get('/ordens/kanban', {
    oticaId: props.OticaIdAtual || props.oticaIdAtual || undefined
  })
}

const filtrarApenasLentesHoje = () => {
  filtroBusca.value = ''
  alert('As OS com lente prevista para hoje estão destacadas na coluna "Aguardando lente".')
}

const filtrarApenasLentesAtrasadas = () => {
  filtroBusca.value = ''
  alert('As OS com lente atrasada estão destacadas na coluna "Aguardando lente".')
}

// 1. AÇÃO: Confirmar OS
const confirmarOS = async (id) => {
  if (!confirm('Deseja confirmar esta Ordem de Serviço e avançar no fluxo?')) return
  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/confirmar/${id}`)
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao confirmar a OS.')
  } finally {
    salvandoFluxo.value = false
  }
}

// 2. AÇÃO: Abrir Modal Pedir Lente
const abrirModalPedirLente = (os) => {
  osSelecionada.value = os
  const hojeMaisTres = new Date()
  hojeMaisTres.setDate(hojeMaisTres.getDate() + 3)
  dataPrevisaoInput.value = isoLocal(hojeMaisTres)
  modalPedirLenteAberto.value = true
}

const definirAtalhoData = (dias) => {
  const dt = new Date()
  dt.setDate(dt.getDate() + dias)
  dataPrevisaoInput.value = isoLocal(dt)
}

const salvarPedidoLente = async () => {
  if (!osSelecionada.value || !dataPrevisaoInput.value) return
  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/pedir-lente/${osSelecionada.value.id || osSelecionada.value.Id}`, {
      dataPrevisaoLente: dataPrevisaoInput.value
    })
    modalPedirLenteAberto.value = false
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao registrar pedido de lente.')
  } finally {
    salvandoFluxo.value = false
  }
}

// Mover Direto Montagem (quando não precisa pedir ao laboratório)
const moverDiretoMontagem = async (id) => {
  if (!confirm('Mover esta OS direto para montagem?')) return
  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/alterar-status/${id}?novoStatus=EM_MONTAGEM`)
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert('Erro ao mover para montagem.')
  } finally {
    salvandoFluxo.value = false
  }
}

// 3. AÇÃO: Marcar que a lente chegou
const marcarLenteChegou = async (id) => {
  if (!confirm('Confirmar recebimento da lente? A OS será movida para Montagem.')) return
  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/lente-chegou/${id}`)
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao registrar chegada da lente.')
  } finally {
    salvandoFluxo.value = false
  }
}

// 4. AÇÃO: Concluir Montagem
const concluirMontagem = async (id) => {
  if (!confirm('Concluir a montagem? A OS será marcada como pronta para retirada.')) return
  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/concluir-montagem/${id}`)
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao concluir montagem.')
  } finally {
    salvandoFluxo.value = false
  }
}

// 5. AÇÃO: WhatsApp Modal
const abrirModalWhatsApp = async (os, tipo) => {
  tipoWhatsAppAtual.value = tipo
  osSelecionada.value = os
  modalWhatsAppAberto.value = true
  carregandoWhatsApp.value = true

  try {
    const { data } = await axios.get(`/api/ordens/${os.id || os.Id}/whatsapp-info?tipo=${tipo}`)
    infoWhatsApp.value = {
      telefone: data.telefone || '',
      mensagem: data.mensagem || '',
      numeroOS: data.numeroOS || os.numeroOS,
      clienteNome: data.clienteNome || os.clienteNome,
      urlWhatsApp: data.urlWhatsApp || ''
    }
  } catch (err) {
    alert('Erro ao carregar mensagem de WhatsApp.')
    modalWhatsAppAberto.value = false
  } finally {
    carregandoWhatsApp.value = false
  }
}

const gerarLinkWhatsAppAtual = () => {
  const tel = (infoWhatsApp.value.telefone || '').replace(/\D/g, '')
  const msg = encodeURIComponent(infoWhatsApp.value.mensagem || '')
  return tel ? `https://api.whatsapp.com/send?phone=${tel}&text=${msg}` : '#'
}

const copiarTextoWhatsApp = () => {
  navigator.clipboard.writeText(infoWhatsApp.value.mensagem || '')
  alert('Mensagem copiada.')
}

const registrarEnvioWhatsApp = async () => {
  try {
    if (osSelecionada.value) {
      await axios.post(`/api/ordens/${osSelecionada.value.id || osSelecionada.value.Id}/marcar-whatsapp-enviado`, {
        tipo: tipoWhatsAppAtual.value
      })
    }
  } catch (e) {}
}

// 6. AÇÃO: Modal Entrega e Quitação
const abrirModalEntrega = (os) => {
  osSelecionada.value = os
  formaPagamentoRetirada.value = 'DINHEIRO'
  parcelasRetirada.value = 1
  modalEntregaAberto.value = true
}

const confirmarEntrega = async () => {
  if (!osSelecionada.value) return
  const id = osSelecionada.value.id || osSelecionada.value.Id
  const saldo = Number(osSelecionada.value.valorRestante || osSelecionada.value.ValorRestante || 0)

  try {
    salvandoFluxo.value = true
    await axios.post(`/ordens/quitar-e-entregar/${id}`, {
      opcaoQuitacao: saldo > 0 ? 'PAGO_RETIRADA' : 'JA_PAGO',
      formaPagamentoRetirada: formaPagamentoRetirada.value,
      parcelasRetirada: formaPagamentoRetirada.value === 'CARTAO_CREDITO' ? parcelasRetirada.value : 1
    })
    modalEntregaAberto.value = false
    router.reload({ preserveScroll: true })
  } catch (err) {
    alert(err.response?.data?.mensagem || 'Erro ao finalizar entrega da OS.')
  } finally {
    salvandoFluxo.value = false
  }
}

// 6b. AÇÃO: Cobrança eletrônica do saldo (Mercado Pago / Pix). Ver docs/pagamentos.md
const saldoOS = (os) => Number(os?.valorRestante || os?.ValorRestante || 0)
const cobrancaAberta = ref(false)
const cobrancaAlvo = ref({ alvo: 'SALDO_OS', ordemServicoId: null, parcelaId: null, valor: 0, descricao: '' })
let cobrancaFoiAprovada = false

const abrirCobrancaSaldo = (os) => {
  if (!os) return
  cobrancaAlvo.value = {
    alvo: 'SALDO_OS',
    ordemServicoId: String(os.id || os.Id),
    parcelaId: null,
    valor: saldoOS(os),
    descricao: `Saldo da OS ${os.numeroOS || os.NumeroOS}`,
  }
  cobrancaFoiAprovada = false
  cobrancaAberta.value = true
}

const recarregarAposCobranca = () => {
  router.reload({
    preserveScroll: true,
    onSuccess: () => {
      // Se o modal de entrega estiver aberto, troca a OS pela versão recarregada (saldo atualizado)
      if (modalEntregaAberto.value && osSelecionada.value) {
        const id = String(osSelecionada.value.id || osSelecionada.value.Id)
        const todas = [...listaProntas.value, ...listaEmMontagem.value, ...listaAguardandoLente.value, ...listaConfirmadas.value, ...listaLancadas.value]
        const nova = todas.find(o => String(o.id || o.Id) === id)
        if (nova) osSelecionada.value = nova
      }
    },
  })
}

const aoAprovarCobranca = () => {
  cobrancaFoiAprovada = true
  recarregarAposCobranca()
}

const aoFecharCobranca = (cobranca) => {
  cobrancaAberta.value = false
  if (cobranca?.status === 'APROVADA' && !cobrancaFoiAprovada) recarregarAposCobranca()
}

// 7. AÇÃO: Ver Detalhes Completos da OS
const abrirDetalhesOS = (os) => {
  osDetalhe.value = os
  modalDetalhesAberto.value = true
}
</script>
