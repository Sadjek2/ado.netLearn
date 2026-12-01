using System.Text;
using PizzeriaOop;

Console.OutputEncoding = Encoding.UTF8;

var order = new Order();
var pizza1 = new Pizza("Маргарита", 400m, 3);
var pizza2 = new Pizza("Пепперони", 450m, 5);
var drink1 = new Drink("Кола", 50m, 500);
var drink2 = new Drink("Лимонад", 60m, 300);
var dessert1 = new Dessert("Чизкейк", 300m, true);
var dessert2 = new Dessert("Тирамису", 350m, false);
var combo = new Combo("Обед", new MenuItem[]
{
    new Pizza("Сырная", 380m, 1),
    new Drink("Чай", 40m, 250)
});

order.Add(pizza1);
order.Add(pizza2);
order.Add(drink1);
order.Add(drink2);
order.Add(dessert1);
order.Add(dessert2);
order.Add(combo);

order.PrintReceipt();
Console.WriteLine($"Итого со скидкой 10%: {order.GetTotalWithDiscount(10m):F2} руб.");

var mostExpensive = order.FindMostExpensive();
Console.WriteLine($"Самая дорогая позиция: {mostExpensive?.GetInfo()}");

order.SortByPrice();
Console.WriteLine("\nПосле сортировки по цене:");
order.PrintReceipt();

// Проверка защиты списка только для чтения:
// order.GetItems().Add(drink1); // Ошибка компиляции: IReadOnlyList<MenuItem> не содержит Add
var items = order.GetItems();
Console.WriteLine($"Позиций в заказе (только чтение): {items.Count}");
