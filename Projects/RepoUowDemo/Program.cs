using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

// An in-memory SQLite database lives as long as this connection stays open.
using var connection = new SqliteConnection("DataSource=:memory:");
connection.Open();

var options = new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options;

ShopContext NewContext() => new(options);

using (var setup = NewContext())
{
    setup.Database.EnsureCreated();
    setup.Products.Add(new Product { Name = "Keyboard", Stock = 5, Price = 40m });
    setup.SaveChanges();
}

async Task PrintState(string label)
{
    using var db = NewContext();
    var product = await db.Products.SingleAsync();
    var orders = await db.Orders.CountAsync();
    Console.WriteLine($"{label,-45} stock = {product.Stock}, orders = {orders}");
}

await PrintState("Start");

// ---------------------------------------------------------------
// PART 1: WITHOUT a Unit of Work (two SaveChanges calls)
// ---------------------------------------------------------------
try
{
    using var db = NewContext();
    var product = await db.Products.SingleAsync();

    product.Stock -= 2;
    await db.SaveChangesAsync();                 // commit 1: stock reduced

    throw new Exception("Simulated crash");      // something fails between the two saves

    // db.Orders.Add(...); await db.SaveChangesAsync();   // commit 2 never happens
}
catch (Exception ex)
{
    Console.WriteLine($"Part 1 failed: {ex.Message}");
}
await PrintState("After Part 1 (INCONSISTENT)");

// ---------------------------------------------------------------
// PART 2: WITH a Unit of Work (one SaveChanges, all or nothing)
// ---------------------------------------------------------------
using (var db = NewContext())
{
    var service = new OrderService(new UnitOfWork(db));
    await service.PlaceOrderAsync(productId: 1, quantity: 2, simulateCrash: false);
}
await PrintState("After successful order");

try
{
    using var db = NewContext();
    var service = new OrderService(new UnitOfWork(db));
    await service.PlaceOrderAsync(productId: 1, quantity: 1, simulateCrash: true);
}
catch (Exception ex)
{
    Console.WriteLine($"Part 2 failed: {ex.Message}");
}
await PrintState("After failed order (NOTHING changed)");