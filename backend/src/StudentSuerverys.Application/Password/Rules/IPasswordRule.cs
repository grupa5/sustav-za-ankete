using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Rules;

// SOLID – O (Open/Closed): novo pravilo za lozinku dodaje se kao nova klasa koja implementira ovo sučelje i registrira se u DI, a handler se ne mijenja.
// SOLID – L (Liskov Substitution): svaka implementacija poštuje isti ugovor – vraća null kad lozinka prolazi ili Error kad ne prolazi, ne baca iznimke i nema nuspojava, pa ih handler sve tretira jednako.
// SOLID – I (Interface Segregation): sučelje ima samo jednu metodu koju handler stvarno treba, umjesto "debelog" servisa za sigurnost.
public interface IPasswordRule
{
    /// <summary>Returns <c>null</c> when the new password satisfies the rule, otherwise the error to report.</summary>
    Error? Check(PasswordChangeContext context);
}
