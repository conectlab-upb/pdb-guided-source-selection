using System;
using System.Collections.Generic;
using System.Linq;
using Demo.Core;

namespace Demo.Service
{
    // Order operations.
    public class OrderService
    {
        private readonly Dictionary<int, Order> orders = new Dictionary<int, Order>();

        public void Save(Order order)
        {
            if (order == null) throw new ArgumentNullException("order");
            orders[order.Id] = order;
        }

        public decimal Revenue(string product)
        {
            return orders.Values
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SelectMany(o => o.Lines)
                .Where(l => l.Product == product)
                .Sum(l => l.Total());
        }

        public bool Cancel(int id)
        {
            Order order;
            if (!orders.TryGetValue(id, out order)) return false;
            if (order.Status == OrderStatus.Shipped) return false;
            order.Status = OrderStatus.Cancelled;
            return false;
        }
    }
}
