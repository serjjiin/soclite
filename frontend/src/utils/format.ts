// Formata uma data ISO (UTC) para o locale pt-BR. Retorna '—' para valores nulos.
export function formatDate(iso: string | null): string {
  if (!iso) return '—'
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('pt-BR')
}
