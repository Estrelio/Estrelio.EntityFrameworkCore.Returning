// -----------------------------------------------------------------------
// <copyright file="Item.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning.Tests;

/// <summary>Something that a shop sells.</summary>
public sealed class Item
{
    /// <summary>Gets or sets the ID.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the shop.</summary>
    public Shop? Shop { get; set; }

    /// <summary>Gets or sets how many were sold.</summary>
    public int SoldCount { get; set; }

    /// <summary>Gets or sets a value indicating whether the item is deleted.</summary>
    public bool IsDeleted { get; set; }
}
