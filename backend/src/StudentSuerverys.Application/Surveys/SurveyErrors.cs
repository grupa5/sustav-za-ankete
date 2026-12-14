using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Surveys;

public static class SurveyErrors
{
    public static readonly Error NoQuestions =
        Error.Validation("Survey.NoQuestions", "Anketa mora sadržavati najmanje 1 pitanje.");

    public static readonly Error NotFound =
        Error.NotFound("Survey.NotFound", "Anketa nije pronađena.");

    public static readonly Error NotOwner =
        Error.Forbidden("Survey.NotOwner", "Možete mijenjati samo ankete koje ste sami kreirali.");

    public static readonly Error NotEditable =
        Error.Conflict("Survey.NotEditable", "Uređivati se mogu samo nacrti i predlošci. Objavljena anketa se ne može mijenjati.");
}
