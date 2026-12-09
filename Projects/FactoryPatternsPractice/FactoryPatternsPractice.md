# Factory Patterns Practice (C# / .NET Interview Prep)

A practical comparison of object creation patterns in C#, progressing from tightly coupled instantiation to decoupled polymorphism and modern .NET Dependency Injection.

---

## Project Structure

- **`INotifier.cs` / `EmailNotifier.cs` / `SmsNotifier.cs`** — Product abstraction and concrete implementations.
- **`BadAlertService.cs`** — Baseline anti-pattern mixing business workflow with hardcoded `new` creation (`switch`).
- **`NotifierFactory.cs`** — **Simple Factory** (centralizes creation in one static method; fixes SRP/duplication, still has a central `switch`).
- **`NotificationCreator.cs` / `EmailNotificationCreator.cs` / `SmsNotificationCreator.cs`** — **Classic GoF Factory Method** (defers creation to subclasses via inheritance; satisfies Open/Closed Principle).
- **`Program.cs`** — Runnable comparison of all implemented approaches.

---

## Pattern Progression & When to Use What

| Approach | Core Mechanism | Fixes | Trade-off |
| :--- | :--- | :--- | :--- |
| **Hardcoded (`BadAlertService`)** | `switch` + `new` inside business logic | Nothing (baseline) | Violates SRP and OCP; hard to unit test |
| **Simple Factory (`NotifierFactory`)** | Centralized `static` creation method | Single Responsibility & duplicate `switch` blocks | Not an official GoF pattern; central `switch` still changes when adding types |
| **Factory Method (`NotificationCreator`)** | Inheritance + `abstract` factory method | Open/Closed Principle (add subclasses without editing existing code) | Creates a parallel creator class hierarchy |
| **Abstract Factory** *(Conceptual)* | Composition of multiple factory methods | Guarantees compatibility across a **family** of related products | Heavy boilerplate; harder to add new product types to the family |
| **.NET 8+ Keyed Services** *(Conceptual)* | Built-in DI container keyed registration & resolution | Eliminates manual factory classes and `switch` statements in DI apps | String/object keys can fail at runtime if mistyped |

---

## Conceptual Interview Notes (Not Implemented in Code)

### 1. Abstract Factory vs. Factory Method
- **Factory Method** uses **inheritance** to defer instantiation of **one** product type (`INotifier`) to subclasses.
- **Abstract Factory** uses **composition** to create a **family of related products** that must work together (for example, pairing `EmailFormatter` + `EmailNotifier` vs. `SmsFormatter` + `SmsNotifier` so incompatible types are never mixed).
- **Seniority Trade-off:** Adding a new *product family* (e.g., Push notifications) is easy and follows OCP, whereas adding a new *product* to every family requires modifying the abstract factory interface and all existing concrete factories.

### 2. Modern .NET 8+ Replacement: Keyed Services
In modern ASP.NET Core or `Microsoft.Extensions.DependencyInjection` applications, **Keyed Services** replace manual factories when selecting between multiple implementations of the same interface:

```csharp
// 1. Registration
services.AddKeyedTransient<INotifier, EmailNotifier>("email");
services.AddKeyedTransient<INotifier, SmsNotifier>("sms");

// 2. Compile-time injection when key is fixed
public sealed class OrderService([FromKeyedServices("email")] INotifier notifier)
{
    public void Confirm(string msg) => notifier.Send(msg);
}

// 3. Runtime lookup when key is dynamic (e.g., route, config, payload)
INotifier dynamicNotifier = serviceProvider.GetRequiredKeyedService<INotifier>(channel);