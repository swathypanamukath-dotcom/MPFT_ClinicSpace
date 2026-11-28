import { NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'

/** Header and navigation. The links shown depend on the user's role. */
export function Layout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const handleSignOut = async () => {
    await logout()
    navigate('/login', { replace: true })
  }

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    `rounded px-3 py-2 font-semibold ${isActive ? 'bg-white text-nhs-blue' : 'text-white hover:underline'}`

  return (
    <div className="min-h-screen">
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:p-2 focus:bg-nhs-yellow">
        Skip to main content
      </a>

      <header className="bg-nhs-blue text-white">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-4 py-4">
          <span className="text-xl font-bold">MPFT Clinic Space</span>

          {user && (
            <div className="flex flex-wrap items-center gap-4 text-sm">
              <span>
                {user.fullName} <span className="opacity-80">({user.role})</span>
              </span>
              <button onClick={handleSignOut} className="underline hover:no-underline">Sign out</button>
            </div>
          )}
        </div>

        {user && (
          <nav aria-label="Main" className="bg-nhs-dark-blue">
            <div className="mx-auto flex max-w-5xl gap-2 px-4 py-2">
              {user.role === 'Requester' && (
                <>
                  <NavLink to="/requests" end className={linkClass}>My requests</NavLink>
                  <NavLink to="/requests/new" className={linkClass}>New request</NavLink>
                </>
              )}
              {user.role === 'Admin' && (
                <NavLink to="/admin/requests" className={linkClass}>All requests</NavLink>
              )}
            </div>
          </nav>
        )}
      </header>

      <main id="main" className="mx-auto max-w-5xl px-4 py-8">
        <Outlet />
      </main>
    </div>
  )
}
