<template>
  <div class="min-h-screen bg-white text-slate-900 flex flex-col">

    <!-- Cabeçalho -->
    <header class="bg-white border-b border-slate-200 sticky top-0 z-40">
      <div class="max-w-6xl mx-auto px-6 h-16 flex items-center justify-between">
        <a href="#inicio"><MarcaRetsys /></a>
        <nav class="flex items-center gap-6 text-sm">
          <a href="#funcionalidades" class="hidden md:inline text-slate-600 hover:text-slate-900">Funcionalidades</a>
          <a href="#pagamentos" class="hidden md:inline text-slate-600 hover:text-slate-900">Pagamentos</a>
          <a href="#redes" class="hidden lg:inline text-slate-600 hover:text-slate-900">Redes de óticas</a>
          <a :href="linkWhatsApp" target="_blank" rel="noopener" class="hidden sm:inline text-slate-600 hover:text-slate-900">Suporte</a>
          <Link href="/login" class="bg-marca-700 hover:bg-marca-800 text-white font-medium px-4 py-2 rounded transition-colors">Entrar</Link>
        </nav>
      </div>
    </header>

    <!-- Abertura -->
    <section id="inicio" class="bg-marca-900 text-white">
      <div class="max-w-6xl mx-auto px-6 pt-14 md:pt-20 pb-0 grid lg:grid-cols-12 gap-10 items-end">
        <div class="lg:col-span-5 pb-12 md:pb-20 space-y-6">
          <p class="text-logo-300 text-sm font-medium">Sistema de gestão para óticas</p>
          <h1 class="text-3xl md:text-[2.6rem] font-semibold leading-tight text-white">
            Da receita à entrega dos óculos, a ótica inteira em um só lugar.
          </h1>
          <p class="text-marca-100 text-lg leading-relaxed">
            O RETSYS organiza o balcão, o laboratório, o caixa e o relacionamento com o cliente.
            Menos papel, menos retrabalho e nenhum óculos esquecido na gaveta.
          </p>
          <div class="flex flex-col sm:flex-row gap-3 pt-2">
            <Link href="/login" class="bg-logo-500 hover:bg-logo-400 text-marca-950 font-semibold px-6 py-3 rounded text-center transition-colors">
              Entrar no sistema
            </Link>
            <a :href="linkWhatsApp" target="_blank" rel="noopener" class="border border-marca-500 hover:bg-marca-800 text-white font-medium px-6 py-3 rounded text-center transition-colors">
              Falar com a equipe
            </a>
          </div>
        </div>
        <div class="lg:col-span-7">
          <figure class="rounded-t-md overflow-hidden border border-marca-700 border-b-0 shadow-2xl bg-white">
            <img :src="'/img/landing/inicio.webp'" width="2160" height="1350" alt="Tela inicial do RETSYS com o resumo da loja: OS do dia, faturamento, lentes não pedidas e entregas atrasadas" class="w-full h-auto block" />
          </figure>
        </div>
      </div>
    </section>

    <!-- Faixa de ganhos -->
    <section class="bg-logo-50 border-b border-logo-100">
      <div class="max-w-6xl mx-auto px-6 py-10 grid sm:grid-cols-2 lg:grid-cols-4 gap-8">
        <div v-for="g in ganhos" :key="g.titulo" class="border-l-2 border-logo-500 pl-4">
          <p class="font-semibold text-slate-900">{{ g.titulo }}</p>
          <p class="text-sm text-slate-700 mt-1 leading-relaxed">{{ g.texto }}</p>
        </div>
      </div>
    </section>

    <!-- Funcionalidades: cada bloco em sua faixa, com uma única imagem de formato próprio -->
    <div id="funcionalidades">

      <!-- 1. Quadro de OS: faixa verde escura, imagem panorâmica em largura total -->
      <section class="bg-marca-900 text-white">
        <div class="max-w-6xl mx-auto px-6 py-16 md:py-24 space-y-12">
          <div class="max-w-2xl">
            <h2 class="text-2xl md:text-3xl font-semibold text-white">Feito para a rotina real de uma ótica</h2>
            <p class="text-marca-100 mt-3 text-lg">Cada tela foi pensada para quem atende no balcão, monta no laboratório e fecha o caixa no fim do dia.</p>
          </div>
          <div class="grid lg:grid-cols-12 gap-x-10 gap-y-6 items-end">
            <div class="lg:col-span-6 space-y-4">
            <p class="text-sm font-medium text-logo-300">{{ quadro.etiqueta }}</p>
            <h3 class="text-2xl font-semibold leading-snug text-white">{{ quadro.titulo }}</h3>
            <p class="text-marca-100 leading-relaxed">{{ quadro.texto }}</p>
            </div>
            <div class="lg:col-span-5 lg:col-start-8">
            <ul class="space-y-2 pt-1">
              <li v-for="item in quadro.itens" :key="item" class="flex gap-3 text-marca-50">
                <span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-400 shrink-0"></span>
                <span>{{ item }}</span>
              </li>
            </ul>
            </div>
          </div>
          <RecorteTela :src="quadro.imagem" :alt="quadro.alt" :recorte="[370, 450, 1690, 775]" class="rounded-md border border-marca-700 shadow-2xl" />
        </div>
      </section>

      <!-- 2. Receita: fundo branco, recorte horizontal da grade de graus -->
      <section class="bg-white">
        <div class="max-w-6xl mx-auto px-6 py-16 md:py-24 grid lg:grid-cols-12 gap-10 lg:gap-14 items-center">
          <div class="lg:col-span-4 space-y-4">
            <p class="text-sm font-medium text-logo-700">{{ receita.etiqueta }}</p>
            <h3 class="text-2xl font-semibold leading-snug ">{{ receita.titulo }}</h3>
            <p class="text-slate-600 leading-relaxed">{{ receita.texto }}</p>
            <ul class="space-y-2 pt-1">
              <li v-for="item in receita.itens" :key="item" class="flex gap-3 text-slate-700">
                <span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-500 shrink-0"></span>
                <span>{{ item }}</span>
              </li>
            </ul>
          </div>
          <div class="lg:col-span-8">
            <RecorteTela :src="receita.imagem" :alt="receita.alt" :recorte="[552, 300, 1372, 565]" class="rounded-md border border-slate-200 shadow-lg" />
          </div>
        </div>
      </section>

      <!-- 3. Lentes: faixa verde clara, imagem menor e mais alta à esquerda -->
      <section class="bg-marca-50 border-y border-marca-100">
        <div class="max-w-6xl mx-auto px-6 py-16 md:py-24 grid lg:grid-cols-12 gap-10 lg:gap-16 items-center">
          <div class="lg:col-span-6 lg:order-1 order-2">
            <RecorteTela :src="lentes.imagem" :alt="lentes.alt" :recorte="[463, 210, 1023, 560]" class="rounded-md border border-marca-200 shadow-lg" />
          </div>
          <div class="lg:col-span-5 lg:col-start-8 lg:order-2 order-1 space-y-4">
            <p class="text-sm font-medium text-marca-700">{{ lentes.etiqueta }}</p>
            <h3 class="text-2xl font-semibold leading-snug text-marca-900">{{ lentes.titulo }}</h3>
            <p class="text-slate-700 leading-relaxed">{{ lentes.texto }}</p>
            <ul class="space-y-2 pt-1">
              <li v-for="item in lentes.itens" :key="item" class="flex gap-3 text-slate-700">
                <span class="mt-2 w-1.5 h-1.5 rounded-full bg-logo-500 shrink-0"></span>
                <span>{{ item }}</span>
              </li>
            </ul>
          </div>
        </div>
      </section>

      <!-- 4. Gestão: fundo branco, texto centralizado e faixa fina de indicadores -->
      <section class="bg-white">
        <div class="max-w-6xl mx-auto px-6 py-16 md:py-24 space-y-10">
          <div class="max-w-2xl mx-auto text-center space-y-4">
            <p class="text-sm font-medium text-logo-700">{{ gestao.etiqueta }}</p>
            <h3 class="text-2xl font-semibold leading-snug ">{{ gestao.titulo }}</h3>
            <p class="text-slate-600 leading-relaxed">{{ gestao.texto }}</p>
          </div>
          <div class="max-w-5xl mx-auto">
            <RecorteTela :src="gestao.imagem" alt="Indicadores das ordens de serviço: total, aguardando lente, em montagem, prontas, entregues e faturamento" :recorte="[370, 205, 1736, 122]" class="rounded-md border border-slate-200 shadow-md" />
          </div>
          <ul class="max-w-5xl mx-auto grid sm:grid-cols-3 gap-6 pt-2">
            <li v-for="item in gestao.itens" :key="item" class="border-l-2 border-logo-500 pl-4 text-slate-700 leading-relaxed">{{ item }}</li>
          </ul>
        </div>
      </section>
    </div>

    <!-- Pagamentos integrados -->
    <section id="pagamentos" class="bg-logo-50 border-y border-logo-100">
      <div class="max-w-6xl mx-auto px-6 py-16 md:py-24 grid lg:grid-cols-12 gap-10 items-center">
        <div class="lg:col-span-7 space-y-5">
          <p class="text-sm font-medium text-logo-700">Pagamentos integrados</p>
          <h2 class="text-2xl md:text-3xl font-semibold leading-snug">Receba pelo sistema, com o dinheiro direto na conta da ótica</h2>
          <p class="text-slate-700 leading-relaxed">
            Conecte a conta Mercado Pago da ótica em um clique e cobre sem digitar valor: o RETSYS dá baixa sozinho na OS,
            na parcela do carnê ou na venda assim que o cliente paga.
          </p>
          <dl class="grid sm:grid-cols-2 gap-x-8 gap-y-5">
            <div v-for="p in pagamentos" :key="p.titulo" class="border-l-2 border-logo-500 pl-4">
              <dt class="font-semibold text-slate-900">{{ p.titulo }}</dt>
              <dd class="text-slate-700 mt-0.5 leading-relaxed">{{ p.texto }}</dd>
            </div>
          </dl>
          <p class="text-sm text-slate-600">
            Já tem maquininha de outra empresa? Continue usando: o registro manual do pagamento segue funcionando normalmente.
          </p>
        </div>
        <div class="lg:col-span-5 flex justify-center">
          <RecorteTela
            :src="'/img/landing/cobranca.webp'"
            alt="Cobrança por Pix na tela do RETSYS, com QR Code, copia e cola e envio pelo WhatsApp"
            :recorte="[710, 226, 720, 928]"
            class="w-full max-w-sm rounded-md border border-slate-300 shadow-2xl"
          />
        </div>
      </div>
    </section>

    <!-- Redes de óticas -->
    <section id="redes" class="bg-marca-50 border-y border-marca-100">
      <div class="max-w-6xl mx-auto px-6 py-16 md:py-20 grid lg:grid-cols-12 gap-10">
        <div class="lg:col-span-4 space-y-3">
          <h2 class="text-2xl md:text-3xl font-semibold">Uma loja ou uma rede inteira</h2>
          <p class="text-slate-700 leading-relaxed">
            Matriz e filiais no mesmo sistema, cada uma com seus dados separados — e o proprietário enxergando tudo.
          </p>
        </div>
        <dl class="lg:col-span-8 grid sm:grid-cols-2 gap-x-10 gap-y-8">
          <div v-for="r in rede" :key="r.titulo">
            <dt class="font-semibold text-marca-900">{{ r.titulo }}</dt>
            <dd class="text-slate-700 mt-1 leading-relaxed">{{ r.texto }}</dd>
          </div>
        </dl>
      </div>
    </section>

    <!-- Chamada final -->
    <section class="bg-marca-900 text-white">
      <div class="max-w-6xl mx-auto px-6 py-14 flex flex-col md:flex-row md:items-center md:justify-between gap-6">
        <div>
          <h2 class="text-2xl font-semibold text-white">Quer ver o RETSYS funcionando na sua ótica?</h2>
          <p class="text-marca-100 mt-2">Fale com a nossa equipe e agende uma demonstração.</p>
        </div>
        <div class="flex flex-col sm:flex-row gap-3">
          <a :href="linkWhatsApp" target="_blank" rel="noopener" class="bg-logo-500 hover:bg-logo-400 text-marca-950 font-semibold px-6 py-3 rounded text-center transition-colors">
            Falar pelo WhatsApp
          </a>
          <Link href="/login" class="border border-marca-500 hover:bg-marca-800 text-white font-medium px-6 py-3 rounded text-center transition-colors">
            Já sou cliente
          </Link>
        </div>
      </div>
    </section>

    <footer class="bg-marca-950 text-marca-200">
      <div class="max-w-6xl mx-auto px-6 py-8 flex flex-col sm:flex-row items-center justify-between gap-4 text-sm">
        <MarcaRetsys tamanho="sm" escuro />
        <div class="text-center sm:text-right space-y-1">
          <p>&copy; {{ ano }} RETSYS · Sistema de gestão para óticas</p>
          <p class="text-marca-300">
            Desenvolvido por
            <a href="https://rvwierzba.github.io" target="_blank" rel="noopener" class="text-logo-300 hover:text-logo-200 underline underline-offset-2">R V Wierzba</a>
          </p>
        </div>
      </div>
    </footer>
  </div>
</template>

<script setup>
import { Link } from '@inertiajs/vue3'
import MarcaRetsys from '../../Shared/MarcaRetsys.vue'
import RecorteTela from '../../Shared/RecorteTela.vue'

const ano = new Date().getFullYear()
const linkWhatsApp = 'https://wa.me/5511950798396?text=' + encodeURIComponent('Olá! Gostaria de conhecer o RETSYS.')

const ganhos = [
  { titulo: 'OS sem papel', texto: 'Receita, medidas, armação, lentes e pagamento numa única ficha, com número sequencial por loja.' },
  { titulo: 'Laboratório sob controle', texto: 'Lentes pedidas, atrasadas e prontas para retirada à vista de toda a equipe.' },
  { titulo: 'Cliente avisado', texto: 'Mensagens de WhatsApp quando a OS é registrada e quando os óculos ficam prontos.' },
  { titulo: 'Receba no sistema', texto: 'Pix na tela, link de pagamento e maquininha com baixa automática na OS e no carnê.' },
]

const [quadro, receita, lentes, gestao] = [
  {
    etiqueta: 'Ordens de serviço',
    titulo: 'Acompanhe cada óculos do balcão até a entrega',
    texto: 'O quadro mostra em que etapa está cada OS — lançada, aguardando lente, em montagem, pronta ou entregue. Basta arrastar o cartão para mudar a situação.',
    itens: [
      'Lentes atrasadas e previstas para hoje destacadas',
      'Entrega com quitação do saldo e baixa das parcelas',
      'Histórico de alterações de cada OS para auditoria',
    ],
    imagem: '/img/landing/quadro.webp',
    alt: 'Quadro de ordens de serviço do RETSYS com colunas Lançadas, Confirmadas, Aguardando lente e Em montagem',
  },
  {
    etiqueta: 'Receita e medidas',
    titulo: 'A receita no formato que o óptico já conhece',
    texto: 'Grade de longe e perto para olho direito e esquerdo, adição calculada automaticamente e medidas técnicas da armação para o laboratório.',
    itens: [
      'Esférico de perto calculado a partir da adição',
      'DNP, altura de montagem, aro, ponte e diagonal maior',
      'Ficha clínica com o histórico de receitas do cliente',
    ],
    imagem: '/img/landing/nova-os.webp',
    alt: 'Etapa de receita da nova ordem de serviço com a grade de graus de longe e perto',
  },
  {
    etiqueta: 'Tabela de lentes',
    titulo: 'Preço certo em cada venda, inclusive no meio par',
    texto: 'A tabela de lentes reúne laboratório, tipo, índice de refração e tratamento. O valor entra na OS automaticamente — e, quando o cliente leva uma lente só, o meio par é calculado pelo percentual definido pela gestão.',
    itens: [
      'Preço de custo visível apenas para a gestão',
      'Filiais usam a tabela da matriz sem poder alterá-la',
      'Importação de tabela de fornecedor colando as linhas',
    ],
    imagem: '/img/landing/lentes.webp',
    alt: 'Tabela de lentes do RETSYS com preços do par e do meio par',
  },
  {
    etiqueta: 'Gestão da loja',
    titulo: 'Os números da ótica sem montar planilha',
    texto: 'Faturamento do dia e do mês, entregas atrasadas, armações com estoque baixo e comissões da equipe na tela inicial do gestor.',
    itens: [
      'Fechamento de caixa por período, pronto para imprimir',
      'Comissão por vendedor com fechamento mensal',
      'Venda rápida no balcão com cupom de 80 mm',
    ],
    imagem: '/img/landing/ordens.webp',
    alt: 'Lista de ordens de serviço com indicadores, filtros e situação de cada OS',
  },
]

const pagamentos = [
  { titulo: 'Pix na tela com baixa automática', texto: 'O QR Code aparece no balcão; quando o cliente paga, a OS ou a parcela já fica quitada.' },
  { titulo: 'Link de pagamento pelo WhatsApp', texto: 'Cobre sinal ou saldo à distância, com Pix ou cartão parcelado em até 12x.' },
  { titulo: 'Maquininha Point integrada', texto: 'O valor vai direto para a maquininha do balcão, sem digitar e sem erro de troco.' },
  { titulo: 'Sem taxa do RETSYS', texto: 'A ótica paga só as tarifas que já tem com o Mercado Pago. Sem Mercado Pago? Gere Pix pela própria chave da loja, de graça.' },
]

const rede = [
  { titulo: 'Dados separados por loja', texto: 'Cada ótica vê apenas os próprios clientes, OS e vendas. O isolamento é garantido pelo próprio sistema, não por cuidado de quem usa.' },
  { titulo: 'Acesso por função', texto: 'Vendedor no balcão, gestor da loja e proprietário da rede: cada um acessa só o que a função permite.' },
  { titulo: 'Proprietário com visão da rede', texto: 'Troque de loja em um clique e acompanhe o resultado de matriz e filiais.' },
  { titulo: 'Relacionamento com o cliente', texto: 'Aniversariantes, retorno anual para novo exame e pós-venda, com mensagens prontas para enviar.' },
]
</script>
