import type { ButtonHTMLAttributes, ReactNode } from 'react'
import type { RequestStatus } from '../api/types'

// Small shared building blocks, so every page looks and behaves the same way.

export function PageHeading({ children, action }: { children: ReactNode; action?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
      <h1 className="text-2xl font-bold text-slate-900">{children}</h1>
      {action}
    </div>
  )
}

export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <div className={`rounded-lg border border-slate-200 bg-white p-6 shadow-sm ${className}`}>{children}</div>
}

export function Loading({ label = 'Loading…' }: { label?: string }) {
  return <p role="status" className="py-8 text-center text-slate-600">{label}</p>
}

/** Error or success message, announced to screen readers. */
export function Alert({ kind, children }: { kind: 'error' | 'success' | 'info'; children: ReactNode }) {
  const styles = {
    error: 'border-red-600 bg-red-50 text-red-900',
    success: 'border-green-700 bg-green-50 text-green-900',
    info: 'border-nhs-blue bg-blue-50 text-slate-900',
  }[kind]
  return (
    <div role={kind === 'error' ? 'alert' : 'status'} className={`mb-6 border-l-4 p-4 ${styles}`}>
      {children}
    </div>
  )
}

/** Status shown with text as well as colour, so it does not rely on colour alone. */
export function StatusBadge({ status }: { status: RequestStatus }) {
  const styles: Record<RequestStatus, string> = {
    Submitted: 'bg-amber-100 text-amber-900 ring-amber-300',
    Accepted: 'bg-green-100 text-green-900 ring-green-300',
    Rejected: 'bg-red-100 text-red-900 ring-red-300',
  }
  return (
    <span className={`inline-block rounded-full px-3 py-0.5 text-sm font-semibold ring-1 ${styles[status]}`}>
      {status}
    </span>
  )
}

const buttonStyles = {
  primary: 'bg-nhs-blue text-white hover:bg-nhs-dark-blue',
  secondary: 'border border-slate-400 bg-white text-slate-900 hover:bg-slate-100',
  success: 'bg-green-700 text-white hover:bg-green-800',
  danger: 'bg-red-700 text-white hover:bg-red-800',
}

export function Button({
  variant = 'primary', className = '', ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: keyof typeof buttonStyles }) {
  return (
    <button
      {...props}
      className={`rounded-md px-4 py-2 font-semibold disabled:cursor-not-allowed disabled:opacity-60 ${buttonStyles[variant]} ${className}`}
    />
  )
}

/** Label, hint and error message wired to the input for screen readers. */
export function Field({
  id, label, hint, error, children,
}: { id: string; label: string; hint?: string; error?: string; children: ReactNode }) {
  return (
    <div className="mb-5">
      <label htmlFor={id} className="mb-1 block font-semibold text-slate-900">{label}</label>
      {hint && <p id={`${id}-hint`} className="mb-1 text-sm text-slate-600">{hint}</p>}
      {error && <p id={`${id}-error`} className="mb-1 text-sm font-semibold text-red-700">{error}</p>}
      {children}
    </div>
  )
}

/** Shared input styling; red border when the field has an error. */
export function inputClass(hasError: boolean) {
  return `w-full rounded-md border px-3 py-2 ${hasError ? 'border-red-600 border-2' : 'border-slate-400'}`
}

/** aria-describedby value linking an input to its hint and error. */
export function describedBy(id: string, hint?: string, error?: string) {
  return [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined
}
