<template>
  <div class="min-h-screen bg-slate-100 text-slate-900 flex">

    <!-- Fundo escurecido do menu no celular -->
    <div
      v-if="sidebarMobileAberta"
      @click="sidebarMobileAberta = false"
      class="fixed inset-0 bg-slate-900/60 z-40 md:hidden"
    ></div>

    <!-- MENU LATERAL: somente texto, agrupado por área (guia: docs/design-system.md) -->
    <aside
      :class="[
        'fixed inset-y-0 left-0 z-50 w-60 bg-slate-800 text-slate-300 flex flex-col transition-transform duration-200 no-print',
        sidebarMobileAberta ? 'translate-x-0' : '-translate-x-full md:translate-x-0'
      ]"
    >
      <div class="flex items-center justify-between px-4 h-14 border-b border-slate-700 shrink-0">
        <Link href="/dashboard">
          <MarcaRetsys tamanho="sm" escuro />
        </Link>
        <button
          @click="sidebarMobileAberta = false"
          class="md:hidden text-slate-400 hover:text-white px-2 py-1 text-lg leading-none"
          title="Fechar menu"
        >×</button>
      </div>

      <nav class="flex-1 overflow-y-auto py-3 text-sm">
        <div v-for="grupo in menuVisivel" :key="grupo.titulo" class="mb-3">
          <p v-if="grupo.titulo" class="px-4 pb-1 text-xs font-medium text-slate-500">{{ grupo.titulo }}</p>
          <Link
            v-for="item in grupo.itens"
            :key="item.href"
            :href="item.href"
            :class="itemClasses(item.href, item.exato)"
            @click="sidebarMobileAberta = false"
          >{{ item.rotulo }}</Link>
        </div>
      </nav>

      <div class="px-4 py-3 border-t border-slate-700 text-xs shrink-0">
        <p class="text-slate-500">Loja</p>
        <p class="text-slate-200 font-medium truncate">{{ nomeOtica }}</p>
      </div>
    </aside>

    <!-- ÁREA PRINCIPAL -->
    <div class="flex-1 flex flex-col md:pl-60 min-w-0">

      <header class="bg-white border-b border-slate-200 h-14 px-4 md:px-6 flex items-center justify-between sticky top-0 z-30 no-print">
        <div class="flex items-center gap-3 min-w-0">
          <button
            @click="sidebarMobileAberta = true"
            class="md:hidden border border-slate-300 rounded px-2.5 py-1 text-sm text-slate-700 hover:bg-slate-50"
            title="Abrir menu"
          >Menu</button>

          <!-- Loja ativa (Dono/Sistema podem alternar) -->
          <div class="relative min-w-0">
            <button
              v-if="podeAlternarOtica"
              @click="menuOticasAberto = !menuOticasAberto"
              class="flex items-center gap-2 border border-slate-300 hover:bg-slate-50 rounded px-3 py-1.5 text-sm text-slate-800 max-w-[260px]"
              title="Trocar de loja"
            >
              <span class="truncate font-medium">{{ nomeOtica }}</span>
              <span class="text-slate-500 text-xs">▾</span>
            </button>
            <span v-else class="text-sm font-medium text-slate-800 truncate block max-w-[260px]">{{ nomeOtica }}</span>

            <div
              v-if="menuOticasAberto"
              class="absolute left-0 top-11 w-72 bg-white rounded-md shadow-lg border border-slate-200 py-1 z-50"
            >
              <div class="px-3 py-2 border-b border-slate-100 flex items-center justify-between">
                <span class="text-xs text-slate-500">Lojas da rede</span>
                <button
                  v-if="ehSistema"
                  @click="abrirModalNovaOtica"
                  class="text-xs text-marca-700 hover:underline font-medium"
                >Cadastrar loja</button>
              </div>
              <div class="max-h-64 overflow-y-auto">
                <button
                  v-for="otica in (oticasDisponiveis || [])"
                  :key="otica.id"
                  @click="selecionarOtica(otica.id)"
                  :class="otica.id === oticaIdAtual ? 'bg-marca-50 text-marca-800 font-medium' : 'text-slate-700 hover:bg-slate-50'"
                  class="w-full text-left px-3 py-2 text-sm flex items-center justify-between"
                >
                  <span class="truncate">{{ otica.nome }}</span>
                  <span v-if="otica.id === oticaIdAtual" class="text-marca-700">✓</span>
                </button>
              </div>
            </div>
          </div>
        </div>

        <div class="flex items-center gap-2">
          <Link
            href="/ordens/nova"
            class="hidden sm:inline-block bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-3 py-1.5 rounded"
          >Nova OS</Link>
          <Link
            href="/vendas/pdv"
            class="hidden sm:inline-block bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded"
          >Venda balcão</Link>

          <div class="relative ml-1">
            <button
              @click="menuAberto = !menuAberto"
              class="flex items-center gap-2 rounded px-2 py-1 hover:bg-slate-50"
              title="Minha conta"
            >
              <span class="w-8 h-8 rounded-full overflow-hidden bg-slate-200 text-slate-700 text-xs font-semibold flex items-center justify-center shrink-0">
                <img v-if="fotoPerfil && !fotoFalhou" :src="fotoPerfil" alt="" class="w-full h-full object-cover" @error="fotoFalhou = true" />
                <template v-else>{{ iniciais }}</template>
              </span>
              <span class="hidden lg:block text-left leading-tight">
                <span class="block text-sm text-slate-800">{{ nomeUsuario }}</span>
                <span class="block text-xs text-slate-500">{{ nomePerfil }}</span>
              </span>
            </button>

            <div
              v-if="menuAberto"
              class="absolute right-0 top-11 w-56 bg-white rounded-md shadow-lg border border-slate-200 py-1 text-sm z-50"
            >
              <div class="px-3 py-2 border-b border-slate-100">
                <p class="font-medium text-slate-900 truncate">{{ nomeUsuario }}</p>
                <p class="text-xs text-slate-500">{{ nomePerfil }} · {{ nomeOtica }}</p>
                <p class="text-xs text-slate-400 tabular-nums mt-1">Conectado há {{ tempoConectado }}</p>
              </div>
              <Link href="/perfil" @click="menuAberto = false" class="block px-3 py-2 text-slate-700 hover:bg-slate-50">Minha conta</Link>
              <Link href="/logout" method="post" as="button" class="w-full text-left px-3 py-2 text-red-700 hover:bg-red-50">Sair</Link>
            </div>
          </div>
        </div>
      </header>

      <!-- Mensagens do servidor (erro / sucesso) -->
      <div v-if="toast.texto" class="fixed top-16 right-4 z-[100] max-w-sm no-print">
        <div
          :class="toast.tipo === 'erro' ? 'bg-red-50 border-red-300 text-red-800' : 'bg-emerald-50 border-emerald-300 text-emerald-900'"
          class="flex items-start gap-3 px-4 py-3 rounded border shadow-sm text-sm"
          role="status"
        >
          <p class="flex-1">{{ toast.texto }}</p>
          <button type="button" class="text-base leading-none opacity-60 hover:opacity-100" @click="toast.texto = ''" title="Fechar">×</button>
        </div>
      </div>

      <main class="flex-grow">
        <slot />
      </main>

      <footer class="py-3 border-t border-slate-200 bg-white mt-auto no-print">
        <div class="px-6 flex flex-col sm:flex-row items-center justify-between gap-2 text-xs text-slate-500">
          <p>RETSYS · {{ new Date().getFullYear() }}</p>
          <p>{{ nomeOtica }}</p>
        </div>
      </footer>

      <div class="fixed bottom-4 right-4 z-40 hidden md:block no-print">
        <SpotifyPlayer />
      </div>
    </div>

    <!-- Cadastro rápido de loja (perfil Sistema) -->
    <div v-if="modalNovaOticaAberta" class="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
      <div class="bg-white rounded-md border border-slate-200 shadow-xl max-w-md w-full">
        <div class="flex items-center justify-between px-5 py-3 border-b border-slate-200">
          <h3 class="text-base font-semibold">Cadastrar loja</h3>
          <button @click="modalNovaOticaAberta = false" class="text-slate-500 hover:text-slate-800 text-lg leading-none" title="Fechar">×</button>
        </div>
        <form @submit.prevent="salvarNovaOtica" class="p-5 space-y-4">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Nome da ótica</label>
            <input
              v-model="formNovaOtica.nome"
              type="text"
              placeholder="Ex.: Ótica Exemplo – Centro"
              class="w-full rounded"
              required
            />
          </div>
          <div class="flex justify-end gap-2">
            <button type="button" @click="modalNovaOticaAberta = false" class="px-4 py-2 rounded border border-slate-300 text-sm text-slate-700 hover:bg-slate-50">Cancelar</button>
            <button type="submit" :disabled="criandoOtica" class="px-4 py-2 rounded bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium disabled:opacity-60">
              {{ criandoOtica ? 'Criando…' : 'Criar e abrir' }}
            </button>
          </div>
        </form>
      </div>
    </div>

  </div>
</template>

<script setup>
import { ref, reactive, watch, onMounted, onUnmounted, computed } from 'vue'
import { Link, usePage, router } from '@inertiajs/vue3'
import SpotifyPlayer from './SpotifyPlayer.vue'
import MarcaRetsys from './MarcaRetsys.vue'

const page = usePage()

// Toast global: a tela de emissão de OS já exibe o erro em banner próprio junto ao formulário
const toast = reactive({ tipo: '', texto: '' })
let toastTimer = null
watch(
  () => [page.props.erro, page.props.sucesso, page.props.flash?.erro, page.props.flash?.sucesso, page.component],
  () => {
    const erro = page.props.erro || page.props.flash?.erro
    const sucesso = page.props.sucesso || page.props.flash?.sucesso
    if (erro && page.component !== 'OrdensServico/Create') {
      toast.tipo = 'erro'
      toast.texto = erro
    } else if (sucesso) {
      toast.tipo = 'sucesso'
      toast.texto = sucesso
    } else {
      return
    }
    clearTimeout(toastTimer)
    toastTimer = setTimeout(() => { toast.texto = '' }, 7000)
  },
  { immediate: true }
)
const sidebarMobileAberta = ref(false)
const menuAberto = ref(false)
const menuOticasAberto = ref(false)
const modalNovaOticaAberta = ref(false)
const criandoOtica = ref(false)
const formNovaOtica = ref({ nome: '' })
const tempoConectado = ref('00:00:00')
let cronometro = null

const authData = computed(() => page.props.auth || {})
const perfil = computed(() => authData.value.usuarioPerfil || 'Vendedor')
const ehSistema = computed(() => !!authData.value.ehSistema || perfil.value === 'Sistema')
const ehDono = computed(() => !!authData.value.ehDono || perfil.value === 'Dono')
// Permissões calculadas no servidor (Program.cs → auth.permissoes); o backend é quem realmente barra
const permissoes = computed(() => authData.value.permissoes || {})
const temPermissaoAdmin = computed(() => !!permissoes.value.gestao)
const nomeUsuario = computed(() => authData.value.usuarioNome || 'Colaborador')
const fotoPerfil = computed(() => authData.value.usuarioFoto || null)
// Se o arquivo da foto não carregar, mostra as iniciais em vez de imagem quebrada
const fotoFalhou = ref(false)
watch(fotoPerfil, () => { fotoFalhou.value = false })
const nomeOtica = computed(() => authData.value.oticaNome || 'Ótica RETSYS')
const oticaIdAtual = computed(() => authData.value.oticaId || null)

const oticasDisponiveis = computed(() => {
  const lista = authData.value.oticasDisponiveis || []
  return lista.map(o => ({
    ...o,
    nome: o.nome ? o.nome.trim() : ''
  }))
})

// O seletor de óticas é exibido para Donos, Administradores, Gerentes e Perfil Sistema sempre que houver mais de 1 loja
const podeAlternarOtica = computed(() => {
  return !!permissoes.value.trocarLoja && oticasDisponiveis.value.length > 1
})

const itemClasses = (href, exact = false, excludes = []) => {
  const currentUrl = page.url || ''
  let active = false

  if (exact) {
    active = currentUrl === href || (href === '/dashboard' && currentUrl === '/')
  } else {
    active = currentUrl.startsWith(href)
    if (active && excludes.length > 0) {
      if (excludes.some(ex => currentUrl.startsWith(ex))) {
        active = false
      }
    }
  }

  const base = 'block px-4 py-1.5 border-l-[3px] transition-colors'
  if (active) {
    return `${base} border-marca-400 bg-slate-700/60 text-white font-medium`
  }
  return `${base} border-transparent text-slate-300 hover:text-white hover:bg-slate-700/40`
}

// Menu lateral (texto apenas). "gestao" = só Admin/Dono/Sistema — o backend também barra.
const menu = [
  { titulo: '', itens: [{ rotulo: 'Início', href: '/dashboard', exato: true }] },
  { titulo: 'Atendimento', itens: [
    { rotulo: 'Ordens de serviço', href: '/ordens', exato: true },
    { rotulo: 'Nova OS', href: '/ordens/nova' },
    { rotulo: 'Quadro de OS', href: '/ordens/kanban' },
    { rotulo: 'Laboratório e montagem', href: '/laboratorio' },
    { rotulo: 'Venda balcão', href: '/vendas/pdv' },
    { rotulo: 'Histórico de vendas', href: '/vendas', exato: true },
  ] },
  { titulo: 'Clientes', itens: [
    { rotulo: 'Cadastro de clientes', href: '/clientes', exato: true },
    { rotulo: 'Aniversariantes', href: '/clientes/aniversariantes' },
    { rotulo: 'Relacionamento (CRM)', href: '/crm' },
  ] },
  { titulo: 'Financeiro', itens: [
    { rotulo: 'Fluxo de caixa', href: '/caixa', exato: true, gestao: true },
    { rotulo: 'Fechamento de caixa', href: '/caixa/fechamento', gestao: true },
    { rotulo: 'Minhas comissões', href: '/minhas-comissoes' },
    { rotulo: 'Comissões da equipe', href: '/admin/comissoes', gestao: true },
  ] },
  { titulo: 'Estoque', itens: [
    { rotulo: 'Armações', href: '/estoque' },
    { rotulo: 'Tabela de lentes', href: '/lentes' },
    { rotulo: 'Marcas', href: '/marcas' },
  ] },
  { titulo: 'Administração', itens: [
    { rotulo: 'Equipe', href: '/equipe', gestao: true },
    { rotulo: 'Configurações da loja', href: '/configuracoes', gestao: true },
  ] },
]

const menuVisivel = computed(() => menu
  .map(g => ({ ...g, itens: g.itens.filter(i => !i.gestao || temPermissaoAdmin.value) }))
  .filter(g => g.itens.length > 0))

const NOMES_PERFIL = { Admin: 'Gestor da loja', Vendedor: 'Vendedor(a)', Dono: 'Proprietário', Sistema: 'Suporte RETSYS' }
const nomePerfil = computed(() => NOMES_PERFIL[perfil.value] || perfil.value)
const iniciais = computed(() => (nomeUsuario.value || '')
  .split(' ').filter(Boolean).slice(0, 2).map(p => p[0]).join('').toUpperCase())

const selecionarOtica = (id) => {
  menuOticasAberto.value = false
  router.post('/sistema/trocar-otica', { oticaId: id }, {
    preserveScroll: true
  })
}

const abrirModalNovaOtica = () => {
  menuOticasAberto.value = false
  formNovaOtica.value.nome = ''
  modalNovaOticaAberta.value = true
}

const salvarNovaOtica = () => {
  if (!formNovaOtica.value.nome.trim()) return
  criandoOtica.value = true

  router.post('/sistema/criar-otica', { nome: formNovaOtica.value.nome }, {
    preserveScroll: true,
    onSuccess: () => {
      modalNovaOticaAberta.value = false
      criandoOtica.value = false
    },
    onError: () => {
      criandoOtica.value = false
    }
  })
}

onMounted(() => {
  const tempoInicio = Date.now()
  
  cronometro = setInterval(() => {
    const totalSegundos = Math.floor((Date.now() - tempoInicio) / 1000)
    const horas = String(Math.floor(totalSegundos / 3600)).padStart(2, '0')
    const minutos = String(Math.floor((totalSegundos % 3600) / 60)).padStart(2, '0')
    const segundos = String(totalSegundos % 60).padStart(2, '0')
    
    tempoConectado.value = `${horas}:${minutos}:${segundos}`
  }, 1000)
})

onUnmounted(() => {
  if (cronometro) clearInterval(cronometro)
})
</script>
