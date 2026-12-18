import { parseResponseData } from '../../domain/formSchema'
import type { UserResponse } from '../../api/types'

const NAME_KEYS = ['nombre', 'name', 'nombres', 'nombrecompleto', 'fullname']
const CONTACT_KEYS = ['email', 'correo', 'telefono', 'phone', 'celular']

/** Nombre y contacto del lead a partir de los datos del formulario, sea cual sea su forma. */
export function leadSummary(json: string): { name: string; contact: string } {
  const data = parseResponseData(json)
  if (data.kind === 'raw') return { name: data.text.slice(0, 60) || 'Sin datos', contact: '' }
  const find = (keys: string[]) => data.entries.find(([k, v]) => keys.includes(k.toLowerCase()) && v)?.[1] ?? ''
  const name = find(NAME_KEYS) || data.entries.find(([, v]) => v)?.[1] || 'Sin nombre'
  return { name, contact: find(CONTACT_KEYS) }
}

const EMAIL_KEYS = ['email', 'correo', 'correoelectronico']
const PHONE_KEYS = ['telefono', 'teléfono', 'phone', 'celular', 'movil', 'móvil']

/** Correo y teléfono del lead, para los botones de contacto. Solo se devuelven si parecen válidos. */
export function leadContacts(json: string): { email: string; phone: string } {
  const data = parseResponseData(json)
  if (data.kind === 'raw') return { email: '', phone: '' }
  const find = (keys: string[]) => data.entries.find(([k, v]) => keys.includes(k.toLowerCase()) && v)?.[1]?.trim() ?? ''
  const email = find(EMAIL_KEYS)
  const phone = find(PHONE_KEYS)
  return {
    email: /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) ? email : '',
    phone: /^\+?[\d\s().-]{6,}$/.test(phone) ? phone : '',
  }
}

export function userLabel(u: Pick<UserResponse, 'name' | 'lastName' | 'userName'>): string {
  return `${u.name} ${u.lastName}`.trim() || u.userName
}

export function formatDate(iso: string | null | undefined): string {
  if (!iso) return ''
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? '' : d.toLocaleString('es-ES', { dateStyle: 'medium', timeStyle: 'short' })
}
