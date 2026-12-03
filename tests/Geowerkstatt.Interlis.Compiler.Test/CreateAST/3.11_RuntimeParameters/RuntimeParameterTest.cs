using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class RuntimeParameterTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Runtime parameters",
            "PARAMETER Scale : 0 .. 1000; Detail : 0 .. 9;",
            RefHB: "3.11-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Scale",
                    NameLocations = { new RangePosition(0, 10, 0, 15) },
                    TypeDef = new DecimalType { Min = 0, Max = 1000, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 18, 0, 27) },
                },
                new ParameterDef
                {
                    Name = "Detail",
                    NameLocations = { new RangePosition(0, 29, 0, 35) },
                    TypeDef = new DecimalType { Min = 0, Max = 9, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 38, 0, 44) },
                },
            }));

        yield return Rule(new(
            "Single runtime parameter with numeric range",
            "PARAMETER Scale : 1 .. 1000000;",
            RefHB: "3.11-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Scale",
                    NameLocations = { new RangePosition(0, 10, 0, 15) },
                    TypeDef = new DecimalType { Min = 1, Max = 1000000, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 18, 0, 30) },
                },
            }));

        yield return Rule(new(
            "Runtime parameter with text type",
            "PARAMETER Symbology : TEXT*30;",
            RefHB: "3.11-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Symbology",
                    NameLocations = { new RangePosition(0, 10, 0, 19) },
                    TypeDef = new TextType { Length = 30, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 22, 0, 29) },
                },
            }));

        yield return Rule(new(
            "Runtime parameter with boolean type",
            "PARAMETER Active : BOOLEAN;",
            RefHB: "3.11-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Active",
                    NameLocations = { new RangePosition(0, 10, 0, 16) },
                    TypeDef = new BooleanType { Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 19, 0, 26) },
                },
            }));

        yield return Rule(new(
            "Runtime parameter with enumeration type",
            "PARAMETER Mode : (draft, final);",
            RefHB: "3.11-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Mode",
                    NameLocations = { new RangePosition(0, 10, 0, 14) },
                    TypeDef = new EnumerationType
                    {
                        Values =
                        {
                            new EnumerationTreeNode { Name = "draft" },
                            new EnumerationTreeNode { Name = "final" },
                        },
                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                        SourceRange = new RangePosition(0, 17, 0, 31),
                    },
                },
            }));

        yield return Rule(new(
            "Runtime parameter with AREA type (currently accepted)",
            "PARAMETER Region : AREA;",
            Description: """
                AREA is not permitted for runtime parameters. The compiler does not yet reject it (parses to a
                SurfaceType), so this documents the current behaviour.
                """,
            RefHB: "3.11-4",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "Region",
                    NameLocations = { new RangePosition(0, 10, 0, 16) },
                    TypeDef = new SurfaceType { IsCoverage = true, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(0, 19, 0, 23) },
                },
            }));

        yield return Rule(new(
            "Runtime parameter for current date",
            "PARAMETER CurrentDate : FORMAT INTERLIS.XMLDate \"2000-01-01\" .. \"2099-12-31\";",
            Description: "Typical runtime parameter is the current date.",
            RefHB: "3.11-5",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new List<ParameterDef>
            {
                new ParameterDef
                {
                    Name = "CurrentDate",
                    NameLocations = { new RangePosition(0, 10, 0, 21) },
                    TypeDef = new FormattedType
                    {
                        FormatBaseType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLDate") } },
                        Min = "2000-01-01",
                        Max = "2099-12-31",
                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                        SourceRange = new RangePosition(0, 24, 0, 76),
                    },
                },
            }));

        const string runtimeParameters = """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                PARAMETER
                    Scale : 1 .. 1000000;
            END Model.
            """;

        yield return FullFile(new(
            "Runtime parameter in a model that is not CONTRACTED",
            runtimeParameters,
            Description: "In RefHB 2.4 CONTRACTED has no function anymore (3.5.1-12), so any model may define runtime parameters.",
            RefHB: "3.5.1-12",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Runtime parameter in a model that is not CONTRACTED is rejected",
            runtimeParameters,
            Description: """
                Runtime parameters "dürfen nur innerhalb von Modellen definiert werden, für die Kontrakte abgeschlossen
                sind" (RefHB 2.3 2.11-4), and such a model must be declared CONTRACTED (2.5.1-11).
                """,
            ExpectedErrors: ["Type check error in 'Model.Scale' at 4:8-4:28: a runtime parameter requires the model 'Model' to be declared CONTRACTED in INTERLIS 2.3."],
            RefHB23: "2.11-4",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c 2.3 accepts runtime parameters in a model that is not CONTRACTED (it demands CONTRACTED for
                functions, line forms and symbology models only); RefHB 2.3 2.11-4 allows them only in models with a
                contract, so we reject.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Runtime parameter in a CONTRACTED model",
            """
            CONTRACTED MODEL Model AT "http://example.com" VERSION "1.0.0" =
                PARAMETER
                    Scale : 1 .. 1000000;
            END Model.
            """,
            RefHB: "3.11-3",
            RefHB23: "2.11-4",
            AssertOutput: false));

        const string collectionOfDomainParameter = """
            CONTRACTED MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Code = TEXT*10;
                PARAMETER
                    Codes : BAG OF Code;
            END Model.
            """;

        yield return FullFile(new(
            "Runtime parameter with a bag of a domain",
            collectionOfDomainParameter,
            Description: "A runtime parameter takes an attribute type (3.11-3), and RefHB 2.4 allows any attribute type after BAG OF (3.6.1-11).",
            RefHB: "3.6.1-11",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Runtime parameter with a bag of a domain is rejected",
            collectionOfDomainParameter,
            Description: """
                A runtime parameter takes an AttrTypeDef (RefHB 2.3 2.11-3), where BAG OF takes only a structure:
                'OF' RestrictedStructureRef (2.6.1-11). The model is CONTRACTED, so only the BAG OF error remains.
                """,
            ExpectedErrors: ["Type check error in 'Model.Codes' at 6:23-6:27: BAG OF a type other than a structure is not available in INTERLIS 2.3."],
            RefHB23: "2.6.1-11",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));
    }

    private static string Wrap(string fragment) => $"""
        MODEL Model AT "http://example.com" VERSION "1.0.0" =
            {fragment}
        END Model.
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(RuntimeParameterTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadRunTimeParameterDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitRunTimeParameterDef(p.runTimeParameterDef()));
    }
}
