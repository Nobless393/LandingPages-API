// Esquema del formulario de una landing (FormDefinitionJson). La API guarda texto libre;
// este es el formato que entiende el frontend. Ver docs/superpowers/specs/2026-12-17-frontend-design.md.

export const FIELD_TYPES = [
  'text',
  'email',
  'tel',
  'number',
  'textarea',
  'select',
  'checkbox',
  'country',
  'city',
  'idType',
] as const

export type FieldType = (typeof FIELD_TYPES)[number]

export type FormField = {
  name: string
  label: string
  type: FieldType
  required: boolean
  options?: string[]
}

export const FALLBACK_FIELDS: FormField[] = [
  { name: 'nombre', label: 'Nombre', type: 'text', required: true },
  { name: 'email', label: 'Correo electrónico', type: 'email', required: true },
]

export const DEFAULT_FORM_DEFINITION = JSON.stringify(
  {
    fields: [
      { name: 'nombre', label: 'Nombre', type: 'text', required: true },
      { name: 'email', label: 'Correo electrónico', type: 'email', required: true },
      { name: 'telefono', label: 'Teléfono', type: 'tel' },
      { name: 'mensaje', label: 'Mensaje', type: 'textarea' },
    ],
  },
  null,
  2,
)

function isFieldType(t: unknown): t is FieldType {
  return typeof t === 'string' && (FIELD_TYPES as readonly string[]).includes(t)
}

function toField(raw: unknown, keepLabel = false): FormField | null {
  if (typeof raw === 'string') {
    const name = raw.trim()
    return name ? { name, label: name, type: 'text', required: false } : null
  }
  if (!raw || typeof raw !== 'object') return null
  const o = raw as Record<string, unknown>
  const name = typeof o.name === 'string' ? o.name.trim() : ''
  if (!name) return null
  const field: FormField = {
    name,
    label: typeof o.label === 'string' && (keepLabel || o.label.trim()) ? o.label : name,
    type: isFieldType(o.type) ? o.type : 'text',
    required: o.required === true,
  }
  if (field.type === 'select') {
    field.options = Array.isArray(o.options) ? o.options.map(String) : []
  } else if (keepLabel && Array.isArray(o.options) && o.options.length) {
    // En el editor se conservan las opciones aunque el tipo cambie, para no perderlas al volver a "Lista".
    field.options = o.options.map(String)
  }
  return field
}

/** Lista de campos tal cual (puede estar vacía), o null si el JSON no es válido o no tiene "fields". */
export function parseFieldsStrict(json: string): FormField[] | null {
  let data: unknown
  try {
    data = JSON.parse(json)
  } catch {
    return null
  }
  const rawFields = (data as { fields?: unknown } | null)?.fields
  if (!Array.isArray(rawFields)) return null
  const seen = new Set<string>()
  const fields: FormField[] = []
  for (const raw of rawFields) {
    const f = toField(raw, true)
    if (f && !seen.has(f.name)) {
      seen.add(f.name)
      fields.push(f)
    }
  }
  return fields
}

export function parseFormDefinition(json: string): { fields: FormField[]; error?: string } {
  let data: unknown
  try {
    data = JSON.parse(json)
  } catch {
    return { fields: FALLBACK_FIELDS, error: 'El JSON del formulario no es válido.' }
  }
  const rawFields = (data as { fields?: unknown } | null)?.fields
  if (!Array.isArray(rawFields)) {
    return { fields: FALLBACK_FIELDS, error: 'El JSON debe tener una lista "fields".' }
  }
  const seen = new Set<string>()
  const fields: FormField[] = []
  for (const raw of rawFields) {
    const f = toField(raw)
    if (f && !seen.has(f.name)) {
      seen.add(f.name)
      fields.push(f)
    }
  }
  if (!fields.length) return { fields: FALLBACK_FIELDS, error: 'El formulario no tiene campos válidos.' }
  return { fields }
}

export type ResponseData = { kind: 'object'; entries: [string, string][] } | { kind: 'raw'; text: string }

function display(v: unknown): string {
  if (v === null || v === undefined) return ''
  if (v === true) return 'Sí'
  if (v === false) return 'No'
  if (typeof v === 'object') return JSON.stringify(v)
  return String(v)
}

export function parseResponseData(json: string): ResponseData {
  try {
    const data: unknown = JSON.parse(json)
    if (data && typeof data === 'object' && !Array.isArray(data)) {
      return { kind: 'object', entries: Object.entries(data).map(([k, v]) => [k, display(v)]) }
    }
  } catch {
    /* texto no JSON */
  }
  return { kind: 'raw', text: json ?? '' }
}
