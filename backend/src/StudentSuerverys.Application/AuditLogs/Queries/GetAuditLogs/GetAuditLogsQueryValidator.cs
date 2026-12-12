using FluentValidation;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

public sealed class GetAuditLogsQueryValidator : AbstractValidator<GetAuditLogsQuery>
{
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.Action)
            .Must(action => Enum.GetNames<AuditAction>().Contains(action, StringComparer.Ordinal))
            .When(x => x.Action is not null)
            .WithMessage("Nepoznata vrsta aktivnosti.");

        RuleFor(x => x.To)
            .GreaterThan(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("Završni datum mora biti nakon početnog.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, AuditLogRules.MaxPageSize);
    }
}
