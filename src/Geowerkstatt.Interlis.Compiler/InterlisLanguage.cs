using Geowerkstatt.Interlis.Compiler.AST;
using System.Collections.Frozen;

namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// One INTERLIS language version as the compiler sees it: INTERLIS 2.3 (RefHB 2.3, eCH-0031 V1.0) or INTERLIS 2.4
/// (RefHB 2.4, eCH-0031 V2.1.0). RefHB 2.4 describes 2.3 as a subset (RefHB 2.4 1.2-26), so both versions share one
/// grammar and one AST, and this table lists, as named flags, what each version allows where the versions differ.
/// Each flag documents the manual paragraphs of both versions it rests on.
/// </summary>
/// <remarks>
/// Every version-dependent check in the compiler reads one of these flags (<c>if (!language.ReferenceAttributesInClasses) …</c>)
/// and never compares version numbers: only <see cref="ForVersion"/> interprets a version number, and the builder of
/// the <see cref="PredefinedModel"/>, whose remaining differences are content of Anhang A rather than rules.
/// A flag therefore exists only for a difference between the two versions, never for something both allow or both
/// forbid. The two instances are the only ones: an unknown or missing version keeps the 2.4 semantics
/// (<see cref="ForVersion"/>), which the reader reports separately.
/// </remarks>
public sealed class InterlisLanguage
{
    /// <summary>
    /// The lexer token types of the words that are reserved only in INTERLIS 2.4 (RefHB 2.4 3.2.7-3 adds them to the
    /// table of RefHB 2.3 2.2.7-3 and removes none): <c>CHARSET CONTEXT DATETIME DEFERRED GENERIC GENERICS MULTIAREA
    /// MULTICOORD MULTIPOLYLINE MULTISURFACE NOINCREMENTALTRANSFER REFSYS TIMEOFDAY XMLNS</c>. In a 2.3 file they are
    /// valid names, so the reader turns such tokens into identifiers (<see cref="KeywordsUsableAsNames"/>).
    /// <c>DATE</c> is not among them: it is reserved in both versions (<see cref="FormerInterlis1Keywords"/>).
    /// </summary>
    public static IReadOnlySet<int> KeywordsNewInInterlis24 { get; } = new[]
    {
        Interlis24Lexer.CHARSET,
        Interlis24Lexer.CONTEXT,
        Interlis24Lexer.DATETIME,
        Interlis24Lexer.DEFERRED,
        Interlis24Lexer.GENERIC,
        Interlis24Lexer.GENERICS,
        Interlis24Lexer.MULTIAREA,
        Interlis24Lexer.MULTICOORD,
        Interlis24Lexer.MULTIPOLYLINE,
        Interlis24Lexer.MULTISURFACE,
        Interlis24Lexer.NOINCREMENTALTRANSFER,
        Interlis24Lexer.REFSYS,
        Interlis24Lexer.TIMEOFDAY,
        Interlis24Lexer.XMLNS,
    }.ToFrozenSet();

    /// <summary>
    /// The lexer token types of the words no syntax rule of RefHB 2.3 uses but which stay reserved in both versions,
    /// because INTERLIS 1 used them (RefHB 2.3 2.2.7-2: "bleiben aus Gründen der Kompatibilität reserviert", printed
    /// in italics in Tabelle 1, 2.2.7-3; RefHB 2.4 3.2.7-3 keeps them all). A 2.3 or 2.4 model must not use them as
    /// names, although ili2c accepts them. RefHB 2.4 gives <c>DATE</c> a use again as a date type
    /// (<see cref="DateTimeTypes"/>).
    /// </summary>
    public static IReadOnlySet<int> FormerInterlis1Keywords { get; } = new[]
    {
        Interlis24Lexer.BLANK,
        Interlis24Lexer.CODE,
        Interlis24Lexer.CONTINUE,
        Interlis24Lexer.CONTOUR,
        Interlis24Lexer.COORD2,
        Interlis24Lexer.COORD3,
        Interlis24Lexer.DATE,
        Interlis24Lexer.DEFAULT,
        Interlis24Lexer.DEGREES,
        Interlis24Lexer.DERIVATIVES,
        Interlis24Lexer.DIM1,
        Interlis24Lexer.DIM2,
        Interlis24Lexer.FIX,
        Interlis24Lexer.FONT,
        Interlis24Lexer.FREE,
        Interlis24Lexer.GRADS,
        Interlis24Lexer.I16,
        Interlis24Lexer.I32,
        Interlis24Lexer.IDENT,
        Interlis24Lexer.LINEATTR,
        Interlis24Lexer.LINESIZE,
        Interlis24Lexer.OPTIONAL,
        Interlis24Lexer.PERIPHERY,
        Interlis24Lexer.RADIANS,
        Interlis24Lexer.TABLE,
        Interlis24Lexer.TID,
        Interlis24Lexer.TIDSIZE,
        Interlis24Lexer.TRANSFER,
        Interlis24Lexer.VERTEXINFO,
    }.ToFrozenSet();

    /// <summary>
    /// INTERLIS 2.3 as defined by RefHB 2.3. Allows <c>LINE ATTRIBUTES</c>, uses the 14 words INTERLIS 2.4 reserved
    /// later as names, requires <c>CONTRACTED</c> for contract-only constructs and restricts reference attributes to
    /// structures.
    /// </summary>
    public static readonly InterlisLanguage Interlis23 = new(
        version: 2.3,
        dateTimeTypes: false,
        domainConstraints: false,
        overlapsWithoutTolerance: false,
        implicitOverlapTolerance: false,
        bagOfAnyType: false,
        expressionsAsAttributeDefaults: false,
        constraintNames: false,
        basketConstraints: false,
        constraintsOfViews: false,
        arithmeticAndImplicationOperators: false,
        functionsWithoutArguments: false,
        lineAttributes: true,
        referenceAttributesInClasses: false,
        contractsRequired: true,
        precisionChangeInExtensions: true,
        overlapToleranceNarrowingInExtensions: true,
        referencesToNoOidClasses: true,
        modelLevelClassReferences: false,
        oidDomainHierarchy: false,
        keywordsUsableAsNames: KeywordsNewInInterlis24);

    /// <summary>
    /// INTERLIS 2.4 as defined by RefHB 2.4: the superset of 2.3 except for the removed line attributes
    /// (RefHB 2.4 1.2-23), with 14 additional reserved words and without the rules dropped from RefHB 2.3.
    /// </summary>
    public static readonly InterlisLanguage Interlis24 = new(
        version: 2.4,
        dateTimeTypes: true,
        domainConstraints: true,
        overlapsWithoutTolerance: true,
        implicitOverlapTolerance: true,
        bagOfAnyType: true,
        expressionsAsAttributeDefaults: true,
        constraintNames: true,
        basketConstraints: true,
        constraintsOfViews: true,
        arithmeticAndImplicationOperators: true,
        functionsWithoutArguments: true,
        lineAttributes: false,
        referenceAttributesInClasses: true,
        contractsRequired: false,
        precisionChangeInExtensions: false,
        overlapToleranceNarrowingInExtensions: false,
        referencesToNoOidClasses: false,
        modelLevelClassReferences: true,
        oidDomainHierarchy: true,
        keywordsUsableAsNames: FrozenSet<int>.Empty);

    /// <summary>All supported language versions, oldest first.</summary>
    public static IReadOnlyList<InterlisLanguage> All { get; } = [Interlis23, Interlis24];

    private InterlisLanguage(
        double version,
        bool dateTimeTypes,
        bool domainConstraints,
        bool overlapsWithoutTolerance,
        bool implicitOverlapTolerance,
        bool bagOfAnyType,
        bool expressionsAsAttributeDefaults,
        bool constraintNames,
        bool basketConstraints,
        bool constraintsOfViews,
        bool arithmeticAndImplicationOperators,
        bool functionsWithoutArguments,
        bool lineAttributes,
        bool referenceAttributesInClasses,
        bool contractsRequired,
        bool precisionChangeInExtensions,
        bool overlapToleranceNarrowingInExtensions,
        bool referencesToNoOidClasses,
        bool modelLevelClassReferences,
        bool oidDomainHierarchy,
        IReadOnlySet<int> keywordsUsableAsNames)
    {
        Version = version;
        DateTimeTypes = dateTimeTypes;
        DomainConstraints = domainConstraints;
        OverlapsWithoutTolerance = overlapsWithoutTolerance;
        ImplicitOverlapTolerance = implicitOverlapTolerance;
        BagOfAnyType = bagOfAnyType;
        ExpressionsAsAttributeDefaults = expressionsAsAttributeDefaults;
        ConstraintNames = constraintNames;
        BasketConstraints = basketConstraints;
        ConstraintsOfViews = constraintsOfViews;
        ArithmeticAndImplicationOperators = arithmeticAndImplicationOperators;
        FunctionsWithoutArguments = functionsWithoutArguments;
        LineAttributes = lineAttributes;
        ReferenceAttributesInClasses = referenceAttributesInClasses;
        ContractsRequired = contractsRequired;
        PrecisionChangeInExtensions = precisionChangeInExtensions;
        OverlapToleranceNarrowingInExtensions = overlapToleranceNarrowingInExtensions;
        ReferencesToNoOidClasses = referencesToNoOidClasses;
        ModelLevelClassReferences = modelLevelClassReferences;
        OidDomainHierarchy = oidDomainHierarchy;
        KeywordsUsableAsNames = keywordsUsableAsNames;
        keywordNamesUsableAsNames = keywordsUsableAsNames
            .Select(tokenType => Interlis24Lexer.DefaultVocabulary.GetLiteralName(tokenType).Trim('\''))
            .ToFrozenSet(StringComparer.Ordinal);

        // Built last: the builder reads the flags above.
        (PredefinedModel, NoOidDomain) = InternalModel.Create(this);
    }

    /// <summary>The <see cref="KeywordsUsableAsNames"/> as written, for checks that see names rather than tokens.</summary>
    private readonly FrozenSet<string> keywordNamesUsableAsNames;

    /// <summary>
    /// The language of the version number written in the <c>INTERLIS x.y;</c> header (<see cref="AST.InterlisEnvironment.Version"/>):
    /// <see cref="Interlis23"/> for 2.3 and <see cref="Interlis24"/> for 2.4. An unknown or missing version is not a
    /// language of its own; such a file is compiled with the 2.4 semantics, and the reader warns about the header.
    /// </summary>
    /// <param name="version">The version number of the header, or <see langword="null"/> without a header.</param>
    public static InterlisLanguage ForVersion(double? version) => FindVersion(version) ?? Interlis24;

    /// <summary>
    /// The language that defines <paramref name="version"/>, or <see langword="null"/> when no supported language
    /// has that version number (including a missing header). Unlike <see cref="ForVersion"/> this does not fall back,
    /// so a caller can tell a supported version from the fallback.
    /// </summary>
    /// <param name="version">The version number of the header, or <see langword="null"/> without a header.</param>
    public static InterlisLanguage? FindVersion(double? version) => All.FirstOrDefault(language => language.Version == version);

    /// <summary>The version number as written in the <c>INTERLIS x.y;</c> header: 2.3 or 2.4.</summary>
    public double Version { get; }

    /// <summary>The name shown in messages, e.g. <c>INTERLIS 2.3</c>.</summary>
    public string DisplayName => $"INTERLIS {Version.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Whether <c>DATE</c>, <c>TIMEOFDAY</c> and <c>DATETIME</c> are types (RefHB 2.4 3.8.7-3, DateTimeType).
    /// RefHB 2.3 has no date types: dates and times are the formatted domains <c>XMLDate</c>, <c>XMLTime</c> and
    /// <c>XMLDateTime</c> of the predefined model (RefHB 2.3 2.8.7-10, Anhang A-28), and <c>DATE</c> is only a
    /// reserved word kept from INTERLIS 1 (RefHB 2.3 2.2.7-2).
    /// </summary>
    public bool DateTimeTypes { get; }

    /// <summary>
    /// Whether a domain definition may end in <c>CONSTRAINTS Name: Logical-Expression</c>
    /// (RefHB 2.4 3.8-10, DomainDef). The RefHB 2.3 rule has no constraint part (RefHB 2.3 2.8-10).
    /// </summary>
    public bool DomainConstraints { get; }

    /// <summary>
    /// Whether <c>WITHOUT OVERLAPS</c> may stand without a tolerance (RefHB 2.4 3.8.12.2-32, IntersectionDef:
    /// <c>[ '&gt;' Dec ]</c>). RefHB 2.3 requires the tolerance: <c>'WITHOUT' 'OVERLAPS' '&gt;' Dec</c> (RefHB 2.3 2.8.12.2-24).
    /// </summary>
    public bool OverlapsWithoutTolerance { get; }

    /// <summary>
    /// Whether a concrete <c>SURFACE</c> or <c>AREA</c> may omit <c>WITHOUT OVERLAPS</c> and use the implicit tolerance
    /// (RefHB 2.4 3.8.13.1-13). RefHB 2.3 requires it to be given or inherited (RefHB 2.3 2.8.13.1-13).
    /// </summary>
    public bool ImplicitOverlapTolerance { get; }

    /// <summary>
    /// Whether <c>BAG OF</c> and <c>LIST OF</c> accept any attribute type (RefHB 2.4 3.6.1-11, AttrTypeDef:
    /// <c>'OF' AttrType</c>). RefHB 2.3 allows only a structure: <c>'OF' RestrictedStructureRef</c>
    /// (RefHB 2.3 2.6.1-11). The syntax version check rejects a written type or reference after <c>OF</c>; a name, which
    /// may denote a domain or a structure, is left to the type checker, because both look alike in the parse tree.
    /// </summary>
    public bool BagOfAnyType { get; }

    /// <summary>
    /// Whether the default values after <c>:=</c> of an attribute (RefHB 2.4 3.6.1-3, AttributeDef) and of a view
    /// attribute (RefHB 2.4 3.15-6, ViewAttributes) are expressions. RefHB 2.3 allows only a factor, i.e. a path,
    /// an inspection, a function call, a runtime parameter or a constant (RefHB 2.3 2.6.1-3 and 2.15-41, Factor 2.13-26).
    /// </summary>
    public bool ExpressionsAsAttributeDefaults { get; }

    /// <summary>
    /// Whether a constraint may be named (<c>MANDATORY CONSTRAINT Name: …</c>, likewise for plausibility, existence,
    /// uniqueness and set constraints; RefHB 2.4 3.12-32 to 3.12-35 and 3.12-39). The RefHB 2.3 rules have no
    /// <c>[ Constraint-Name ':' ]</c> (RefHB 2.3 2.12-27 to 2.12-30 and 2.12-34).
    /// </summary>
    public bool ConstraintNames { get; }

    /// <summary>
    /// Whether a uniqueness or set constraint may be restricted to a basket: <c>UNIQUE (BASKET)</c> (RefHB 2.4 3.12-35,
    /// UniquenessConstraint) and <c>SET CONSTRAINT (BASKET)</c> (RefHB 2.4 3.12-39, SetConstraint). RefHB 2.3 knows no
    /// <c>(BASKET)</c> (RefHB 2.3 2.12-30 and 2.12-34).
    /// </summary>
    public bool BasketConstraints { get; }

    /// <summary>
    /// Whether <c>CONSTRAINTS OF</c> may name any viewable, including a view or a structure (RefHB 2.4 3.12-42,
    /// ConstraintsDef: <c>ViewableRef</c>, 3.15-37). RefHB 2.3 allows only a class or association:
    /// <c>ClassOrAssociationRef</c> (RefHB 2.3 2.12-37, 2.6.1-15; a structure is no <c>ClassRef</c>, 2.5.3-13/-14).
    /// Checked by the type checker, because the referenced name has to be resolved first.
    /// </summary>
    public bool ConstraintsOfViews { get; }

    /// <summary>
    /// Whether expressions have the arithmetic operators <c>+ - * /</c> and the implication <c>=&gt;</c>
    /// (RefHB 2.4 3.13-3 to 3.13-5, Term, Term0, Term1). RefHB 2.3 expressions only combine terms with <c>OR</c> and
    /// <c>AND</c> (RefHB 2.3 2.13-3 to 2.13-5).
    /// </summary>
    public bool ArithmeticAndImplicationOperators { get; }

    /// <summary>
    /// Whether a function may be defined (RefHB 2.4 3.14-10, FunctionDef) and called (RefHB 2.4 3.13-31, FunctionCall)
    /// with an empty argument list <c>()</c>. RefHB 2.3 requires at least one argument in the definition
    /// (RefHB 2.3 2.14-16) and in the call (RefHB 2.3 2.13-32).
    /// </summary>
    public bool FunctionsWithoutArguments { get; }

    /// <summary>
    /// Whether <c>SURFACE</c> and <c>AREA</c> may carry <c>LINE ATTRIBUTES Structure-Name</c> (RefHB 2.3 2.8.12.2-20,
    /// LineType, and 2.8.12.2-27, LineAttrDef). The only syntax that exists in 2.3 but not in 2.4: RefHB 2.4 removed
    /// line attributes (RefHB 2.4 1.2-23; LineType 3.8.12.2-28 has no LineAttrDef).
    /// </summary>
    public bool LineAttributes { get; }

    /// <summary>
    /// Whether a class may have reference attributes. RefHB 2.3 allows reference attributes only in structures, and a
    /// structure that directly or indirectly contains one must not be extended to a class (RefHB 2.3 2.6.3-1).
    /// RefHB 2.4 dropped both sentences (RefHB 2.4 3.6.3-1).
    /// </summary>
    public bool ReferenceAttributesInClasses { get; }

    /// <summary>
    /// Whether a model that uses contract-only constructs must be declared <c>CONTRACTED</c> (RefHB 2.3 2.5.1-11).
    /// In 2.3 these are <c>SYMBOLOGY</c> models (RefHB 2.3 2.5.1-4), further line forms (2.8.12.3-1), runtime
    /// parameters (2.11-4) and functions (2.14-1); <c>OID AS</c> and <c>BASKET OID AS</c> (2.5.2-14) are deliberately
    /// exempt: ili2c does not enforce that rule and most published 2.3 models would fail it. Since the declaration has a
    /// function in 2.3, a translation must repeat it exactly like its original, which it matches "strukturell exakt"
    /// (RefHB 2.3 2.5.1-10). In 2.4, <c>CONTRACTED</c> has no function anymore (RefHB 2.4 3.5.1-12).
    /// </summary>
    public bool ContractsRequired { get; }

    /// <summary>
    /// Whether the extension of a numeric range may change the precision (Stellenzahl). RefHB 2.3 only demands that
    /// the bounds be narrowed (2.8.5-5) and judges an extension with more digits by its bounds rounded to the inherited
    /// precision: <c>Genau EXTENDS Normal = 0.0000 .. 7.9949</c> over <c>Normal = 0.00 .. 7.99</c> is "richtig, da auch
    /// Normal darstellbar", <c>0.0000 .. 7.9999</c> "falsch, da gerundet ausserhalb Normal" (2.8.5-6). RefHB 2.4 forbids
    /// changing the precision at all ("Die Genauigkeit (Stellenzahl) darf nicht verändert werden", 3.8.5-4) and marks
    /// the same <c>Genau</c> as "falsch, da Stellenzahl grösser" (3.8.5-5).
    /// </summary>
    public bool PrecisionChangeInExtensions { get; }

    /// <summary>
    /// Whether the extension of a line type may lower the inherited <c>WITHOUT OVERLAPS</c> tolerance. RefHB 2.3 only
    /// demands that an extension restricts its base (2.8-5), so only a larger tolerance is wrong. RefHB 2.4 forbids
    /// any change ("Die Toleranzangabe (explizit oder implizit) kann nicht übersteuert werden", 3.8.12.2-23).
    /// </summary>
    public bool OverlapToleranceNarrowingInExtensions { get; }

    /// <summary>
    /// Whether a reference attribute or an association role may reference a class declared <c>NO OID</c>. RefHB 2.4
    /// forbids it: "NO OID bedeutet, dass die Objektidentifikation nicht stabil ist. Als Folge ist es weder möglich, …
    /// noch Referenzen (Beziehungen, Beziehungsattribute) auf diese Klasse zu definieren" (RefHB 2.4 3.5.3-2). RefHB 2.3
    /// 2.5.3-2 introduces <c>NO OID</c> without that consequence, and no other paragraph of RefHB 2.3 states it.
    /// </summary>
    public bool ReferencesToNoOidClasses { get; }

    /// <summary>
    /// Whether an association role may target a class defined directly in a model (outside every topic). RefHB 2.3
    /// forbids it: "Es ist auch nicht zulässig, Assoziationen zu solchen Klassen zu definieren" (RefHB 2.3 2.5.3-6);
    /// RefHB 2.4 3.5.3-6 dropped the sentence. The paragraph's preceding sentence, "Klassen, die ausserhalb von Themen
    /// (also direkt im Modell) definiert sind, dürfen keine Referenzattribute enthalten", needs no flag: for classes it
    /// is subsumed by <see cref="ReferenceAttributesInClasses"/> (RefHB 2.3 2.6.3-1), and it does not apply to
    /// structures, which may contain reference attributes wherever they are defined.
    /// </summary>
    public bool ModelLevelClassReferences { get; }

    /// <summary>
    /// The predefined <c>INTERLIS</c> model of this version (Anhang A of its manual); every environment of this version
    /// holds this instance.
    /// </summary>
    public ModelDef PredefinedModel { get; }

    /// <summary>
    /// The domain an unwritten <c>NO OID</c> stands for, <c>INTERLIS.NOOID</c>, so a <c>NO OID</c> has the same AST in
    /// both versions. Only RefHB 2.4 declares <c>NOOID</c> (Anhang A-7); in 2.3 the domain is not in the model's
    /// content, so a written <c>INTERLIS.NOOID</c> does not resolve.
    /// </summary>
    public DomainDef NoOidDomain { get; }

    /// <summary>
    /// Whether the predefined OID domains form the hierarchy <c>NOOID</c> ← <c>ANYOID</c> (abstract) ←
    /// <c>I32OID</c>, <c>STANDARDOID</c>, <c>UUIDOID</c> (RefHB 2.4 Anhang A-7/A-8). RefHB 2.3 Anhang A-7 has no
    /// <c>NOOID</c>, a concrete <c>ANYOID</c>, and the other three extend nothing.
    /// <para>
    /// In 2.4 the hierarchy is also the only way OID definitions may be refined: an OID domain extends only along
    /// <c>NOOID</c> → <c>ANYOID</c> → a concrete definition (RefHB 2.4 3.8.9-13), and a class replaces an inherited
    /// <c>NO OID</c> by <c>ANY</c> and an inherited <c>ANY</c> by a concrete definition (RefHB 2.4 3.5.3-2). RefHB 2.3
    /// has neither the domain rule nor the <c>NO OID</c> step: an OID domain extends like any other domain (2.8-5),
    /// and a class may only replace an inherited <c>ANY</c> by a concrete definition (RefHB 2.3 2.5.3-2), so an
    /// inherited <c>NO OID</c> stays.
    /// </para>
    /// </summary>
    public bool OidDomainHierarchy { get; }

    /// <summary>
    /// The lexer token types the lexer (which knows the reserved words of INTERLIS 2.4) tokenizes as keywords, but
    /// which this version does not reserve, so a model of this version may use them as names: in 2.3 the
    /// <see cref="KeywordsNewInInterlis24"/> (RefHB 2.3 2.2.7-3 lacks them), in 2.4 none.
    /// </summary>
    public IReadOnlySet<int> KeywordsUsableAsNames { get; }

    /// <summary>
    /// Whether <paramref name="name"/> is spelled like one of the <see cref="KeywordsUsableAsNames"/>: a keyword of
    /// INTERLIS 2.4 that this version does not reserve. A check that works on names rather than tokens, such as the
    /// reference resolver, uses it to tell a 2.4 construct written in a 2.3 file (<c>Geom: MULTISURFACE …</c>, where
    /// the reader turned the keyword into a name) from a plain unknown name.
    /// </summary>
    public bool IsKeywordUsableAsName(string name) => keywordNamesUsableAsNames.Contains(name);

    public override string ToString() => DisplayName;
}
