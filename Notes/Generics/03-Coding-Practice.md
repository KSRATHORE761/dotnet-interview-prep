# Generics: Coding Practice (Beginner to Interview Level)

14 exercises, from easy to harder. Each one has a **task**, **expected output**, a **hint**, and the **solution** right after it.

## How to practice

1. Create a console project once: `dotnet new console -n GenericsPractice`
2. **Type each solution yourself** (don't copy and paste). Typing is what makes it stick.
3. Try the exercise **before** reading the hint, and the hint **before** the solution.
4. Run it and compare with the expected output.
5. In `Program.cs`, put your test code first and the classes **below it**. Or use separate `.cs` files.
6. Implicit usings are on by default in new projects, so `System`, `System.Linq` and `System.Collections.Generic` are already available.

| Level | Exercises | Topics |
|-------|-----------|--------|
| 1. Basics | 1 to 4 | Generic class, method, type inference |
| 2. Constraints | 5 to 7 | `IComparable<T>`, `new()`, `where T : class, IEntity` |
| 3. Delegates and data structures | 8 to 10 | `Func`, `yield`, stack, cache |
| 4. Interview level | 11 to 14 | `Result<T>`, `IEquatable<T>`, variance, paging |

---

# Level 1: Basics

## Exercise 1: `Box<T>`

**Task:** Create a generic class `Box<T>` that stores one value and has a `Show()` method. Use it with an `int`, a `string` and a `bool`.

**Expected output:**

```
Box contains: 42
Box contains: Hello
Box contains: True
```

**Hint:** `public class Box<T>` with a `Value` property and a constructor that takes `T`.

**Solution:**

```csharp
var a = new Box<int>(42);
var b = new Box<string>("Hello");
var c = new Box<bool>(true);
a.Show();
b.Show();
c.Show();

public class Box<T>
{
    public T Value { get; set; }

    public Box(T value) => Value = value;

    public void Show() => Console.WriteLine($"Box contains: {Value}");
}
```

---

## Exercise 2: `Swap<T>`

**Task:** Write a generic method `Swap<T>(ref T a, ref T b)`. Test it with two `int`s and two `string`s. Call it once **without** writing the type, and once **with** `<int>`.

**Expected output:**

```
Before: x=1, y=2
After:  x=2, y=1
Before: a=left, b=right
After:  a=right, b=left
```

**Hint:** Use a temporary variable of type `T`.

**Solution:**

```csharp
int x = 1, y = 2;
Console.WriteLine($"Before: x={x}, y={y}");
Swap(ref x, ref y);                  // T inferred as int
Console.WriteLine($"After:  x={x}, y={y}");

string a = "left", b = "right";
Console.WriteLine($"Before: a={a}, b={b}");
Swap<string>(ref a, ref b);          // explicit
Console.WriteLine($"After:  a={a}, b={b}");

static void Swap<T>(ref T a, ref T b)
{
    T temp = a;
    a = b;
    b = temp;
}
```

**Think:** Why does `Swap(ref x, ref y)` work without `<int>`? (The compiler infers `T` from the arguments.)

---

## Exercise 3: `PrintAll<T>`

**Task:** Write a generic method `PrintAll<T>(IEnumerable<T> items)` that prints each item on its own line. Call it with a `List<int>`, a `string[]` and a `List<double>`.

**Expected output:**

```
1
2
3
apple
pear
1.5
2.5
```

**Hint:** `IEnumerable<T>` accepts lists and arrays, so one method covers all three.

**Solution:**

```csharp
PrintAll(new List<int> { 1, 2, 3 });
PrintAll(new[] { "apple", "pear" });
PrintAll(new List<double> { 1.5, 2.5 });

static void PrintAll<T>(IEnumerable<T> items)
{
    foreach (var item in items)
        Console.WriteLine(item);
}
```

**Think:** Why `IEnumerable<T>` and not `List<T>` as the parameter? (Accept the most general type, so more callers can use it.)

---

## Exercise 4: `Pair<TKey, TValue>`

**Task:** Create `Pair<TKey, TValue>` with two read-only properties `Key` and `Value`, and override `ToString()` to return `(key, value)`. Create `Pair<string,int>` and `Pair<int,bool>`.

**Expected output:**

```
(age, 30)
(1, True)
```

**Hint:** Two type parameters, separated by a comma.

**Solution:**

```csharp
var p1 = new Pair<string, int>("age", 30);
var p2 = new Pair<int, bool>(1, true);
Console.WriteLine(p1);
Console.WriteLine(p2);

public class Pair<TKey, TValue>
{
    public TKey Key { get; }
    public TValue Value { get; }

    public Pair(TKey key, TValue value)
    {
        Key = key;
        Value = value;
    }

    public override string ToString() => $"({Key}, {Value})";
}
```

---

# Level 2: Constraints

## Exercise 5: `Max<T>` with `IComparable<T>`

**Task:**
1. Write `Max<T>(T a, T b)` that returns the larger value. Test with `int`, `string`, `double`.
2. First write it **without** a constraint and read the compile error.
3. Then create a `Product` class (`Name`, `Price`) and make `Max` work for it.

**Expected output:**

```
7
pear
2.5
Book
```

**Hint:** `where T : IComparable<T>` and `a.CompareTo(b)`. For `Product`, implement `IComparable<Product>`.

**Solution:**

```csharp
Console.WriteLine(Max(3, 7));
Console.WriteLine(Max("apple", "pear"));
Console.WriteLine(Max(2.5, 1.5));

var pen = new Product { Name = "Pen", Price = 10 };
var book = new Product { Name = "Book", Price = 50 };
Console.WriteLine(Max(pen, book).Name);

static T Max<T>(T a, T b) where T : IComparable<T>
{
    return a.CompareTo(b) >= 0 ? a : b;
}

public class Product : IComparable<Product>
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }

    public int CompareTo(Product? other)
        => other is null ? 1 : Price.CompareTo(other.Price);
}
```

**Think:**
- Without the constraint the error is: operator `>` (or `CompareTo`) can't be used on `T`, because the compiler only knows `T` is an `object`.
- If `Product` did **not** implement `IComparable<Product>`, `Max(pen, book)` would not compile. Why? (`Product` doesn't satisfy the constraint.)

---

## Exercise 6: `Create<T>()` with `new()`

**Task:** Write `Create<T>()` that returns a new `T`. Test it with `List<int>` and a `Customer` class whose parameterless constructor sets `Name = "Unknown"`. Then add a second constructor and remove the parameterless one. What happens?

**Expected output:**

```
1
Unknown
```

**Hint:** `where T : new()`.

**Solution:**

```csharp
var list = Create<List<int>>();
list.Add(5);
Console.WriteLine(list.Count);          // 1

var customer = Create<Customer>();
Console.WriteLine(customer.Name);       // Unknown

static T Create<T>() where T : new()
{
    return new T();
}

public class Customer
{
    public string Name { get; set; }

    public Customer() => Name = "Unknown";
}
```

**Think:**
- If `Customer` only has `Customer(string name)`, then `Create<Customer>()` gives compile error **CS0310** (it needs a public parameterless constructor).
- `new T(name)` is never allowed. Workaround: pass a factory, `Create<T>(Func<T> factory) => factory();`

---

## Exercise 7: Generic `Repository<T>`

**Task:** Create an `IEntity` interface (`int Id`) and a `Repository<T>` (where `T : class, IEntity`) with `Add`, `GetById`, `GetAll` and `Remove(int id)` (returns `bool`). Use it with `Product` and `Customer`.

**Expected output:**

```
Found: Pen
Total products: 2
Removed: True
Total products: 1
Customer found: a@x.com
```

**Hint:** `GetById` needs the `IEntity` constraint so the compiler knows `T` has an `Id`.

**Solution:**

```csharp
var products = new Repository<Product>();
products.Add(new Product { Id = 1, Name = "Pen" });
products.Add(new Product { Id = 2, Name = "Book" });

Console.WriteLine("Found: " + products.GetById(1)?.Name);
Console.WriteLine("Total products: " + products.GetAll().Count);
Console.WriteLine("Removed: " + products.Remove(1));
Console.WriteLine("Total products: " + products.GetAll().Count);

var customers = new Repository<Customer>();
customers.Add(new Customer { Id = 10, Email = "a@x.com" });
Console.WriteLine("Customer found: " + customers.GetById(10)?.Email);

public interface IEntity
{
    int Id { get; }
}

public class Product : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Customer : IEntity
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
}

public class Repository<T> where T : class, IEntity
{
    private readonly List<T> _items = new();

    public void Add(T item) => _items.Add(item);

    public T? GetById(int id) => _items.FirstOrDefault(x => x.Id == id);

    public IReadOnlyList<T> GetAll() => _items;

    public bool Remove(int id)
    {
        var item = GetById(id);
        return item is not null && _items.Remove(item);
    }
}
```

**Think:** Is a generic repository over EF Core always a good idea? (See the answer to Q21 in the questions file.)

---

# Level 3: Delegates and data structures

## Exercise 8: Your own `Filter` and `Map`

**Task:** Write `Filter<T>(IEnumerable<T>, Func<T,bool>)` and `Map<TInput,TOutput>(IEnumerable<TInput>, Func<TInput,TOutput>)` (your own `Where` and `Select`). Use `yield return`.

**Expected output:**

```
Evens: 2, 4, 6
Squares: 4, 16, 36
Lengths: 1, 2, 3
```

**Hint:** `foreach` over the source and `yield return` the result. Map has **two** type parameters.

**Solution:**

```csharp
var numbers = new[] { 1, 2, 3, 4, 5, 6 };

var evens = Filter(numbers, n => n % 2 == 0);
Console.WriteLine("Evens: " + string.Join(", ", evens));

var squares = Map(evens, n => n * n);
Console.WriteLine("Squares: " + string.Join(", ", squares));

var lengths = Map(new[] { "a", "bb", "ccc" }, s => s.Length);
Console.WriteLine("Lengths: " + string.Join(", ", lengths));

static IEnumerable<T> Filter<T>(IEnumerable<T> source, Func<T, bool> predicate)
{
    foreach (var item in source)
        if (predicate(item))
            yield return item;
}

static IEnumerable<TOutput> Map<TInput, TOutput>(
    IEnumerable<TInput> source, Func<TInput, TOutput> selector)
{
    foreach (var item in source)
        yield return selector(item);
}
```

**Think:** `Map` can change the type (`string` → `int`). That's why it needs two type parameters. Also, `yield return` means the work runs **when you enumerate** (deferred execution), not when you call `Filter`.

---

## Exercise 9: `MyStack<T>`

**Task:** Build a generic stack using an **array** with `Push`, `Pop`, `Peek`, `TryPop` and `Count`. Resize when full. Throw `InvalidOperationException` when popping an empty stack.

**Expected output:**

```
Peek: 3
Pop: 3
Pop: 2
Count: 1
Pop: 1
TryPop on empty: False
Error: Stack is empty
```

**Hint:** Keep an array and a `_count`. When `_count == _items.Length`, double it with `Array.Resize`.

**Solution:**

```csharp
var stack = new MyStack<int>();
stack.Push(1);
stack.Push(2);
stack.Push(3);

Console.WriteLine("Peek: " + stack.Peek());
Console.WriteLine("Pop: " + stack.Pop());
Console.WriteLine("Pop: " + stack.Pop());
Console.WriteLine("Count: " + stack.Count);
Console.WriteLine("Pop: " + stack.Pop());
Console.WriteLine("TryPop on empty: " + stack.TryPop(out _));

try { stack.Pop(); }
catch (InvalidOperationException ex) { Console.WriteLine("Error: " + ex.Message); }

public class MyStack<T>
{
    private T[] _items = new T[4];
    private int _count;

    public int Count => _count;

    public void Push(T item)
    {
        if (_count == _items.Length)
            Array.Resize(ref _items, _items.Length * 2);

        _items[_count++] = item;
    }

    public T Pop()
    {
        if (_count == 0)
            throw new InvalidOperationException("Stack is empty");

        T item = _items[--_count];
        _items[_count] = default!;      // let the GC collect the object
        return item;
    }

    public T Peek()
    {
        if (_count == 0)
            throw new InvalidOperationException("Stack is empty");

        return _items[_count - 1];
    }

    public bool TryPop(out T item)
    {
        if (_count == 0)
        {
            item = default!;
            return false;
        }

        item = Pop();
        return true;
    }
}
```

**Think:** Why `TryPop` as well as `Pop`? (Try pattern: no exception for an expected situation.) Is it thread-safe? (No. Use `ConcurrentStack<T>` or a lock.)

---

## Exercise 10: `Cache<TKey, TValue>`

**Task:** Build a generic in-memory cache with `GetOrAdd(key, factory)`. If the key exists, return the stored value; otherwise call the factory, store the result, and return it. Count how many times the factory ran.

**Expected output:**

```
User-1
User-1
User-2
Factory calls: 2
```

**Hint:** Use a `Dictionary<TKey,TValue>` and `TryGetValue`. Add `where TKey : notnull`.

**Solution:**

```csharp
var cache = new Cache<int, string>();
int calls = 0;

string Load(int id)
{
    calls++;
    return $"User-{id}";
}

Console.WriteLine(cache.GetOrAdd(1, Load));
Console.WriteLine(cache.GetOrAdd(1, Load));     // from the cache, factory NOT called
Console.WriteLine(cache.GetOrAdd(2, Load));
Console.WriteLine("Factory calls: " + calls);

public class Cache<TKey, TValue> where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _store = new();

    public int Count => _store.Count;

    public bool Contains(TKey key) => _store.ContainsKey(key);

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory)
    {
        if (_store.TryGetValue(key, out var value))
            return value;

        value = factory(key);
        _store[key] = value;
        return value;
    }
}
```

**Think:** Is this thread-safe? (No. Use `ConcurrentDictionary<,>.GetOrAdd`.) How would you add expiry or a maximum size? (Store a timestamp per entry, or evict the oldest.)

---

# Level 4: Interview level

## Exercise 11: `Result<T>`

**Task:** Create `Result<T>` with `IsSuccess`, `Value`, `Error`, and static `Success(value)` / `Failure(error)` methods. Write `Divide(int a, int b)` that returns a `Result<int>` instead of throwing when `b == 0`.

**Expected output:**

```
OK: 5
Error: Cannot divide by zero
```

**Hint:** Make the constructor `private` so callers must use `Success` / `Failure`.

**Solution:**

```csharp
Print(Divide(10, 2));
Print(Divide(1, 0));

static Result<int> Divide(int a, int b)
    => b == 0
        ? Result<int>.Failure("Cannot divide by zero")
        : Result<int>.Success(a / b);

static void Print(Result<int> r)
    => Console.WriteLine(r.IsSuccess ? $"OK: {r.Value}" : $"Error: {r.Error}");

public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(string error) => new(false, default, error);
}
```

**Think:** When do you return a `Result<T>` and when do you throw? (Expected failures → `Result`. Unexpected failures → exceptions. See the Exception Handling notes.)

---

## Exercise 12: Using your own class as a dictionary key (`IEquatable<T>`)

**Task:** Create a `Point` class (`X`, `Y`). Make two `Point(1,2)` objects count as **equal** in a `Dictionary` and a `HashSet`. Then remove `GetHashCode` and see what happens.

**Expected output:**

```
True
1
```

**Hint:** Implement `IEquatable<Point>`, override `Equals(object?)` and `GetHashCode()`. Use `HashCode.Combine(X, Y)`.

**Solution:**

```csharp
var map = new Dictionary<Point, string> { [new Point(1, 2)] = "A" };
Console.WriteLine(map.ContainsKey(new Point(1, 2)));      // True

var set = new HashSet<Point> { new Point(1, 2), new Point(1, 2) };
Console.WriteLine(set.Count);                             // 1

public class Point : IEquatable<Point>
{
    public int X { get; }
    public int Y { get; }

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }

    public bool Equals(Point? other)
        => other is not null && X == other.X && Y == other.Y;

    public override bool Equals(object? obj) => Equals(obj as Point);

    public override int GetHashCode() => HashCode.Combine(X, Y);
}
```

**Think:**
- Without the `GetHashCode` override, `ContainsKey` usually returns **False**: the two equal points get different hash codes, so the lookup goes to the wrong bucket.
- Without `Equals`/`GetHashCode` at all, two `Point(1,2)` objects are different (reference equality).
- A `record Point(int X, int Y)` does all of this for you.

---

## Exercise 13: Variance. Will it compile?

**Task:** Use these classes and predict which lines **compile**. Then check in Visual Studio.

```csharp
class Animal { public string Name = ""; }
class Dog : Animal { }
class Cat : Animal { }

public interface IProducer<out T> { T Produce(); }
public interface IConsumer<in T> { void Consume(T item); }
class DogProducer : IProducer<Dog> { public Dog Produce() => new Dog(); }
class AnimalConsumer : IConsumer<Animal> { public void Consume(Animal a) => Console.WriteLine(a.Name); }
```

```csharp
// 1
IEnumerable<Animal> a = new List<Dog>();

// 2
List<Animal> b = new List<Dog>();

// 3
Action<Animal> feed = x => Console.WriteLine(x.Name);
Action<Dog> feedDog = feed;

// 4
Action<Dog> onlyDogs = d => Console.WriteLine(d.Name);
Action<Animal> feedAny = onlyDogs;

// 5
Func<Dog> makeDog = () => new Dog();
Func<Animal> makeAnimal = makeDog;

// 6
IEnumerable<object> e = new List<int>();

// 7
IProducer<Animal> p = new DogProducer();

// 8
IConsumer<Dog> c = new AnimalConsumer();

// 9
Animal[] animals = new Dog[2];
animals[0] = new Cat();
```

**Solution:**

| # | Compiles? | Why |
|---|-----------|-----|
| 1 | ✅ | `IEnumerable<out T>` is covariant |
| 2 | ❌ | `List<T>` is invariant |
| 3 | ✅ | `Action<in T>` is contravariant (something that handles any animal can handle a dog) |
| 4 | ❌ | Wrong direction: an action that only handles dogs can't be used for any animal |
| 5 | ✅ | `Func<out TResult>` is covariant |
| 6 | ❌ | Variance doesn't work with value types (`int` → `object` needs boxing) |
| 7 | ✅ | `IProducer<out T>`: `Dog` → `Animal` |
| 8 | ✅ | `IConsumer<in T>`: `Animal` → `Dog` |
| 9 | ✅ compiles, 💥 **runtime error** | Array covariance: the assignment `animals[0] = new Cat();` throws `ArrayTypeMismatchException` |

**Memory trick:** `out` = produces = covariant. `in` = consumes = contravariant.

---

## Exercise 14: `PagedResult<T>` with a generic extension method

**Task:** Create `PagedResult<T>` (`Items`, `TotalCount`, `Page`, `PageSize`, `TotalPages`) and an extension method `ToPagedResult<T>(this IEnumerable<T> source, int page, int pageSize)`. Test it with the numbers 1 to 25, page 2, page size 10. Reject `page < 1`.

**Expected output:**

```
Page 2/3: 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 (total 25)
```

**Hint:** `Skip((page - 1) * pageSize).Take(pageSize)`. `TotalPages = (int)Math.Ceiling(TotalCount / (double)PageSize)`.

**Solution:**

```csharp
var result = Enumerable.Range(1, 25).ToPagedResult(page: 2, pageSize: 10);

Console.WriteLine($"Page {result.Page}/{result.TotalPages}: " +
                  $"{string.Join(", ", result.Items)} (total {result.TotalCount})");

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }
    public int TotalCount { get; }
    public int Page { get; }
    public int PageSize { get; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }
}

public static class PagingExtensions
{
    public static PagedResult<T> ToPagedResult<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page), "Page must be 1 or more");
        if (pageSize < 1) throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be 1 or more");

        var list = source.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<T>(items, list.Count, page, pageSize);
    }
}
```

**Think:** This works on in-memory data (`IEnumerable<T>`). For a database, do the paging **in SQL** with `IQueryable<T>`: run a `Count` query, then `Skip(...).Take(...)`. Otherwise `ToList()` loads the whole table (the `IEnumerable` vs `IQueryable` trap).

---

## Self-check

| Done | Meaning |
|------|---------|
| 1 to 4 without help | You understand generic classes and methods |
| 5 to 7 | You understand constraints |
| 8 to 10 | You can use generics with delegates and build data structures |
| 11 to 14 | You're at interview level |

**Suggested time:** about 3 hours in total. Do one level per sitting. After each level, answer the matching questions in `02-Practice-Questions.md`.
