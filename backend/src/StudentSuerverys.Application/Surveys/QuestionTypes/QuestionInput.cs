using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.QuestionTypes;

public sealed record QuestionInput(
    string Text,
    QuestionType Type,
    bool IsRequired,
    IReadOnlyList<string>? Options,
    int? ScaleMax);
