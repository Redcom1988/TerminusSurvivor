using System;
using System.Runtime.CompilerServices;

// Same technique as SizeScaler: skip CLR access checks for the game's
// assemblies, so the publicized (really private) members are callable.
#pragma warning disable CS0436
[assembly: IgnoresAccessChecksTo("Assembly-CSharp")]
[assembly: IgnoresAccessChecksTo("RoR2")]

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    internal sealed class IgnoresAccessChecksToAttribute : Attribute
    {
        public IgnoresAccessChecksToAttribute(string assemblyName)
        {
            AssemblyName = assemblyName;
        }

        public string AssemblyName { get; }
    }
}
#pragma warning restore CS0436
