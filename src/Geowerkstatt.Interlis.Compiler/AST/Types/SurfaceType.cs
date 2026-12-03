namespace Geowerkstatt.Interlis.Compiler.AST.Types;

public class SurfaceType : TypeDef, ILineType
{
    public bool IsMultiGeometry { get; set; }
    public bool IsCoverage { get; set; }

    public Reference<DomainDef>? VertexType { get; set; }
    public WithoutOverlapsDef? WithoutOverlaps { get; set; }

    public List<Reference<LineFormTypeDef>> LineForms { get; } = new List<Reference<LineFormTypeDef>>();

    /// <summary>
    /// The structure of the line attributes, <c>LINE ATTRIBUTES Structure-Name</c> (RefHB 2.3 2.8.12.2-27): the
    /// attributes every boundary line of the surface or area carries besides its geometry (RefHB 2.3 2.8.12.2-25,
    /// 2.8.13.2-2), reachable as <c>SurfaceEdge.LineAttrs</c> in inspections (RefHB 2.3 2.15-14 to 2.15-16).
    /// Only INTERLIS 2.3 has line attributes (RefHB 2.4 1.2-23 removed them), so the reference is
    /// <see langword="null"/> in a valid INTERLIS 2.4 model. The type checker requires the target to be a structure.
    /// </summary>
    public Reference<ClassDef>? LineAttributes { get; set; }

    /// <summary>
    /// A surface/area extension inherits the definition parts it omits (RefHB 3.8-4): the line form and the
    /// vertex declaration, and the overlap tolerance, which can not be overridden anyway (RefHB 3.8.12.2-23). A
    /// SURFACE may be extended to an AREA (RefHB 3.8.13.4-3), so the coverage flag is kept once set. The line
    /// attributes are inherited too unless the extension declares its own: an extension may add line attributes
    /// (RefHB 2.3 2.8.13.4-5), and declared ones replace the inherited structure, which they must extend
    /// (RefHB 2.3 2.8.12.2-25, checked by the type checker).
    /// </summary>
    internal override TypeDef MergeWithBase(TypeDef effectiveBase)
    {
        if (effectiveBase is not SurfaceType baseSurface)
        {
            return this;
        }

        var merged = new SurfaceType
        {
            IsMultiGeometry = IsMultiGeometry || baseSurface.IsMultiGeometry,
            IsCoverage = IsCoverage || baseSurface.IsCoverage,
            VertexType = VertexType ?? baseSurface.VertexType,
            WithoutOverlaps = WithoutOverlaps is WithoutOverlapsDef.Explicit ? WithoutOverlaps : baseSurface.WithoutOverlaps ?? WithoutOverlaps,
            LineAttributes = LineAttributes ?? baseSurface.LineAttributes,
        };
        merged.LineForms.AddRange(LineForms.Count > 0 ? LineForms : baseSurface.LineForms);
        return merged;
    }
}
