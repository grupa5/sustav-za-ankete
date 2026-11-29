// Client-side rules mirror the backend (StudentSurveys.Core/Constants/UserRules.cs and RegisterCommandValidator).
// The backend stays the source of truth; these only give faster feedback in Croatian.

export const rules = {
  emailMaxLength: 256,
  usernameMinLength: 3,
  usernameMaxLength: 50,
  usernamePattern: /^[a-zA-Z0-9._-]+$/,
  nameMaxLength: 100,
  jmbagPattern: /^[0-9]{10}$/,
  passwordMinLength: 5,
  passwordMaxLength: 128,
}

// Same idea as the backend check: something@domain.tld, no spaces.
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function validateEmail(value: string): string | null {
  const email = value.trim()
  if (!email) return 'Unesite email adresu.'
  if (email.length > rules.emailMaxLength) return `Email može imati najviše ${rules.emailMaxLength} znakova.`
  if (!emailPattern.test(email)) return 'Unesite ispravnu email adresu (npr. ime.prezime@algebra.hr).'
  return null
}

export function validateUsername(value: string): string | null {
  const username = value.trim()
  if (!username) return 'Unesite korisničko ime.'
  if (username.length < rules.usernameMinLength || username.length > rules.usernameMaxLength)
    return `Korisničko ime mora imati od ${rules.usernameMinLength} do ${rules.usernameMaxLength} znakova.`
  if (!rules.usernamePattern.test(username))
    return 'Korisničko ime smije sadržavati samo slova, brojke te znakove . _ -'
  return null
}

export function validateName(value: string, label: string): string | null {
  const name = value.trim()
  if (!name) return `Unesite ${label}.`
  if (name.length > rules.nameMaxLength) return `Polje može imati najviše ${rules.nameMaxLength} znakova.`
  return null
}

export function validateJmbag(value: string): string | null {
  const jmbag = value.trim()
  if (!jmbag) return 'Unesite JMBAG.'
  if (!rules.jmbagPattern.test(jmbag)) return 'JMBAG mora imati točno 10 znamenki.'
  return null
}

export function validatePassword(value: string): string | null {
  if (!value) return 'Unesite lozinku.'
  if (value.length < rules.passwordMinLength) return `Lozinka mora imati najmanje ${rules.passwordMinLength} znakova.`
  if (value.length > rules.passwordMaxLength) return `Lozinka može imati najviše ${rules.passwordMaxLength} znakova.`
  return null
}
