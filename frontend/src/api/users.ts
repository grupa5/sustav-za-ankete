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

export const usersApi = {
  me: (accessToken: string) => apiRequest<CurrentUserResponse>('/api/users/me', { accessToken }),
}

export const roleLabels: Record<UserRole, string> = {
  Student: 'Student',
  StudentAssociationMember: 'Član studentske udruge',
  Admin: 'Administrator',
}
