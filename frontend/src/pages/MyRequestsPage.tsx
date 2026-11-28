import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router'
import { api, ApiError } from '../api/client'
import type { RequestSummary } from '../api/types'
import { Alert, Loading, PageHeading } from '../components/Ui'
import { RequestTable } from '../components/RequestTable'

export function MyRequestsPage() {
  const location = useLocation()
  const message = (location.state as { message?: string } | null)?.message

  const [requests, setRequests] = useState<RequestSummary[] | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    api.myRequests()
      .then(setRequests)
      .catch(err => setError(err instanceof ApiError ? err.message : 'Could not load your requests.'))
  }, [])

  return (
    <>
      <PageHeading action={
        <Link to="/requests/new" className="rounded-md bg-nhs-blue px-4 py-2 font-semibold text-white hover:bg-nhs-dark-blue">
          New request
        </Link>
      }>
        My requests
      </PageHeading>

      {message && <Alert kind="success">{message}</Alert>}
      {error && <Alert kind="error">{error}</Alert>}

      {!requests && !error && <Loading />}
      {requests && requests.length === 0 && (
        <Alert kind="info">You have not made any requests yet. Use <strong>New request</strong> to ask for a clinical space.</Alert>
      )}
      {requests && requests.length > 0 && <RequestTable requests={requests} />}
    </>
  )
}
