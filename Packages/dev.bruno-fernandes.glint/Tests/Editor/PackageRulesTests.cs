using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Guards Asset Store rules that hold for every Glint assembly, whatever it contains.</summary>
    public sealed class PackageRulesTests
    {
        private static Assembly[] GlintAssemblies() =>
            UnityEditor.Compilation.CompilationPipeline.GetAssemblies()
                .Select(assembly => assembly.name)
                .Where(name => name.StartsWith("BrunoCPF.Glint", StringComparison.Ordinal))
                .Select(Assembly.Load)
                .ToArray();

        [Test]
        public void RuntimeAssemblyIsLoaded()
        {
            Assert.That(GlintAssemblies().Select(assembly => assembly.GetName().Name), Does.Contain("BrunoCPF.Glint"));
        }

        [Test]
        public void EveryTypeIsInTheGlintNamespace()
        {
            string[] strays = Strays(GlintAssemblies().SelectMany(assembly => assembly.GetTypes()));
            Assert.That(strays, Is.Empty, "Asset Store rule 2.5.a: all code lives in the publisher's own namespace.");
        }

        [Test]
        public void GlobalNamespaceTypesAreFlagged()
        {
            ModuleBuilder module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("GlintNamespaceProbe"), AssemblyBuilderAccess.Run)
                .DefineDynamicModule("GlintNamespaceProbe");
            Type global = module.DefineType("GlobalProbe", TypeAttributes.Public | TypeAttributes.Sealed).CreateType()!;
            Type outside = module.DefineType("Other.Probe", TypeAttributes.Public | TypeAttributes.Sealed).CreateType()!;
            Assert.That(global.Namespace, Is.Null);

            string[] strays = Strays(new[] { global, outside, typeof(GlintClock), typeof(PackageRulesTests) });
            Assert.That(strays, Is.EquivalentTo(new[] { "GlobalProbe", "Other.Probe" }));
        }

        private static string[] Strays(IEnumerable<Type> types) => types
            .Where(type => !IsCompilerGenerated(type))
            .Where(type => type.Namespace == null || !type.Namespace.StartsWith("BrunoCPF.Glint", StringComparison.Ordinal))
            .Select(type => type.FullName ?? type.Name)
            .ToArray();

        /// <summary>Types the compiler emits (<c>&lt;Module&gt;</c>, <c>&lt;PrivateImplementationDetails&gt;</c>, closures, embedded attributes such as NullableAttribute) and nested types of them.</summary>
        private static bool IsCompilerGenerated(Type type)
        {
            for (Type? current = type; current != null; current = current.DeclaringType)
            {
                if (current.Name.StartsWith("<", StringComparison.Ordinal)
                    || current.IsDefined(typeof(CompilerGeneratedAttribute), false)
                    || current.GetCustomAttributes(false).Any(attribute => attribute.GetType().FullName == "Microsoft.CodeAnalysis.EmbeddedAttribute"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
