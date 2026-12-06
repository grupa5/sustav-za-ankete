import { apiRequest } from './client'

// Mirrors Policies.ChangeOwnPassword in StudentSurveys.Api/Authorization/Policies.cs.
export const changeOwnPasswordPermission = 'profile.change-password'

// SOLID – S (Single Responsibility): modul samo šalje zahtjev za promjenu lozinke; stranica ne zna ništa o HTTP-u ni ruti API-ja.
export const passwordApi = {
  /** PUT /api/users/me/password → 204. Throws ApiError (e.g. code Password.InvalidCurrentPassword) on failure. */
  change: (accessToken: string, currentPassword: string, newPassword: string) =>
    apiRequest<void>('/api/users/me/password', {
      method: 'PUT',
      body: { currentPassword, newPassword },
      accessToken,
    }),
}
