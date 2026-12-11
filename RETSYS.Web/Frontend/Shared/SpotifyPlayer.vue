<template>
  <div>
    <!-- ESTADO 1: FECHADO (botão discreto para reabrir) -->
    <div v-if="fechado">
      <button 
        @click="reabrir" 
        class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-3 py-1.5 rounded shadow-sm transition-colors"
        title="Abrir música ambiente (Spotify)"
      >
        Música
      </button>
    </div>

    <!-- ESTADO 2: MINIMIZADO -->
    <div 
      v-else-if="minimizado" 
      class="bg-white border border-slate-300 rounded-md px-3 py-1.5 shadow-sm flex items-center gap-2 select-none"
    >
      
      <div class="flex items-center gap-1.5 max-w-[150px]">
        <span 
          v-if="estaConectado && musicaAtual.titulo" 
          class="text-xs font-medium text-slate-900 truncate"
          :title="`${musicaAtual.titulo} - ${musicaAtual.artista}`"
        >
          {{ musicaAtual.titulo }}
        </span>
        <span v-else class="text-xs text-slate-600">
          {{ estaConectado ? 'Spotify conectado' : 'Spotify desconectado' }}
        </span>
      </div>

      <!-- Tocar / pausar -->
      <button 
        v-if="estaConectado"
        @click.stop="alternarPlayPause" 
        class="text-xs text-marca-700 hover:underline px-1"
        :title="musicaAtual.tocando ? 'Pausar' : 'Tocar'"
      >
        {{ musicaAtual.tocando ? 'Pausar' : 'Tocar' }}
      </button>

      <!-- Expandir -->
      <button 
        @click.stop="expandir" 
        class="text-xs text-slate-600 hover:text-slate-900 px-1"
        title="Expandir player"
      >
        ▲
      </button>

      <!-- Fechar -->
      <button 
        @click.stop="fechar" 
        class="text-sm text-slate-500 hover:text-slate-900 px-1 leading-none"
        title="Fechar"
      >
        ×
      </button>
    </div>

    <!-- ESTADO 3: EXPANDIDO -->
    <div 
      v-else 
      class="bg-white border border-slate-200 rounded-md p-3 shadow-lg max-w-sm w-full select-none"
    >
      <div class="flex items-center justify-between pb-2 mb-3 border-b border-slate-200">
        <span class="text-xs font-medium text-slate-600">Música ambiente</span>
        
        <div class="flex items-center gap-1">
          <button 
            @click="minimizar" 
            class="w-6 h-6 rounded flex items-center justify-center text-slate-500 hover:text-slate-900 hover:bg-slate-100 transition-colors text-xs"
            title="Minimizar"
          >
            —
          </button>
          
          <button 
            @click="fechar" 
            class="w-6 h-6 rounded flex items-center justify-center text-slate-500 hover:text-slate-900 hover:bg-slate-100 transition-colors text-sm"
            title="Fechar"
          >
            ×
          </button>
        </div>
      </div>
      
      <!-- Desconectado -->
      <div v-if="!estaConectado" class="flex items-center justify-between gap-3">
        <div>
          <h4 class="text-sm font-medium text-slate-900">Spotify desconectado</h4>
          <p class="text-xs text-slate-600">Conecte uma conta Spotify Premium nas configurações.</p>
        </div>
        <Link 
          v-if="eAdmin"
          href="/configuracoes" 
          class="text-sm text-marca-700 hover:underline shrink-0"
        >
          Conectar
        </Link>
      </div>

      <!-- Conectado -->
      <div v-else class="space-y-3">
        
        <div class="flex items-center gap-3">
          <div class="w-12 h-12 rounded bg-slate-100 border border-slate-200 overflow-hidden shrink-0 flex items-center justify-center">
            <img 
              v-if="musicaAtual.capaUrl" 
              :src="musicaAtual.capaUrl" 
              alt="Capa do álbum" 
              class="w-full h-full object-cover" 
            />
          </div>
          
          <div class="overflow-hidden flex-1">
            <p class="text-sm font-medium text-slate-900 truncate" :title="musicaAtual.titulo">
              {{ musicaAtual.titulo || (playerLocalPronto ? 'Spotify conectado' : 'Nenhuma faixa tocando') }}
            </p>
            <p class="text-xs text-slate-600 truncate">
              {{ musicaAtual.artista || (playerLocalPronto ? 'Pronto para tocar nesta aba' : 'Abra o Spotify para começar') }}
            </p>
          </div>

          <span 
            class="w-2 h-2 rounded-full shrink-0"
            :class="playerLocalPronto ? 'bg-emerald-500' : 'bg-amber-400'"
            :title="playerLocalPronto ? 'Player ativo neste navegador' : 'Conectando o player...'"
          ></span>
        </div>

        <div class="flex items-center justify-center gap-2 border-t border-slate-200 pt-3">
          <button 
            @click="controlarMidia('anterior')" 
            class="text-sm text-slate-700 hover:bg-slate-100 px-2 py-1 rounded transition-colors"
            title="Música anterior"
          >Anterior</button>
          
          <button 
            @click="alternarPlayPause" 
            class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-1.5 rounded transition-colors"
            :title="musicaAtual.tocando ? 'Pausar' : 'Tocar'"
          >
            {{ musicaAtual.tocando ? 'Pausar' : 'Tocar' }}
          </button>
          
          <button 
            @click="controlarMidia('proxima')" 
            class="text-sm text-slate-700 hover:bg-slate-100 px-2 py-1 rounded transition-colors"
            title="Próxima música"
          >Próxima</button>
        </div>

      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, onUnmounted, computed } from 'vue'
import { Link, usePage } from '@inertiajs/vue3'

const page = usePage()

const eAdmin = computed(() => ['Admin', 'Sistema', 'Gerente'].includes(page.props.auth?.usuarioPerfil))
const estaConectado = computed(() => !!page.props.auth?.spotifyTokenAtivo)

// Controle de Visibilidade do Balão (Minimizado e Fechado)
const minimizado = ref(false)
const fechado = ref(false)

const minimizar = () => {
  minimizado.value = true
  fechado.value = false
  try {
    localStorage.setItem('retsys_spotify_minimizado', 'true')
    localStorage.removeItem('retsys_spotify_fechado')
  } catch (e) {}
}

const expandir = () => {
  minimizado.value = false
  fechado.value = false
  try {
    localStorage.removeItem('retsys_spotify_minimizado')
    localStorage.removeItem('retsys_spotify_fechado')
  } catch (e) {}
}

const fechar = () => {
  fechado.value = true
  try {
    localStorage.setItem('retsys_spotify_fechado', 'true')
  } catch (e) {}
}

const reabrir = () => {
  fechado.value = false
  minimizado.value = false
  try {
    localStorage.removeItem('retsys_spotify_fechado')
    localStorage.removeItem('retsys_spotify_minimizado')
  } catch (e) {}
}

const intervaloStatus = ref(null)
const playerLocalPronto = ref(false)
const localDeviceId = ref(null)
let playerInstance = null

const musicaAtual = ref({
  titulo: '',
  artista: '',
  capaUrl: '',
  tocando: false
})

const buscarStatusReproducao = async () => {
  if (!estaConectado.value) return

  try {
    const resposta = await fetch('/api/spotify/status-atual')
    if (resposta.ok) {
      const dados = await resposta.json()
      musicaAtual.value.titulo = dados.titulo || dados.Titulo || ''
      musicaAtual.value.artista = dados.artista || dados.Artista || ''
      musicaAtual.value.capaUrl = dados.capaUrl || dados.CapaUrl || ''
      musicaAtual.value.tocando = dados.tocando ?? dados.Tocando ?? false
    }
  } catch (err) {
    console.error("Falha silenciosa ao sincronizar faixa do Spotify:", err)
  }
}

const carregarEInicializarSDK = () => {
  if (!estaConectado.value) return

  const scriptExistente = document.getElementById('spotify-player-sdk')
  if (!scriptExistente) {
    const script = document.createElement('script')
    script.id = 'spotify-player-sdk'
    script.src = 'https://sdk.scdn.co/spotify-player.js'
    script.async = true
    document.body.appendChild(script)
  }

  window.onSpotifyWebPlaybackSDKReady = () => {
    playerInstance = new window.Spotify.Player({
      name: 'RETSYS Som da Ótica',
      getOAuthToken: async (cb) => {
        try {
          const res = await fetch('/api/spotify/status-atual')
          if (res.ok) {
            const data = await res.json()
            const tokenLimpo = data.token || data.Token
            if (tokenLimpo) {
              cb(tokenLimpo)
              return
            }
          }
        } catch (e) {
          console.error("Erro ao obter token do Spotify:", e)
        }
        cb('')
      },
      volume: 0.8
    })

    playerInstance.addListener('ready', ({ device_id }) => {
      localDeviceId.value = device_id
      playerLocalPronto.value = true
      console.log('[RETSYS Spotify Player] Dispositivo local registrado! ID:', device_id)
    })

    playerInstance.addListener('player_state_changed', (state) => {
      if (!state) return
      const currentTrack = state.track_window.current_track
      if (currentTrack) {
        musicaAtual.value.titulo = currentTrack.name
        musicaAtual.value.artista = currentTrack.artists.map(a => a.name).join(', ')
        musicaAtual.value.capaUrl = currentTrack.album.images[0]?.url || ''
        musicaAtual.value.tocando = !state.paused
      }
    })

    playerInstance.connect()
  }
}

const controlarMidia = async (acao) => {
  if (playerInstance && playerLocalPronto.value) {
    if (acao === 'anterior') playerInstance.previousTrack()
    else if (acao === 'proxima') playerInstance.nextTrack()
    else if (acao === 'tocar' || acao === 'pausar') playerInstance.togglePlay()
  }

  try {
    const devIdParam = localDeviceId.value ? `&deviceId=${localDeviceId.value}` : ''
    await fetch(`/api/spotify/controlar?comando=${acao}${devIdParam}`, { method: 'POST' })
    setTimeout(buscarStatusReproducao, 300)
  } catch (err) {
    console.error(`Erro ao disparar comando [${acao}]:`, err)
  }
}

const alternarPlayPause = () => {
  controlarMidia(musicaAtual.value.tocando ? 'pausar' : 'tocar')
}

onMounted(() => {
  try {
    if (localStorage.getItem('retsys_spotify_fechado') === 'true') {
      fechado.value = true
    } else if (localStorage.getItem('retsys_spotify_minimizado') === 'true') {
      minimizado.value = true
    }
  } catch (e) {}

  if (estaConectado.value) {
    buscarStatusReproducao()
    carregarEInicializarSDK()
    intervaloStatus.value = setInterval(buscarStatusReproducao, 5000)
  }
})

onUnmounted(() => {
  if (intervaloStatus.value) clearInterval(intervaloStatus.value)
  if (playerInstance) playerInstance.disconnect()
})
</script>