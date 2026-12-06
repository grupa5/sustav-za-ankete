using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

// SOLID – O (Open/Closed): svaki tip pitanja ima svoju klasu koja implementira ovo sučelje.
// Novi tip pitanja (npr. "rangiranje") dodaje se NOVOM klasom i jednom linijom u DI-ju –
// validator, handler i postojeći tipovi ostaju netaknuti (nema switch/if-else po tipu).
//
// SOLID – I (Interface Segregation): sučelje ima samo ono što treba za KREIRANJE pitanja
// (koji tip pokriva i kako se provjerava definicija). Glasanje i izračun rezultata dobit će
// svoja mala sučelja u kasnijim pričama, umjesto jednog "debelog" IQuestionType koji bi
// npr. tekstualno pitanje tjerao da implementira zbrajanje glasova.
//
// SOLID – L (Liskov Substitution) – ugovor koji MORA poštovati svaka implementacija:
//   * vraća praznu listu kad je pitanje ispravno, inače listu povreda pravila;
//   * nikad ne baca iznimku za neispravan unos (to je normalna povreda pravila);
//   * nema nuspojava (ne mijenja pitanje, ne piše u bazu).
// Zato validator može raditi s bilo kojom implementacijom bez provjere o kojoj se radi.
public interface IQuestionTypeRules
{
    QuestionType Type { get; }

    IReadOnlyList<QuestionRuleViolation> Validate(QuestionInput question);
}

public sealed record QuestionRuleViolation(string PropertyName, string Message);
