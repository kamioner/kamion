using Game.Gameplay;

// WORKING_VALUE: synthetic client IDs, settlement counts, amounts and thresholds.
Check(3, "BBAACCCD", "BACD", "1,1,0,2", "AB");
Check(3, "BBAACCCD", "C", "0", "");
Check(5, "aaZZb", "baZ", "4,3,3", "Za");
Check(0, "A", "A", "0", "");
Check(3, "", "", "", "");

static void Check(int threshold, string paid, string clients, string remaining, string expected)
{
    var snapshot = new DeliveryLedger.Snapshot(0m);
    foreach (char id in paid)
        snapshot.Entries.Add(new DeliveryLedger.Delivery(Guid.NewGuid(), id.ToString(), 1m));
    var definitions = clients.ToDictionary(id => id.ToString(), id => id.ToString());
    var map = definitions.Keys.ToDictionary(id => id,
        id => new ClientUnlockEvidence(snapshot, definitions, id, threshold));
    Console.WriteLine($"WORKING_VALUE threshold={threshold} paid=[{paid}] Remaining=[{string.Join(",", map.Select(p => $"{p.Key}={p.Value.Remaining}"))}]");
    if (string.Join(",", map.Values.Select(e => e.Remaining)) != remaining)
        throw new Exception("Unexpected evidence");
    var result = NextClientMilestone.Find(map);
    Console.WriteLine($"IDs=[{string.Join(",", result)}]");
    if (!result.SequenceEqual(expected.Select(id => id.ToString())))
        throw new Exception("Unexpected client IDs");
}
