using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourDeposit
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly long DepositGrosze;
            // Null means pending. Zero is an approved decision.
            public readonly long? ApprovedDamageGrosze;

            public Item(string id, long depositGrosze, long? approvedDamageGrosze)
            {
                Id = id;
                DepositGrosze = depositGrosze;
                ApprovedDamageGrosze = approvedDamageGrosze;
            }
        }

        public readonly struct Line
        {
            public readonly Item Source;
            public readonly long RefundGrosze;
            public readonly long DeductionGrosze;
            public readonly long HeldGrosze;
            public readonly long ExcessGrosze;

            internal Line(Item item)
            {
                Source = item;
                long damage = item.ApprovedDamageGrosze.GetValueOrDefault();
                HeldGrosze = item.ApprovedDamageGrosze.HasValue ? 0 : item.DepositGrosze;
                DeductionGrosze = Math.Min(item.DepositGrosze, damage);
                RefundGrosze = item.DepositGrosze - HeldGrosze - DeductionGrosze;
                ExcessGrosze = damage - DeductionGrosze;
            }
        }

        public sealed class Settlement
        {
            public readonly IReadOnlyList<Line> Lines;
            public readonly long DepositGrosze;
            public readonly long RefundGrosze;
            public readonly long DeductionGrosze;
            public readonly long HeldGrosze;
            public readonly long ExcessGrosze;

            internal Settlement(Line[] lines)
            {
                Lines = Array.AsReadOnly(lines);
                checked
                {
                    foreach (Line line in lines)
                    {
                        DepositGrosze += line.Source.DepositGrosze;
                        RefundGrosze += line.RefundGrosze;
                        DeductionGrosze += line.DeductionGrosze;
                        HeldGrosze += line.HeldGrosze;
                        ExcessGrosze += line.ExcessGrosze;
                    }
                }
            }
        }

        // Cargo feasibility precedes settlement. Invalid compatible inputs throw.
        public static (CargoFit.Verdict Status, Settlement Result) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Item> items)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lines = new Line[items.Count];
            for (int i = 0; i < lines.Length; i++)
            {
                Item item = items[i];
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || !ids.Add(item.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed IDs.", nameof(items));
                if (item.DepositGrosze <= 0 || item.ApprovedDamageGrosze < 0)
                    throw new ArgumentOutOfRangeException(nameof(items), "Expected positive deposit and nonnegative damage.");
                lines[i] = new Line(item);
            }
            return (status, new Settlement(lines));
        }
    }
}
