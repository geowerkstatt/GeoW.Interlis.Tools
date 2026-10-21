using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class DateTimeTypeTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Date attribute",
            "Attr : DATE;",
            RefHB: "3.8.7-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new TypeRef
                {
                    Extends = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLDate") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                },
            }));

        yield return Rule(new(
            "Date attribute is rejected",
            "Attr : DATE;",
            Description: """
                RefHB 2.3 has no date types: its BaseType lacks DateTimeType (2.8-13), a date is the formatted domain
                INTERLIS.XMLDate (2.8.7-10), and DATE is only a reserved word kept from INTERLIS 1 (2.2.7-2). The syntax
                version check rejects the type, and the AST is still built as in INTERLIS 2.4.
                """,
            ExpectedErrors: ["DATE is not available in INTERLIS 2.3 at 1:7-1:11."],
            RefHB: "3.8.7-3",
            RefHB23: "2.8-13",
            Versions: [InterlisLanguage.Interlis23],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new TypeRef
                {
                    Extends = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLDate") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                },
            }));

        yield return Rule(new(
            "Time attribute",
            "Attr : TIMEOFDAY;",
            RefHB: "3.8.7-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new TypeRef
                {
                    Extends = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLTime") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                },
            }));

        yield return Rule(new(
            "Date time attribute",
            "Attr : DATETIME;",
            RefHB: "3.8.7-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new AttributeDef
            {
                Name = "Attr",
                NameLocations = { new RangePosition(0, 0, 0, 4) },
                TypeDef = new TypeRef
                {
                    Extends = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLDateTime") } },
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                },
            }));

        yield return FullFile(new(
            "Time and date time types in an INTERLIS 2.3 model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Struct =
                    Time : TIMEOFDAY;
                    DateTime : DATETIME;
                END Struct;
            END Model.
            """,
            Description: """
                TIMEOFDAY and DATETIME are names in INTERLIS 2.3 (RefHB 2.3 Tabelle 1, 2.2.7-3, lacks them; BaseType 2.8-13
                has no date types), so the INTERLIS 2.4 types read as references to unknown domains, and the unresolved
                references say that the words are INTERLIS 2.4 keywords.
                """,
            ExpectedErrors:
            [
                "Could not resolve 'reference 'TIMEOFDAY' from Model.Struct' at 4:15-4:24; 'TIMEOFDAY' is a keyword in INTERLIS 2.4, which INTERLIS 2.3 does not have",
                "Could not resolve 'reference 'DATETIME' from Model.Struct' at 5:19-5:27; 'DATETIME' is a keyword in INTERLIS 2.4, which INTERLIS 2.3 does not have",
            ],
            ExpectedInfo:
            [
                "'TIMEOFDAY' at 4:15-4:24 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'DATETIME' at 5:19-5:27 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
            ],
            RefHB23: "2.8-13",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Datetime format range attribute",
            "Start : FORMAT INTERLIS.XMLDateTime \"2000-01-01T00:00:00.000\" .. \"2005-12-31T23:59:59.999\";",
            RefHB: "3.8.7-20",
            RefHB23: "2.8.7-12",
            Expected: new AttributeDef
            {
                Name = "Start",
                NameLocations = { new RangePosition(0, 0, 0, 5) },
                TypeDef = new FormattedType
                {
                    FormatBaseType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("XMLDateTime") } },
                    Min = "2000-01-01T00:00:00.000",
                    Max = "2005-12-31T23:59:59.999",
                    Cardinality = new Cardinality { Min = 0, Max = 1 },
                    SourceRange = new RangePosition(0, 8, 0, 90),
                },
            }));

        yield return FullFile(new(
            "Datetime format range worked example (Projekt)",
            """
            MODEL ModelName AT "foo:test" VERSION "123" =
                TOPIC Topic =
                    CLASS Projekt =
                        Start: FORMAT INTERLIS.XMLDateTime "2000-01-01T00:00:00.000" .. "2005-12-31T23:59:59.999";
                        Ende: FORMAT INTERLIS.XMLDateTime "2002-01-01T00:00:00.000" .. "2007-12-31T23:59:59.999";
                    END Projekt;
                END Topic;
            END ModelName.
            """,
            RefHB: "3.8.7-20",
            RefHB23: "2.8.7-12",
            AssertOutput: false));

        yield return FullFile(new(
            "Read file with Datetime",
            """
            MODEL ModelName AT "foo:test" VERSION "123" =
                STRUCTURE Struct =
                    Date : DATE;
                    Time : TIMEOFDAY;
                    DateTime : DATETIME;
                END Struct;
            END ModelName.
            """,
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content =
                {
                    { InternalModel.Interlis.Name, InternalModel.Interlis },
                    {
                        "ModelName",
                        new ModelDef
                        {
                            Name = "ModelName",
                            URI = "foo:test",
                            Version = "123",
                            Content =
                            {
                                {
                                    "Struct",
                                    new ClassDef
                                    {
                                        Name = "Struct",
                                        IsStructure = true,
                                        Content =
                                        {
                                            {
                                                "Date",
                                                new AttributeDef
                                                {
                                                    Name = "Date",
                                                    TypeDef = new TypeRef
                                                    {
                                                        Extends = new Reference<DomainDef> { Target = (DomainDef)InternalModel.Interlis.Content["XMLDate"], Path = { new("INTERLIS"), new("XMLDate") } },
                                                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                                                    },
                                                }
                                            },
                                            {
                                                "Time",
                                                new AttributeDef
                                                {
                                                    Name = "Time",
                                                    TypeDef = new TypeRef
                                                    {
                                                        Extends = new Reference<DomainDef> { Target = (DomainDef)InternalModel.Interlis.Content["XMLTime"], Path = { new("INTERLIS"), new("XMLTime") } },
                                                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                                                    },
                                                }
                                            },
                                            {
                                                "DateTime",
                                                new AttributeDef
                                                {
                                                    Name = "DateTime",
                                                    TypeDef = new TypeRef
                                                    {
                                                        Extends = new Reference<DomainDef> { Target = (DomainDef)InternalModel.Interlis.Content["XMLDateTime"], Path = { new("INTERLIS"), new("XMLDateTime") } },
                                                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                                                    },
                                                }
                                            },
                                        },
                                    }
                                },
                            },
                            Imports =
                            {
                                { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Target = InternalModel.Interlis, Path = { new(InternalModel.Interlis.Name) } }) }
                            },
                        }
                    }
                },
            }));
    }

    private static string Wrap(string fragment) => $"""
        MODEL Model AT "http://example.com" VERSION "1.0.0" =
            TOPIC Topic =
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
        => ComparisonRows(nameof(DateTimeTypeTest), GetCases(), Wrap);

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
