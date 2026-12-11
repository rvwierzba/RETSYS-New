/** @type {import('tailwindcss').Config} */
// Guia visual: docs/design-system.md
// - Uma única cor de destaque ("marca"); neutros em slate; cores de status só para status.
// - Fonte Source Sans 3 (auto-hospedada). Sem fontes "tech"/mono na interface.
export default {
  content: [
    "./Views/**/*.cshtml",
    "./Frontend/**/*.vue",
    "./Frontend/**/*.js"
  ],
  theme: {
    extend: {
      fontFamily: {
        sans: ['"Source Sans 3 Variable"', '"Segoe UI"', '"Helvetica Neue"', 'Arial', 'sans-serif'],
      },
      colors: {
        // Petróleo escuro: evolução sóbria do verde-água original da marca
        marca: {
          50: '#f1f6f6',
          100: '#dce9e8',
          200: '#b9d3d1',
          300: '#8bb5b2',
          400: '#5a918d',
          500: '#3b7571',
          600: '#2a605c',
          700: '#214e4b',
          800: '#1b3f3d',
          900: '#163332',
          950: '#0c1f1e',
        },
        // Turquesa do símbolo WO (logo). Uso restrito à identidade: marca "RETSYS" e página inicial.
        logo: {
          50: '#effbf8',
          100: '#d3f4ec',
          300: '#7fe0c9',
          400: '#3fcfb0',
          500: '#1fb597',
          600: '#16937c',
          700: '#157565',
        },
      },
    },
  },
  plugins: [],
}
