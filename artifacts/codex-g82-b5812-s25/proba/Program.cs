using System;
using System.Reflection;

namespace Offline
{
    static class Assert
    {
        public static int Count;
        public static void AreEqual(object expected, object actual)
        {
            if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
            Count++;
        }

        static void Main()
        {
            var probe = new B5812Tests();
            var methods = probe.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            foreach (var method in methods)
            {
                int before = Count;
                method.Invoke(probe, null);
                Console.WriteLine($"{method.Name} PASS {Count - before}");
            }
            Console.WriteLine($"PASS {methods.Length} cases, {Count} assertions");
        }
    }
}
