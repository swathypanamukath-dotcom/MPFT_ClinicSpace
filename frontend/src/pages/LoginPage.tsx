import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { homeFor } from '../auth/RequireRole'
import { Alert, Button, Card, Field, inputClass } from '../components/Ui'

export function LoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (user) return <Navigate to={homeFor(user.role)} replace />

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    if (!email.trim() || !password) {
      setError('Enter your email address and password.')
      return
    }
    setSubmitting(true)
    try {
      const signedIn = await login(email, password)
      navigate(from ?? homeFor(signedIn.role), { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Sign-in failed. Please try again.')
      setPassword('')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="mx-auto max-w-md">
      <h1 className="mb-2 text-2xl font-bold text-slate-900">Sign in</h1>
      <p className="mb-6 text-slate-600">Use your MPFT Clinic Space account to request or manage clinical space.</p>

      {error && <Alert kind="error">{error}</Alert>}

      <Card>
        <form onSubmit={handleSubmit} noValidate>
          <Field id="email" label="Email address">
            <input
              id="email" type="email" autoComplete="username" value={email}
              onChange={e => setEmail(e.target.value)} className={inputClass(!!error)}
            />
          </Field>
          <Field id="password" label="Password">
            <input
              id="password" type="password" autoComplete="current-password" value={password}
              onChange={e => setPassword(e.target.value)} className={inputClass(!!error)}
            />
          </Field>
          <Button type="submit" disabled={submitting} className="w-full">
            {submitting ? 'Signing in…' : 'Sign in'}
          </Button>
        </form>
      </Card>

      <p className="mt-6 text-sm text-slate-600">
        In a live service, sign-in would use your NHS Microsoft account (Microsoft Entra ID).
      </p>
    </div>
  )
}
