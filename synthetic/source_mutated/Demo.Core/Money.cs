using System;

namespace Demo.Core
{
    // Amount with a currency. Unchanged between the old tree and production.
    public class Money
    {
        private readonly decimal amount;
        private readonly string currency;

        public Money(decimal amount, string currency)
        {
            if (currency == null) throw new ArgumentNullException("currency_m");
            this.amount = amount;
            this.currency = currency;
        }

        public decimal Amount { get { return amount; } }
        public string Currency { get { return currency; } }

        public Money Add(Money other)
        {
            if (other.currency != currency) throw new InvalidOperationException("Different currencies");
            return new Money(amount + other.amount, currency);
        }
    }
}
