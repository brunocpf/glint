using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Guards Asset Store rules that hold for every Glint assembly, whatever it contains.</summary>
    public sealed class PackageRulesTests
    {
        private static Assembly[] GlintAssemblies() =>
            AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => assembly.GetName().Name.StartsWith("BrunoCPF.Glint", StringComparison.Ordinal))
                .ToArray();

        [Test]
        public void RuntimeAssemblyIsLoaded()
        {
            Assert.That(GlintAssemblies().Select(assembly => assembly.GetName().Name), Does.Contain("BrunoCPF.Glint"));
        }

        [Test]
        public void EveryTypeIsInTheGlintNamespace()
        {
            string[] strays = GlintAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.Namespace != null && !type.Namespace.StartsWith("BrunoCPF.Glint", StringComparison.Ordinal))
                .Select(type => type.FullName ?? type.Name)
                .ToArray();
            Assert.That(strays, Is.Empty, "Asset Store rule 2.5.a: all code lives in the publisher's own namespace.");
        }
    }
}
