// Tokens are kept in sessionStorage: they survive a page refresh in the same tab,
// but are gone when the tab is closed (shared computers, SCRUM-516). Never log them.

export interface StoredTokens {
  accessToken: string
  refreshToken: string
}

const storageKey = 'student-surveys.tokens'

export const tokenStorage = {
  read(): StoredTokens | null {
    try {
      const raw = sessionStorage.getItem(storageKey)
      if (!raw) return null
      const parsed = JSON.parse(raw) as Partial<StoredTokens>
      return parsed.accessToken && parsed.refreshToken
        ? { accessToken: parsed.accessToken, refreshToken: parsed.refreshToken }
        : null
    } catch {
      return null
    }
  },

  save(tokens: StoredTokens): void {
    try {
      sessionStorage.setItem(storageKey, JSON.stringify(tokens))
    } catch {
      // Storage can be blocked (private mode); the session then lasts until refresh.
    }
  },

  clear(): void {
    try {
      sessionStorage.removeItem(storageKey)
    } catch {
      // ignore
    }
  },
}
