import { useEffect, useRef, useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import {
  ChevronsUpDown,
  Contact,
  KeyRound,
  LayoutTemplate,
  LogOut,
  Megaphone,
  Package,
  Users,
  type LucideIcon,
} from 'lucide-react'
import { useAuth } from '../../auth/useAuth'
import { menuForRoles } from '../../domain/roles'
import { Avatar, Brand } from '../../components/Brand'
import { ChangePasswordDialog } from './ChangePasswordDialog'

const ICONS: Record<string, LucideIcon> = {
  '/admin/leads': Contact,
  '/admin/campaigns': Megaphone,
  '/admin/landings': LayoutTemplate,
  '/admin/products': Package,
  '/admin/users': Users,
}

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
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && setMenuOpen(false)
    document.addEventListener('mousedown', close)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', close)
      document.removeEventListener('keydown', onKey)
    }
  }, [menuOpen])

  if (!session) return null
  const { user } = session
  const items = menuForRoles(user.roles)
  const fullName = `${user.name} ${user.lastName}`.trim() || user.userName

  return (
    <div className="admin-shell">
      <aside className="sidebar">
        <Brand />
        <nav aria-label="Secciones">
          {items.map((i) => {
            const Icon = ICONS[i.to] ?? Contact
            return (
              <NavLink key={i.to} to={i.to} className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                <Icon size={18} aria-hidden="true" />
                {i.label}
              </NavLink>
            )
          })}
        </nav>
        <div className="user-menu" ref={menuRef}>
          <button aria-haspopup="menu" aria-expanded={menuOpen} onClick={() => setMenuOpen((o) => !o)}>
            <Avatar name={fullName} />
            <span className="who">
              <strong>{fullName}</strong>
              <span>{user.roles.join(', ')}</span>
            </span>
            <ChevronsUpDown size={16} aria-hidden="true" className="muted" />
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
                <KeyRound size={16} aria-hidden="true" />
                Cambiar contraseña
              </button>
              <button
                role="menuitem"
                onClick={() => {
                  logout()
                  navigate('/admin/login', { replace: true })
                }}
              >
                <LogOut size={16} aria-hidden="true" />
                Cerrar sesión
              </button>
            </div>
          )}
        </div>
      </aside>
      <div className="admin-main">
        <main className="page">
          <Outlet />
        </main>
      </div>
      {changingPassword && <ChangePasswordDialog onClose={() => setChangingPassword(false)} />}
    </div>
  )
}
