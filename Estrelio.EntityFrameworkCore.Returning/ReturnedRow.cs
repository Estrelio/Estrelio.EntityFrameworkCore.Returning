// -----------------------------------------------------------------------
// <copyright file="ReturnedRow.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning;

/// <summary>Which version of a changed row the update returns.</summary>
public enum ReturnedRow
{
    /// <summary>The row as it was before the update.</summary>
    Old,

    /// <summary>The row as it is after the update.</summary>
    New,
}
