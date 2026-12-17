public class OrderService(IUnitOfWork uow)
{
    public async Task PlaceOrderAsync(int productId, int quantity, bool simulateCrash)
    {
        var product = await uow.Products.GetByIdAsync(productId)??
            throw new InvalidOperationException("Product not found");
        
        if(product.Stock < quantity)
        {
            throw new InvalidOperationException("Not enough stock");
        }
        product.Stock -=quantity;
        await uow.Orders.AddAsync(new Order
        {
            Customer = "demo",
            Total = product.Price * quantity
        });
        if (simulateCrash)
            throw new Exception("Simulated crash before commit");   // nothing was written yet

        await uow.SaveChangesAsync();
    }
}