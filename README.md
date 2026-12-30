# Estrelio.EntityFrameworkCore.Returning

Updates rows with EF Core and returns them in one round trip. EF Core's own `ExecuteUpdateAsync` returns only how many
rows it changed ([dotnet/efcore#29898](https://github.com/dotnet/efcore/issues/29898)).

## Use

Turn it on in the database context:

```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder.UseUpdateReturning();
}
```

Then update and read the rows together:

```csharp
List<Voucher> vouchers = await dbContext.Vouchers
    .Where(voucher => voucher.Id == voucherId)
    .ExecuteUpdateReturningAsync(
        dbContext,
        ReturnedRow.Old,
        setters => setters.SetProperty(voucher => voucher.ClaimedCount, voucher => voucher.ClaimedCount + 1),
        cancellationToken);
```

`ReturnedRow.Old` returns the rows as they were before the update, and `ReturnedRow.New` as they are after it.

## How it works

EF Core writes the SQL. An interceptor stops the update just before it is sent, and the package sends it once, with
`RETURNING old.*` or `RETURNING new.*` at the end.

## Limits

- It needs PostgreSQL 18, the first version with `old` and `new` in `RETURNING`.
- It returns whole rows, and either the old or the new ones.
- The returned entities are not tracked, and their navigations are empty.
- Without `UseUpdateReturning()` it throws, and nothing is updated.

## Release

Raise `version` in the project file, merge, then run the **Publish NuGet Package** workflow.
