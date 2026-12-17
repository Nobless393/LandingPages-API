export type Role = 'Admin' | 'Manager' | 'Designer' | 'Agent'
export type Action = 'viewAllLeads' | 'assignLeads' | 'editContent' | 'viewOwnLeads' | 'manageUsers'

// Mismo reparto que las políticas de la API (Contracts/Common/Constants/Policies.cs).
const ALLOWED: Record<Action, Role[]> = {
  viewAllLeads: ['Admin', 'Manager'],
  assignLeads: ['Admin', 'Manager'],
  editContent: ['Admin', 'Manager', 'Designer'],
  viewOwnLeads: ['Admin', 'Manager', 'Designer', 'Agent'],
  manageUsers: ['Admin', 'Manager'],
}

export const can = (roles: string[], action: Action) => roles.some((r) => (ALLOWED[action] as string[]).includes(r))

export type MenuItem = { to: string; label: string }

export function menuForRoles(roles: string[]): MenuItem[] {
  const items: MenuItem[] = []
  if (can(roles, 'viewAllLeads')) items.push({ to: '/admin/leads', label: 'Leads' })
  else if (roles.includes('Agent')) items.push({ to: '/admin/leads', label: 'Mis leads' })
  if (can(roles, 'editContent')) {
    items.push(
      { to: '/admin/campaigns', label: 'Campañas' },
      { to: '/admin/landings', label: 'Landings' },
      { to: '/admin/products', label: 'Productos' },
    )
  }
  if (can(roles, 'manageUsers')) items.push({ to: '/admin/users', label: 'Usuarios' })
  return items
}

// Gestión de usuarios: mismas reglas que la API (AuthService). El Admin asigna cualquier rol;
// un Manager solo crea y edita usuarios con rol Agent.
export function assignableRoles<T extends { normalizedName: string }>(myRoles: string[], all: T[]): T[] {
  if (myRoles.includes('Admin')) return all
  if (myRoles.includes('Manager')) return all.filter((r) => r.normalizedName === 'Agent')
  return []
}

export function canEditUser(myRoles: string[], targetRoles: string[]): boolean {
  if (myRoles.includes('Admin')) return true
  return myRoles.includes('Manager') && targetRoles.length > 0 && targetRoles.every((r) => r === 'Agent')
}
