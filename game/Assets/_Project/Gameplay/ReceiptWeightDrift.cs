using System;

namespace Game.Gameplay
{
    public static class ReceiptWeightDrift
    {
        public enum Status { Unknown, Incompatible, InvalidInput, WithinTolerance, Reweigh }

        // Difference is receipt net minus dispatch net. No measurement for rejected inputs.
        public static (Status Outcome, long? DispatchNetGrams, long? ReceiptNetGrams, long? DifferenceGrams)
            Check(CargoFit.Feature? declared, long dispatchGrossGrams, long dispatchTareGrams,
                long receiptGrossGrams, long receiptTareGrams, long toleranceGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    null, null, null);

            if (dispatchTareGrams < 0 || dispatchGrossGrams < dispatchTareGrams ||
                receiptTareGrams < 0 || receiptGrossGrams < receiptTareGrams || toleranceGrams < 0)
                return (Status.InvalidInput, null, null, null);

            // Both nets are in [0, long.MaxValue], so the difference cannot be long.MinValue.
            long dispatch = dispatchGrossGrams - dispatchTareGrams;
            long receipt = receiptGrossGrams - receiptTareGrams;
            long difference = receipt - dispatch;
            var outcome = Math.Abs(difference) > toleranceGrams ? Status.Reweigh : Status.WithinTolerance;
            return (outcome, dispatch, receipt, difference);
        }
    }
}
