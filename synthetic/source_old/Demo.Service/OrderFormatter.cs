using System.Text;
using Demo.Core;

namespace Demo.Service
{
    // Formats orders. In production, Format has one more optional parameter.
    public class OrderFormatter
    {
        public string Format(Order order, bool withLines = true)
        {
            StringBuilder text = new StringBuilder();
            text.Append("Order ").Append(order.Id);
            if (withLines)
            {
                foreach (OrderLine line in order.Lines)
                {
                    text.Append("; ").Append(line.Product).Append(" x ").Append(line.Quantity);
                }
            }
            return text.ToString();
        }
    }
}
