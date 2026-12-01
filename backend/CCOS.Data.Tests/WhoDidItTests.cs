using CCOS.Data;
using CCOS.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CCOS.Data.Tests;

/// <summary>
/// CAR-122: saving a removal, a restore or an order status change records who did it and when.
/// </summary>
public class WhoDidItTests
{
    [Fact]
    public async Task Removing_a_product_saves_who_and_when_and_restoring_clears_it()
    {
        await using SqliteConnection connection = await OpenAsync();
        int productId;
        await using (AppDbContext setup = await NewContextAsync(connection, actor: null))
        {
            Product shirt = NewProduct();
            setup.Products.Add(shirt);
            await setup.SaveChangesAsync();
            productId = shirt.ProductId;
        }

        await using (AppDbContext officer = await NewContextAsync(connection, new FixedActor("Officer Sample")))
        {
            Product shirt = await officer.Products.SingleAsync(product => product.ProductId == productId);
            shirt.IsActive = false;
            await officer.SaveChangesAsync();
        }

        await using (AppDbContext check = await NewContextAsync(connection, actor: null))
        {
            Product removed = await check.Products.IgnoreQueryFilters().SingleAsync(product => product.ProductId == productId);
            Assert.Equal("Officer Sample", removed.RemovedByName);
            Assert.NotNull(removed.RemovedAtUtc);

            removed.IsActive = true;
            await check.SaveChangesAsync();
            Assert.Null(removed.RemovedByName);
            Assert.Null(removed.RemovedAtUtc);
        }
    }

    [Fact]
    public async Task Removing_a_venue_saves_who_and_when()
    {
        await using SqliteConnection connection = await OpenAsync();
        await using AppDbContext db = await NewContextAsync(connection, new FixedActor("Officer Sample"));
        Venue hall = new() { Name = "Main Hall", Capacity = 50 };
        db.Venues.Add(hall);
        await db.SaveChangesAsync();

        hall.IsActive = false;
        await db.SaveChangesAsync();

        Assert.Equal("Officer Sample", hall.RemovedByName);
        Assert.NotNull(hall.RemovedAtUtc);
    }

    [Fact]
    public async Task Changing_an_order_status_saves_who_and_when()
    {
        await using SqliteConnection connection = await OpenAsync();
        await using AppDbContext db = await NewContextAsync(connection, new FixedActor("Officer Sample"));
        Customer buyer = new() { FirstName = "Member", LastName = "Sample" };
        db.Customers.Add(buyer);
        await db.SaveChangesAsync();
        Order order = new() { CustomerId = buyer.CustomerId, OrderDate = DateTime.UtcNow, TotalAmount = 10m };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        Assert.Null(order.StatusChangedByName);

        order.Status = "Paid";
        await db.SaveChangesAsync();

        Assert.Equal("Officer Sample", order.StatusChangedByName);
        Assert.NotNull(order.StatusChangedAtUtc);
    }

    [Fact]
    public async Task Editing_something_else_leaves_who_and_when_alone()
    {
        await using SqliteConnection connection = await OpenAsync();
        await using AppDbContext db = await NewContextAsync(connection, new FixedActor("Officer Sample"));
        Product shirt = NewProduct();
        db.Products.Add(shirt);
        await db.SaveChangesAsync();

        shirt.Price = 30m;
        await db.SaveChangesAsync();

        Assert.Null(shirt.RemovedByName);
        Assert.Null(shirt.RemovedAtUtc);
    }

    [Fact]
    public async Task With_no_one_signed_in_the_time_is_still_saved()
    {
        await using SqliteConnection connection = await OpenAsync();
        await using AppDbContext db = await NewContextAsync(connection, actor: null);
        Product shirt = NewProduct();
        db.Products.Add(shirt);
        await db.SaveChangesAsync();

        shirt.IsActive = false;
        await db.SaveChangesAsync();

        Assert.Null(shirt.RemovedByName);
        Assert.NotNull(shirt.RemovedAtUtc);
    }

    private static Product NewProduct() => new()
    {
        Category = "Apparel",
        Name = "Club T-Shirt",
        Price = 25m,
        MemberPrice = 20m,
        StockQuantity = 10,
    };

    private static async Task<SqliteConnection> OpenAsync()
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<AppDbContext> NewContextAsync(SqliteConnection connection, IActorName? actor)
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        AppDbContext db = new(options, actor);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private sealed class FixedActor(string name) : IActorName
    {
        public string? Name { get; } = name;
    }
}
