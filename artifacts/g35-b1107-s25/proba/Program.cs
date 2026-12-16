using System;
using Game.Gameplay;

// WORKING_VALUE
var snapshot = new DeliveryLedger.Snapshot(0m);
var profile = Guid.Parse("10000000-0000-0000-0000-000000000000");
var route = new[] { new DeliveryReceipt.Visit("region", "test") };
var rows = new DeliveryReceipt[6];
for (int i = 0; i < rows.Length; i++)
{
    var id = new Guid(i+1, 0, 0, new byte[8]);
    snapshot.Entries.Add(new DeliveryLedger.Delivery(id, "test", null));
    rows[i] = DeliveryReceipt.Find(snapshot, id).WithRoute(profile, route);
}
var foreign = DeliveryReceipt.Find(snapshot, rows[5].DeliveryId)
    .WithRoute(Guid.Parse("20000000-0000-0000-0000-000000000000"), route);
Check("selected=6 rows=1..6", rows, 5, 5, 1, 0);
Check("selected=6 rows=1..6", rows, 6, 5, 0, 5);
Check("filtered", rows[..5], 5, -1, null, null);
Check("foreign same delivery", new[]{foreign}, 5, -1, null, null);
Check("unselected", rows, 5, -1, null, null, false);

void Check(string name, DeliveryReceipt[] list, int capacity, int expected, int? page, int? position, bool select = true)
{
    var selection = new ReceiptSelection();
    if (select) selection.Select(rows[5]);
    int index = selection.RestoreIndex(list);
    if (index != expected) throw new Exception(name);
    var result = ReceiptPage.FromIndex(index, capacity);
    if (result.PageIndex != page || result.Position != position) throw new Exception(name);
    Console.WriteLine($"WORKING_VALUE {name} capacity={capacity} index={index} => ({page?.ToString() ?? "null"},{position?.ToString() ?? "null"})");
}

foreach (int capacity in new[] { 0, -1 })
{
    try
    {
        ReceiptPage.FromIndex(-1, capacity);
        throw new Exception("Invalid capacity accepted");
    }
    catch (ArgumentOutOfRangeException e) when (e.ParamName == "capacity")
    {
        Console.WriteLine($"WORKING_VALUE capacity={capacity} rejected");
    }
}
