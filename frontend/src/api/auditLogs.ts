import { apiRequest } from './client'

// Mirrors StudentSurveys.Core/Enums/AuditAction.cs.
export type AuditAction =
  | 'UserRegistered'
  | 'LoginSucceeded'
  | 'LoginFailed'
  | 'AccountLocked'
  | 'LoginDeniedDeactivated'
  | 'LoggedOut'
  | 'ProfileUpdated'
  | 'PasswordChanged'
  | 'UserRoleChanged'
  | 'UserImported'
  | 'SurveyCreated'
  | 'SurveyUpdated'
  | 'SurveyDuplicated'

export interface AuditLogEntry {
  id: string
  occurredAt: string
  action: AuditAction
  actorId: string | null
  actorName: string
  actorEmail: string | null
  targetId: string | null
  targetName: string | null
  /** Written for administrators by the backend, shown as is. */
  description: string
}

export interface AuditLogPage {
  items: AuditLogEntry[]
  totalCount: number
  page: number
  pageSize: number
}

export interface AuditLogFilters {
  userId: string
  action: AuditAction | ''
  /** Dates as YYYY-MM-DD from <input type="date">, in the user's time zone; both days are included. */
  fromDate: string
  toDate: string
}

export const emptyAuditLogFilters: AuditLogFilters = {
  userId: '',
  action: '',
  fromDate: '',
  toDate: '',
}

export const auditLogPageSize = 25

export const viewAuditLogsPermission = 'audit-logs.view'

export const auditLogsApi = {
  list: (accessToken: string, filters: AuditLogFilters, page: number) =>
    apiRequest<AuditLogPage>(`/api/audit-logs?${toQueryString(filters, page)}`, { accessToken }),
}

export function toQueryString(filters: AuditLogFilters, page: number): string {
  const params = new URLSearchParams()
  if (filters.userId) params.set('userId', filters.userId)
  if (filters.action) params.set('action', filters.action)
  if (filters.fromDate) params.set('from', startOfLocalDay(filters.fromDate).toISOString())
  if (filters.toDate) params.set('to', startOfLocalDay(filters.toDate, 1).toISOString())
  params.set('page', String(page))
  params.set('pageSize', String(auditLogPageSize))
  return params.toString()
}

function startOfLocalDay(date: string, addDays = 0): Date {
  const [year, month, day] = date.split('-').map(Number)
  return new Date(year, month - 1, day + addDays)
}

export type AuditTone = 'neutral' | 'warn' | 'admin'

export const auditActions: Record<AuditAction, { label: string; tone: AuditTone }> = {
  LoginSucceeded: { label: 'Prijava', tone: 'neutral' },
  LoginFailed: { label: 'Neuspješna prijava', tone: 'warn' },
  AccountLocked: { label: 'Račun zaključan', tone: 'warn' },
  LoginDeniedDeactivated: {
    label: 'Prijava na deaktivirani račun',
    tone: 'warn',
  },
  LoggedOut: { label: 'Odjava', tone: 'neutral' },
  UserRegistered: { label: 'Registracija', tone: 'neutral' },
  ProfileUpdated: { label: 'Izmjena profila', tone: 'neutral' },
  PasswordChanged: { label: 'Promjena lozinke', tone: 'neutral' },
  UserRoleChanged: { label: 'Promjena uloge', tone: 'admin' },
  UserImported: { label: 'Uvoz korisnika', tone: 'admin' },
  SurveyCreated: { label: 'Nova anketa', tone: 'neutral' },
  SurveyUpdated: { label: 'Uređena anketa', tone: 'neutral' },
  SurveyDuplicated: { label: 'Duplicirana anketa', tone: 'neutral' },
}

export const auditActionGroups: { label: string; actions: AuditAction[] }[] = [
  {
    label: 'Prijave i odjave',
    actions: ['LoginSucceeded', 'LoginFailed', 'AccountLocked', 'LoginDeniedDeactivated', 'LoggedOut'],
  },
  {
    label: 'Korisnički računi',
    actions: ['UserRegistered', 'ProfileUpdated', 'PasswordChanged', 'UserRoleChanged', 'UserImported'],
  },
  { label: 'Ankete', actions: ['SurveyCreated', 'SurveyUpdated', 'SurveyDuplicated'] },
]

const dateTimeFormat = new Intl.DateTimeFormat('hr-HR', {
  dateStyle: 'medium',
  timeStyle: 'short',
})

export function formatOccurredAt(occurredAt: string): string {
  return dateTimeFormat.format(new Date(occurredAt))
}
