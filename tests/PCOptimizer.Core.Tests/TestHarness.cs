using System;
using System.Collections.Generic;
using System.Reflection;

namespace PCOptimizer.Core.Tests
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestMethodAttribute : Attribute { }

    public static class Assert
    {
        public static void IsTrue(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Assertion failed: " + message);
        }

        public static void AreEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(string.Format(
                    "Assertion failed ({0}): expected <{1}>, actual <{2}>.",
                    message,
                    expected,
                    actual));
            }
        }

        public static void IsNotNull(object obj, string message)
        {
            if (obj == null) throw new InvalidOperationException("Assertion failed (expected non-null): " + message);
        }
    }

    internal static class TestRunner
    {
        public static int RunAssembly(Assembly assembly)
        {
            int passed = 0;
            int failed = 0;
            Type[] types = assembly.GetTypes();

            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type.GetCustomAttributes(typeof(TestFixtureAttribute), false).Length == 0)
                {
                    continue;
                }

                object instance = Activator.CreateInstance(type);
                MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance);
                for (int j = 0; j < methods.Length; j++)
                {
                    MethodInfo method = methods[j];
                    if (method.GetCustomAttributes(typeof(TestMethodAttribute), false).Length == 0)
                    {
                        continue;
                    }

                    try
                    {
                        method.Invoke(instance, null);
                        Console.WriteLine("  [PASS] " + type.Name + "." + method.Name);
                        passed++;
                    }
                    catch (TargetInvocationException ex)
                    {
                        Exception inner = ex.InnerException ?? ex;
                        Console.WriteLine("  [FAIL] " + type.Name + "." + method.Name + " -> " + inner.Message);
                        failed++;
                    }
                }
            }

            Console.WriteLine("Summary: {0} passed, {1} failed (Arch={2}).", passed, failed, Environment.Is64BitProcess ? "x64" : "x86");
            return failed == 0 ? 0 : 1;
        }
    }
}
