import { apiRequest } from './client'

export const changeOwnPasswordPermission = 'profile.change-password'

export interface ChangePasswordResponse {
  changedAt: string
  revokedSessions: number
}

export const passwordApi = {
  change: (accessToken: string, currentPassword: string, newPassword: string) =>
    apiRequest<ChangePasswordResponse>('/api/users/me/password', {
      method: 'PUT',
      body: { currentPassword, newPassword },
      accessToken,
    }),
}
