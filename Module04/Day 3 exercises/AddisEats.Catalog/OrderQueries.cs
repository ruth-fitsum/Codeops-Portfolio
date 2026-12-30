namespace AddisEats.Catalog;

public static class OrderQueries
{
    public static List<Order> GetBoleOrdersOver500(List<Order> orders) =>
        orders.Where(order => order.Area == "Bole" && order.Amount > 500m).ToList();

    public static List<string> GetCustomerNamesAlphabetically(List<Order> orders) =>
        orders.Select(order => order.CustomerName).OrderBy(name => name).ToList();

    public static decimal GetKazanchisRevenue(List<Order> orders) =>
        orders.Where(order => order.Area == "Kazanchis").Sum(order => order.Amount);

    public static List<Order> GetNewestPage(List<Order> orders, int pageNumber = 3, int pageSize = 10) =>
        orders.OrderByDescending(order => order.OrderDate)
              .Skip((pageNumber - 1) * pageSize)
              .Take(pageSize)
              .ToList();
}
