// Mirrors the DTOs returned by the API (backend/ClinicSpace.Api/Contracts/Dtos.cs).

export type Role = 'Admin' | 'Requester'
export type RequestStatus = 'Submitted' | 'Accepted' | 'Rejected'

export interface CurrentUser {
  id: number
  fullName: string
  email: string
  role: Role
}

export interface LookupItem {
  id: number
  name: string
}

export interface CreateRequest {
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  buildingId: number | null
  startDateTime: string | null // "yyyy-MM-ddTHH:mm", UK local time
  endDateTime: string | null
  sinkRequired: boolean | null
  clinicalCouchRequired: boolean | null
  additionalRequirements: string
  termsAccepted: boolean
}

export interface RequestSummary {
  id: number
  requesterName: string
  regionName: string
  siteName: string
  buildingName: string
  startDateTime: string
  endDateTime: string
  status: RequestStatus
  createdAtUtc: string
}

export interface RequestDetail extends RequestSummary {
  requesterEmail: string
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  sinkRequired: boolean
  clinicalCouchRequired: boolean
  additionalRequirements: string | null
  termsAcceptedAtUtc: string
  decidedByName: string | null
  decidedAtUtc: string | null
  decisionNotes: string | null
  updatedAtUtc: string
}

/** Field name → error messages, as returned in a 400 validation response. */
export type FieldErrors = Record<string, string[]>
