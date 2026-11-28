import { Link } from 'react-router'
import type { RequestSummary } from '../api/types'
import { formatRange, formatUtc } from '../utils/format'
import { StatusBadge } from './Ui'

/** List of requests, used by both My Requests and the admin view. */
export function RequestTable({ requests, showRequester = false }: { requests: RequestSummary[]; showRequester?: boolean }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
      <table className="w-full text-left">
        <caption className="sr-only">Clinical space requests</caption>
        <thead className="bg-slate-100 text-sm text-slate-700">
          <tr>
            <th scope="col" className="px-4 py-3">Ref</th>
            {showRequester && <th scope="col" className="px-4 py-3">Requester</th>}
            <th scope="col" className="px-4 py-3">Location</th>
            <th scope="col" className="px-4 py-3">When</th>
            <th scope="col" className="px-4 py-3">Submitted</th>
            <th scope="col" className="px-4 py-3">Status</th>
          </tr>
        </thead>
        <tbody>
          {requests.map(r => (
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
