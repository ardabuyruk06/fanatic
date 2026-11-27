using System;
using System.Linq;
using System.Reflection;

namespace Fanatic.Tests
{
    public class AssertFailed : Exception
    {
        public AssertFailed(string msg) : base(msg) { }
    }

    public static class TestRunner
    {
        public static void Eq(object expected, object actual, string name)
        {
            if (!object.Equals(expected, actual))
                throw new AssertFailed(name + ": beklenen <" + expected + ">, gelen <" + actual + ">");
        }

        public static void True(bool cond, string name)
        {
            if (!cond) throw new AssertFailed(name);
        }

        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;

            if (args.Contains("-Live"))
            {
                LiveChecks.Run();
                return 0;
            }

            int failed = 0, passed = 0;
            var types = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.Name.EndsWith("Tests")).OrderBy(t => t.Name);
            foreach (var type in types)
            {
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Where(m => m.Name.StartsWith("Test")).OrderBy(m => m.Name))
                {
                    try
                    {
                        m.Invoke(null, null);
                        passed++;
                        Console.WriteLine("GECTI  " + type.Name + "." + m.Name);
                    }
                    catch (TargetInvocationException e)
                    {
                        failed++;
                        Console.WriteLine("KALDI  " + type.Name + "." + m.Name + " -> " + e.InnerException.Message);
                    }
                }
            }
            Console.WriteLine();
            Console.WriteLine(passed + " geçti, " + failed + " kaldı");
            return failed;
        }
    }
}
