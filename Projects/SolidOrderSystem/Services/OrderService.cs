using SolidOrderSystem.Discounts;
using SolidOrderSystem.Domain;
using SolidOrderSystem.Repositories;
using SolidOrderSystem.Warehouse;

namespace SolidOrderSystem.Services;

public class OrderService
{
    private readonly OrderValidator _validator;
    private readonly DiscountCalculator _discountCalculator;
    private readonly IWriteOrderRepository _writeRepo;
    private readonly IOrderPacker _packer;
    private readonly IEmailSender _email;

    public OrderService(
        OrderValidator validator,
        DiscountCalculator discountCalculator,
        IWriteOrderRepository writeRepo,
        IOrderPacker packer,
        IEmailSender email)
    {
        _validator = validator;
        _discountCalculator = discountCalculator;
        _writeRepo = writeRepo;
        _packer = packer;
        _email = email;
    }

    public void PlaceOrder(Order order, string customerType)
    {
        _validator.Validate(order);
        var discount = _discountCalculator.Calcuate(customerType,order.Total);
        order.FinalTotal = order.Total - discount;

        _writeRepo.save(order);
        _packer.Pack(order);
        if(order is IShippable shippableOrder)
        {
            shippableOrder.Ship();
        }

        _email.Send(order.CustomerEmail,"Order placed", $"Thanks! Final total: {order.FinalTotal:C}");
    }
}