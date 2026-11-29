import { apiRequest } from './client'

export interface RegisterRequest {
  email: string
  username: string
  password: string
  firstName: string
  lastName: string
  jmbag: string
}

export interface RegisterResponse {
  id: string
  email: string
  username: string
  firstName: string
  lastName: string
  jmbag: string | null
  role: string
  createdAt: string
}

export interface TokenResponse {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  tokenType: string
}

export const authApi = {
  register: (request: RegisterRequest) =>
    apiRequest<RegisterResponse>('/api/auth/register', { method: 'POST', body: request }),

  login: (email: string, password: string) =>
    apiRequest<TokenResponse>('/api/auth/login', { method: 'POST', body: { email, password } }),

  refresh: (refreshToken: string) =>
    apiRequest<TokenResponse>('/api/auth/refresh', { method: 'POST', body: { refreshToken } }),

  logout: (refreshToken: string) =>
    apiRequest<void>('/api/auth/logout', { method: 'POST', body: { refreshToken } }),
}
