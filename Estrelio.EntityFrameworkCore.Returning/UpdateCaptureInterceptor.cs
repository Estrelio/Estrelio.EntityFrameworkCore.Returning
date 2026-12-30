// -----------------------------------------------------------------------
// <copyright file="UpdateCaptureInterceptor.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning;

using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// Takes the SQL that EF Core writes for an <c>ExecuteUpdateAsync</c> instead of letting it run. It does so only inside
/// <see cref="CaptureAsync"/>, so every other command runs as usual.
/// </summary>
internal sealed class UpdateCaptureInterceptor : DbCommandInterceptor
{
    /// <summary>The one instance, which holds no state of its own.</summary>
    public static readonly UpdateCaptureInterceptor Instance = new();

    private static readonly AsyncLocal<Capture?> CurrentCapture = new();

    private UpdateCaptureInterceptor()
    {
    }

    /// <summary>Runs an update up to the point where it would be sent, and returns its SQL.</summary>
    /// <param name="executeUpdateAsync">Calls <c>ExecuteUpdateAsync</c>.</param>
    /// <returns>The SQL and copies of its parameters.</returns>
    public static async Task<(string Sql, object[] Parameters)> CaptureAsync(Func<Task> executeUpdateAsync)
    {
        Capture capture = new();

        // The value flows into the update below, and never out to the caller or to a request that runs at the same time.
        CurrentCapture.Value = capture;
        await executeUpdateAsync().ConfigureAwait(false);
        return (
            capture.Sql ?? throw new InvalidOperationException("EF Core sent no SQL for the update."),
            capture.Parameters);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (CurrentCapture.Value is not { } capture)
        {
            return ValueTask.FromResult(result);
        }

        capture.Sql = command.CommandText;

        // A parameter belongs to one command only, so the second command needs copies.
        capture.Parameters = [.. command.Parameters.Cast<ICloneable>().Select(parameter => parameter.Clone())];
        return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
    }

    private sealed class Capture
    {
        public string? Sql { get; set; }

        public object[] Parameters { get; set; } = [];
    }
}
