// -----------------------------------------------------------------------
// <copyright file="PostgreSqlFixture.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning.Tests;

using Testcontainers.PostgreSql;

/// <summary>One PostgreSQL server for all tests. Each test uses a shop of its own.</summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

    /// <summary>Creates a database context.</summary>
    /// <param name="usesUpdateReturning">Whether the context turns the package on.</param>
    /// <returns>The context.</returns>
    public ShopDbContext CreateDbContext(bool usesUpdateReturning = true)
    {
        return new ShopDbContext(this._container.GetConnectionString(), usesUpdateReturning);
    }

    /// <summary>Saves a shop with items.</summary>
    /// <param name="shopName">The shop's name.</param>
    /// <param name="items">The items.</param>
    /// <returns>A task.</returns>
    public async Task SeedAsync(string shopName, params Item[] items)
    {
        await using ShopDbContext dbContext = this.CreateDbContext();
        Shop shop = new() { Name = shopName };
        dbContext.Shops.Add(shop);
        foreach (Item item in items)
        {
            item.Shop = shop;
        }

        dbContext.Items.AddRange(items);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await this._container.StartAsync(TestContext.Current.CancellationToken);
        await using ShopDbContext dbContext = this.CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await this._container.DisposeAsync();
    }
}
