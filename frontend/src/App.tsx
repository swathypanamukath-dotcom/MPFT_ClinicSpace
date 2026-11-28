import { Link, Navigate, Route, Routes } from 'react-router'
import { useAuth } from './auth/AuthContext'
import { RequireRole, homeFor } from './auth/RequireRole'
import { Layout } from './components/Layout'
import { Loading, PageHeading } from './components/Ui'
import { AdminRequestsPage } from './pages/AdminRequestsPage'
import { LoginPage } from './pages/LoginPage'
import { MyRequestsPage } from './pages/MyRequestsPage'
import { NewRequestPage } from './pages/NewRequestPage'
import { RequestDetailPage } from './pages/RequestDetailPage'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/" element={<Home />} />

        <Route path="/requests" element={<RequireRole role="Requester"><MyRequestsPage /></RequireRole>} />
        <Route path="/requests/new" element={<RequireRole role="Requester"><NewRequestPage /></RequireRole>} />
        {/* Both roles: the API decides whether this user may see this request. */}
        <Route path="/requests/:id" element={<RequireRole><RequestDetailPage /></RequireRole>} />

        <Route path="/admin/requests" element={<RequireRole role="Admin"><AdminRequestsPage /></RequireRole>} />

        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  )
}

/** Sends each user to the right starting page for their role. */
function Home() {
  const { user, loading } = useAuth()
  if (loading) return <Loading />
  return <Navigate to={user ? homeFor(user.role) : '/login'} replace />
}

function NotFound() {
  return (
    <>
      <PageHeading>Page not found</PageHeading>
      <p className="mb-4">The page you were looking for does not exist.</p>
      <Link to="/" className="text-nhs-blue underline">Go to the home page</Link>
    </>
  )
}
