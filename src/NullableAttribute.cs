using System;

namespace System.Runtime.CompilerServices;

// The generated Unity references expose this name without the standard constructors.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Event | AttributeTargets.Field |
    AttributeTargets.GenericParameter | AttributeTargets.Parameter | AttributeTargets.Property |
    AttributeTargets.ReturnValue | AttributeTargets.Struct)]
internal sealed class NullableAttribute : Attribute
{
    public readonly byte[] NullableFlags;

    public NullableAttribute(byte flag) => NullableFlags = new[] { flag };
    public NullableAttribute(byte[] flags) => NullableFlags = flags;
}
