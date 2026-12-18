import { LEAD_STATUS } from '../../domain/leadStatus'
import { STATUS_COLOR } from '../../components/Status'

type Props = {
  counts: Record<number, number>
  selected: string
  onSelect: (status: string) => void
}

/** Embudo de leads: cuántos hay en cada estado. Cada tramo filtra la tabla al pulsarlo. */
export function Pipeline({ counts, selected, onSelect }: Props) {
  const ids = Object.keys(LEAD_STATUS).map(Number)
  const total = ids.reduce((sum, id) => sum + (counts[id] ?? 0), 0)
  const won = counts[6] ?? 0
  const closed = won + (counts[7] ?? 0)

  return (
    <section className="card pipeline" aria-label="Embudo de leads">
      <div className="pipeline-head">
        <h2>Embudo</h2>
        <span className="muted small num">
          {total} leads, {closed ? `${Math.round((won / closed) * 100)} % de cierres ganados` : 'sin cierres todavía'}
        </span>
      </div>
      <div className="pipeline-bar" aria-hidden="true">
        {total > 0 &&
          ids
            .filter((id) => counts[id])
            .map((id) => (
              <span
                key={id}
                style={{ flexGrow: counts[id], background: STATUS_COLOR(id) }}
                title={`${LEAD_STATUS[id]}: ${counts[id]}`}
              />
            ))}
      </div>
      <div className="pipeline-legend">
        {ids.map((id) => (
          <button
            key={id}
            type="button"
            aria-pressed={selected === String(id)}
            onClick={() => onSelect(selected === String(id) ? '' : String(id))}
          >
            <span>
              <span className="dot" style={{ background: STATUS_COLOR(id) }} />
              {LEAD_STATUS[id]}
            </span>
            <span className="count">{counts[id] ?? 0}</span>
          </button>
        ))}
      </div>
    </section>
  )
}
