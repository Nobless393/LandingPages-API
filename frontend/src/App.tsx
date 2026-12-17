import { Link, Navigate, Route, Routes } from 'react-router-dom'
import { LandingPage } from './features/public/LandingPage'
import { AuthProvider } from './auth/AuthProvider'
import { RequireAuth } from './auth/RequireAuth'
import { LoginPage } from './features/admin/LoginPage'
import { AdminLayout } from './features/admin/AdminLayout'
import { AdminHome } from './features/admin/AdminHome'
import { ProductsPage } from './features/products/ProductsPage'
import { CampaignsPage } from './features/campaigns/CampaignsPage'
import { LandingsPage } from './features/landings/LandingsPage'
import { LandingEditor } from './features/landings/LandingEditor'
import { LeadsPage } from './features/leads/LeadsPage'
import { LeadDetailPage } from './features/leads/LeadDetailPage'
import { UsersPage } from './features/users/UsersPage'

function Home() {
  return (
    <main className="home">
      <h1>LandingPages</h1>
      <p>Frontend de la API LandingPages: landings públicas y panel de gestión de leads.</p>
      <Link className="btn btn-primary" to="/admin">
        Ir al panel
      </Link>
    </main>
  )
}

export function AppRoutes() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/l/id/:landingId" element={<LandingPage />} />
        <Route path="/l/:productName" element={<LandingPage />} />

        <Route path="/admin/login" element={<LoginPage />} />
        <Route element={<RequireAuth />}>
          <Route path="/admin" element={<AdminLayout />}>
            <Route index element={<AdminHome />} />
            <Route element={<RequireAuth roles={['Admin', 'Manager', 'Agent']} />}>
              <Route path="leads" element={<LeadsPage />} />
              <Route path="leads/:leadId" element={<LeadDetailPage />} />
            </Route>
            <Route element={<RequireAuth roles={['Admin', 'Manager']} />}>
              <Route path="users" element={<UsersPage />} />
            </Route>
            <Route element={<RequireAuth roles={['Admin', 'Manager', 'Designer']} />}>
              <Route path="products" element={<ProductsPage />} />
              <Route path="campaigns" element={<CampaignsPage />} />
              <Route path="landings" element={<LandingsPage />} />
              <Route path="landings/new" element={<LandingEditor />} />
              <Route path="landings/:landingId" element={<LandingEditor />} />
            </Route>
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </AuthProvider>
  )
}
