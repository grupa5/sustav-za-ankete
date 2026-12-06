namespace StudentSuerverys.Application.Password.Rules;

// SOLID – I (Interface Segregation): pravila dobivaju samo podatke koje trebaju za provjeru, a ne cijeli User entitet ni IDbContext s metodama za mijenjanje.
public sealed record PasswordChangeContext(string CurrentPassword, string NewPassword, string Username);
