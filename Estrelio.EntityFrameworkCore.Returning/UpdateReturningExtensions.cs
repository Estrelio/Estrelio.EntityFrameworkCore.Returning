// -----------------------------------------------------------------------
// <copyright file="UpdateReturningExtensions.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;

/// <summary>
/// Updates rows and returns them in one round trip, which EF Core cannot do itself. Needs PostgreSQL 18, the first version
/// that can return the old row.
/// </summary>
public static class UpdateReturningExtensions
{
    /// <summary>Lets a database context use <see cref="ExecuteUpdateReturningAsync"/>.</summary>
    /// <param name="optionsBuilder">The context's options.</param>
    /// <returns>The same options.</returns>
    public static DbContextOptionsBuilder UseUpdateReturning(this DbContextOptionsBuilder optionsBuilder)
    {
        return optionsBuilder.AddInterceptors(UpdateCaptureInterceptor.Instance);
    }

    /// <summary>
    /// Updates the rows that the query matches, as <c>ExecuteUpdateAsync</c> does, and returns each of them whole. EF Core
    /// does not track the returned entities, and their navigations are empty.
    /// </summary>
    /// <param name="source">The rows to update.</param>
    /// <param name="dbContext">The database context that <paramref name="source"/> comes from.</param>
    /// <param name="returnedRow">Whether to return the rows as they were before or as they are after.</param>
    /// <param name="setPropertyCalls">The columns to set.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <returns>The updated rows. The list is empty when no row matched.</returns>
    /// <exception cref="InvalidOperationException">The context does not call <see cref="UseUpdateReturning"/>.</exception>
    public static async Task<List<TEntity>> ExecuteUpdateReturningAsync<TEntity>(
        this IQueryable<TEntity> source,
        DbContext dbContext,
        ReturnedRow returnedRow,
        Action<UpdateSettersBuilder<TEntity>> setPropertyCalls,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        EnsureUpdateIsCaptured(dbContext);
        string row = returnedRow switch
        {
            ReturnedRow.Old => "old",
            ReturnedRow.New => "new",
            _ => throw new ArgumentOutOfRangeException(nameof(returnedRow), returnedRow, null),
        };
        (string sql, object[] parameters) = await UpdateCaptureInterceptor
            .CaptureAsync(() => source.ExecuteUpdateAsync(setPropertyCalls, cancellationToken))
            .ConfigureAwait(false);

        // FromSqlRaw reads braces as placeholders. The update already holds the query filters, and SQL cannot be added
        // around an update, so the filters and automatic includes are left out here.
        string returningSql = $"{sql.Replace("{", "{{").Replace("}", "}}")}\nRETURNING {row}.*";
        return await dbContext.Set<TEntity>()
            .FromSqlRaw(returningSql, parameters)
            .IgnoreQueryFilters()
            .IgnoreAutoIncludes()
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Without the interceptor the update would run at once and return nothing, so it must not start.</summary>
    private static void EnsureUpdateIsCaptured(DbContext dbContext)
    {
        CoreOptionsExtension? options = dbContext.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>();
        if (options?.Interceptors?.Contains(UpdateCaptureInterceptor.Instance) != true)
        {
            throw new InvalidOperationException(
                $"Call {nameof(UseUpdateReturning)} in {dbContext.GetType().Name}'s OnConfiguring first. Nothing was updated.");
        }
    }
}
