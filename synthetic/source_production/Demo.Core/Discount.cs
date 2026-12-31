namespace Demo.Core
{
    // Discount rules, second version.
    public static class Discount
    {
        public static decimal Apply(decimal total)
        {
            decimal rate = 1m;
            if (total > 5000m) rate = 0.9m;
            else if (total > 1000m) rate = 0.95m;
            return total * rate;
        }

        public static bool IsEligible(Order order)
        {
            return order != null && order.Status == OrderStatus.Confirmed && order.Lines.Count > 0;
        }
    }
}
