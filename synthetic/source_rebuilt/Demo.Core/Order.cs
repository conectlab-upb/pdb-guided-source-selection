using System.Collections.Generic;
using System.Linq;

namespace Demo.Core
{
    // Order with its lines.
    public class Order
    {
        private readonly List<OrderLine> lines = new List<OrderLine>();

        public int Id { get; set; }
        public OrderStatus Status { get; set; }
        public IList<OrderLine> Lines { get { return lines; } }

        public decimal Total()
        {
            return lines.Sum(l => l.Total());
        }

        public IEnumerable<OrderLine> LargeLines(decimal limit)
        {
            foreach (OrderLine line in lines)
            {
                if (line.Total() > limit) yield return line;
            }
        }
    }
}
