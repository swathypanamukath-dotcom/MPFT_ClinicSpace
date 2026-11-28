import type {
  CreateRequest,
  CurrentUser,
  FieldErrors,
  LookupItem,
  RequestDetail,
  RequestStatus,
  RequestSummary,
} from './types'

/**
 * An error response from the API, in Problem Details format.
 * `fieldErrors` is filled for 400 validation responses.
 */
export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: FieldErrors

  constructor(status: number, message: string, fieldErrors: FieldErrors = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

// Called when any request (other than sign-in) returns 401, e.g. the session
// has expired. AuthProvider sets this so the app can return to the sign-in page.
let onUnauthorised: () => void = () => {}
export function setUnauthorisedHandler(handler: () => void) {
  onUnauthorised = handler
}

async function send<T>(method: string, url: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(url, {
      method,
      credentials: 'same-origin', // send the HttpOnly sign-in cookie
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'Could not reach the server. Check your connection and try again.')
  }

  if (response.status === 204) return undefined as T

  const isJson = response.headers.get('content-type')?.includes('json') ?? false
  const data = isJson ? await response.json() : null

  if (!response.ok) {
    if (response.status === 401 && url !== '/api/auth/login' && url !== '/api/auth/me') {
      onUnauthorised()
    }
    throw new ApiError(response.status, messageFor(response.status, data), data?.errors ?? {})
  }
  return data as T
}

function messageFor(status: number, data: { title?: string } | null): string {
  switch (status) {
    case 400: return data?.title && data.title !== 'One or more validation errors occurred.'
      ? data.title
      : 'Some details need correcting. Check the messages below.'
    case 401: return data?.title ?? 'Please sign in.'
    case 403: return 'You do not have permission to do that.'
    case 404: return 'Not found. It may have been removed, or you may not have access to it.'
    case 429: return 'Too many attempts. Please wait a minute and try again.'
    default: return data?.title ?? 'Something went wrong. Please try again.'
  }
}

export const api = {
  login: (email: string, password: string) =>
    send<CurrentUser>('POST', '/api/auth/login', { email, password }),
  logout: () => send<void>('POST', '/api/auth/logout'),
  me: () => send<CurrentUser>('GET', '/api/auth/me'),

  regions: () => send<LookupItem[]>('GET', '/api/locations/regions'),
  sites: (regionId: number) => send<LookupItem[]>('GET', `/api/locations/regions/${regionId}/sites`),
  buildings: (siteId: number) => send<LookupItem[]>('GET', `/api/locations/sites/${siteId}/buildings`),

  createRequest: (request: CreateRequest) => send<RequestDetail>('POST', '/api/requests', request),
  myRequests: () => send<RequestSummary[]>('GET', '/api/requests/mine'),
  getRequest: (id: number) => send<RequestDetail>('GET', `/api/requests/${id}`),

  allRequests: (status?: RequestStatus) =>
    send<RequestSummary[]>('GET', `/api/admin/requests${status ? `?status=${status}` : ''}`),
  decide: (id: number, decision: 'Accept' | 'Reject', notes: string) =>
    send<RequestDetail>('POST', `/api/admin/requests/${id}/decision`, { decision, notes }),
}
