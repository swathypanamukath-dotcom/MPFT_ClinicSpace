// Requested start/end times are UK local times with no time zone, e.g. "2026-12-10T09:00:00".
// Audit timestamps (*Utc fields) are UTC. The API sends both without a zone suffix,
// so UTC values need a "Z" added before the browser converts them to local time.

const dateTime = new Intl.DateTimeFormat('en-GB', {
  weekday: 'short', day: 'numeric', month: 'short', year: 'numeric',
  hour: '2-digit', minute: '2-digit',
})
const timeOnly = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit' })

/** Formats a UK local date/time from the API, e.g. "Thu 10 Dec 2026, 09:00". */
export function formatLocal(value: string): string {
  return dateTime.format(new Date(value))
}

/** Formats a UTC timestamp from the API in the user's local time. */
export function formatUtc(value: string | null): string {
  if (!value) return ''
  const utc = /[zZ]|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`
  return dateTime.format(new Date(utc))
}

/** "Thu 10 Dec 2026, 09:00 – 12:00", or both full dates if the booking spans days. */
export function formatRange(start: string, end: string): string {
  const s = new Date(start)
  const e = new Date(end)
  return s.toDateString() === e.toDateString()
    ? `${dateTime.format(s)} – ${timeOnly.format(e)}`
    : `${dateTime.format(s)} – ${dateTime.format(e)}`
}

/** Current local time in the format used by <input type="datetime-local">. */
export function nowForInput(): string {
  const d = new Date()
  d.setSeconds(0, 0)
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
