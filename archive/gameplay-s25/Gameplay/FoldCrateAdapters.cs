using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateAdapters
    {
        public enum ContactKind { Direct, Adapted, MissingRule, Exhausted }

        public readonly struct Rule
        {
            public readonly string Lower, Upper, AdapterId;

            // Only null denotes an explicitly allowed direct contact.
            public Rule(string lower, string upper, string adapterId = null)
            {
                Lower = lower;
                Upper = upper;
                AdapterId = adapterId;
            }
        }

        public readonly struct Stock
        {
            public readonly string AdapterId;
            public readonly int Count;

            public Stock(string adapterId, int count)
            {
                AdapterId = adapterId;
                Count = count;
            }
        }

        public readonly struct Contact
        {
            public readonly int LowerIndex;
            public readonly string Lower, Upper, AdapterId;
            public readonly ContactKind Kind;

            internal Contact(int index, string lower, string upper, ContactKind kind, string adapterId)
            {
                LowerIndex = index;
                Lower = lower;
                Upper = upper;
                Kind = kind;
                AdapterId = adapterId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Contact> Contacts { get; }
            public Contact? FirstImpossible { get; }

            internal Result(List<Contact> contacts, Contact? failure)
            {
                Contacts = contacts.AsReadOnly();
                FirstImpossible = failure;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Stack index 0 is the bottom. Contacts include the first failure, if any.
        // Invalid input throws only after the pallet gate has passed.
        public static (CargoFit.Verdict Verdict, Result Operation) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stack,
            IReadOnlyList<Rule> rules, IReadOnlyList<Stock> stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (stack == null || stack.Count <= 0)
                throw new ArgumentException("Expected a nonempty stack.", nameof(stack));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            foreach (var series in stack)
                if (!ValidId(series)) throw new ArgumentException("Invalid series.", nameof(stack));

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (!ValidId(item.AdapterId) || item.Count < 0)
                    throw new ArgumentException("Invalid stock entry.", nameof(stock));
                remaining.Add(item.AdapterId, item.Count);
            }

            // Add rejects duplicate definitions, including identical pairs.
            var table = new Dictionary<(string, string), string>();
            foreach (var rule in rules)
            {
                if (!ValidId(rule.Lower) || !ValidId(rule.Upper) ||
                    (rule.AdapterId != null && !remaining.ContainsKey(rule.AdapterId)))
                    throw new ArgumentException("Invalid series or undefined adapter.", nameof(rules));
                table.Add((rule.Lower, rule.Upper), rule.AdapterId);
            }

            var contacts = new List<Contact>();
            for (int i = 1; i < stack.Count; i++)
            {
                string lower = stack[i - 1], upper = stack[i];
                ContactKind kind;
                if (!table.TryGetValue((lower, upper), out var id))
                    kind = ContactKind.MissingRule;
                else if (id == null)
                    kind = ContactKind.Direct;
                else if (remaining[id] == 0)
                    kind = ContactKind.Exhausted;
                else
                {
                    remaining[id]--;
                    kind = ContactKind.Adapted;
                }

                var contact = new Contact(i - 1, lower, upper, kind, id);
                contacts.Add(contact);
                if (kind == ContactKind.MissingRule || kind == ContactKind.Exhausted)
                    return (verdict, new Result(contacts, contact));
            }
            return (verdict, new Result(contacts, null));
        }
    }
}
