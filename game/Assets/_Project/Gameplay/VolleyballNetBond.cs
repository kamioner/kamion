using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Settles volleyball net bonds (kaucje) at a settlement minute. For nets issued per the
    /// manifest and returns up to and including the settlement minute, computes the released
    /// and retained bond in grosze according to the manifest amounts. A return at the exact
    /// settlement minute counts; a repeated return of the same net inside the settlement window
    /// is rejected as invalid data. The damage deduction is capped at the net's bond, and the
    /// released plus retained bond always conserves the total issued bond.
    /// Time is continuous whole simulation minutes (non-negative); amounts are grosze.
    /// Event order within the same minute is preserved (stable chronological order); remaining
    /// ties are resolved by ordinal ID. Input collections are not mutated.
    /// </summary>
    public static class VolleyballNetBond
    {
        /// <summary>Manifest entry: an issued net with its bond in grosze.</summary>
        public readonly struct NetBond
        {
            public readonly string NetId;
            public readonly long BondGrosz;

            public NetBond(string netId, long bondGrosz)
            {
                NetId = netId;
                BondGrosz = bondGrosz;
            }
        }

        /// <summary>Return event: net returned at a simulation minute, with damage cost in grosze.</summary>
        public readonly struct ReturnEvent
        {
            public readonly string NetId;
            public readonly long Minute;
            public readonly long DamageGrosz;

            public ReturnEvent(string netId, long minute, long damageGrosz)
            {
                NetId = netId;
                Minute = minute;
                DamageGrosz = damageGrosz;
            }
        }

        /// <summary>Per-net settlement line: bond split into released and retained parts.</summary>
        public readonly struct NetSettlement : IEquatable<NetSettlement>
        {
            public readonly string NetId;
            public readonly long BondGrosz;
            public readonly bool Returned;
            public readonly long? ReturnMinute;
            public readonly long DamageGrosz;
            public readonly long DeductionGrosz;
            public readonly long ReleasedGrosz;
            public readonly long RetainedGrosz;

            internal NetSettlement(
                string netId,
                long bondGrosz,
                bool returned,
                long? returnMinute,
                long damageGrosz,
                long deductionGrosz,
                long releasedGrosz,
                long retainedGrosz)
            {
                NetId = netId;
                BondGrosz = bondGrosz;
                Returned = returned;
                ReturnMinute = returnMinute;
                DamageGrosz = damageGrosz;
                DeductionGrosz = deductionGrosz;
                ReleasedGrosz = releasedGrosz;
                RetainedGrosz = retainedGrosz;
            }

            /// <summary>Per-net conservation: released + retained equals the bond.</summary>
            public bool SumConserved => ReleasedGrosz + RetainedGrosz == BondGrosz;

            public bool Equals(NetSettlement other) =>
                string.Equals(NetId, other.NetId, StringComparison.Ordinal) &&
                BondGrosz == other.BondGrosz &&
                Returned == other.Returned &&
                ReturnMinute == other.ReturnMinute &&
                DamageGrosz == other.DamageGrosz &&
                DeductionGrosz == other.DeductionGrosz &&
                ReleasedGrosz == other.ReleasedGrosz &&
                RetainedGrosz == other.RetainedGrosz;

            public override bool Equals(object obj) => obj is NetSettlement other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (NetId == null ? 0 : StringComparer.Ordinal.GetHashCode(NetId));
                    hash = hash * 31 + BondGrosz.GetHashCode();
                    hash = hash * 31 + Returned.GetHashCode();
                    hash = hash * 31 + ReturnMinute.GetHashCode();
                    hash = hash * 31 + DamageGrosz.GetHashCode();
                    hash = hash * 31 + DeductionGrosz.GetHashCode();
                    hash = hash * 31 + ReleasedGrosz.GetHashCode();
                    hash = hash * 31 + RetainedGrosz.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"NetSettlement({NetId}, bond={BondGrosz}, returned={Returned}, " +
                $"deduction={DeductionGrosz}, released={ReleasedGrosz}, retained={RetainedGrosz})";
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Settled
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long SettlementMinute;
            public readonly long TotalNets;
            public readonly long ReturnedNets;
            public readonly long TotalBondGrosz;
            public readonly long TotalDamageGrosz;
            public readonly long TotalDeductionGrosz;
            public readonly long TotalReleasedGrosz;
            public readonly long TotalRetainedGrosz;
            public readonly IReadOnlyList<NetSettlement> Nets;
            public readonly IReadOnlyList<string> UnreturnedNetIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long settlementMinute,
                long totalNets,
                long returnedNets,
                long totalBondGrosz,
                long totalDamageGrosz,
                long totalDeductionGrosz,
                long totalReleasedGrosz,
                long totalRetainedGrosz,
                List<NetSettlement> nets,
                List<string> unreturnedNetIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                SettlementMinute = settlementMinute;
                TotalNets = totalNets;
                ReturnedNets = returnedNets;
                TotalBondGrosz = totalBondGrosz;
                TotalDamageGrosz = totalDamageGrosz;
                TotalDeductionGrosz = totalDeductionGrosz;
                TotalReleasedGrosz = totalReleasedGrosz;
                TotalRetainedGrosz = totalRetainedGrosz;
                Nets = nets == null ? Array.Empty<NetSettlement>() : nets.AsReadOnly();
                UnreturnedNetIds = unreturnedNetIds == null
                    ? Array.Empty<string>()
                    : unreturnedNetIds.AsReadOnly();
            }

            /// <summary>Conservation check: released + retained equals the total issued bond.</summary>
            public bool SumConserved =>
                TotalBondGrosz - TotalRetainedGrosz == TotalReleasedGrosz &&
                TotalBondGrosz - TotalReleasedGrosz == TotalRetainedGrosz;

            public bool HasSettlement => State == Status.Settled;
        }

        private sealed class NetState
        {
            public readonly NetBond Bond;
            public bool Returned;
            public long ReturnMinute;
            public long DamageGrosz;

            public NetState(NetBond bond)
            {
                Bond = bond;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any settlement work.
        /// Unknown or Incompatible returns the verdict without a settlement result.
        /// Invalid identifiers, references, ranges or overflow yield <see cref="Status.InvalidData"/>;
        /// a repeated in-window return is invalid data as well. Returns after the settlement minute
        /// are validated but not applied. A valid input always settles: <see cref="Status.Settled"/>.
        /// Input collections are not mutated. Events keep their input order within the same minute.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<NetBond> manifest,
            IReadOnlyList<ReturnEvent> returns,
            long settlementMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (manifest == null || returns == null || settlementMinute < 0L)
                return Invalid(fit.Status, fit.Missing);

            var states = new Dictionary<string, NetState>(StringComparer.Ordinal);
            long totalBondGrosz = 0L;
            for (int i = 0; i < manifest.Count; i++)
            {
                NetBond bond = manifest[i];
                if (!IsValidId(bond.NetId) || bond.BondGrosz < 0L || states.ContainsKey(bond.NetId))
                    return Invalid(fit.Status, fit.Missing);
                if (bond.BondGrosz > long.MaxValue - totalBondGrosz)
                    return Invalid(fit.Status, fit.Missing);
                totalBondGrosz += bond.BondGrosz;
                states.Add(bond.NetId, new NetState(bond));
            }

            var order = new int[returns.Count];
            for (int i = 0; i < returns.Count; i++)
            {
                ReturnEvent ret = returns[i];
                if (!IsValidId(ret.NetId) || !states.ContainsKey(ret.NetId) ||
                    ret.Minute < 0L || ret.DamageGrosz < 0L)
                    return Invalid(fit.Status, fit.Missing);
                order[i] = i;
            }

            // Chronological order; within the same minute the input event order is preserved.
            Array.Sort(order, (a, b) =>
            {
                int time = returns[a].Minute.CompareTo(returns[b].Minute);
                return time != 0 ? time : a.CompareTo(b);
            });

            long returnedNets = 0L;
            long totalDamageGrosz = 0L;
            for (int k = 0; k < order.Length; k++)
            {
                ReturnEvent ret = returns[order[k]];
                if (ret.Minute > settlementMinute)
                    continue; // outside the settlement window: validated, not applied

                NetState state = states[ret.NetId];
                if (state.Returned)
                    return Invalid(fit.Status, fit.Missing); // repeated return rejected

                state.Returned = true;
                state.ReturnMinute = ret.Minute;
                state.DamageGrosz = ret.DamageGrosz;
                returnedNets++;
                if (ret.DamageGrosz > long.MaxValue - totalDamageGrosz)
                    return Invalid(fit.Status, fit.Missing);
                totalDamageGrosz += ret.DamageGrosz;
            }

            var nets = new List<NetSettlement>(states.Count);
            var unreturnedNetIds = new List<string>();
            long totalDeductionGrosz = 0L;
            long totalReleasedGrosz = 0L;
            long totalRetainedGrosz = 0L;

            try
            {
                checked
                {
                    foreach (KeyValuePair<string, NetState> pair in states)
                    {
                        NetState state = pair.Value;
                        long bond = state.Bond.BondGrosz;
                        // Deduction is capped at the bond: damage may exceed a single net's bond.
                        long deduction = state.Returned && state.DamageGrosz < bond
                            ? state.DamageGrosz
                            : state.Returned ? bond : 0L;
                        long released = state.Returned ? bond - deduction : 0L;
                        long retained = bond - released;

                        totalDeductionGrosz += deduction;
                        totalReleasedGrosz += released;
                        totalRetainedGrosz += retained;

                        nets.Add(new NetSettlement(
                            state.Bond.NetId,
                            bond,
                            state.Returned,
                            state.Returned ? state.ReturnMinute : (long?)null,
                            state.Returned ? state.DamageGrosz : 0L,
                            deduction,
                            released,
                            retained));
                        if (!state.Returned)
                            unreturnedNetIds.Add(state.Bond.NetId);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            nets.Sort((a, b) => string.CompareOrdinal(a.NetId, b.NetId));
            unreturnedNetIds.Sort(StringComparer.Ordinal);

            return new Result(
                Status.Settled,
                fit.Status,
                fit.Missing,
                settlementMinute,
                states.Count,
                returnedNets,
                totalBondGrosz,
                totalDamageGrosz,
                totalDeductionGrosz,
                totalReleasedGrosz,
                totalRetainedGrosz,
                nets,
                unreturnedNetIds);
        }
    }
}
