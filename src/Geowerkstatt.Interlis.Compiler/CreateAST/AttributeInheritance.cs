using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;

namespace Geowerkstatt.Interlis.Compiler.CreateAST;

/// <summary>
/// What an attribute inherits through <c>EXTENDED</c> redefinitions, shared by the passes that must agree on it (the
/// type checker judges an extension against what the path resolver lets paths reach).
/// </summary>
internal static class AttributeInheritance
{
    /// <summary>The nearest attribute (or role) of the same name in the bases of the attribute's class or association, which an <c>EXTENDED</c> attribute redefines.</summary>
    internal static AttributeDef? FindBaseAttribute(AttributeDef attribute) => attribute.Parent switch
    {
        ClassDef classDef => FindBaseAttribute(classDef, attribute.Name),
        AssociationDef associationDef => FindBaseAttribute(associationDef, attribute.Name),
        _ => null,
    };

    /// <summary>
    /// The nearest attribute (or role) of the given name inherited through the container's <c>EXTENDS</c> chain.
    /// Guarded against an extension cycle (reported by the type checker), which would otherwise loop this walk
    /// forever.
    /// </summary>
    internal static AttributeDef? FindBaseAttribute<T>(T container, string name) where T : class, IInterlisDefinitionContainer, IExtending<T>
    {
        var visited = new HashSet<T>();
        for (var baseContainer = container.Extends?.Target; baseContainer != null && visited.Add(baseContainer); baseContainer = baseContainer.Extends?.Target)
        {
            if (baseContainer.Content.TryGetValue(name, out var element) && element is AttributeDef baseAttribute)
            {
                return baseAttribute;
            }
        }

        return null;
    }

    /// <summary>
    /// The <c>LINE ATTRIBUTES</c> clause (RefHB 2.3 2.8.12.2-27) a type declares itself or through its domain chain
    /// (a domain alias or extension that omits the clause inherits it, RefHB 2.3 2.8-4/-5), or <see langword="null"/>
    /// without one. The reference may be unresolved.
    /// </summary>
    internal static Reference<ClassDef>? DeclaredLineAttributes(TypeDef type)
    {
        var visited = new HashSet<TypeDef>();
        for (var current = type; current != null && visited.Add(current); current = current.Extends?.Target?.TypeDef)
        {
            if (current is SurfaceType { LineAttributes: { } lineAttributes })
            {
                return lineAttributes;
            }
        }

        return null;
    }

    /// <summary>
    /// The structure of the line attributes of a surface or area <paramref name="attribute"/>, or
    /// <see langword="null"/> for any other attribute, one without line attributes, or an unresolved clause. An
    /// extended attribute that declares none, inline or through its domain, keeps the inherited ones
    /// (RefHB 2.3 2.8.12.2-25), so the base attributes are searched next.
    /// </summary>
    internal static ClassDef? LineAttributesOf(AttributeDef attribute)
    {
        var visited = new HashSet<AttributeDef>();
        for (var current = attribute; current != null && visited.Add(current); current = current.Properties.Contains(Property.Extended) ? FindBaseAttribute(current) : null)
        {
            if (DeclaredLineAttributes(current.TypeDef) is { } lineAttributes)
            {
                return lineAttributes.Target;
            }
        }

        return null;
    }
}
