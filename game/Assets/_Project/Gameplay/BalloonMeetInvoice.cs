using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetInvoice
    {
        public readonly struct Tariff
        {
            public readonly string TeamId;
            public readonly long PerPalletGrosze;
            public readonly long SecondSiteGrosze;
            public readonly bool SecondSiteConfirmed;

            public Tariff(string teamId, long perPalletGrosze, long secondSiteGrosze, bool secondSiteConfirmed)
            {
                TeamId = teamId;
                PerPalletGrosze = perPalletGrosze;
                SecondSiteGrosze = secondSiteGrosze;
                SecondSiteConfirmed = secondSiteConfirmed;
            }
        }

        // One final decision per pallet in this delivery.
        public readonly struct Receipt
        {
            public readonly string PalletId;
            public readonly string TeamId;
            public readonly bool Accepted;
            public readonly bool AtSecondSite;

            public Receipt(string palletId, string teamId, bool accepted, bool atSecondSite)
            {
                PalletId = palletId;
                TeamId = teamId;
                Accepted = accepted;
                AtSecondSite = atSecondSite;
            }
        }

        public readonly struct Line
        {
            public readonly string TeamId;
            public readonly int AcceptedPallets;
            public readonly long BaseGrosze;
            public readonly long SurchargeGrosze;
            public readonly long DueGrosze;

            internal Line(Tariff rate, int accepted, bool deliveredToSecondSite)
            {
                TeamId = rate.TeamId;
                AcceptedPallets = accepted;
                BaseGrosze = checked(rate.PerPalletGrosze * accepted);
                SurchargeGrosze = rate.SecondSiteConfirmed && deliveredToSecondSite
                    ? rate.SecondSiteGrosze : 0;
                DueGrosze = checked(BaseGrosze + SurchargeGrosze);
            }
        }

        // A failed cargo check has no lines. Invalid data and arithmetic overflow throw.
        public static (CargoFit.Verdict Status, IReadOnlyList<Line> Lines) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Tariff> tariffs, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (tariffs == null) throw new ArgumentNullException(nameof(tariffs));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var teams = new SortedDictionary<string, (Tariff Rate, int Count, bool Second)>(StringComparer.Ordinal);
            foreach (var rate in tariffs)
            {
                if (string.IsNullOrWhiteSpace(rate.TeamId) || teams.ContainsKey(rate.TeamId))
                    throw new ArgumentException("Missing or duplicate team ID.", nameof(tariffs));
                if (rate.PerPalletGrosze < 0 || rate.SecondSiteGrosze < 0)
                    throw new ArgumentOutOfRangeException(nameof(tariffs));
                teams.Add(rate.TeamId, (rate, 0, false));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.PalletId) || !seen.Add(receipt.PalletId))
                    throw new ArgumentException("Missing or duplicate pallet ID.", nameof(receipts));
                if (string.IsNullOrWhiteSpace(receipt.TeamId) || !teams.TryGetValue(receipt.TeamId, out var team))
                    throw new ArgumentException("Unknown team.", nameof(receipts));
                if (!receipt.Accepted) continue;
                teams[receipt.TeamId] = (team.Rate, checked(team.Count + 1), team.Second || receipt.AtSecondSite);
            }

            var lines = new List<Line>(teams.Count);
            foreach (var team in teams.Values)
                lines.Add(new Line(team.Rate, team.Count, team.Second));
            return (fit.Status, lines.AsReadOnly());
        }
    }
}
