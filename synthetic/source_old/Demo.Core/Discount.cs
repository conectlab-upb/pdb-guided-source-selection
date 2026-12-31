namespace Demo.Core
{
    // Discount rules. Changed in production.
    public static class Discount
    {
        public static decimal Apply(decimal total)
        {
            if (total > 1000m) return total * 0.95m;
            return total;
        }
    }
}
