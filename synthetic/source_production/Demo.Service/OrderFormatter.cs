using System.Text;
using Demo.Core;

namespace Demo.Service
{
    // Formats orders, with an optional separator.
    public class OrderFormatter
    {
        public string Format(Order order, bool withLines = true, string separator = "; ")
        {
            StringBuilder text = new StringBuilder();
            text.Append("Order ").Append(order.Id);
            if (withLines)
            {
                foreach (OrderLine line in order.Lines)
                {
                    text.Append(separator).Append(line.Product).Append(" x ").Append(line.Quantity);
                }
            }
            return text.ToString();
        }
    }
}
