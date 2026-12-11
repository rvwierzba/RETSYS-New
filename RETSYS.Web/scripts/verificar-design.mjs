// Verificador do guia visual (docs/design-system.md).
// Roda antes do `vite build` e FALHA o build se algum componente Vue voltar a usar padrões
// típicos de interface gerada por IA ("AI slop"): emojis como ícone, font-mono/uppercase em rótulos,
// cantos rounded-2xl, cores fora da paleta, blur, gradientes, animações decorativas.
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

const raiz = new URL('../Frontend/', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');

const regras = [
  { nome: 'emoji na interface', re: /[\u{1F300}-\u{1FAFF}\u{2600}-\u{26FF}\u{2700}-\u{27BF}\u{2B50}\u{23F3}\u{231B}\u{2705}\u{274C}]/u, excecao: /[✓×→]/u },
  { nome: 'font-mono', re: /\bfont-mono\b/ },
  { nome: 'tracking-wider/widest', re: /\btracking-(wider|widest)\b/ },
  { nome: 'uppercase', re: /\buppercase\b/ },
  { nome: 'font-black/extrabold', re: /\bfont-(black|extrabold)\b/ },
  { nome: 'texto menor que 12px', re: /\btext-\[(?:[0-9]|1[01])px\]/ },
  { nome: 'rounded-xl/2xl/3xl', re: /\brounded(?:-[tblr]{1,2})?-(xl|2xl|3xl)\b/ },
  { nome: 'cor fora da paleta (use marca/slate/status)', re: /\b(?:bg|text|border|ring|from|to|via|accent|divide|outline|fill|stroke)-(indigo|purple|violet|cyan|teal|fuchsia|pink)-\d/ },
  { nome: 'gradiente', re: /\bbg-gradient-|\bbg-clip-text\b/ },
  { nome: 'backdrop-blur', re: /\bbackdrop-blur/ },
  { nome: 'animação decorativa', re: /\banimate-(pulse|ping|bounce)\b/ },
  { nome: 'escala no hover/clique', re: /\b(?:hover|active|group-hover):scale-/ },
];

function arquivosVue(dir) {
  return readdirSync(dir).flatMap((n) => {
    const p = join(dir, n);
    return statSync(p).isDirectory() ? arquivosVue(p) : p.endsWith('.vue') ? [p] : [];
  });
}

const problemas = [];
for (const arq of arquivosVue(raiz)) {
  const linhas = readFileSync(arq, 'utf8').split(/\r?\n/);
  linhas.forEach((linha, i) => {
    if (linha.includes('design-ok')) return; // escape explícito e justificado na própria linha
    for (const r of regras) {
      const m = linha.match(r.re);
      if (m && !(r.excecao && r.excecao.test(m[0]))) {
        problemas.push(`${relative(raiz, arq)}:${i + 1}  [${r.nome}]  ${linha.trim().slice(0, 110)}`);
      }
    }
  });
}

if (problemas.length) {
  console.error(`\nGuia visual violado (${problemas.length} ocorrência(s)) — ver docs/design-system.md:\n`);
  console.error(problemas.slice(0, 80).join('\n'));
  if (problemas.length > 80) console.error(`... e mais ${problemas.length - 80}`);
  process.exit(1);
}
console.log('Guia visual: OK');
