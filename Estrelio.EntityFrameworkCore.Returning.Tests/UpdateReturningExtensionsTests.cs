// -----------------------------------------------------------------------
// <copyright file="UpdateReturningExtensionsTests.cs" company="Estrelio">
// Copyright (c) Estrelio. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace Estrelio.EntityFrameworkCore.Returning.Tests;

using Microsoft.EntityFrameworkCore;

/// <summary>Tests for <see cref="UpdateReturningExtensions"/> against PostgreSQL.</summary>
/// <param name="postgreSql">The PostgreSQL server.</param>
public sealed class UpdateReturningExtensionsTests(PostgreSqlFixture postgreSql) : IClassFixture<PostgreSqlFixture>
{
    [Theory]
    [InlineData(ReturnedRow.Old, 5)]
    [InlineData(ReturnedRow.New, 6)]
    public async Task ReturnsTheChosenRowAndUpdatesOnceAsync(ReturnedRow returnedRow, int expected)
    {
        Item item = new() { SoldCount = 5 };
        Item other = new() { SoldCount = 5 };
        await postgreSql.SeedAsync(NewName(), item, other);
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();

        List<Item> returned = await SellOneAsync(dbContext, item.Id, returnedRow);

        Item only = returned.ShouldHaveSingleItem();
        (only.Id, only.SoldCount).ShouldBe((item.Id, expected));
        dbContext.ChangeTracker.Entries().ShouldBeEmpty();
        (await ReadSoldCountAsync(item.Id)).ShouldBe(6);
        (await ReadSoldCountAsync(other.Id)).ShouldBe(5);
    }

    [Fact]
    public async Task ReturnsADifferentOldRowToEachCaller_WhenTheyRunTogetherAsync()
    {
        Item item = new();
        await postgreSql.SeedAsync(NewName(), item);

        List<Item>[] returned = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await using ShopDbContext dbContext = postgreSql.CreateDbContext();
            return await SellOneAsync(dbContext, item.Id, ReturnedRow.Old);
        }));

        returned.Select(items => items.Single().SoldCount).ShouldBe(Enumerable.Range(0, 20), ignoreOrder: true);
        (await ReadSoldCountAsync(item.Id)).ShouldBe(20);
    }

    [Fact]
    public async Task ReturnsEveryMatchedRow_WhenTheFilterReadsAnotherTableAsync()
    {
        string shopName = NewName();
        Item[] items = [new(), new(), new() { IsDeleted = true }];
        await postgreSql.SeedAsync(shopName, items);
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();

        List<Item> returned = await dbContext.Items
            .Where(item => item.Shop!.Name == shopName)
            .ExecuteUpdateReturningAsync(
                dbContext,
                ReturnedRow.New,
                setters => setters.SetProperty(item => item.SoldCount, 7),
                TestContext.Current.CancellationToken);

        // The deleted item is left out by the query filter.
        returned.Select(item => item.Id).ShouldBe(items.Take(2).Select(item => item.Id), ignoreOrder: true);
        returned.ShouldAllBe(item => item.SoldCount == 7);
        (await ReadSoldCountAsync(items[2].Id)).ShouldBe(0);
    }

    [Fact]
    public async Task KeepsBraces_WhenTheSqlContainsThemAsync()
    {
        await postgreSql.SeedAsync("{0} {name}");
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();

        // EF Core writes a constant into the SQL itself, where "{0}" looks like a placeholder.
        List<Shop> returned = await dbContext.Shops
            .Where(shop => shop.Name == "{0} {name}")
            .ExecuteUpdateReturningAsync(
                dbContext,
                ReturnedRow.New,
                setters => setters.SetProperty(shop => shop.Name, shop => shop.Name + "{1}"),
                TestContext.Current.CancellationToken);

        returned.ShouldHaveSingleItem().Name.ShouldBe("{0} {name}{1}");
    }

    [Fact]
    public async Task ReturnsNothing_WhenNoRowMatchesAsync()
    {
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();

        (await SellOneAsync(dbContext, itemId: -1, ReturnedRow.Old)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ThrowsAndUpdatesNothing_WhenTheContextDoesNotTurnItOnAsync()
    {
        Item item = new();
        await postgreSql.SeedAsync(NewName(), item);
        await using ShopDbContext dbContext = postgreSql.CreateDbContext(usesUpdateReturning: false);

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            SellOneAsync(dbContext, item.Id, ReturnedRow.Old));

        exception.Message.ShouldContain(nameof(UpdateReturningExtensions.UseUpdateReturning));
        (await ReadSoldCountAsync(item.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task LeavesExecuteUpdateAloneAsync()
    {
        Item item = new();
        await postgreSql.SeedAsync(NewName(), item);
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();
        await SellOneAsync(dbContext, item.Id, ReturnedRow.Old);

        int updatedCount = await dbContext.Items
            .Where(candidate => candidate.Id == item.Id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(candidate => candidate.SoldCount, 9),
                TestContext.Current.CancellationToken);

        updatedCount.ShouldBe(1);
        (await ReadSoldCountAsync(item.Id)).ShouldBe(9);
    }

    private static string NewName()
    {
        return $"Shop {Guid.CreateVersion7()}";
    }

    private static async Task<List<Item>> SellOneAsync(ShopDbContext dbContext, int itemId, ReturnedRow returnedRow)
    {
        return await dbContext.Items
            .Where(item => item.Id == itemId)
            .ExecuteUpdateReturningAsync(
                dbContext,
                returnedRow,
                setters => setters.SetProperty(item => item.SoldCount, item => item.SoldCount + 1),
                TestContext.Current.CancellationToken);
    }

    private async Task<int> ReadSoldCountAsync(int itemId)
    {
        await using ShopDbContext dbContext = postgreSql.CreateDbContext();
        return await dbContext.Items
            .IgnoreQueryFilters()
            .Where(item => item.Id == itemId)
            .Select(item => item.SoldCount)
            .SingleAsync(TestContext.Current.CancellationToken);
    }
}
