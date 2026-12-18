using System;
using System.Collections;
using Game.Tests.EditMode;

static class Check
{
    static int count;
    public static void AreEqual(object expected, object actual)
    {
        if (!StructuralComparisons.StructuralEqualityComparer.Equals(expected, actual)
            && !(expected is IList a && actual is IList b && Same(a, b)))
            throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }

    static bool Same(IList a, IList b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!Equals(a[i], b[i])) return false;
        return true;
    }

    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { count++; return; }
        throw new Exception("Expected " + typeof(T));
    }

    static void Main()
    {
        var o = new Offline();
        foreach (Action run in new Action[] { o.CompleteInReverseScanOrder,
            o.SwapIsTwoMistakesWithoutEmptySlots, o.ForeignAndEmptyAreDistinct,
            o.BlockedBeforeReadingTray, o.RejectsMalformedData })
        {
            int before = count;
            run();
            Console.WriteLine($"{run.Method.Name} PASS {count-before}");
        }
        Console.WriteLine($"PASS {count} assertions");
    }
}
