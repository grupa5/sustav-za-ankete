import { apiRequest } from './client'

export const changeOwnPasswordPermission = 'profile.change-password'

export const passwordApi = {
  change: (accessToken: string, currentPassword: string, newPassword: string) =>
    apiRequest<void>('/api/users/me/password', {
      method: 'PUT',
      body: { currentPassword, newPassword },
      accessToken,
    }),
}
