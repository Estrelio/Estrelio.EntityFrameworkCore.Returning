// -----------------------------------------------------------------------
// <copyright file="ShopDbContext.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning.Tests;

using Microsoft.EntityFrameworkCore;

/// <summary>A small shop, to run updates against.</summary>
/// <param name="connectionString">The connection string.</param>
/// <param name="usesUpdateReturning">Whether the context turns the package on.</param>
public sealed class ShopDbContext(string connectionString, bool usesUpdateReturning = true) : DbContext
{
    /// <summary>Gets the shops.</summary>
    public DbSet<Shop> Shops => this.Set<Shop>();

    /// <summary>Gets the items. A deleted item is hidden by a query filter, and an item always loads its shop.</summary>
    public DbSet<Item> Items => this.Set<Item>();

    /// <inheritdoc />
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql(connectionString);
        if (usesUpdateReturning)
        {
            optionsBuilder.UseUpdateReturning();
        }
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>().HasQueryFilter(item => !item.IsDeleted);
        modelBuilder.Entity<Item>().Navigation(item => item.Shop).AutoInclude();
    }
}
