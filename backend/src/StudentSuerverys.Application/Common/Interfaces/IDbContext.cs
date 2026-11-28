using Microsoft.EntityFrameworkCore;

namespace StudentSuerverys.Application.Common.Interfaces;

public interface IDbContext
{
    DbSet<TEntity> Set<TEntity>() where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
