import { Link } from 'react-router-dom'
import { Brand } from '../../components/Brand'
import { DEMO_PASSWORD, DEMO_USERS } from '../../domain/demo'

export function HomePage() {
  return (
    <div className="home">
      <main className="home-intro">
        <Brand />
        <h1 style={{ marginTop: '2rem' }}>LandingPages: de la landing al cierre del lead.</h1>
        <p className="lead">
          Publica páginas de captación con su propio formulario, recibe cada contacto en el panel y repártelo entre tu
          equipo para seguirlo hasta cerrar la venta.
        </p>
        <div className="home-actions">
          <Link className="btn btn-primary" to="/admin">
            Ir al panel
          </Link>
          <Link className="btn" to="/l/Ingles">
            Ver una landing de ejemplo
          </Link>
        </div>
        <ol className="home-flow">
          <li>
            <span className="step">1</span>Un diseñador crea la landing y su formulario.
          </li>
          <li>
            <span className="step">2</span>El visitante deja sus datos y se guarda como lead.
          </li>
          <li>
            <span className="step">3</span>Un manager lo asigna a un asesor de la campaña.
          </li>
          <li>
            <span className="step">4</span>El asesor registra cada gestión hasta ganarlo o perderlo.
          </li>
        </ol>
      </main>

      <aside className="home-demo" aria-label="Usuarios de ejemplo">
        <h2>Pruébalo con los datos de ejemplo</h2>
        <p>
          Al arrancar la API en Development con una base de datos vacía se crean productos, campañas, landings y leads
          de muestra, y estos usuarios. La contraseña de todos es <code>{DEMO_PASSWORD}</code>.
        </p>
        <div className="demo-users">
          {DEMO_USERS.map((u) => (
            <div className="demo-user" key={u.userName}>
              <strong>{u.userName}</strong>
              <code>{u.role}</code>
              <span>{u.sees}</span>
            </div>
          ))}
        </div>
        <p className="demo-note">El administrador es el que configuraste en user-secrets; ve y gestiona todo.</p>
      </aside>
    </div>
  )
}
