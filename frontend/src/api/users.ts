import { apiRequest } from './client'

export type UserRole = 'Student' | 'StudentAssociationMember' | 'Admin'

export interface User {
  id: string
  email: string
  username: string
  firstName: string
  lastName: string
  jmbag: string | null
  role: UserRole
  isActive: boolean
  createdAt: string
}

export interface CurrentUserResponse {
  user: User
  permissions: string[]
}

export interface UsersResponse {
  users: User[]
}

export interface ImportedUser {
  line: number
  id: string
  email: string
  username: string
  firstName: string
  lastName: string
  role: UserRole
  temporaryPassword: string
}

export interface RejectedImportRow {
  line: number
  email: string
  reason: string
}

export interface ImportUsersResponse {
  importedCount: number
  rejectedCount: number
  imported: ImportedUser[]
  rejected: RejectedImportRow[]
}

export interface UpdateProfileRequest {
  firstName: string
  lastName: string
  username: string
}

export const usersApi = {
  me: (accessToken: string) => apiRequest<CurrentUserResponse>('/api/users/me', { accessToken }),

  updateMe: (accessToken: string, body: UpdateProfileRequest) =>
    apiRequest<User>('/api/users/me', { method: 'PUT', body, accessToken }),

  list: (accessToken: string) => apiRequest<UsersResponse>('/api/users', { accessToken }),

  changeRole: (accessToken: string, userId: string, role: UserRole) =>
    apiRequest<User>(`/api/users/${encodeURIComponent(userId)}/role`, { method: 'PUT', body: { role }, accessToken }),

  importUsers: (accessToken: string, content: string) =>
    apiRequest<ImportUsersResponse>('/api/users/import', { method: 'POST', body: { content }, accessToken }),
}

export const roleLabels: Record<UserRole, string> = {
  Student: 'Student',
  StudentAssociationMember: 'Član studentske udruge',
  Admin: 'Administrator',
}

export const allRoles: UserRole[] = ['Student', 'StudentAssociationMember', 'Admin']

// Mirrors StudentSurveys.Api/Authorization/Policies.cs.
export const permissions = {
  editOwnProfile: 'profile.edit-own',
  viewUsers: 'users.view',
  manageUserRoles: 'users.manage-roles',
  importUsers: 'users.import',
} as const
