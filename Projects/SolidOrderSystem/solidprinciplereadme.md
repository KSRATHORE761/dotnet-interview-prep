# SolidOrderSystem — SOLID Principles in C# & .NET

A practical C# / .NET console application demonstrating all five **SOLID principles** through an end-to-end **Order Processing System**.

## How to Run

```bash
dotnet restore
dotnet build
dotnet run
```

## Project Structure

```text
SolidOrderSystem/
├── Domain/
│   ├── IShippable.cs
│   └── Order.cs
├── Repositories/
│   └── IOrderRepositories.cs
├── Discounts/
│   └── DiscountRules.cs
├── Warehouse/
│   └── WarehouseWorkers.cs
├── Services/
│   ├── OrderValidator.cs
│   ├── EmailSender.cs
│   ├── OrderAuditService.cs
│   └── OrderService.cs
├── Program.cs
└── solidprinciplereadme.md
```

---

## Where Each SOLID Principle Is Implemented

| Principle | Files & Classes | Implementation & Benefit |
| :--- | :--- | :--- |
| **S — Single Responsibility (SRP)** | `Services/OrderValidator.cs`<br>`Repositories/IOrderRepositories.cs`<br>`Services/EmailSender.cs`<br>`Services/OrderService.cs` | Separated validation, persistence, and notifications into dedicated classes. `OrderService` only orchestrates the workflow, giving each class **one reason to change**. |
| **O — Open/Closed (OCP)** | `Discounts/DiscountRules.cs` (`IDiscountRule`, `RegularDiscount`, `PremiumDiscount`, `VipDiscount`, `DiscountCalculator`) | `DiscountCalculator` receives `IEnumerable<IDiscountRule>` and selects the matching rule dynamically. New discount tiers can be added by creating a new class and registering it in `Program.cs` **without modifying `DiscountCalculator`**. |
| **L — Liskov Substitution (LSP)** | `Domain/IShippable.cs`<br>`Domain/Order.cs` (`Order`, `PhysicalOrder`, `DigitalOrder`) | Moved `Ship()` out of the base `Order` class into `IShippable`. `PhysicalOrder` implements `IShippable`, while `DigitalOrder` does not—preventing `NotSupportedException` errors when processing subtypes. |
| **I — Interface Segregation (ISP)** | `Repositories/IOrderRepositories.cs` (`IReadOrderRepository`, `IWriteOrderRepository`)<br>`Warehouse/WarehouseWorkers.cs` (`IOrderPacker`, `IBreakSchedule`) | 1. Split repository operations so `OrderAuditService` only depends on `IReadOrderRepository` and `OrderService` only depends on `IWriteOrderRepository`.<br>2. Separated `IBreakSchedule` (`Eat`/`Sleep`) from `IOrderPacker` so `RobotPacker` is never forced to implement human break methods. |
| **D — Dependency Inversion (DIP)** | `Services/OrderService.cs`<br>`Program.cs` | `OrderService` depends only on abstractions (`IWriteOrderRepository`, `IOrderPacker`, `IEmailSender`) injected via its constructor. `Program.cs` acts as the composition root wiring concrete classes via `ServiceCollection`. |

---

## Step-by-Step Execution Flow (`OrderService.PlaceOrder`)

1. **`_validator.Validate(order)` (SRP):** Validates items and total amount in a dedicated validator class.
2. **`_discountCalculator.Calculate(...)` (OCP):** Applies the customer's discount strategy without `if/else` chains.
3. **`_writeRepo.Save(order)` (ISP + DIP):** Persists the order through a narrow, write-only interface.
4. **`_packer.Pack(order)` (ISP + DIP):** Packs the order using whichever worker (`RobotPacker` or `HumanPacker`) is configured in `Program.cs`.
5. **`if (order is IShippable shippableOrder)` (LSP):** Ships physical orders safely without affecting digital orders.
6. **`_email.Send(...)` (SRP + DIP):** Sends confirmation via an abstracted notification interface.

---

## Practice Drills

- **OCP Drill:** Add a `CorporateDiscount` (15%) class in `Discounts/DiscountRules.cs` and register it in `Program.cs` without editing `DiscountCalculator` or `OrderService`.
- **DIP / ISP Drill:** Swap `RobotPacker` for `HumanPacker` in `Program.cs` in a single line.
- **LSP Drill:** Create a `GiftCardOrder : Order` class and run it through `OrderService.PlaceOrder` to confirm it processes cleanly without shipping errors.
- **Unit Testing Drill:** Add an `xUnit` test project and test `OrderService` using fake implementations of `IWriteOrderRepository`, `IOrderPacker`, and `IEmailSender`.
