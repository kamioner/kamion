using System;
var cases = new Game.Tests.EditMode.B6012Tests();
cases.PartialDeliveryKeepsManifestOrder();
cases.LastCrateMustBeIntact();
cases.RepeatedScanCannotReplaceMissingCrate();
cases.BlockedTripsSkipEvenManifestValidation();
cases.RejectsMalformedManifests();
Console.WriteLine($"PASS {Check.Count} assertions");
static class Check
{
    public static int Count;
    public static void IsTrue(bool ok)
    {
        if (!ok) throw new Exception($"Failure at {Count + 1}");
        Count++;
    }
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T ex) when (ex.GetType() == typeof(T)) { Count++; return; }
        throw new Exception("Expected " + typeof(T));
    }
}
