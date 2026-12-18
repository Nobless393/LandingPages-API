// Usuarios que crea la API con los datos de ejemplo (DemoDataSeeder, solo en Development).
export const DEMO_PASSWORD = 'Demo-1234!'

export const DEMO_USERS = [
  {
    userName: 'manager.demo',
    role: 'Manager',
    sees: 'Todos los leads, reparto a asesores, contenido y su equipo de asesores.',
  },
  {
    userName: 'disenadora.demo',
    role: 'Designer',
    sees: 'Productos, campañas y landings. No ve leads.',
  },
  {
    userName: 'asesor1.demo',
    role: 'Agent',
    sees: 'Solo sus leads asignados y su historial.',
  },
  {
    userName: 'asesor2.demo',
    role: 'Agent',
    sees: 'Otro asesor, con leads de otras campañas.',
  },
] as const

/** Los atajos de la demo solo se muestran en desarrollo (npm run dev), nunca en el build publicado. */
export const SHOW_DEMO_HINTS = import.meta.env.DEV
