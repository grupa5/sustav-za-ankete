using System.Text.Json.Serialization;

namespace StudentSurveys.Core.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<QuestionType>))]
public enum QuestionType
{
    SingleChoice = 1,

    MultipleChoice = 2,

    Text = 3,

    Rating = 4,
}
