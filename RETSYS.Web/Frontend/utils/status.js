// Rótulos legíveis para os códigos de status vindos do backend (OS, laboratório, comissões, WhatsApp).
// Use sempre que um status for exibido ao usuário: {{ rotuloStatus(os.status) }}
const ROTULOS = {
  // Ordem de serviço
  EM_ABERTO: 'Em aberto',
  CONFIRMADA: 'Confirmada',
  AGUARDANDO_LENTE: 'Aguardando lente',
  EM_LABORATORIO: 'No laboratório',
  EM_MONTAGEM: 'Em montagem',
  PRONTA: 'Pronta',
  PRONTO: 'Pronta',
  ENTREGUE: 'Entregue',
  CANCELADO: 'Cancelada',
  CANCELADA: 'Cancelada',
  // Laboratório
  BALCAO: 'Aguardando envio',
  LABORATORIO_EXTERNO: 'Laboratório externo',
  PRONTO_RETIRADA: 'Pronto para retirada',
  // Comissões / fechamentos
  PENDENTE: 'Pendente',
  ABERTO: 'Aberto',
  FECHADO: 'Fechado',
  PAGO: 'Pago',
  // Vendas
  CONCLUIDA: 'Concluída',
  // Fila de WhatsApp
  ENVIADA: 'Enviada',
  FALHA: 'Falha',
  // Cobranças eletrônicas
  APROVADA: 'Aprovada',
  RECUSADA: 'Recusada',
  EXPIRADA: 'Expirada',
  ESTORNADA: 'Estornada',
}

export function rotuloStatus(codigo) {
  if (codigo === null || codigo === undefined || codigo === '') return '—'
  const chave = String(codigo).trim().toUpperCase()
  if (ROTULOS[chave]) return ROTULOS[chave]
  const texto = chave.replace(/_/g, ' ').toLowerCase()
  return texto.charAt(0).toUpperCase() + texto.slice(1)
}
