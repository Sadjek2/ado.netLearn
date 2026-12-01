namespace PizzeriaOop;

public interface IDiscountable
{
    decimal ApplyDiscount(decimal percent);
    string GetDiscountInfo();
}

public abstract class MenuItem
{
    private readonly string _name;
    protected readonly decimal _basePrice;

    public string Name => _name;

    protected MenuItem(string name, decimal basePrice)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        if (basePrice < 0)
            throw new ArgumentException("Базовая цена не может быть отрицательной.", nameof(basePrice));
        _name = name;
        _basePrice = basePrice;
    }

    public abstract decimal GetFinalPrice();
    public abstract string GetInfo();
    public virtual string GetCategory() => "Позиция меню";
}

public class Pizza : MenuItem, IDiscountable
{
    public int ToppingsCount { get; }

    public Pizza(string name, decimal basePrice, int toppingsCount)
        : base(name, basePrice)
    {
        ToppingsCount = Math.Max(0, toppingsCount);
    }

    public override decimal GetFinalPrice() => _basePrice + ToppingsCount * 50m;

    public override string GetCategory() => "Пицца";

    public override string GetInfo() =>
        $"Пицца «{Name}», топпингов: {ToppingsCount}, итого: {GetFinalPrice():F2} руб.";

    public decimal ApplyDiscount(decimal percent)
    {
        decimal totalPercent = percent + (ToppingsCount > 3 ? 5m : 0m);
        totalPercent = Math.Clamp(totalPercent, 0m, 100m);
        return GetFinalPrice() * (1m - totalPercent / 100m);
    }

    public string GetDiscountInfo() =>
        ToppingsCount > 3
            ? "Участвует в акции (+5% дополнительно за >3 топпингов)"
            : "Участвует в акции (стандартная скидка)";
}

public class Drink : MenuItem
{
    public int VolumeMl { get; }

    public Drink(string name, decimal basePrice, int volumeMl)
        : base(name, basePrice)
    {
        VolumeMl = Math.Max(0, volumeMl);
    }

    public override decimal GetFinalPrice() => _basePrice + VolumeMl * 0.5m;

    public override string GetCategory() => "Напиток";

    public override string GetInfo() =>
        $"Напиток «{Name}», объём: {VolumeMl} мл, итого: {GetFinalPrice():F2} руб.";
}

public class Dessert : MenuItem, IDiscountable
{
    public bool IsTodayFresh { get; }

    public Dessert(string name, decimal basePrice, bool isTodayFresh)
        : base(name, basePrice)
    {
        IsTodayFresh = isTodayFresh;
    }

    public override decimal GetFinalPrice() =>
        IsTodayFresh ? _basePrice : _basePrice * 0.7m;

    public override string GetCategory() => "Десерт";

    public override string GetInfo() =>
        $"Десерт «{Name}» ({(IsTodayFresh ? "свежий" : "вчерашний")}), итого: {GetFinalPrice():F2} руб.";

    public decimal ApplyDiscount(decimal percent)
    {
        decimal totalPercent = percent + (!IsTodayFresh ? 10m : 0m);
        totalPercent = Math.Clamp(totalPercent, 0m, 100m);
        return GetFinalPrice() * (1m - totalPercent / 100m);
    }

    public string GetDiscountInfo() =>
        !IsTodayFresh
            ? "Участвует в акции (+10% распродажа)"
            : "Участвует в акции (стандартная скидка)";
}

public class Combo : MenuItem
{
    private readonly List<MenuItem> _children;

    public Combo(string name, IEnumerable<MenuItem> items)
        : base(name, 0m)
    {
        _children = items.ToList();
    }

    public override decimal GetFinalPrice()
    {
        decimal sum = _children.Sum(i => i.GetFinalPrice());
        return sum * 0.85m;
    }

    public override string GetCategory() => "Комбо (-15%)";

    public override string GetInfo() =>
        $"Комбо «{Name}» ({_children.Count} поз.), итого: {GetFinalPrice():F2} руб.";
}
