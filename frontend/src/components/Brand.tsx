import { Target } from 'lucide-react'
import { initials } from '../domain/initials'

/** Marca de la aplicación: icono + nombre. */
export function Brand({ name = 'LandingPages', className = 'brand' }: { name?: string; className?: string }) {
  return (
    <div className={className}>
      <span className="mark" aria-hidden="true">
        <Target size={17} strokeWidth={2.4} />
      </span>
      <span>{name}</span>
    </div>
  )
}

export function Avatar({ name, large }: { name: string; large?: boolean }) {
  return (
    <span className={`avatar${large ? ' avatar-lg' : ''}`} aria-hidden="true">
      {initials(name)}
    </span>
  )
}
