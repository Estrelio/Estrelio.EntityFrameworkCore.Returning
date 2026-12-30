// -----------------------------------------------------------------------
// <copyright file="Shop.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning.Tests;

/// <summary>A shop.</summary>
public sealed class Shop
{
    /// <summary>Gets or sets the ID.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public required string Name { get; set; }
}
