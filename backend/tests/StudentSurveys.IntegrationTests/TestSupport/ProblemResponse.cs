namespace StudentSurveys.IntegrationTests.TestSupport;

public sealed record ProblemResponse(int Status, string Title, string Code, Dictionary<string, string[]>? Errors);
