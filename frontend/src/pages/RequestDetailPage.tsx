import { useEffect, useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { api, ApiError } from '../api/client'
import type { RequestDetail } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { Alert, Button, Card, Field, Loading, PageHeading, StatusBadge, inputClass } from '../components/Ui'
import { formatLocal, formatUtc } from '../utils/format'

/** Request details. Admins also see the Accept/Reject panel while a request is Submitted. */
export function RequestDetailPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'

  const [request, setRequest] = useState<RequestDetail | null>(null)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    const requestId = Number(id)
    if (!Number.isInteger(requestId) || requestId <= 0) {
      setError('Not found. It may have been removed, or you may not have access to it.')
      return
    }
    api.getRequest(requestId)
      .then(setRequest)
      .catch(err => setError(err instanceof ApiError ? err.message : 'Could not load this request.'))
  }, [id])

  const backLink = isAdmin ? '/admin/requests' : '/requests'

  if (error) return (
    <>
      <Alert kind="error">{error}</Alert>
      <Link to={backLink} className="text-nhs-blue underline">Back to requests</Link>
    </>
  )
  if (!request) return <Loading />

  return (
    <>
      <Link to={backLink} className="mb-4 inline-block text-nhs-blue underline">← Back to requests</Link>
      <PageHeading action={<StatusBadge status={request.status} />}>Request #{request.id}</PageHeading>

      {message && <Alert kind="success">{message}</Alert>}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <Card>
            <h2 className="mb-4 text-lg font-bold">Request details</h2>
            <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-[12rem_1fr]">
              <Row label="Requester">{request.requesterName} ({request.requesterEmail})</Row>
              <Row label="Cost code">{request.costCode}</Row>
              <Row label="Budget holder">{request.budgetHolderName} ({request.budgetHolderEmail})</Row>
              <Row label="Location">{request.buildingName}, {request.siteName}, {request.regionName}</Row>
              <Row label="Start">{formatLocal(request.startDateTime)}</Row>
              <Row label="End">{formatLocal(request.endDateTime)}</Row>
              <Row label="Sink required">{request.sinkRequired ? 'Yes' : 'No'}</Row>
              <Row label="Clinical couch required">{request.clinicalCouchRequired ? 'Yes' : 'No'}</Row>
              <Row label="Other requirements">
                {request.additionalRequirements
                  ? <span className="whitespace-pre-line">{request.additionalRequirements}</span>
                  : <span className="text-slate-500">None</span>}
              </Row>
            </dl>
          </Card>

          {request.status !== 'Submitted' && (
            <Card>
              <h2 className="mb-4 text-lg font-bold">Decision</h2>
              <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-[12rem_1fr]">
                <Row label="Outcome"><StatusBadge status={request.status} /></Row>
                <Row label="Decided by">{request.decidedByName}</Row>
                <Row label="Decided on">{formatUtc(request.decidedAtUtc)}</Row>
                <Row label="Comments">
                  {request.decisionNotes
                    ? <span className="whitespace-pre-line">{request.decisionNotes}</span>
                    : <span className="text-slate-500">None</span>}
                </Row>
              </dl>
            </Card>
          )}
        </div>

        <div className="space-y-6">
          {isAdmin && request.status === 'Submitted' && (
            <DecisionPanel request={request} onDecided={(updated, msg) => { setRequest(updated); setMessage(msg) }} />
          )}

          <Card>
            <h2 className="mb-3 text-lg font-bold">History</h2>
            <ul className="space-y-2 text-sm">
              <li><strong>Submitted:</strong> {formatUtc(request.createdAtUtc)}</li>
              <li><strong>Terms accepted:</strong> {formatUtc(request.termsAcceptedAtUtc)}</li>
              <li><strong>Last updated:</strong> {formatUtc(request.updatedAtUtc)}</li>
            </ul>
          </Card>
        </div>
      </div>
    </>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <>
      <dt className="font-semibold text-slate-700">{label}</dt>
      <dd>{children}</dd>
    </>
  )
}

function DecisionPanel({ request, onDecided }: {
  request: RequestDetail
  onDecided: (updated: RequestDetail, message: string) => void
}) {
  const [notes, setNotes] = useState('')
  const [notesError, setNotesError] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState<'Accept' | 'Reject' | null>(null)

  const decide = async (decision: 'Accept' | 'Reject') => {
    setError('')
    setNotesError('')
    if (decision === 'Reject' && !notes.trim()) {
      setNotesError('Give a reason so the requester knows why the request was rejected.')
      document.getElementById('notes')?.focus()
      return
    }
    setBusy(decision)
    try {
      const updated = await api.decide(request.id, decision, notes.trim())
      const outcome = decision === 'Accept' ? 'accepted' : 'rejected'
      onDecided(updated, `Request #${request.id} has been ${outcome}. ${request.requesterName} has been sent an email.`)
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        // Another admin got there first: show the latest version.
        const latest = await api.getRequest(request.id).catch(() => null)
        if (latest) onDecided(latest, err.message)
        else setError(err.message)
      } else if (err instanceof ApiError && err.fieldErrors.notes) {
        setNotesError(err.fieldErrors.notes[0])
      } else {
        setError(err instanceof ApiError ? err.message : 'Something went wrong. Please try again.')
      }
    } finally {
      setBusy(null)
    }
  }

  return (
    <Card className="border-2 border-nhs-blue">
      <h2 className="mb-4 text-lg font-bold">Review this request</h2>
      {error && <Alert kind="error">{error}</Alert>}
      <Field id="notes" label="Comments for the requester"
        hint="Required if you reject the request. Optional if you accept it." error={notesError}>
        <textarea id="notes" rows={4} maxLength={1000} value={notes} onChange={e => setNotes(e.target.value)}
          aria-invalid={!!notesError}
          aria-describedby={['notes-hint', notesError && 'notes-error'].filter(Boolean).join(' ')}
          className={inputClass(!!notesError)} />
      </Field>
      <div className="flex flex-wrap gap-3">
        <Button variant="success" disabled={busy !== null} onClick={() => decide('Accept')}>
          {busy === 'Accept' ? 'Accepting…' : 'Accept'}
        </Button>
        <Button variant="danger" disabled={busy !== null} onClick={() => decide('Reject')}>
          {busy === 'Reject' ? 'Rejecting…' : 'Reject'}
        </Button>
      </div>
    </Card>
  )
}
