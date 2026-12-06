using System.Text.Json.Serialization;

namespace StudentSurveys.Core.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<SurveyStatus>))]
public enum SurveyStatus
{
    Draft = 1,

    Template = 2,

    Active = 3,
}
