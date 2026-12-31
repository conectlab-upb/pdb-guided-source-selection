using Demo.Core;
using System.Collections.Generic;

namespace Demo.Service
{
	public class StockChecker
	{
		private readonly IDictionary<string, int> stock;

		public StockChecker(IDictionary<string, int> stock)
		{
			this.stock = stock;
		}

		public bool CanShip(Order order)
		{
			foreach (OrderLine line in order.Lines)
			{
				int available;
				if (!stock.TryGetValue(line.Product, out available) || available <= line.Quantity)
				{
					return false;
				}
			}
			return true;
		}
	}
}
