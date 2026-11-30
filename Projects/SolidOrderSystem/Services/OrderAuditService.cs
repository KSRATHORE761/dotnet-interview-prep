using SolidOrderSystem.Repositories;

namespace SolidOrderSystem.Services;

public class OrderAuditService
{
    private readonly IReadOrderRepository _readRepo;
    public OrderAuditService(IReadOrderRepository readRepo)
    {
        _readRepo = readRepo;
    }
    public void PrintSummary()
    {
        var orders = _readRepo.GetAll().ToList();
        Console.WriteLine($"\n--- Audit Report: {orders.Count} Total Orders | Revenue: {orders.Sum(o => o.FinalTotal):C} ---");
    }
}