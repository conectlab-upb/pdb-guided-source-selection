using Demo.Core;

namespace Demo.Service
{
    // Unchanged source. Its IL depends on the optional parameters of OrderFormatter.Format.
    public class OrderPrinter
    {
        private readonly OrderFormatter formatter = new OrderFormatter();

        public string Print(Order order)
        {
            return formatter.Format(order);
        }
    }
}
