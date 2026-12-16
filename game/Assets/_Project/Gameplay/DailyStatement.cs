using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Controls;
using UnityEngine.UIElements;

namespace Game.Gameplay
{
    public sealed class DailyStatement
    {
        public sealed class Day
        {
            public decimal Revenue { get; internal set; }
            public decimal Costs { get; internal set; }
            public decimal Result => Revenue - Costs;
        }

        readonly Dictionary<int, Day> days = new Dictionary<int, Day>();
        readonly string companyName, currency;
        public int CurrentDay { get; }
        public decimal UndatedRevenue { get; private set; }
        public int UndatedCount { get; private set; }

        static string Stamp(CompanyProfile company, Guid id) =>
            Path.Combine(company.DirectoryPath, id.ToString("N") + ".paid-time");

        // Bind to RampSettlement.Confirm's afterPayment for the accepting company.
        public static Action<RampSettlement.Receipt> OnPayment(CompanyProfile company) =>
            receipt => Record(company, receipt.Entry, receipt.SimulationSeconds);

        public static void Record(CompanyProfile company, DeliveryReceipt receipt, double seconds)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (receipt.State != DeliveryReceipt.Status.Paid ||
                DeliveryReceipt.Find(company.ReadDeliveries(), receipt.DeliveryId).Payment != receipt.Payment)
                throw new ArgumentException("Expected paid receipt of this company.", nameof(receipt));

            string path = Stamp(company, receipt.DeliveryId);
            if (File.Exists(path)) return;
            string temp = path + ".tmp";
            File.WriteAllText(temp, seconds.ToString("R", CultureInfo.InvariantCulture));
            File.Move(temp, path);
        }

        Day Bucket(int day)
        {
            if (!days.TryGetValue(day, out var value)) days.Add(day, value = new Day());
            return value;
        }

        public Day this[int day] => days.TryGetValue(day, out var value) ? value : new Day();

        public DailyStatement(CompanyProfile.Store store, TripClock clock, EconomySettings settings)
        {
            var company = store.Active ?? throw new InvalidOperationException("No active company.");
            companyName = company.DisplayName;
            currency = settings.Currency;
            int DayOf(double seconds) => clock.DayAt(seconds, settings.ReportSimulationHour);
            CurrentDay = DayOf(clock.ElapsedSeconds);
            foreach (var delivery in company.ReadDeliveries().Deliveries)
            {
                if (!delivery.Payment.HasValue) continue;
                string path = Stamp(company, delivery.Id);
                if (!File.Exists(path))
                {
                    UndatedCount++;
                    UndatedRevenue += delivery.Payment.Value;
                    continue;
                }
                double seconds = double.Parse(File.ReadAllText(path), CultureInfo.InvariantCulture);
                Bucket(DayOf(seconds)).Revenue += delivery.Payment.Value;
            }
            foreach (var receipt in company.Fuel.Read().Costs)
                Bucket(DayOf(receipt.SimulationSeconds)).Costs += receipt.Cost;
        }

        public VisualElement CreateView(int day)
        {
            var totals = this[day];
            var view = new VisualElement();
            string Money(decimal amount) => amount.ToString("N2", CultureInfo.GetCultureInfo("pl-PL")) + " " + currency;
            view.Add(new Label(companyName) { enableRichText = false });
            view.Add(new Label($"Raport dnia {day}"));
            view.Add(new Label("Przychód  " + Money(totals.Revenue)));
            view.Add(new Label("Koszty paliwa  " + Money(totals.Costs)));
            view.Add(new Label("Wynik  " + Money(totals.Result)));
            if (UndatedCount > 0)
                view.Add(new Label($"Poza raportem • kwity bez daty ({UndatedCount})  " + Money(UndatedRevenue)));
            return view;
        }
    }
}
