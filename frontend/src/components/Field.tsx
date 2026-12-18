import { useQuery } from '@tanstack/react-query'
import { getCities, getCountries, getIdTypes } from '../api/endpoints'
import type { CatalogItem } from '../api/types'
import type { FormField } from '../domain/formSchema'

export type FieldValue = string | boolean

type Props = {
  field: FormField
  value: FieldValue
  error?: string
  onChange: (v: FieldValue, displayText?: string) => void
  /** Valor del campo de país del mismo formulario (para el campo ciudad). */
  countryId?: string
  preview?: boolean
  idPrefix: string
}

const INPUT_TYPES: Partial<Record<FormField['type'], string>> = {
  text: 'text',
  email: 'email',
  tel: 'tel',
  number: 'number',
}

function useCatalog(type: FormField['type'], countryId: string | undefined, enabled: boolean) {
  return useQuery<CatalogItem[]>({
    queryKey: ['catalog', type, type === 'city' ? countryId : null],
    queryFn: () => (type === 'country' ? getCountries() : type === 'city' ? getCities(countryId!) : getIdTypes()),
    enabled: enabled && (type !== 'city' || !!countryId),
    staleTime: 60 * 60 * 1000,
  })
}

export function Field({ field, value, error, onChange, countryId, preview, idPrefix }: Props) {
  const id = `${idPrefix}-${field.name}`
  const isCatalog = field.type === 'country' || field.type === 'city' || field.type === 'idType'
  const catalog = useCatalog(field.type, countryId, isCatalog && !preview)
  const errorId = error ? `${id}-error` : undefined
  const common = {
    id,
    name: field.name,
    'aria-invalid': error ? true : undefined,
    'aria-describedby': errorId,
  }

  const label = (
    <label htmlFor={id}>
      {field.label}
      {field.required && <span className="req" aria-hidden="true"> *</span>}
    </label>
  )

  let control
  if (field.type === 'checkbox') {
    return (
      <div className="field field-check">
        <input {...common} type="checkbox" checked={value === true} onChange={(e) => onChange(e.target.checked)} />
        {label}
        {error && <p className="field-error" id={errorId}>{error}</p>}
      </div>
    )
  } else if (field.type === 'textarea') {
    control = <textarea {...common} rows={4} value={String(value)} onChange={(e) => onChange(e.target.value)} />
  } else if (field.type === 'select' || isCatalog) {
    const options: CatalogItem[] =
      field.type === 'select'
        ? (field.options ?? []).map((o) => ({ id: o, value: o }))
        : preview
          ? [{ id: 'ejemplo', value: 'Opción de ejemplo' }]
          : (catalog.data ?? [])
    const disabled = field.type === 'city' && !preview && !countryId
    control = (
      <select
        {...common}
        value={String(value)}
        disabled={disabled}
        onChange={(e) => onChange(e.target.value, e.target.selectedOptions[0]?.text)}
      >
        <option value="">{disabled ? 'Elige primero un país' : catalog.isLoading ? 'Cargando…' : 'Selecciona…'}</option>
        {options.map((o) => (
          <option key={o.id} value={o.id}>
            {o.value}
          </option>
        ))}
      </select>
    )
  } else {
    control = (
      <input {...common} type={INPUT_TYPES[field.type] ?? 'text'} value={String(value)} onChange={(e) => onChange(e.target.value)} />
    )
  }

  return (
    <div className="field">
      {label}
      {control}
      {catalog.isError && <p className="field-error">No se pudo cargar la lista.</p>}
      {error && <p className="field-error" id={errorId}>{error}</p>}
    </div>
  )
}
