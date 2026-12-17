import { useEffect, useRef, useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import { menuForRoles } from '../../domain/roles'
import { ChangePasswordDialog } from './ChangePasswordDialog'

export function AdminLayout() {
  const { session, logout } = useAuth()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)
  const [changingPassword, setChangingPassword] = useState(false)
  const menuRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!menuOpen) return
    const close = (e: MouseEvent) => {
      if (!menuRef.current?.contains(e.target as Node)) setMenuOpen(false)
    }
    document.addEventListener('mousedown', close)
    return () => document.removeEventListener('mousedown', close)
  }, [menuOpen])

  if (!session) return null
  const { user } = session
  const items = menuForRoles(user.roles)

  return (
    <div className="admin-shell">
      <aside className="sidebar">
        <div className="brand">LandingPages</div>
        <nav aria-label="Secciones">
          {items.map((i) => (
            <NavLink key={i.to} to={i.to} className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
              {i.label}
            </NavLink>
          ))}
        </nav>
      </aside>
      <div className="admin-main">
        <header className="topbar">
          <div className="user-menu" ref={menuRef}>
            <button className="btn btn-ghost" aria-haspopup="menu" aria-expanded={menuOpen} onClick={() => setMenuOpen((o) => !o)}>
              {user.name} {user.lastName} <span className="muted">· {user.roles.join(', ')}</span>
            </button>
            {menuOpen && (
              <div className="dropdown" role="menu">
                <button
                  role="menuitem"
                  onClick={() => {
                    setMenuOpen(false)
                    setChangingPassword(true)
                  }}
                >
                  Cambiar contraseña
                </button>
                <button
                  role="menuitem"
                  onClick={() => {
                    logout()
                    navigate('/admin/login', { replace: true })
                  }}
                >
                  Cerrar sesión
                </button>
              </div>
            )}
          </div>
        </header>
        <main className="page">
          <Outlet />
        </main>
      </div>
      {changingPassword && <ChangePasswordDialog onClose={() => setChangingPassword(false)} />}
    </div>
  )
}
