import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { api, ApiError } from '../api/client'
import type { CreateRequest, LookupItem } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { Alert, Button, Card, Field, PageHeading, describedBy, inputClass } from '../components/Ui'
import { nowForInput } from '../utils/format'

type Errors = Record<string, string>

const emptyForm: CreateRequest = {
  costCode: '',
  budgetHolderName: '',
  budgetHolderEmail: '',
  buildingId: null,
  startDateTime: null,
  endDateTime: null,
  sinkRequired: null,
  clinicalCouchRequired: null,
  additionalRequirements: '',
  termsAccepted: false,
}

/**
 * Quick checks in the browser so users get instant feedback.
 * The API repeats every check and is the one that is trusted.
 */
function validate(form: CreateRequest, regionId: number | null, siteId: number | null): Errors {
  const e: Errors = {}
  const costCode = form.costCode.trim()
  if (!costCode) e.costCode = 'Enter a cost code.'
  else if (costCode.length > 20) e.costCode = 'Cost code must be 20 characters or fewer.'
  else if (!/^[A-Za-z0-9-]+$/.test(costCode)) e.costCode = 'Cost code can only contain letters, numbers and hyphens.'

  if (!form.budgetHolderName.trim()) e.budgetHolderName = "Enter the budget holder's name."
  const email = form.budgetHolderEmail.trim()
  if (!email) e.budgetHolderEmail = "Enter the budget holder's email address."
  else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) e.budgetHolderEmail = 'Enter a valid email address, like name@example.nhs.uk.'

  if (!regionId) e.buildingId = 'Select a region.'
  else if (!siteId) e.buildingId = 'Select a site.'
  else if (!form.buildingId) e.buildingId = 'Select a building.'

  if (!form.startDateTime) e.startDateTime = 'Enter a start date and time.'
  else if (new Date(form.startDateTime) <= new Date()) e.startDateTime = 'Start date and time must be in the future.'
  if (!form.endDateTime) e.endDateTime = 'Enter an end date and time.'
  else if (form.startDateTime && form.endDateTime <= form.startDateTime) e.endDateTime = 'End date and time must be after the start.'

  if (form.sinkRequired === null) e.sinkRequired = 'Select whether a sink is required.'
  if (form.clinicalCouchRequired === null) e.clinicalCouchRequired = 'Select whether a clinical couch is required.'
  if (form.additionalRequirements.length > 1000) e.additionalRequirements = 'Additional requirements must be 1000 characters or fewer.'
  if (!form.termsAccepted) e.termsAccepted = 'You must accept the terms and conditions.'
  return e
}

/** Turns the API's { field: [messages] } into { field: firstMessage }. */
function fromServer(fieldErrors: Record<string, string[]>): Errors {
  const e: Errors = {}
  for (const [key, messages] of Object.entries(fieldErrors)) {
    // ASP.NET may return keys with a capital first letter; normalise to the form's names.
    const field = key.charAt(0).toLowerCase() + key.slice(1)
    if (messages.length) e[field] = messages[0]
  }
  return e
}

export function NewRequestPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const summaryRef = useRef<HTMLDivElement>(null)

  const [form, setForm] = useState<CreateRequest>(emptyForm)
  const [regionId, setRegionId] = useState<number | null>(null)
  const [siteId, setSiteId] = useState<number | null>(null)

  const [regions, setRegions] = useState<LookupItem[]>([])
  const [sites, setSites] = useState<LookupItem[]>([])
  const [buildings, setBuildings] = useState<LookupItem[]>([])

  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const update = <K extends keyof CreateRequest>(key: K, value: CreateRequest[K]) =>
    setForm(f => ({ ...f, [key]: value }))

  // Region → Site → Building: each choice loads the next list and clears the later choices.
  useEffect(() => {
    api.regions().then(setRegions).catch(() => setFormError('Could not load the list of regions. Refresh the page to try again.'))
  }, [])

  const chooseRegion = (value: string) => {
    const id = value ? Number(value) : null
    setRegionId(id); setSiteId(null); update('buildingId', null)
    setSites([]); setBuildings([])
    if (id) api.sites(id).then(setSites).catch(() => setFormError('Could not load sites. Please try again.'))
  }

  const chooseSite = (value: string) => {
    const id = value ? Number(value) : null
    setSiteId(id); update('buildingId', null)
    setBuildings([])
    if (id) api.buildings(id).then(setBuildings).catch(() => setFormError('Could not load buildings. Please try again.'))
  }

  // After a failed submit, move focus to the error summary so keyboard and
  // screen-reader users know something needs fixing.
  useEffect(() => {
    if (Object.keys(errors).length) summaryRef.current?.focus()
  }, [errors])

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setFormError('')
    const clientErrors = validate(form, regionId, siteId)
    if (Object.keys(clientErrors).length) {
      setErrors(clientErrors)
      return
    }

    setSubmitting(true)
    try {
      const created = await api.createRequest({
        ...form,
        costCode: form.costCode.trim(),
        budgetHolderName: form.budgetHolderName.trim(),
        budgetHolderEmail: form.budgetHolderEmail.trim(),
      })
      navigate('/requests', { state: { message: `Request #${created.id} has been submitted.` } })
    } catch (err) {
      if (err instanceof ApiError && err.status === 400 && Object.keys(err.fieldErrors).length) {
        setErrors(fromServer(err.fieldErrors))
      } else {
        setFormError(err instanceof ApiError ? err.message : 'Something went wrong. Please try again.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  // Where each error in the summary should jump to.
  const anchorFor = (field: string) => {
    if (field === 'buildingId') return !regionId ? 'regionId' : !siteId ? 'siteId' : 'buildingId'
    if (field === 'sinkRequired' || field === 'clinicalCouchRequired') return `${field}-yes`
    return field
  }

  const errorList = Object.entries(errors)

  return (
    <>
      <PageHeading>New clinical space request</PageHeading>

      {formError && <Alert kind="error">{formError}</Alert>}

      {errorList.length > 0 && (
        <div ref={summaryRef} tabIndex={-1} role="alert" aria-labelledby="error-summary-title"
          className="mb-6 border-4 border-red-600 bg-white p-4">
          <h2 id="error-summary-title" className="mb-2 text-lg font-bold">There is a problem</h2>
          <ul className="list-disc pl-5">
            {errorList.map(([field, message]) => (
              <li key={field}>
                <a href={`#${anchorFor(field)}`} className="font-semibold text-red-700 underline">{message}</a>
              </li>
            ))}
          </ul>
        </div>
      )}

      <form onSubmit={handleSubmit} noValidate className="space-y-6">
        <Card>
          <h2 className="mb-4 text-lg font-bold">Your details</h2>
          <dl className="grid gap-2 sm:grid-cols-[10rem_1fr]">
            <dt className="font-semibold">Name</dt><dd>{user?.fullName}</dd>
            <dt className="font-semibold">Email</dt><dd>{user?.email}</dd>
          </dl>
          <p className="mt-3 text-sm text-slate-600">These come from your account and cannot be changed here.</p>
        </Card>

        <Card>
          <h2 className="mb-4 text-lg font-bold">Budget</h2>
          <Field id="costCode" label="Cost code" hint="Letters, numbers and hyphens, for example CC-1234." error={errors.costCode}>
            <input id="costCode" value={form.costCode} maxLength={20}
              onChange={e => update('costCode', e.target.value)}
              aria-invalid={!!errors.costCode} aria-describedby={describedBy('costCode', 'hint', errors.costCode)}
              className={`${inputClass(!!errors.costCode)} sm:w-60`} />
          </Field>
          <Field id="budgetHolderName" label="Budget holder name" error={errors.budgetHolderName}>
            <input id="budgetHolderName" value={form.budgetHolderName} maxLength={200} autoComplete="off"
              onChange={e => update('budgetHolderName', e.target.value)}
              aria-invalid={!!errors.budgetHolderName} aria-describedby={describedBy('budgetHolderName', undefined, errors.budgetHolderName)}
              className={inputClass(!!errors.budgetHolderName)} />
          </Field>
          <Field id="budgetHolderEmail" label="Budget holder email address" error={errors.budgetHolderEmail}>
            <input id="budgetHolderEmail" type="email" value={form.budgetHolderEmail} maxLength={256} autoComplete="off"
              onChange={e => update('budgetHolderEmail', e.target.value)}
              aria-invalid={!!errors.budgetHolderEmail} aria-describedby={describedBy('budgetHolderEmail', undefined, errors.budgetHolderEmail)}
              className={inputClass(!!errors.budgetHolderEmail)} />
          </Field>
        </Card>

        <Card>
          <h2 className="mb-4 text-lg font-bold">Location</h2>
          {errors.buildingId && <p id="location-error" className="mb-3 text-sm font-semibold text-red-700">{errors.buildingId}</p>}
          <div className="grid gap-4 sm:grid-cols-3">
            <Field id="regionId" label="Region">
              <select id="regionId" value={regionId ?? ''} onChange={e => chooseRegion(e.target.value)}
                aria-invalid={!!errors.buildingId && !regionId}
                aria-describedby={errors.buildingId ? 'location-error' : undefined}
                className={inputClass(!!errors.buildingId && !regionId)}>
                <option value="">Select a region</option>
                {regions.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
              </select>
            </Field>
            <Field id="siteId" label="Site">
              <select id="siteId" value={siteId ?? ''} onChange={e => chooseSite(e.target.value)} disabled={!regionId}
                aria-invalid={!!errors.buildingId && !!regionId && !siteId}
                aria-describedby={errors.buildingId ? 'location-error' : undefined}
                className={`${inputClass(!!errors.buildingId && !!regionId && !siteId)} disabled:bg-slate-100`}>
                <option value="">{regionId ? 'Select a site' : 'Select a region first'}</option>
                {sites.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}
              </select>
            </Field>
            <Field id="buildingId" label="Building">
              <select id="buildingId" value={form.buildingId ?? ''} disabled={!siteId}
                onChange={e => update('buildingId', e.target.value ? Number(e.target.value) : null)}
                aria-invalid={!!errors.buildingId && !!siteId}
                aria-describedby={errors.buildingId ? 'location-error' : undefined}
                className={`${inputClass(!!errors.buildingId && !!siteId)} disabled:bg-slate-100`}>
                <option value="">{siteId ? 'Select a building' : 'Select a site first'}</option>
                {buildings.map(b => <option key={b.id} value={b.id}>{b.name}</option>)}
              </select>
            </Field>
          </div>
        </Card>

        <Card>
          <h2 className="mb-4 text-lg font-bold">When</h2>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field id="startDateTime" label="Start date and time" error={errors.startDateTime}>
              <input id="startDateTime" type="datetime-local" min={nowForInput()} value={form.startDateTime ?? ''}
                onChange={e => update('startDateTime', e.target.value || null)}
                aria-invalid={!!errors.startDateTime} aria-describedby={describedBy('startDateTime', undefined, errors.startDateTime)}
                className={inputClass(!!errors.startDateTime)} />
            </Field>
            <Field id="endDateTime" label="End date and time" error={errors.endDateTime}>
              <input id="endDateTime" type="datetime-local" min={form.startDateTime ?? nowForInput()} value={form.endDateTime ?? ''}
                onChange={e => update('endDateTime', e.target.value || null)}
                aria-invalid={!!errors.endDateTime} aria-describedby={describedBy('endDateTime', undefined, errors.endDateTime)}
                className={inputClass(!!errors.endDateTime)} />
            </Field>
          </div>
        </Card>

        <Card>
          <h2 className="mb-4 text-lg font-bold">Additional requirements</h2>
          <YesNo name="sinkRequired" legend="Is a sink required?" value={form.sinkRequired}
            error={errors.sinkRequired} onChange={v => update('sinkRequired', v)} />
          <YesNo name="clinicalCouchRequired" legend="Is a clinical couch required?" value={form.clinicalCouchRequired}
            error={errors.clinicalCouchRequired} onChange={v => update('clinicalCouchRequired', v)} />
          <Field id="additionalRequirements" label="Other requirements (optional)"
            hint={`For example, wheelchair access or IT equipment. ${1000 - form.additionalRequirements.length} characters remaining.`}
            error={errors.additionalRequirements}>
            <textarea id="additionalRequirements" rows={4} maxLength={1000} value={form.additionalRequirements}
              onChange={e => update('additionalRequirements', e.target.value)}
              aria-invalid={!!errors.additionalRequirements}
              aria-describedby={describedBy('additionalRequirements', 'hint', errors.additionalRequirements)}
              className={inputClass(!!errors.additionalRequirements)} />
          </Field>
        </Card>

        <Card>
          <h2 className="mb-4 text-lg font-bold">Terms and conditions</h2>
          <details className="mb-4 rounded border border-slate-300 p-3">
            <summary className="cursor-pointer font-semibold text-nhs-blue">Read the terms and conditions</summary>
            <div className="mt-3 space-y-2 text-sm text-slate-700">
              <p>Placeholder terms for this exercise:</p>
              <ul className="list-disc pl-5">
                <li>The space must be left clean and tidy, and in the condition it was found.</li>
                <li>Bookings are charged to the cost code given, with the budget holder's approval.</li>
                <li>Cancel as early as possible if the space is no longer needed.</li>
                <li>Follow the site's infection prevention and fire safety procedures.</li>
              </ul>
            </div>
          </details>
          {errors.termsAccepted && <p id="termsAccepted-error" className="mb-2 text-sm font-semibold text-red-700">{errors.termsAccepted}</p>}
          <label className="flex items-start gap-3">
            <input id="termsAccepted" type="checkbox" checked={form.termsAccepted}
              onChange={e => update('termsAccepted', e.target.checked)}
              aria-invalid={!!errors.termsAccepted}
              aria-describedby={errors.termsAccepted ? 'termsAccepted-error' : undefined}
              className="mt-1 h-5 w-5" />
            <span>I have read and accept the terms and conditions.</span>
          </label>
        </Card>

        <div className="flex gap-3">
          <Button type="submit" disabled={submitting}>{submitting ? 'Submitting…' : 'Submit request'}</Button>
          <Button type="button" variant="secondary" onClick={() => navigate('/requests')}>Cancel</Button>
        </div>
      </form>
    </>
  )
}

/** A Yes/No radio pair. Starts with neither selected, so the user must choose. */
function YesNo({ name, legend, value, error, onChange }: {
  name: string; legend: string; value: boolean | null; error?: string; onChange: (v: boolean) => void
}) {
  return (
    <fieldset className="mb-5" aria-describedby={error ? `${name}-error` : undefined}>
      <legend className="mb-1 font-semibold text-slate-900">{legend}</legend>
      {error && <p id={`${name}-error`} className="mb-1 text-sm font-semibold text-red-700">{error}</p>}
      <div className={`flex gap-6 ${error ? 'border-l-4 border-red-600 pl-3' : ''}`}>
        {[true, false].map(option => {
          const id = `${name}-${option ? 'yes' : 'no'}`
          return (
            <label key={id} htmlFor={id} className="flex items-center gap-2">
              <input id={id} type="radio" name={name} checked={value === option}
                onChange={() => onChange(option)} className="h-5 w-5" />
              {option ? 'Yes' : 'No'}
            </label>
          )
        })}
      </div>
    </fieldset>
  )
}
