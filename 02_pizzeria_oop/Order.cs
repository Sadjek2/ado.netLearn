namespace PizzeriaOop;

public class Order
{
    private readonly List<MenuItem> _items = new();
    private const int MaxItems = 20;

    public void Add(MenuItem item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        if (_items.Count >= MaxItems)
            throw new InvalidOperationException("В заказе достигнут максимум позиций.");
        _items.Add(item);
    }

    public IReadOnlyList<MenuItem> GetItems() => _items.AsReadOnly();

    public decimal GetTotal() => _items.Sum(i => i.GetFinalPrice());

    public decimal GetTotalWithDiscount(decimal percent)
    {
        decimal sum = 0m;
        foreach (var item in _items)
        {
            sum += item is IDiscountable discountable
                ? discountable.ApplyDiscount(percent)
                : item.GetFinalPrice();
        }
        return sum;
    }

    public void SortByPrice() =>
        _items.Sort((a, b) => a.GetFinalPrice().CompareTo(b.GetFinalPrice()));

    public MenuItem? FindMostExpensive() =>
        _items.OrderByDescending(i => i.GetFinalPrice()).FirstOrDefault();

    public void PrintReceipt()
    {
        Console.WriteLine("=== ЧЕК ===");
        foreach (var item in _items)
        {
            Console.WriteLine($"[{item.GetCategory()}] {item.GetInfo()}");
        }
        Console.WriteLine($"Итого: {GetTotal():F2} руб.");
    }
}
