import { useId, useState, type FormEvent, type ReactNode } from 'react'
import type { FormField } from '../domain/formSchema'
import { Field, type FieldValue } from './Field'

export type FormValues = Record<string, FieldValue>

type Props = {
  fields: FormField[]
  onSubmit: (values: FormValues) => Promise<void> | void
  submitLabel?: string
  disabled?: boolean
  /** Se pinta justo antes del botón (p. ej. la casilla de términos). */
  extra?: ReactNode
  /** Vista previa en el editor: sin llamadas a catálogos y sin enviar. */
  preview?: boolean
}

const CATALOG_TYPES: FormField['type'][] = ['country', 'city', 'idType']
const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

function initialValues(fields: FormField[]): FormValues {
  return Object.fromEntries(fields.map((f) => [f.name, f.type === 'checkbox' ? false : '']))
}

export function validate(fields: FormField[], values: FormValues): Record<string, string> {
  const errors: Record<string, string> = {}
  for (const f of fields) {
    const v = values[f.name]
    const empty = f.type === 'checkbox' ? v !== true : String(v ?? '').trim() === ''
    if (f.required && empty) errors[f.name] = 'Este campo es obligatorio'
    else if (!empty && f.type === 'email' && !EMAIL_RE.test(String(v).trim())) errors[f.name] = 'Correo no válido'
    else if (!empty && f.type === 'number' && Number.isNaN(Number(v))) errors[f.name] = 'Debe ser un número'
  }
  return errors
}

export function DynamicForm({ fields, onSubmit, submitLabel = 'Enviar', disabled, extra, preview }: Props) {
  const idPrefix = useId()
  const [values, setValues] = useState<FormValues>(() => initialValues(fields))
  const [errors, setErrors] = useState<Record<string, string>>({})
  // Texto visible de los campos de catálogo: se envía el nombre ("España"), no el código.
  const [labels, setLabels] = useState<Record<string, string>>({})
  const [submitting, setSubmitting] = useState(false)

  const countryField = fields.find((f) => f.type === 'country')
  const countryId = countryField ? String(values[countryField.name] ?? '') : undefined

  function set(field: FormField, v: FieldValue, displayText?: string) {
    if (CATALOG_TYPES.includes(field.type)) setLabels((prev) => ({ ...prev, [field.name]: v ? (displayText ?? String(v)) : '' }))
    setValues((prev) => {
      const next = { ...prev, [field.name]: v }
      // Al cambiar de país, la ciudad elegida deja de valer.
      if (field.type === 'country') fields.filter((f) => f.type === 'city').forEach((c) => (next[c.name] = ''))
      return next
    })
    setErrors((prev) => ({ ...prev, [field.name]: '' }))
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (preview) return
    const errs = validate(fields, values)
    setErrors(errs)
    if (Object.values(errs).some(Boolean)) return
    const clean: FormValues = Object.fromEntries(
      fields.map((f) => {
        const v = values[f.name]
        if (CATALOG_TYPES.includes(f.type)) return [f.name, v ? (labels[f.name] ?? String(v)) : '']
        return [f.name, typeof v === 'string' ? v.trim() : v]
      }),
    )
    setSubmitting(true)
    try {
      await onSubmit(clean)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <form className="dynamic-form" onSubmit={handleSubmit} noValidate>
      {fields.map((f) => (
        <Field
          key={f.name}
          field={f}
          value={values[f.name] ?? ''}
          error={errors[f.name]}
          onChange={(v, text) => set(f, v, text)}
          countryId={f.type === 'city' ? countryId : undefined}
          preview={preview}
          idPrefix={idPrefix}
        />
      ))}
      {extra}
      <button className="btn btn-primary" type="submit" disabled={preview || disabled || submitting}>
        {submitting ? 'Enviando…' : submitLabel}
      </button>
    </form>
  )
}
