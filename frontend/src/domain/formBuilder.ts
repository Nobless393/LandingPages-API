// Lógica pura del editor visual del formulario. Genera el mismo formato que entiende formSchema.ts.
import { FIELD_TYPES, type FieldType, type FormField } from './formSchema'

export const FIELD_TYPE_LABELS: Record<FieldType, string> = {
  text: 'Texto',
  email: 'Correo',
  tel: 'Teléfono',
  number: 'Número',
  textarea: 'Texto largo',
  select: 'Lista de opciones',
  checkbox: 'Casilla',
  country: 'País',
  city: 'Ciudad',
  idType: 'Tipo de documento',
}

/** "¿Año de nacimiento?" → "ano_de_nacimiento". Nunca devuelve una cadena vacía. */
export function slugify(label: string): string {
  const s = label
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '_')
    .replace(/^_+|_+$/g, '')
  if (!s) return 'campo'
  return /^[0-9]/.test(s) ? `campo_${s}` : s
}

export function uniqueName(base: string, taken: string[]): string {
  if (!taken.includes(base)) return base
  let i = 2
  while (taken.includes(`${base}_${i}`)) i++
  return `${base}_${i}`
}

/**
 * Cambia la etiqueta. El nombre interno se regenera solo en campos nuevos: los que ya existían
 * (lockedNames) lo conservan, para que los leads recibidos antes sigan usando la misma clave.
 */
export function relabel(fields: FormField[], index: number, label: string, lockedNames: string[] = []): FormField[] {
  const current = fields[index].name
  const others = fields.filter((_, i) => i !== index).map((f) => f.name)
  const name = lockedNames.includes(current) ? current : uniqueName(slugify(label), others)
  return fields.map((f, i) => (i === index ? { ...f, label, name } : f))
}

export function addFields(fields: FormField[], newOnes: FormField[]): FormField[] {
  const result = [...fields]
  for (const f of newOnes) {
    result.push({ ...f, name: uniqueName(f.name, result.map((x) => x.name)) })
  }
  return result
}

export type Preset = { id: string; label: string; fields: FormField[] }

const field = (name: string, label: string, type: FieldType, required = false): FormField => ({ name, label, type, required })

export const PRESETS: Preset[] = [
  { id: 'nombre', label: 'Nombre', fields: [field('nombre', 'Nombre completo', 'text', true)] },
  { id: 'email', label: 'Correo', fields: [field('email', 'Correo electrónico', 'email', true)] },
  { id: 'telefono', label: 'Teléfono', fields: [field('telefono', 'Teléfono', 'tel')] },
  { id: 'ubicacion', label: 'País y ciudad', fields: [field('pais', 'País', 'country'), field('ciudad', 'Ciudad', 'city')] },
  { id: 'documento', label: 'Documento', fields: [field('tipo_documento', 'Tipo de documento', 'idType')] },
  { id: 'mensaje', label: 'Mensaje', fields: [field('mensaje', 'Mensaje', 'textarea')] },
  { id: 'novedades', label: 'Acepto novedades', fields: [field('novedades', 'Acepto recibir novedades', 'checkbox')] },
]

export function presetUsed(preset: Preset, fields: FormField[]): boolean {
  return preset.fields.some((p) => fields.some((f) => f.name === p.name))
}

export type BuilderErrors = { general?: string; byIndex: Record<number, string> }

export function validateBuilder(fields: FormField[]): BuilderErrors {
  const errors: BuilderErrors = { byIndex: {} }
  if (!fields.length) return { ...errors, general: 'Añade al menos un campo' }
  fields.forEach((f, i) => {
    if (!f.label.trim()) errors.byIndex[i] = 'Escribe una etiqueta'
    else if (f.type === 'select' && !(f.options ?? []).some((o) => o.trim())) errors.byIndex[i] = 'Añade al menos una opción'
  })
  if (fields.some((f) => f.type === 'city') && !fields.some((f) => f.type === 'country'))
    errors.general = 'El campo Ciudad necesita un campo País'
  return errors
}

export const hasBuilderErrors = (e: BuilderErrors) => !!e.general || Object.keys(e.byIndex).length > 0

export function serializeFields(fields: FormField[]): string {
  return JSON.stringify(
    {
      fields: fields.map((f) => ({
        name: f.name,
        label: f.label,
        type: f.type,
        required: f.required,
        ...(f.type === 'select'
          ? { options: (f.options ?? []).filter((o) => o.trim()) }
          : f.options?.length
            ? { options: f.options }
            : {}),
      })),
    },
    null,
    2,
  )
}

const KNOWN_KEYS = ['name', 'label', 'type', 'required', 'options']

/** Partes de un JSON válido que el editor visual no conserva (para avisar antes de usarlo). */
export function findUnsupported(json: string): string[] {
  let data: unknown
  try {
    data = JSON.parse(json)
  } catch {
    return []
  }
  const raw = (data as { fields?: unknown } | null)?.fields
  if (!Array.isArray(raw)) return []
  const out = new Set<string>()
  let unnamed = false
  for (const item of raw) {
    if (typeof item === 'string') {
      if (!item.trim()) unnamed = true
      continue
    }
    if (!item || typeof item !== 'object') {
      unnamed = true
      continue
    }
    const o = item as Record<string, unknown>
    if (typeof o.name !== 'string' || !o.name.trim()) unnamed = true
    if (o.type !== undefined && !(FIELD_TYPES as readonly unknown[]).includes(o.type)) out.add(`tipo "${String(o.type)}"`)
    Object.keys(o).filter((k) => !KNOWN_KEYS.includes(k)).forEach((k) => out.add(`propiedad "${k}"`))
  }
  const list = [...out]
  if (unnamed) list.push('campos sin "name"')
  return list
}
