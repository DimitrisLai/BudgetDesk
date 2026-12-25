using System;
using System.Collections.Generic;
using System.Linq;

namespace BudgetDesk
{
    // Round the cumulative CZK value, separately for each month and kind.
    // Allocate the difference to the next row. Filter only after allocation.
    // Splits follow the same boundaries, first in account cents, then in report cents.
    internal sealed class ReportingRows
    {
        private readonly decimal rate;
        private readonly Dictionary<Entry, decimal> before = new Dictionary<Entry, decimal>();

        internal static IOrderedEnumerable<Entry> Ordered(IEnumerable<Entry> rows)
        {
            return rows.OrderBy(x => x.Date, StringComparer.Ordinal)
                .ThenBy(x => x.Time ?? "", StringComparer.Ordinal)
                .ThenBy(x => x.Id, StringComparer.Ordinal);
        }
        internal ReportingRows(BudgetData d, IEnumerable<Entry> scope)
        {
            rate = Ledger.Rate(d, d.BaseCurrency);
            foreach (var group in scope.Where(x => x.Kind != "Transfer")
                .GroupBy(e => new { Month = e.Date.Substring(0, 7), e.Kind }))
            {
                decimal running = 0;
                foreach (Entry e in Ordered(group))
                {
                    before.Add(e, running);
                    running += Ledger.AccountAmount(e.Amount, e.ExchangeRate) * e.RateToCzk;
                }
            }
        }
        private decimal Boundary(Entry e, decimal through)
        {
            decimal prefix;
            before.TryGetValue(e, out prefix);
            decimal czk = Ledger.AccountAmount(through, e.ExchangeRate) * e.RateToCzk;
            return Decimal.Round((prefix + czk) / rate, 2, MidpointRounding.AwayFromZero);
        }
        internal decimal Amount(Entry e)
        {
            return Boundary(e, e.Amount) - Boundary(e, 0);
        }
        internal decimal Category(Entry e, string categoryId)
        {
            if (!Ledger.HasCategory(e, categoryId)) return 0;
            if (!Ledger.HasSplits(e)) return Amount(e);
            decimal previous = 0;
            foreach (var part in e.Splits)
            {
                if (part.CategoryId == categoryId)
                    return Boundary(e, previous + part.Amount) - Boundary(e, previous);
                previous += part.Amount;
            }
            return 0;
        }
    }
}
