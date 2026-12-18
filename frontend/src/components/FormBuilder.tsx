import { useState } from 'react'
import { FIELD_TYPES, type FieldType, type FormField } from '../domain/formSchema'
import {
  addFields,
  FIELD_TYPE_LABELS,
  PRESETS,
  presetUsed,
  relabel,
  validateBuilder,
} from '../domain/formBuilder'

type Props = { fields: FormField[]; onChange: (fields: FormField[]) => void; lockedNames?: string[] }

function OptionsEditor({ field, index, onChange }: { field: FormField; index: number; onChange: (o: string[]) => void }) {
  const [draft, setDraft] = useState('')
  const options = field.options ?? []
  function add() {
    const v = draft.trim()
    if (v && !options.includes(v)) onChange([...options, v])
    setDraft('')
  }
  return (
    <div className="fb-options">
      {options.map((o, k) => (
        <span className="chip" key={k}>
          {o}
          <button type="button" aria-label={`Quitar opción ${o}`} onClick={() => onChange(options.filter((_, j) => j !== k))}>
            ×
          </button>
        </span>
      ))}
      <input
        aria-label={`Nueva opción del campo ${index + 1}`}
        placeholder="Nueva opción y Enter"
        value={draft}
        onChange={(e) => setDraft(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') {
            e.preventDefault()
            add()
          }
        }}
      />
      <button type="button" className="btn btn-small" onClick={add} disabled={!draft.trim()}>
        Añadir
      </button>
    </div>
  )
}

export function FormBuilder({ fields, onChange, lockedNames = [] }: Props) {
  const errors = validateBuilder(fields)
  const update = (i: number, patch: Partial<FormField>) => onChange(fields.map((f, j) => (j === i ? { ...f, ...patch } : f)))
  const move = (i: number, d: -1 | 1) => {
    const next = [...fields]
    ;[next[i], next[i + d]] = [next[i + d], next[i]]
    onChange(next)
  }

  function changeType(i: number, type: FieldType) {
    // Las opciones se conservan aunque el tipo cambie: si se vuelve a "Lista", siguen ahí.
    update(i, { type, options: type === 'select' ? (fields[i].options ?? []) : fields[i].options })
  }

  return (
    <div className="form-builder">
      <div className="fb-presets" role="group" aria-label="Añadir campos">
        {PRESETS.map((p) => (
          <button key={p.id} type="button" className="btn btn-small" disabled={presetUsed(p, fields)} onClick={() => onChange(addFields(fields, p.fields))}>
            + {p.label}
          </button>
        ))}
        <button
          type="button"
          className="btn btn-small btn-ghost-primary"
          onClick={() => onChange(addFields(fields, [{ name: 'nuevo_campo', label: 'Nuevo campo', type: 'text', required: false }]))}
        >
          + Campo en blanco
        </button>
      </div>

      {errors.general && <p className="field-error fb-general">{errors.general}</p>}

      <ol className="fb-list" aria-label="Campos del formulario">
        {fields.map((f, i) => {
          const name = f.label || `campo ${i + 1}`
          return (
            <li key={i} className={`fb-row${errors.byIndex[i] ? ' fb-row-error' : ''}`}>
              <div className="fb-move">
                <button type="button" aria-label={`Subir ${name}`} disabled={i === 0} onClick={() => move(i, -1)}>
                  ↑
                </button>
                <button type="button" aria-label={`Bajar ${name}`} disabled={i === fields.length - 1} onClick={() => move(i, 1)}>
                  ↓
                </button>
              </div>
              <div className="fb-main">
                <div className="fb-line">
                  <input
                    className="fb-label"
                    aria-label={`Etiqueta del campo ${i + 1}`}
                    value={f.label}
                    onChange={(e) => onChange(relabel(fields, i, e.target.value, lockedNames))}
                  />
                  <select aria-label={`Tipo del campo ${i + 1}`} value={f.type} onChange={(e) => changeType(i, e.target.value as FieldType)}>
                    {FIELD_TYPES.map((t) => (
                      <option key={t} value={t}>
                        {FIELD_TYPE_LABELS[t]}
                      </option>
                    ))}
                  </select>
                  <label className="fb-required">
                    <input
                      type="checkbox"
                      aria-label={`Obligatorio: ${name}`}
                      checked={f.required}
                      onChange={(e) => update(i, { required: e.target.checked })}
                    />
                    Obligatorio
                  </label>
                  <button type="button" className="btn btn-small btn-danger-ghost" aria-label={`Eliminar ${name}`} onClick={() => onChange(fields.filter((_, j) => j !== i))}>
                    Eliminar
                  </button>
                </div>
                <code className="fb-name muted small">
                  {f.name}
                  {lockedNames.includes(f.name) && ' · nombre fijo (ya usado en leads)'}
                </code>
                {f.type === 'select' && <OptionsEditor key={f.name} field={f} index={i} onChange={(options) => update(i, { options })} />}
                {errors.byIndex[i] && <p className="field-error">{errors.byIndex[i]}</p>}
              </div>
            </li>
          )
        })}
      </ol>
    </div>
  )
}
