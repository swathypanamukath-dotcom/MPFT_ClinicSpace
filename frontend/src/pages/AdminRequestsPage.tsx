import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router'
import { api, ApiError } from '../api/client'
import type { RequestStatus, RequestSummary } from '../api/types'
import { Alert, Loading, PageHeading, inputClass } from '../components/Ui'
import { RequestTable } from '../components/RequestTable'

const filters: { label: string; value?: RequestStatus }[] = [
  { label: 'Awaiting decision', value: 'Submitted' },
  { label: 'Accepted', value: 'Accepted' },
  { label: 'Rejected', value: 'Rejected' },
  { label: 'All' },
]

export function AdminRequestsPage() {
  // The filter lives in the URL (?status=...) so it survives a refresh and the back button.
  const [params, setParams] = useSearchParams()
  const status = (params.get('status') ?? 'Submitted') as RequestStatus | 'All'

  const [requests, setRequests] = useState<RequestSummary[] | null>(null)
  const [error, setError] = useState('')
  const [search, setSearch] = useState('')

  useEffect(() => {
    setRequests(null)
    setError('')
    api.allRequests(status === 'All' ? undefined : status)
      .then(setRequests)
      .catch(err => setError(err instanceof ApiError ? err.message : 'Could not load requests.'))
  }, [status])

  // Simple search across requester and location, done in the browser.
  const visible = useMemo(() => {
    const term = search.trim().toLowerCase()
    if (!requests || !term) return requests
    return requests.filter(r =>
      [r.requesterName, r.buildingName, r.siteName, r.regionName, `#${r.id}`]
        .some(text => text.toLowerCase().includes(term)))
  }, [requests, search])

  return (
    <>
      <PageHeading>All requests</PageHeading>

      <div className="mb-6 flex flex-wrap items-end justify-between gap-4">
        <div role="group" aria-label="Filter by status" className="flex flex-wrap gap-2">
          {filters.map(f => {
            const value = f.value ?? 'All'
            const active = status === value
            return (
              <button key={value} type="button" aria-pressed={active}
                onClick={() => setParams(value === 'Submitted' ? {} : { status: value })}
                className={`rounded-full px-4 py-1.5 font-semibold ring-1 ${active
                  ? 'bg-nhs-blue text-white ring-nhs-blue'
                  : 'bg-white text-slate-800 ring-slate-300 hover:bg-slate-100'}`}>
                {f.label}
              </button>
            )
          })}
        </div>

        <div className="w-full sm:w-72">
          <label htmlFor="search" className="mb-1 block text-sm font-semibold">Search</label>
          <input id="search" type="search" value={search} onChange={e => setSearch(e.target.value)}
            placeholder="Requester, building, site or #ref" className={inputClass(false)} />
        </div>
      </div>

      {error && <Alert kind="error">{error}</Alert>}
      {!visible && !error && <Loading />}
      {visible && visible.length === 0 && (
        <Alert kind="info">{search ? 'No requests match your search.' : 'There are no requests with this status.'}</Alert>
      )}
      {visible && visible.length > 0 && (
        <>
          <p className="mb-2 text-sm text-slate-600" aria-live="polite">
            Showing {visible.length} request{visible.length === 1 ? '' : 's'}
          </p>
          <RequestTable requests={visible} showRequester sortable />
        </>
      )}
    </>
  )
}
