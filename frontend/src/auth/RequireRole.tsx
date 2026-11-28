import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import type { Role } from '../api/types'
import { Loading } from '../components/Ui'
import { useAuth } from './AuthContext'

/**
 * Hides pages from users who are not signed in, or who have the wrong role.
 * This only controls what the screen shows: the API enforces the same rules,
 * so changing the front end cannot bypass them.
 */
export function RequireRole({ role, children }: { role?: Role; children: ReactNode }) {
  const { user, loading } = useAuth()
  const location = useLocation()

  if (loading) return <Loading />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (role && user.role !== role) return <Navigate to="/" replace />
  return <>{children}</>
}

/** The landing page for each role. */
export function homeFor(role: Role): string {
  return role === 'Admin' ? '/admin/requests' : '/requests'
}
