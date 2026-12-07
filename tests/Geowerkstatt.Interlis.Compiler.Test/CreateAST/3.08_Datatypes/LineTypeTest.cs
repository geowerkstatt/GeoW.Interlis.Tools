using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class LineTypeTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Abstract polyline without line form or vertex",
            "Attr : POLYLINE;",
            Description: "Abstract line range: line form and vertex range may be omitted (a bare POLYLINE).",
            RefHB: "3.8.12.2-1",
            RefHB23: "2.8.12.2-1",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 15),
                },
            }));

        yield return FullFile(new(
            "Line extension reduces curve form",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Base =
                        Geom : POLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: "Extensibility: the curve form may be reduced (ARCS dropped), not extended, in an attribute extension.",
            RefHB: "3.8.12.2-2",
            RefHB23: "2.8.12.2-3",
            AssertOutput: false));

        yield return FullFile(new(
            "Line extension restricts coordinate range",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordWide = COORD 0.000 .. 100.000, 0.000 .. 100.000;
                    CoordNarrow EXTENDS CoordWide = COORD 0.000 .. 50.000, 0.000 .. 50.000;
                TOPIC Topic =
                    CLASS Base =
                        Geom : POLYLINE WITH (STRAIGHTS) VERTEX CoordWide;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : POLYLINE WITH (STRAIGHTS) VERTEX CoordNarrow;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: "Extensibility: the coordinate range of an extended line must be a restriction of the base range.",
            RefHB: "3.8.12.2-3",
            RefHB23: "2.8.12.2-4",
            AssertOutput: false));

        yield return FullFile(new(
            "Line extension inheriting form and vertex is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                    Line (ABSTRACT) = POLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;
                    DirectedLine EXTENDS Line = DIRECTED POLYLINE;
            END Model.
            """,
            Description: """
                A line extension inherits the omitted line form and vertex declaration (RefHB 3.8-4), so a concrete
                extension adding only the direction is complete through its base and needs no ABSTRACT declaration. This
                is the CHBase Geometry_V2 pattern (Line/DirectedLine).
                """,
            RefHB: "3.8.12.2-23",
            RefHB23: "2.8.12.2-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Area extension inheriting form and vertex is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                    Surface (ABSTRACT) = SURFACE WITH (STRAIGHTS, ARCS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    Territory EXTENDS Surface = AREA;
            END Model.
            """,
            Description: """
                The same inheritance turning a SURFACE into an AREA, with the overlap tolerance declared on the base (it
                can not be overridden anyway, RefHB 3.8.12.2-23).
                """,
            RefHB: "3.8.13.4-3",
            RefHB23: "2.8.13.4-3",
            AssertOutput: false));

        yield return FullFile(new(
            "Extension with a larger overlap tolerance is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
              DOMAIN
                CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                Wider EXTENDS Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 5;
                Line = POLYLINE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
              TOPIC Topic =
                CLASS Base =
                  Geom : Line;
                END Base;
                CLASS Sub EXTENDS Base =
                  Geom (EXTENDED) : POLYLINE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.05;
                END Sub;
              END Topic;
            END Model.
            """,
            Description: """
                An extension may only restrict its base (RefHB 2.3 2.8-5), so it can not raise the inherited WITHOUT
                OVERLAPS tolerance; shown for a domain extension and for an attribute extension. Several public
                INTERLIS 2.3 models extend CHBase surfaces this way.
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.Wider' at 6:4-6:88: the WITHOUT OVERLAPS tolerance 5 must not be larger than the inherited tolerance 0.001.",
                "Type check error in 'Model.Topic.Sub -> Geom' at 13:6-13:88: the WITHOUT OVERLAPS tolerance 0.05 must not be larger than the inherited tolerance 0.001.",
            ],
            RefHB23: "2.8-5",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Extension with a smaller overlap tolerance is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
              DOMAIN
                CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.010;
                Narrower EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                Same EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.01;
            END Model.
            """,
            Description: """
                A smaller tolerance restricts the base (RefHB 2.3 2.8-5), and the same tolerance in another notation is no
                change.
                """,
            RefHB23: "2.8-5",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Extension with a smaller overlap tolerance is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
              DOMAIN
                CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.010;
                Narrower EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                Same EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.01;
            END Model.
            """,
            Description: """
                The tolerance can not be overridden (RefHB 3.8.12.2-23), so even a smaller one is rejected; the same
                tolerance in another notation is no change. A larger one is rejected with the same message.
                """,
            ExpectedErrors: ["Type check error in 'Model.Narrower' at 6:4-6:92: the WITHOUT OVERLAPS tolerance 0.005 must match the inherited tolerance 0.01."],
            RefHB: "3.8.12.2-23",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: """
                ili2c only rejects a larger tolerance in an extension, as RefHB 2.3 2.8-5 does; RefHB 3.8.12.2-23 does not
                let an extension change the tolerance at all, so we reject the smaller one too.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Explicit overlap tolerance over an implicit one is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
              DOMAIN
                CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                Surface (ABSTRACT) = SURFACE;
                Concrete EXTENDS Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
            END Model.
            """,
            Description: """
                Only an explicit inherited tolerance is protected: the implicit tolerance of a base without WITHOUT
                OVERLAPS depends on the vertex domain, which an abstract base may still leave open.
                """,
            RefHB: "3.8.12.2-23",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return Rule(new(
            "Polyline without overlaps with explicit tolerance",
            "Attr : POLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;",
            Description: "Explicit overlap tolerance on a single polyline: a decimal > 0 follows WITHOUT OVERLAPS >.",
            RefHB: "3.8.12.2-16",
            RefHB23: "2.8.12.2-13",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.005 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 77),
                },
            }));

        yield return Rule(new(
            "Polyline without overlaps",
            "Attr : POLYLINE VERTEX CoordD WITHOUT OVERLAPS;",
            Description: "Single polyline overlap-freedom: WITHOUT OVERLAPS may be requested on a POLYLINE.",
            RefHB: "3.8.12.2-19",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Implicit(),
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 46),
                },
            }));

        yield return Rule(new(
            "Surface without explicit overlaps clause",
            "Attr : SURFACE WITH (STRAIGHTS) VERTEX CoordD;",
            Description: "Overlap-freedom is mandatory for SURFACE, so WITHOUT OVERLAPS may be omitted.",
            RefHB: "3.8.12.2-22",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 45),
                },
            }));

        yield return FullFile(new(
            "Undirected polyline extended to directed",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Base =
                        Geom : POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : DIRECTED POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: "3.8.12.2-24 Extensibility: an undirected polyline may be extended to a directed polyline.",
            RefHB: "3.8.12.2-23",
            RefHB23: "2.8.12.2-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Extended attribute completes an inherited line type",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Base (ABSTRACT) =
                        Geom : POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : DIRECTED POLYLINE;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: """
                Like a domain extension (DirectedLine EXTENDS Line = DIRECTED POLYLINE, RefHB 3.8.12.2-23), the
                extended attribute's line type adds only the direction and inherits the line form and vertex
                declaration from the inherited attribute — it is complete through its base, so neither the
                attribute nor its class needs an ABSTRACT declaration.
                """,
            RefHB: "3.8.12.2-23",
            RefHB23: "2.8.12.2-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Line on abstract coordinate in abstract structure",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    AbstractCoord (ABSTRACT) = COORD NUMERIC, NUMERIC;
                TOPIC Topic =
                    STRUCTURE LineStruct (ABSTRACT) =
                        Geom : POLYLINE WITH (STRAIGHTS) VERTEX AbstractCoord;
                    END LineStruct;
                END Topic;
            END Model.
            """,
            Description: """
                If the vertex coordinate type is abstract, the line must itself be declared abstract — the abstract
                structure alone is not enough, the attribute carrying the line type must be ABSTRACT too.
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.LineStruct -> Geom' at 7:12-7:66: must be declared ABSTRACT because its type is not fully defined."],
            RefHB: "3.8.12.2-26",
            RefHB23: "2.8.12.2-18",
            AssertOutput: false));

        yield return Rule(new(
            "Directed polyline",
            "Attr : DIRECTED POLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: [DIRECTED] POLYLINE.",
            RefHB: "3.8.12.2-28",
            RefHB23: "2.8.12.2-20",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    IsDirected = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 61),
                },
            }));

        yield return Rule(new(
            "Multipolyline",
            "Attr : MULTIPOLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: MULTIPOLYLINE.",
            RefHB: "3.8.12.2-28",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    IsMultiGeometry = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 57),
                },
            }));

        yield return Rule(new(
            "Directed multipolyline",
            "Attr : DIRECTED MULTIPOLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: DIRECTED MULTIPOLYLINE.",
            RefHB: "3.8.12.2-28",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    IsMultiGeometry = true,
                    IsDirected = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 66),
                },
            }));

        yield return Rule(new(
            "Surface with overlap tolerance",
            "Attr : SURFACE WITH (STRAIGHTS, ARCS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;",
            Description: "LineType alternatives: SURFACE (single surface) with explicit overlap tolerance.",
            RefHB: "3.8.12.2-28",
            RefHB23: "2.8.12.2-20",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.005 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 76),
                },
            }));

        yield return Rule(new(
            "Area",
            "Attr : AREA WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: AREA (area partition).",
            RefHB: "3.8.12.2-28",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    IsCoverage = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 48),
                },
            }));

        yield return Rule(new(
            "Multisurface",
            "Attr : MULTISURFACE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: MULTISURFACE.",
            RefHB: "3.8.12.2-28",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    IsMultiGeometry = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 56),
                },
            }));

        yield return Rule(new(
            "Multiarea",
            "Attr : MULTIAREA WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: "LineType alternatives: MULTIAREA.",
            RefHB: "3.8.12.2-28",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    IsMultiGeometry = true,
                    IsCoverage = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 53),
                },
            }));

        yield return Rule(new(
            "Polyline with line forms and vertex",
            "Attr : POLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            RefHB: "3.8.12.2-29",
            RefHB23: "2.8.12.2-21",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } } },
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 52),
                },
            }));

        yield return Rule(new(
            "Polyline with straights only",
            "Attr : POLYLINE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.010;",
            Description: "3.8.12.2-30 LineForm with a single LineFormType (STRAIGHTS only).",
            RefHB: "3.8.12.2-29",
            RefHB23: "2.8.12.2-21",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.01 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 71),
                },
            }));

        yield return Rule(new(
            "Polyline with model-qualified line form",
            "Attr : POLYLINE WITH (STRAIGHTS, ARCS, OtherModel.Klothoide) VERTEX CoordD;",
            Description: """
                3.8.12.2-31 LineFormType qualified with a model name (Model-Name '.' LineFormType-Name): the custom
                form is a Reference<LineFormTypeDef> preserving the qualification. The comparison agrees on rejection
                for different reasons — ili2c fails to parse the qualified name (RefHB 3.8.12.2-30 allows it), while
                this compiler parses it and then reports the reference unresolvable (OtherModel is not imported).
                """,
            RefHB: "3.8.12.2-30",
            RefHB23: "2.8.12.2-22",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } }, new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("ARCS") } }, new Reference<LineFormTypeDef> { Path = { new("OtherModel"), new("Klothoide") } } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 74),
                },
            }));

        yield return FullFile(new(
            "Custom line form in a WITH list resolves",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE BezierSegment EXTENDS INTERLIS.LineSegment =
                    ControlX: 0.000 .. 100.000;
                END BezierSegment;
                LINE FORM Bezier : BezierSegment;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : POLYLINE WITH (STRAIGHTS, Bezier) VERTEX CoordD;
                    END ClassA;
                END Topic;
            END Model.
            """,
            Description: """
                A custom line form used in a WITH (...) list is a registered reference resolving to the model's
                LINE FORM definition, so the model compiles clean. The line structure extends INTERLIS.LineSegment
                as every line structure must (RefHB 3.8.12.3-4).
                """,
            RefHB: "3.8.12.2-30",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires the model to be CONTRACTED to define line forms — a leftover INTERLIS 2.3 contract rule; RefHB 3.5.1-12 states CONTRACTED has no function anymore and is kept only for compatibility, so we accept line form definitions in any model.",
            AssertOutput: false));

        yield return FullFile(new(
            "Unknown custom line form is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : POLYLINE WITH (STRAIGHTS, Klothoide) VERTEX CoordD;
                    END ClassA;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Could not resolve 'reference 'Klothoide' from Model.Topic.ClassA' at 7:45-7:54"],
            RefHB: "3.8.12.2-30",
            RefHB23: "2.8.12.2-22",
            AssertOutput: false));

        yield return Rule(new(
            "Polyline without line form",
            "Attr : POLYLINE VERTEX CoordD;",
            Description: "3.8.12.2-32 ControlPoints: VERTEX only, no LineForm (line form may be omitted).",
            RefHB: "3.8.12.2-31",
            RefHB23: "2.8.12.2-23",
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new PolyLineType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 29),
                },
            }));

        yield return Rule(new(
            "Surface without overlaps without explicit tolerance",
            "Attr : SURFACE VERTEX CoordD WITHOUT OVERLAPS;",
            Description: "3.8.12.2-33 IntersectionDef: WITHOUT OVERLAPS without an explicit decimal tolerance.",
            RefHB: "3.8.12.2-32",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Implicit(),
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 45),
                },
            }));

        yield return Rule(new(
            "Surface without overlaps without explicit tolerance is rejected",
            "Attr : SURFACE VERTEX CoordD WITHOUT OVERLAPS;",
            Description: """
                The IntersectionDef of RefHB 2.3 requires the tolerance: 'WITHOUT' 'OVERLAPS' '>' Dec (2.8.12.2-24); RefHB 2.4
                made it optional (3.8.12.2-32). The AST is still built as in INTERLIS 2.4.
                """,
            ExpectedErrors: ["WITHOUT OVERLAPS without a tolerance is not available in INTERLIS 2.3 at 1:29-1:45."],
            RefHB: "3.8.12.2-32",
            RefHB23: "2.8.12.2-24",
            Versions: [InterlisLanguage.Interlis23],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Implicit(),
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 45),
                },
            }));

        yield return Rule(new(
            "Surface with line attributes",
            "Attr : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;",
            Description: """
                LineAttrDef: in INTERLIS 2.3 a SURFACE may name the structure of the attributes its boundary lines carry
                (RefHB 2.3 2.8.12.2-25, 2.8.13.2-2); the clause follows the IntersectionDef and becomes
                SurfaceType.LineAttributes, a reference to the structure.
                """,
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis23],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.001 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } } },
                    LineAttributes = new Reference<ClassDef> { Path = { new("LAttrs") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 93),
                },
            }));

        yield return Rule(new(
            "Surface with line attributes is rejected",
            "Attr : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;",
            Description: """
                RefHB 2.4 removed line attributes (1.2-23): its LineType ends with the IntersectionDef (3.8.12.2-28).
                The syntax version check rejects the clause, and the AST is still built completely, so the name can
                still be navigated.
                """,
            ExpectedErrors: ["LINE ATTRIBUTES is not available in INTERLIS 2.4 at 1:71-1:93."],
            RefHB: "1.2-23",
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.001 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } } },
                    LineAttributes = new Reference<ClassDef> { Path = { new("LAttrs") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 93),
                },
            }));

        yield return Rule(new(
            "Area with line attributes",
            "Attr : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;",
            Description: "LineAttrDef on an area partition: allowed on SURFACE and AREA (RefHB 2.3 2.8.12.2-25).",
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis23],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new SurfaceType
                {
                    IsCoverage = true,
                    VertexType = new Reference<DomainDef> { Path = { new("CoordD") } },
                    WithoutOverlaps = new WithoutOverlapsDef.Explicit { Tolerance = 0.001 },
                    LineForms = { new Reference<LineFormTypeDef> { Path = { new("INTERLIS"), new("STRAIGHTS") } } },
                    LineAttributes = new Reference<ClassDef> { Path = { new("LAttrs") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 7, 0, 90),
                },
            }));

        yield return FullFile(new(
            "Line attributes naming an unknown structure are reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES Missing;
                    END ClassA;
                END Topic;
            END Model.
            """,
            Description: "The Structure-Name of a LineAttrDef is resolved like any other name; an unknown one is reported.",
            ExpectedErrors: ["Could not resolve 'reference 'Missing' from Model.Topic.ClassA' at 7:99-7:106"],
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Line attributes naming a class are rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    END ClassA;
                    DOMAIN
                        Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                END Topic;
            END Model.
            """,
            Description: """
                The line attributes are defined by a structure (RefHB 2.3 2.8.12.2-25), so a class is rejected, in an
                attribute and in a domain.
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.Topic.ClassA -> Geom' at 10:99-10:105: the line attributes 'LAttrs' must be a structure, not a class.",
                "Type check error in 'Model.Topic.Surface' at 13:102-13:108: the line attributes 'LAttrs' must be a structure, not a class.",
            ],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Line attributes with non-local attributes are rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Target =
                    END Target;
                    STRUCTURE Part =
                        Name : TEXT*10;
                    END Part;
                    STRUCTURE BaseLAttrs =
                        Axis : POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END BaseLAttrs;
                    STRUCTURE LAttrs EXTENDS BaseLAttrs =
                        LArt : (welldefined, fuzzy);
                        Parts : BAG OF Part;
                        Owner : REFERENCE TO Target;
                    END LAttrs;
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    END ClassA;
                END Topic;
            END Model.
            """,
            Description: """
                The structure of line attributes "darf nur lokale Attribute und Funktionsaufrufe aufweisen" (RefHB 2.3
                2.8.12.2-25). The manual does not define local attributes; read like the ili2c message catalogue, an
                attribute held by the boundary line itself: neither a line geometry of its own nor a substructure nor a
                reference to another object (RefHB 2.3 2.6.3-1). Inherited attributes of the structure count too.
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.Topic.ClassA -> Geom' at 20:99-20:105: the line attributes 'LAttrs' may have only local attributes and function calls, but 'Parts' is a structure attribute.",
                "Type check error in 'Model.Topic.ClassA -> Geom' at 20:99-20:105: the line attributes 'LAttrs' may have only local attributes and function calls, but 'Owner' is a reference attribute.",
                "Type check error in 'Model.Topic.ClassA -> Geom' at 20:99-20:105: the line attributes 'LAttrs' may have only local attributes and function calls, but 'Axis' is a POLYLINE, SURFACE or AREA attribute.",
            ],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: "ili2c 5.6.8 accepts line attributes with line geometries, substructures and references (its messages err_lineType_inLineTable, err_lineType_compositionLineAttr and err_lineType_aggregateLineAttr exist but are never raised); RefHB 2.3 2.8.12.2-25 allows only local attributes and function calls, so we reject.",
            AssertOutput: false));

        yield return Rule(new(
            "Polyline with line attributes is rejected",
            "Attr : POLYLINE WITH (STRAIGHTS) VERTEX CoordD LINE ATTRIBUTES LAttrs;",
            Description: "The rule LineAttrDef is allowed only on SURFACE and AREA (RefHB 2.3 2.8.12.2-25), not on a POLYLINE.",
            ExpectedErrors: ["Compile error at 1:47-1:51 LINE ATTRIBUTES are only allowed on SURFACE and AREA, not on POLYLINE."],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Polyline domain on generic coordinate",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Coord2 (GENERIC) = COORD NUMERIC, NUMERIC;
                    Line = POLYLINE WITH (STRAIGHTS, ARCS) VERTEX Coord2;
            END Model.
            """,
            Description: "3.8.12.2-36 Worked example: line type built on a generic coordinate domain.",
            RefHB: "3.8.12.2-34",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Surface extended to area",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Base =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: "Extensibility: SURFACE may be redefined as AREA in an extension.",
            RefHB: "3.8.13.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            AssertOutput: false));

        yield return FullFile(new(
            "Surface domain without WITHOUT OVERLAPS uses the implicit tolerance",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                    Flaeche = SURFACE WITH (STRAIGHTS) VERTEX CoordD;
            END Model.
            """,
            RefHB: "3.8.13.1-13",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c requires an explicit WITHOUT OVERLAPS on surface and area types and rejects the omission as incomplete; RefHB 3.8.12.2-22 explicitly permits omitting it (overlap-freedom is mandatory for surfaces and area partitions anyway, and the tolerance is implicit or inherited per 3.8.13.1-13), so we accept.",
            AssertOutput: false));

        yield return FullFile(new(
            "Concrete surface without WITHOUT OVERLAPS must be abstract",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                    Basis (ABSTRACT) = SURFACE WITH (STRAIGHTS) VERTEX CoordD;
                    Flaeche = SURFACE WITH (STRAIGHTS) VERTEX CoordD;
                    Mit = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                    Erbt EXTENDS Mit = SURFACE WITH (STRAIGHTS) VERTEX CoordD;
                TOPIC Topic =
                    CLASS ClassName =
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD;
                    END ClassName;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 2.3 requires WITHOUT OVERLAPS for a concrete SURFACE or AREA, given or inherited (2.8.13.1-13), so
                'Flaeche' and 'Geom' are incomplete; 'Basis' is ABSTRACT and 'Erbt' inherits the tolerance of 'Mit'.
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.Flaeche' at 6:8-6:57: must be declared ABSTRACT because its type is not fully defined; a concrete SURFACE or AREA needs WITHOUT OVERLAPS in INTERLIS 2.3.",
                "Type check error in 'Model.Topic.ClassName' at 10:8-12:22: is not ABSTRACT and therefore can not have abstract attributes.",
                "Type check error in 'Model.Topic.ClassName -> Geom' at 11:12-11:55: must be declared ABSTRACT because its type is not fully defined; a concrete SURFACE or AREA needs WITHOUT OVERLAPS in INTERLIS 2.3.",
            ],
            RefHB23: "2.8.13.1-13",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Extension adds line attributes",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    STRUCTURE LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS Base =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: "An extended surface or area may add line attributes the base did not have (RefHB 2.3 2.8.13.4-5).",
            RefHB23: "2.8.13.4-5",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Extension extends the inherited line attributes",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                STRUCTURE MoreLAttrs EXTENDS LAttrs =
                    Precision : (precise, unprecise);
                END MoreLAttrs;
                DOMAIN
                    Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    Territory EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                TOPIC Topic =
                    CLASS Base =
                        Geom : Surface;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES MoreLAttrs;
                    END Sub;
                    CLASS Inheriting EXTENDS Base =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                    END Inheriting;
                END Topic;
            END Model.
            """,
            Description: """
                An extended surface or area either declares no line attributes, and keeps the inherited ones, or declares
                a structure that extends (or repeats) the inherited structure (RefHB 2.3 2.8.12.2-25); this adds further
                line attributes (RefHB 2.3 2.8.13.4-5). Shown for a domain extension and for attribute extensions.
                """,
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Extension with unrelated line attributes is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                STRUCTURE OtherLAttrs =
                    Precision : (precise, unprecise);
                END OtherLAttrs;
                DOMAIN
                    Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    Territory EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                    Other = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                TOPIC Topic =
                    CLASS Base =
                        Geom : Surface;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                    END Sub;
                    CLASS ByDomain EXTENDS Base =
                        Geom (EXTENDED) : Other;
                    END ByDomain;
                END Topic;
            END Model.
            """,
            Description: """
                The line attributes of an extended surface or area must extend the inherited structure
                (RefHB 2.3 2.8.12.2-25); an unrelated structure is rejected in a domain extension and in an attribute
                extension, inline or through a domain (then reported at the attribute, since the clause is written in
                the domain).
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.Territory' at 13:113-13:124: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'.",
                "Type check error in 'Model.Topic.Sub -> Geom' at 20:110-20:121: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'.",
                "Type check error in 'Model.Topic.ByDomain -> Geom' at 23:12-23:36: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'.",
            ],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Line attributes are inherited across an extension that omits them",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                STRUCTURE OtherLAttrs =
                    Precision : (precise, unprecise);
                END OtherLAttrs;
                DOMAIN
                    S1 = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    S2 EXTENDS S1 = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                    S3 EXTENDS S2 = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                TOPIC Topic =
                    CLASS Base =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    END Base;
                    CLASS Mid EXTENDS Base =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                    END Mid;
                    CLASS Sub EXTENDS Mid =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: """
                An extension that declares no line attributes keeps the inherited ones (RefHB 2.3 2.8.12.2-25, read with
                2.8-5: omitted definition parts are inherited, and 2.8.13.4-5 only lets an extension add line
                attributes), in a domain extension (S2) as in an attribute extension (Mid). A later extension must
                therefore still extend the line attributes of the first level.
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.S3' at 14:101-14:112: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'.",
                "Type check error in 'Model.Topic.Sub -> Geom' at 23:107-23:118: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'.",
            ],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: "ili2c 5.6.8 accepts: an extension without LINE ATTRIBUTES drops the inherited line attributes there, so the next level may name any structure; we keep them per RefHB 2.3 2.8.12.2-25 (an extension either declares none or extends the base structure) and 2.8.13.4-5 (line attributes can only be added), so the unrelated structure is rejected.",
            AssertOutput: false));

        yield return FullFile(new(
            "Line attributes are inherited across an extension typed by a domain without them",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                STRUCTURE OtherLAttrs =
                    Precision : (precise, unprecise);
                END OtherLAttrs;
                DOMAIN
                    Plain = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001;
                TOPIC Topic =
                    CLASS Base =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                    END Base;
                    CLASS Mid EXTENDS Base =
                        Geom (EXTENDED) : Plain;
                    END Mid;
                    CLASS Sub EXTENDS Mid =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES OtherLAttrs;
                    END Sub;
                END Topic;
            END Model.
            """,
            Description: """
                An attribute extension typed by a domain without line attributes declares none either, so it keeps the
                inherited ones (RefHB 2.3 2.8.12.2-25) although the domain otherwise replaces the inherited type; a later
                extension must still extend them. Inspections see the same line attributes on Mid. ili2c rejects the
                file too, for another reason: it does not accept a domain as the type of an extended attribute whose
                base type is written inline ("has a type, that is not extending the type of").
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.Sub -> Geom' at 21:107-21:118: the line attributes 'OtherLAttrs' must be an extension of the inherited line attributes 'LAttrs'."],
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Multipolyline attribute in an INTERLIS 2.3 model",
            "Attr : MULTIPOLYLINE WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: """
                The LineType of RefHB 2.3 has no MULTIPOLYLINE (2.8.12.2-20), and the word is a name in INTERLIS 2.3
                (Tabelle 1, 2.2.7-3, lacks it): the INTERLIS 2.4 type is a syntax error plus the keyword message. The
                IdentifierTest shows the same for MULTISURFACE in a whole file, with the hint on the unresolved name.
                """,
            ExpectedErrors: ["Compile error at 1:21-1:25 mismatched input 'WITH' expecting {';', ':='}."],
            ExpectedInfo: ["'MULTIPOLYLINE' at 1:7-1:20 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4."],
            RefHB: "3.8.12.2-28",
            RefHB23: "2.8.12.2-20",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Multiarea attribute in an INTERLIS 2.3 model",
            "Attr : MULTIAREA WITH (STRAIGHTS, ARCS) VERTEX CoordD;",
            Description: """
                The LineType of RefHB 2.3 has no MULTIAREA (2.8.12.2-20), and the word is a name in INTERLIS 2.3
                (Tabelle 1, 2.2.7-3, lacks it): the INTERLIS 2.4 type is a syntax error plus the keyword message.
                """,
            ExpectedErrors: ["Compile error at 1:17-1:21 mismatched input 'WITH' expecting {';', ':='}."],
            ExpectedInfo: ["'MULTIAREA' at 1:7-1:16 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4."],
            RefHB: "3.8.12.2-28",
            RefHB23: "2.8.12.2-20",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));
    }

    // Define the vertex coordinate domain so both compilers resolve it (ili2c requires VERTEX), and a structure for
    // the INTERLIS 2.3 line attribute cases.
    private static string Wrap(string fragment) => $"""
        MODEL Model AT "http://example.com" VERSION "1.0.0" =
            DOMAIN
                CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
            TOPIC Topic =
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                CLASS ClassName =
                    {fragment}
                END ClassName;
            END Topic;
        END Model.
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(LineTypeTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadAttributeDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitAttributeDef(p.attributeDef()));
    }
}
