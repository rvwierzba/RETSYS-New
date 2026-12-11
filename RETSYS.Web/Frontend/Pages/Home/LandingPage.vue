<template>
  <div class="min-h-screen bg-white flex flex-col justify-between">

    <header class="border-b border-slate-200 bg-white">
      <div class="w-full max-w-5xl mx-auto px-6 py-4 flex items-center justify-between">
        <span class="text-xl font-semibold text-slate-900">RETSYS</span>
        <nav class="flex items-center gap-5">
          <a 
            href="https://wa.me/5511950798396?text=Olá!%20Gostaria%20de%20suporte%20no%20painel%20da%20RET%20SYS." 
            target="_blank" 
            class="text-sm text-slate-600 hover:text-slate-900 transition-colors"
          >
            Suporte
          </a>
          <Link href="/login" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded transition-colors">
            Entrar
          </Link>
        </nav>
      </div>
    </header>

    <main class="w-full max-w-5xl mx-auto px-6 py-12 md:py-16 flex-grow space-y-12">

      <section class="max-w-2xl space-y-4">
        <h1 class="text-3xl font-semibold text-slate-900">
          Sistema de gestão para óticas
        </h1>
        <p class="text-base text-slate-600 leading-relaxed">
          Cadastro de clientes e receitas, ordens de serviço, acompanhamento do laboratório, vendas no balcão,
          carnê, caixa e comissão de vendedores. Tudo no navegador, com acesso por usuário e função.
        </p>
        <div class="flex flex-col sm:flex-row gap-3 pt-2">
          <Link href="/login" class="bg-marca-700 hover:bg-marca-800 text-white text-sm font-medium px-4 py-2 rounded text-center transition-colors">
            Acessar minha conta
          </Link>
          <a 
            href="https://wa.me/5500000000000?text=Olá!%20Gostaria de falar com o time RETSYS." 
            target="_blank" 
            class="bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 text-sm font-medium px-4 py-2 rounded text-center transition-colors"
          >
            Falar com a equipe
          </a>
        </div>
      </section>

      <section class="border-t border-slate-200 pt-8">
        <h2 class="text-base font-semibold text-slate-900 mb-4">O que o sistema faz</h2>
        <dl class="grid grid-cols-1 sm:grid-cols-2 gap-x-10 gap-y-4 text-sm">
          <div>
            <dt class="font-medium text-slate-900">Receitas e ficha clínica</dt>
            <dd class="text-slate-600">Graus, adição e DNP do cliente, com leitura da receita por foto.</dd>
          </div>
          <div>
            <dt class="font-medium text-slate-900">Ordens de serviço e laboratório</dt>
            <dd class="text-slate-600">Da emissão da OS à entrega, com o status de cada etapa.</dd>
          </div>
          <div>
            <dt class="font-medium text-slate-900">Vendas, carnê e PIX</dt>
            <dd class="text-slate-600">Venda no balcão, parcelamento em carnê e cobrança via PIX.</dd>
          </div>
          <div>
            <dt class="font-medium text-slate-900">Caixa e comissões</dt>
            <dd class="text-slate-600">Fechamento do dia e comissão calculada por vendedor.</dd>
          </div>
          <div>
            <dt class="font-medium text-slate-900">Usuários e permissões</dt>
            <dd class="text-slate-600">Cada funcionário acessa só o que a função dele permite.</dd>
          </div>
          <div>
            <dt class="font-medium text-slate-900">Música ambiente</dt>
            <dd class="text-slate-600">Player do Spotify integrado ao sistema da loja.</dd>
          </div>
        </dl>
      </section>
    </main>

    <footer class="border-t border-slate-200 py-6 text-center text-xs text-slate-600">
      <p>&copy; 2026 RETSYS. Todos os direitos reservados.</p>
    </footer>

  </div>
</template>

<script setup>
import { Link } from '@inertiajs/vue3'
</script>