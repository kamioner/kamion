using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressProofStock
    {
        public readonly struct Form
        {
            public readonly string Id;
            public readonly long CopiesPerSheet, ProofSheets;

            public Form(string id, long copiesPerSheet, long proofSheets)
            {
                Id = id;
                CopiesPerSheet = copiesPerSheet;
                ProofSheets = proofSheets;
            }
        }

        public readonly struct Job
        {
            public readonly string Id, FormId;
            public readonly long Copies;

            public Job(string id, string formId, long copies)
            {
                Id = id;
                FormId = formId;
                Copies = copies;
            }
        }

        public enum Outcome { NoPlan, InvalidData, Covered, Shortage }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly long? TotalSheets;
            public readonly string FirstUncoveredJobId;

            internal Result(CargoFit.Verdict verdict, Outcome status, long? total = null, string first = null)
            {
                Verdict = verdict;
                Status = status;
                TotalSheets = total;
                FirstUncoveredJobId = first;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, long stock,
            IReadOnlyList<Form> forms, IReadOnlyList<Job> jobs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NoPlan);

            var invalid = new Result(verdict, Outcome.InvalidData);
            if (stock < 0 || forms == null || jobs == null)
                return invalid;

            var byId = new Dictionary<string, Form>(StringComparer.Ordinal);
            foreach (var form in forms)
            {
                if (string.IsNullOrWhiteSpace(form.Id) || form.CopiesPerSheet <= 0 ||
                    form.ProofSheets < 0 || !byId.TryAdd(form.Id, form))
                    return invalid;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            string previous = null, first = null;
            foreach (var job in jobs)
            {
                if (string.IsNullOrWhiteSpace(job.Id) || !seen.Add(job.Id) || job.Copies <= 0 ||
                    job.FormId == null || !byId.TryGetValue(job.FormId, out var form))
                    return invalid;

                long sheets = 1 + (job.Copies - 1) / form.CopiesPerSheet;
                long proofs = previous == form.Id ? 0 : form.ProofSheets;
                if (long.MaxValue - total - sheets < proofs)
                    return invalid;

                total += sheets + proofs;
                if (first == null && total > stock)
                    first = job.Id;
                previous = form.Id;
            }

            return new Result(verdict, first == null ? Outcome.Covered : Outcome.Shortage, total, first);
        }
    }
}
