using Geowerkstatt.Interlis.Compiler.AST;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class IdentifierTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Invalid identifier",
            """
            MODEL snake-case AT "http://example.com" VERSION "1.0.0" =
            END snake-case.
            """,
            ExpectedErrors: ["Compile error at 1:11-1:12 mismatched input '-' expecting {'(', 'AT', 'NOINCREMENTALTRANSFER'}."],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: new ModelDef
            {
                Name = "snake",
                NameLocations = { new RangePosition(0, 6, 0, 11) },
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
            }));

        yield return Rule(new(
            "Reserved identifier",
            """
            MODEL ARCS AT "http://example.com" VERSION "1.0.0" =
            END ARCS.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:10 mismatched input 'ARCS' expecting IDENTIFIER."],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: null));

        yield return Rule(new(
            "Identifier reserved because of compatibility with older INTERLIS versions",
            """
            MODEL TABLE AT "http://example.com" VERSION "1.0.0" =
            END TABLE.
            """,
            Description: """
                TABLE is a keyword of INTERLIS 1 that no syntax rule of INTERLIS 2 uses, but both Tabelle 1 keep it
                reserved for compatibility (RefHB 2.3 2.2.7-2, RefHB 2.4 3.2.7-2), so it cannot be a name in either version.
                """,
            ExpectedErrors: ["Compile error at 1:6-1:11 mismatched input 'TABLE' expecting IDENTIFIER."],
            RefHB: "3.2.7-2",
            RefHB23: "2.2.7-2",
            Expected: null,
            Ili2cDivergenceReason: "we reserve TABLE as a former INTERLIS 1 keyword (RefHB 2.3 2.2.7-2, RefHB 2.4 3.2.7-2) and reject it as a name, ili2c accepts it"));

        yield return Rule(new(
            "Identifier must not start with a digit",
            """
            MODEL 2Model AT "http://example.com" VERSION "1.0.0" =
            END 2Model.
            """,
            ExpectedErrors: [
                "Compile error at 1:6-1:7 extraneous input '2' expecting IDENTIFIER.",
                "Compile error at 2:4-2:5 extraneous input '2' expecting IDENTIFIER.",
            ],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 7, 0, 12), new RangePosition(1, 5, 1, 10) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
                URI = "http://example.com",
                Version = "1.0.0",
            }));

        yield return Rule(new(
            "Identifier must not start with an underscore",
            """
            MODEL _Model AT "http://example.com" VERSION "1.0.0" =
            END _Model.
            """,
            ExpectedErrors: [
                "Compile error at 1:6-1:7 extraneous input '_' expecting IDENTIFIER.",
                "Compile error at 2:4-2:5 extraneous input '_' expecting IDENTIFIER.",
            ],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 7, 0, 12), new RangePosition(1, 5, 1, 10) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
                URI = "http://example.com",
                Version = "1.0.0",
            }));

        yield return Rule(new(
            "Identifier rejecting a dot as a special character",
            """
            MODEL my.model AT "http://example.com" VERSION "1.0.0" =
            END my.model.
            """,
            ExpectedErrors: ["Compile error at 1:8-1:9 mismatched input '.' expecting {'(', 'AT', 'NOINCREMENTALTRANSFER'}."],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: new ModelDef
            {
                Name = "my",
                NameLocations = { new RangePosition(0, 6, 0, 8) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
            }));

        yield return Rule(new(
            "Identifiers are case sensitive",
            """
            MODEL Foo AT "http://example.com" VERSION "1.0.0" =
            END foo.
            """,
            ExpectedErrors: ["Compile error at 2:4-2:7 Start name 'Foo' and end name 'foo' do not match."],
            RefHB: "3.2.2-1",
            RefHB23: "2.2.2-1",
            Expected: new ModelDef
            {
                Name = "Foo",
                NameLocations = { new RangePosition(0, 6, 0, 9), new RangePosition(1, 4, 1, 7) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
                URI = "http://example.com",
                Version = "1.0.0",
            }));

        yield return Rule(new(
            "Valid identifier with letters, digits and underscores",
            """
            MODEL MyModel_2 AT "http://example.com" VERSION "1.0.0" =
            END MyModel_2.
            """,
            ExpectedErrors: null,
            RefHB: "3.2.2-3",
            RefHB23: "2.2.2-3",
            Expected: new ModelDef
            {
                Name = "MyModel_2",
                NameLocations = { new RangePosition(0, 6, 0, 15), new RangePosition(1, 4, 1, 13) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
                URI = "http://example.com",
                Version = "1.0.0",
            }));

        yield return Rule(new(
            "Lowercase variant of a reserved word is allowed as a name",
            """
            MODEL model AT "http://example.com" VERSION "1.0.0" =
            END model.
            """,
            ExpectedErrors: null,
            RefHB: "3.2.7-1",
            RefHB23: "2.2.7-1",
            Expected: new ModelDef
            {
                Name = "model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(1, 4, 1, 9) },
                Imports = { { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) } },
                URI = "http://example.com",
                Version = "1.0.0",
            }));

        yield return Rule(new(
            "Reserved word CLASS rejected as a name",
            """
            MODEL CLASS AT "http://example.com" VERSION "1.0.0" =
            END CLASS.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 mismatched input 'CLASS' expecting IDENTIFIER."],
            RefHB: "3.2.7-3",
            RefHB23: "2.2.7-3",
            Expected: null));

        yield return FullFile(new(
            "Keywords new in INTERLIS 2.4 are names in INTERLIS 2.3",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MULTISURFACE = TEXT*10;
                TOPIC Topic =
                    CLASS Shape =
                        CONTEXT : MULTISURFACE;
                    END Shape;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 2.3 Tabelle 1 (2.2.7-3) lacks the 14 words RefHB 2.4 added to its Tabelle 1 (3.2.7-3), and 2.2.7-2
                reserves only the listed words, so an INTERLIS 2.3 model may use them as names. The reader turns such
                tokens into identifiers (the names resolve like any other) and reports each occurrence, because the same
                file is a syntax error as INTERLIS 2.4.
                """,
            ExpectedInfo: [
                "'MULTISURFACE' at 4:8-4:20 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'CONTEXT' at 7:12-7:19 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'MULTISURFACE' at 7:22-7:34 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
            ],
            RefHB23: "2.2.7-3",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Keywords new in INTERLIS 2.4 are reserved in INTERLIS 2.4",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MULTISURFACE = TEXT*10;
                TOPIC Topic =
                    CLASS Shape =
                        CONTEXT : MULTISURFACE;
                    END Shape;
                END Topic;
            END Model.
            """,
            Description: "The INTERLIS 2.3 model above as INTERLIS 2.4: Tabelle 1 (3.2.7-3) reserves MULTISURFACE and CONTEXT, so they are syntax errors as names.",
            ExpectedErrors: [
                "Compile error at 4:8-4:20 extraneous input 'MULTISURFACE' expecting {'CLASS', 'CONTEXT', 'DOMAIN', 'END', 'FUNCTION', 'LINE', 'PARAMETER', 'REFSYSTEM', 'SIGN', 'STRUCTURE', 'TOPIC', 'UNIT', 'VIEW'}.",
                "Compile error at 7:12-7:19 mismatched input 'CONTEXT' expecting {'ATTRIBUTE', 'CONSTRAINT', 'CONTINUOUS', 'END', 'EXISTENCE', 'MANDATORY', 'NO', 'OID', 'PARAMETER', 'SET', 'SUBDIVISION', 'UNIQUE', IDENTIFIER}.",
                "Compile error at 7:20-7:21 extraneous input ':' expecting {'CLASS', 'CONTEXT', 'DOMAIN', 'END', 'FUNCTION', 'LINE', 'PARAMETER', 'REFSYSTEM', 'SIGN', 'STRUCTURE', 'TOPIC', 'UNIT', 'VIEW'}.",
                "Compile error at 8:17-8:18 mismatched input ';' expecting '.'.",
                "Compile error at 8:12-8:17 Start name 'Model' and end name 'Shape' do not match.",
            ],
            RefHB: "3.2.7-3",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "INTERLIS 2.4 line type in an INTERLIS 2.3 model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Coord = COORD 0.000 .. 100.000, 0.000 .. 100.000;
                TOPIC Topic =
                    CLASS Shape =
                        Geom : MULTISURFACE WITH (STRAIGHTS) VERTEX Coord WITHOUT OVERLAPS > 0.001;
                    END Shape;
                END Topic;
            END Model.
            """,
            Description: """
                MULTISURFACE is a name in INTERLIS 2.3 (RefHB 2.3 Tabelle 1, 2.2.7-3, lacks it), so the INTERLIS 2.4 line
                type reads as a reference to an unknown domain followed by a syntax error, not as a construct of the
                wrong version. The unresolved reference therefore says that the word is an INTERLIS 2.4 keyword.
                """,
            ExpectedErrors: [
                "Compile error at 7:32-7:36 mismatched input 'WITH' expecting {';', ':='}.",
                "Compile error at 7:62-7:69 mismatched input 'WITHOUT' expecting {':', '('}.",
                "Could not resolve 'reference 'MULTISURFACE' from Model.Topic.Shape' at 7:19-7:31; 'MULTISURFACE' is a keyword in INTERLIS 2.4, which INTERLIS 2.3 does not have",
            ],
            ExpectedInfo: ["'MULTISURFACE' at 7:19-7:31 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4."],
            RefHB23: "2.2.7-3",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Unknown member of a container named like an INTERLIS 2.4 keyword",
            """
            MODEL CONTEXT AT "http://example.com" VERSION "1.0.0" =
                TOPIC GENERIC =
                    DOMAIN
                        D = TEXT*10;
                    CLASS C =
                        A : CONTEXT.GENERIC.Dx;
                    END C;
                END GENERIC;
            END CONTEXT.
            """,
            Description: """
                CONTEXT and GENERIC are names in INTERLIS 2.3 (RefHB 2.3 Tabelle 1, 2.2.7-3, lacks them) and here name a
                declared model and topic, so they resolve; the name that is missing is Dx. The unresolved reference
                therefore keeps the plain message and does not blame the keyword-spelled segments.
                """,
            ExpectedErrors: ["Could not resolve 'reference 'CONTEXT.GENERIC.Dx' from CONTEXT.GENERIC.C' at 7:16-7:34"],
            ExpectedInfo: [
                "'CONTEXT' at 2:6-2:13 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'GENERIC' at 3:10-3:17 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'CONTEXT' at 7:16-7:23 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'GENERIC' at 7:24-7:31 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'GENERIC' at 9:8-9:15 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'CONTEXT' at 10:4-10:11 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
            ],
            RefHB23: "2.2.7-3",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "DATE rejected as a name in INTERLIS 2.3",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    DATE = TEXT*10;
            END Model.
            """,
            Description: """
                DATE is not among the words new in INTERLIS 2.4: RefHB 2.3 Tabelle 1 (2.2.7-3) already lists it as a word
                kept from INTERLIS 1 (2.2.7-2), so it stays a keyword in a 2.3 file and cannot be a name. ili2c lets a 2.3
                model use it.
                """,
            ExpectedErrors: ["Compile error at 3:8-3:12 extraneous input 'DATE' expecting {'CLASS', 'CONTEXT', 'DOMAIN', 'END', 'FUNCTION', 'LINE', 'PARAMETER', 'REFSYSTEM', 'SIGN', 'STRUCTURE', 'TOPIC', 'UNIT', 'VIEW'}."],
            RefHB23: "2.2.7-2",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false,
            Ili2cDivergenceReason: "we reserve DATE in INTERLIS 2.3 as RefHB 2.3 2.2.7-2 does (Tabelle 1, 2.2.7-3) and reject it as a name, ili2c accepts it in a 2.3 model"));
    }

    private static string Wrap(string fragment) => $"""
        {fragment}
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(IdentifierTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadModelDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitModelDef(p.modelDef()));
    }

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }
}
