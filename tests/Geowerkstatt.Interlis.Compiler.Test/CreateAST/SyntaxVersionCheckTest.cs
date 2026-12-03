using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using Geowerkstatt.Interlis.Compiler.Test;
using Microsoft.Extensions.Logging;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// Verifies the syntax version check (<see cref="CreateAST.SyntaxVersionChecker"/>) on
/// whole files: a construct of the other INTERLIS version is reported, but the file keeps compiling, so every other
/// diagnostic is still reported and the AST is built completely (hover, navigation and the diagram keep working).
/// The constructs themselves are tested per row in the chapter folder of each construct.
/// </summary>
public class SyntaxVersionCheckTest
{
    /// <summary>
    /// A model using one construct of each keyword-less INTERLIS 2.4 row of the version check, plus an unknown domain
    /// that is unrelated to the versions. Written with the 2.4 header; the cases replace it for INTERLIS 2.3.
    /// </summary>
    private const string Interlis24ConstructsModel = """
        CONTRACTED MODEL Model AT "http://example.com" VERSION "1.0.0" =
            DOMAIN
                Percent = 0 .. 100 CONSTRAINTS notFull: THIS < 100;
                Coord = COORD 0.000 .. 9.000, 0.000 .. 9.000;

            FUNCTION ready (): BOOLEAN;

            TOPIC Topic =
                STRUCTURE Part =
                    Kind : TEXT*10;
                END Part;

                CLASS Parcel =
                    Area : Percent;
                    Since : DATE;
                    Geometry : SURFACE WITH (STRAIGHTS) VERTEX Coord WITHOUT OVERLAPS;
                    Names : BAG OF TEXT*20;
                    Parts : BAG OF Part;
                    Large (TRANSIENT) : BOOLEAN := Area > 50;
                    Owner : Unknown;
                    MANDATORY CONSTRAINT AreaSet: DEFINED(Area);
                    MANDATORY CONSTRAINT ((Area * 2) >= 10) => ready();
                    UNIQUE (BASKET) Area;
                END Parcel;
            END Topic;
        END Model.
        """;

    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return FullFile(new(
            "INTERLIS 2.4 constructs in an INTERLIS 2.3 file are all reported in source order",
            Interlis24ConstructsModel,
            Description: """
                Each construct RefHB 2.3 lacks gets its own error, in the order of the source, after the syntax errors and
                before the errors of the later passes; the unknown domain, which has nothing to do with the version, is
                still reported.
                """,
            ExpectedErrors:
            [
                "CONSTRAINTS in a domain definition is not available in INTERLIS 2.3 at 4:27-4:58.",
                "A function definition without arguments is not available in INTERLIS 2.3 at 7:13-7:21.",
                "DATE is not available in INTERLIS 2.3 at 16:20-16:24.",
                "WITHOUT OVERLAPS without a tolerance is not available in INTERLIS 2.3 at 17:61-17:77.",
                "BAG OF a type other than a structure is not available in INTERLIS 2.3 at 18:20-18:34.",
                "An expression other than a factor after ':=' is not available in INTERLIS 2.3 at 20:43-20:52.",
                "A constraint name is not available in INTERLIS 2.3 at 22:33-22:41.",
                "The operator '*' is not available in INTERLIS 2.3 at 23:40-23:41.",
                "The operator '=>' is not available in INTERLIS 2.3 at 23:52-23:54.",
                "A function call without arguments is not available in INTERLIS 2.3 at 23:55-23:62.",
                "UNIQUE (BASKET) is not available in INTERLIS 2.3 at 24:12-24:27.",
                "Could not resolve 'reference 'Unknown' from Model.Topic.Parcel' at 21:20-21:27",
            ],
            RefHB23: "2.3-1",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "The same constructs in an INTERLIS 2.4 file",
            Interlis24ConstructsModel,
            Description: "The model above as INTERLIS 2.4, which has every construct: only the unknown domain is reported.",
            ExpectedErrors: ["Could not resolve 'reference 'Unknown' from Model.Topic.Parcel' at 21:20-21:27"],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));
    }

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(SyntaxVersionCheckTest), GetCases());

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    /// <summary>
    /// The AST of the INTERLIS 2.3 file with INTERLIS 2.4 constructs is the one the file would have as INTERLIS 2.4:
    /// every definition is there, the references resolve, and the rejected constructs keep their content.
    /// </summary>
    [Test]
    public async Task Interlis23FileWithInterlis24ConstructsBuildsCompleteAst()
    {
        var source = $"{Header(InterlisLanguage.Interlis23)}\n{Interlis24ConstructsModel}";
        var logProvider = new TestLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logProvider));
        var environment = new InterlisReader(loggerFactory).ReadFile(new StringReader(source));

        var model = (ModelDef)environment.Content["Model"];
        var percent = (DomainDef)model.Content["Percent"];
        var parcel = (ClassDef)((TopicDef)model.Content["Topic"]).Content["Parcel"];
        var attribute = (string name) => (AttributeDef)parcel.Content[name];

        using (Assert.Multiple())
        {
            await Assert.That(environment.Version).IsEqualTo(2.3);
            await Assert.That(logProvider.GetMessages(level => level >= LogLevel.Error)).Count().IsEqualTo(12);
            await Assert.That(percent.TypeDef.Constraints.Keys).IsEquivalentTo(["notFull"]);
            await Assert.That(model.Content.ContainsKey("ready")).IsTrue();
            await Assert.That(parcel.Content.Keys).IsEquivalentTo(["Area", "Since", "Geometry", "Names", "Parts", "Large", "Owner"]);
            await Assert.That(((TypeRef)attribute("Area").TypeDef!).Extends!.Target).IsSameReferenceAs(percent);
            await Assert.That(((TypeRef)attribute("Since").TypeDef!).Extends!.Target).IsSameReferenceAs(InterlisLanguage.Interlis23.PredefinedModel.Content["XMLDate"]);
            await Assert.That(((SurfaceType)attribute("Geometry").TypeDef!).VertexType!.Target).IsSameReferenceAs(model.Content["Coord"]);
            await Assert.That(((SurfaceType)attribute("Geometry").TypeDef!).WithoutOverlaps).IsTypeOf<WithoutOverlapsDef.Implicit>();
            await Assert.That(attribute("Names").TypeDef).IsTypeOf<TextType>();
            await Assert.That(attribute("Large").Values.Single()).IsTypeOf<ComparisonExpression>();
            await Assert.That(parcel.Constraints.Select(constraint => constraint.Name)).Contains("AreaSet");
            await Assert.That(parcel.Constraints.OfType<UniquenessConstraint>().Single().IsBasket).IsTrue();
        }
    }
}
