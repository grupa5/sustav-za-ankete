using Microsoft.EntityFrameworkCore;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Common.Interfaces;

public interface IDbContext
{
    DbSet<User> Users { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<Survey> Surveys { get; }

    DbSet<AuditLog> AuditLogs { get; }

    DbSet<TEntity> Set<TEntity>() where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
