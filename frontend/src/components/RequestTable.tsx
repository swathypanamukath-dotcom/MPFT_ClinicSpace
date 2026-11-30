import { useMemo, useState } from 'react'
import { Link } from 'react-router'
import type { RequestStatus, RequestSummary } from '../api/types'
import { formatRange, formatUtc } from '../utils/format'
import { StatusBadge } from './Ui'

type SortKey = 'id' | 'requester' | 'location' | 'start' | 'submitted' | 'status'
type Direction = 'asc' | 'desc'

// Status order for sorting: requests still needing a decision come first.
const statusOrder: Record<RequestStatus, number> = { Submitted: 0, Accepted: 1, Rejected: 2 }

const compare: Record<SortKey, (a: RequestSummary, b: RequestSummary) => number> = {
  id: (a, b) => a.id - b.id,
  requester: (a, b) => a.requesterName.localeCompare(b.requesterName),
  location: (a, b) => `${a.buildingName} ${a.siteName}`.localeCompare(`${b.buildingName} ${b.siteName}`),
  start: (a, b) => a.startDateTime.localeCompare(b.startDateTime), // ISO dates sort as text
  submitted: (a, b) => a.createdAtUtc.localeCompare(b.createdAtUtc),
  status: (a, b) => statusOrder[a.status] - statusOrder[b.status],
}

/**
 * List of requests, used by both My Requests and the admin view.
 * With `sortable`, column headings become buttons that sort the list
 * (click again to reverse). The current order is announced to screen readers via aria-sort.
 */
export function RequestTable({ requests, showRequester = false, sortable = false }: {
  requests: RequestSummary[]
  showRequester?: boolean
  sortable?: boolean
}) {
  // Default matches the API: newest submitted first.
  const [sortKey, setSortKey] = useState<SortKey>('submitted')
  const [direction, setDirection] = useState<Direction>('desc')

  const rows = useMemo(() => {
    if (!sortable) return requests
    const sorted = [...requests].sort((a, b) => compare[sortKey](a, b) || a.id - b.id)
    return direction === 'asc' ? sorted : sorted.reverse()
  }, [requests, sortable, sortKey, direction])

  const sortBy = (key: SortKey) => {
    if (key === sortKey) {
      setDirection(d => (d === 'asc' ? 'desc' : 'asc'))
    } else {
      setSortKey(key)
      // Dates are most useful newest first; names and refs A→Z / lowest first.
      setDirection(key === 'submitted' ? 'desc' : 'asc')
    }
  }

  // A plain function (not a nested component), so the buttons are not re-created
  // on each render and keyboard focus stays on the heading after sorting.
  const header = (label: string, sortKeyFor: SortKey) => {
    if (!sortable) return <th scope="col" className="px-4 py-3">{label}</th>
    const active = sortKey === sortKeyFor
    const ariaSort = active ? (direction === 'asc' ? 'ascending' : 'descending') : 'none'
    return (
      <th scope="col" aria-sort={ariaSort} className="px-2 py-1">
        <button type="button" onClick={() => sortBy(sortKeyFor)}
          className="flex items-center gap-1 rounded px-2 py-2 font-semibold hover:bg-slate-200">
          {label}
          <span aria-hidden="true" className={active ? 'text-nhs-blue' : 'text-slate-400'}>
            {active ? (direction === 'asc' ? '▲' : '▼') : '↕'}
          </span>
        </button>
      </th>
    )
  }

  return (
    <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
      <table className="w-full text-left">
        <caption className="sr-only">
          Clinical space requests{sortable ? '. Select a column heading to sort.' : ''}
        </caption>
        <thead className="bg-slate-100 text-sm text-slate-700">
          <tr>
            {header('Ref', 'id')}
            {showRequester && header('Requester', 'requester')}
            {header('Location', 'location')}
            {header('When', 'start')}
            {header('Submitted', 'submitted')}
            {header('Status', 'status')}
          </tr>
        </thead>
        <tbody>
          {rows.map(r => (
            <tr key={r.id} className="border-t border-slate-200 hover:bg-slate-50">
              <td className="px-4 py-3">
                <Link to={`/requests/${r.id}`} className="font-semibold text-nhs-blue underline">
                  #{r.id}<span className="sr-only"> – view details</span>
                </Link>
              </td>
              {showRequester && <td className="px-4 py-3">{r.requesterName}</td>}
              <td className="px-4 py-3">
                <div className="font-semibold">{r.buildingName}</div>
                <div className="text-sm text-slate-600">{r.siteName}, {r.regionName}</div>
              </td>
              <td className="px-4 py-3 text-sm">{formatRange(r.startDateTime, r.endDateTime)}</td>
              <td className="px-4 py-3 text-sm">{formatUtc(r.createdAtUtc)}</td>
              <td className="px-4 py-3"><StatusBadge status={r.status} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
