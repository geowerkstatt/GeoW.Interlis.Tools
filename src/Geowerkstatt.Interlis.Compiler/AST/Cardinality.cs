namespace Geowerkstatt.Interlis.Compiler.AST;

/// <summary>
/// Defines how many objects are applicable and if they are ordered. A pure multiplicity value — what it counts
/// depends on where it sits: the size of an owned value on attribute types, the link population per source object
/// on a <see cref="Types.RoleType"/> (RefHB 3.7.3), the size of the denoted set on a computed
/// <see cref="Types.ObjectType"/>.
/// </summary>
public sealed record Cardinality
{
    public static readonly long? Unbound = null;

    public required long? Min { get; init; } = Unbound;
    public required long? Max { get; init; } = Unbound;
    public bool Ordered { get; init; } = false;

    /// <summary>
    /// Whether the cardinality was written as a collection, <c>BAG OF</c> or <c>LIST OF</c> (RefHB 3.6.1-11), rather
    /// than derived from <c>MANDATORY</c> or an optional attribute. Internal: consumers read the multiplicity, which is
    /// the same for <c>BAG {0..1} OF Part</c> and <c>Part</c>; the type checker needs the written form only for the
    /// INTERLIS 2.3 rule that a collection holds structures (RefHB 2.3 2.6.1-11). It takes no part in equality.
    /// </summary>
    internal bool IsCollection { get; init; }

    /// <summary>Whether <paramref name="other"/> has the same multiplicity; <see cref="IsCollection"/> is not compared.</summary>
    public bool Equals(Cardinality? other) => other is not null && Min == other.Min && Max == other.Max && Ordered == other.Ordered;

    public override int GetHashCode() => HashCode.Combine(Min, Max, Ordered);
}
