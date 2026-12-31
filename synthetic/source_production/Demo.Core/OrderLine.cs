namespace Demo.Core
{
    // One line of an order.
    public class OrderLine
    {
        public string Product { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal Total()
        {
            return Quantity * UnitPrice;
        }
    }
}
