using Demo.Core;
using System.Text;

namespace Demo.Service
{
	public class OrderFormatter
	{
		public string Format(Order order, bool withLines = true, string separator = "; ")
		{
			StringBuilder text = new StringBuilder();
			text.Append("Order _m").Append(order.Id);
			if (withLines)
			{
				foreach (OrderLine line in order.Lines)
				{
					text.Append(separator).Append(line.Product).Append(" x ")
						.Append(line.Quantity);
				}
			}
			return text.ToString();
		}
	}
}
