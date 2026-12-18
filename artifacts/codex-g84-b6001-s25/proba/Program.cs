using System;
using System.Reflection;
using Game.Tests.EditMode;
namespace NUnit.Framework
{
    class TestAttribute : Attribute {}
    static class Assert
    {
        public static int Count;
        public static void AreEqual(object expected, object actual)
        {
            if (!Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
            Count++;
        }
        public static void IsTrue(bool b) => AreEqual(true,b);
        public static void IsFalse(bool b) => AreEqual(false,b);
        public static void Throws<T>(Action action) where T:Exception
        {
            try { action(); }
            catch(Exception e) when(e.GetType()==typeof(T)) { Count++; return; }
            throw new Exception("Expected " + typeof(T));
        }
        static void Main()
        {
            int cases = 0;
            foreach(var m in typeof(B6001Tests).GetMethods())
            {
                if(m.GetCustomAttribute<TestAttribute>() == null) continue;
                m.Invoke(new B6001Tests(), null);
                Console.WriteLine("PASS " + m.Name);
                cases++;
            }
            Console.WriteLine($"{cases} cases, {Count} assertions");
        }
    }
}
