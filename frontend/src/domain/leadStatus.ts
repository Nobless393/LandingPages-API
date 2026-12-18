// Copia de LandingPages.Domain/Entities/LeadStatus.cs. Solo sirve para mostrar opciones:
// la API es quien valida de verdad cada transición.

export const LEAD_STATUS: Record<number, string> = {
  1: 'Nuevo',
  2: 'En seguimiento',
  3: 'Interesado',
  4: 'Propuesta enviada',
  5: 'Negociación',
  6: 'Cerrado - ganado',
  7: 'Cerrado - perdido',
  8: 'Contactar nuevamente',
}

const IDS = Object.keys(LEAD_STATUS).map(Number)

export const isClosed = (id: number) => id === 6 || id === 7

export function canTransition(current: number, next: number): boolean {
  if (!(current in LEAD_STATUS) || !(next in LEAD_STATUS) || current === next) return false
  if (isClosed(current) || next === 1) return false
  switch (current) {
    case 1:
    case 2:
    case 3:
    case 8:
      return true
    case 4:
      return [5, 6, 7, 8].includes(next)
    case 5:
      return [6, 7, 8].includes(next)
    default:
      return false
  }
}

export const allowedNextStatuses = (current: number) => IDS.filter((n) => canTransition(current, n))
