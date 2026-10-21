using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

// RefHB 3.15 Sichten (views).
public class ViewTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "View attribute with property derived by assignment",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE NewAttr (FINAL) := base->Attr; END V;",
            Description: """
                ViewAttributes 'Attribute-Name Properties := Expression' production: derived attribute carrying a
                property (FINAL).
                """,
            RefHB: "3.15-6",
            RefHB23: "2.15-41",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 80, 0, 81) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                    { "NewAttr", new AttributeDef
                    {
                        Name = "NewAttr",
                        NameLocations = { new RangePosition(0, 45, 0, 52) },
                        TypeDef = UndefinedType.Instance,
                        Properties = { Property.Final },
                        Values = {
                            new PathExpression
                            {
                                Reference = new Reference<IInterlisDefinition> { Path = {
                                    new("base"),
                                    new("Attr"),
                                } },
                            },
                        },
                    } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "Abstract view property",
            "VIEW V (ABSTRACT) PROJECTION OF base~Class; = ATTRIBUTE END V;",
            Description: "ViewDef property ABSTRACT (RefHB 3.15-3 / 3.15-7 Properties).",
            RefHB: "3.15-7",
            RefHB23: "2.15-6",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 60, 0, 61) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 32, 0, 36) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Properties = { Property.Abstract },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 32, 0, 36) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "Transient view property",
            "VIEW V (TRANSIENT) PROJECTION OF base~Class; = ATTRIBUTE END V;",
            Description: "ViewDef property TRANSIENT (RefHB 3.15-2 / 3.15-7 Properties).",
            RefHB: "3.15-7",
            RefHB23: "2.15-6",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 61, 0, 62) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 33, 0, 37) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Properties = { Property.Transient },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 33, 0, 37) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "View extends another view",
            "VIEW V EXTENDS BaseView = ATTRIBUTE END V;",
            Description: "ViewDef EXTENDS another view, no formation (RefHB 3.15-4).",
            RefHB: "3.15-7",
            RefHB23: "2.15-6",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 40, 0, 41) },
                Extends = new Reference<ViewDef> { Path = { new("BaseView") } },
            }));

        yield return Rule(new(
            "Abstract view extends another view",
            "VIEW V (ABSTRACT) EXTENDS BaseView = ATTRIBUTE END V;",
            Description: "ViewDef EXTENDS combined with a property (RefHB 3.15-4).",
            RefHB: "3.15-7",
            RefHB23: "2.15-6",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 51, 0, 52) },
                Properties = { Property.Abstract },
                Extends = new Reference<ViewDef> { Path = { new("BaseView") } },
            }));

        yield return Rule(new(
            "View extends a qualified view ref",
            "VIEW V EXTENDS ModelX.TopicX.BaseView = ATTRIBUTE END V;",
            Description: "ViewRef qualified with Model '.' Topic '.' View-Name used in an EXTENDS (RefHB 3.15-9).",
            RefHB: "3.15-8",
            RefHB23: "2.15-7",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 54, 0, 55) },
                Extends = new Reference<ViewDef> { Path = { new("ModelX"), new("TopicX"), new("BaseView") } },
            }));

        yield return Rule(new(
            "Aggregation view attribute from AGGREGATES",
            "VIEW V AGGREGATION OF base~Class ALL; = ATTRIBUTE NewAttr := AGGREGATES; END V;",
            Description: "Implicit AGGREGATES attribute assigned to a view attribute inside an aggregation view (RefHB 3.15-16).",
            RefHB: "3.15-14",
            RefHB23: "2.15-12",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 77, 0, 78) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                    { "NewAttr", new AttributeDef
                    {
                        Name = "NewAttr",
                        NameLocations = { new RangePosition(0, 50, 0, 57) },
                        TypeDef = UndefinedType.Instance,
                        Values = {
                            new PathExpression
                            {
                                Reference = new Reference<IInterlisDefinition> { Path = { new KeywordPathSegment(PathKeyword.Aggregates) } },
                            },
                        },
                    } },
                },
                Formation = new AggregationView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    All = true,
                },
            }));

        yield return Rule(new(
            "Projection view",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE END V;",
            Description: """
                The rule-level case references an undefined class (only meaningful with a surrounding viewable): its AST
                is verified by ReadViewDef, but the comparison diverges (ili2c rejects the undefined class) and is left
                red as a known compiler-gap signal. The self-contained full-file case exercises the comparison with both
                compilers accepting.
                """,
            RefHB: "3.15-29",
            RefHB23: "2.15-24",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 49, 0, 50) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return FullFile(new(
            "Projection view in a topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        Attr : TEXT;
                    END Class;

                    VIEW AView
                      PROJECTION OF base~Class;
                      =
                      ATTRIBUTE
                        ALL OF base;
                    END AView;
                END Topic;
            END Model.
            """,
            RefHB: "3.15-29",
            Versions: [InterlisLanguage.Interlis24],
            Expected: TestTools.Build(() =>
            {
                var classDef = new ClassDef
                {
                    Name = "Class",
                    Content =
                    {
                        {
                            "Attr",
                            new AttributeDef
                            {
                                Name = "Attr",
                                TypeDef = new TextType { Cardinality = new Cardinality { Min = 0, Max = 1 } },
                            }
                        },
                    },
                };

                var baseView = new BaseView
                {
                    Name = "base",
                    IsRenamed = true,
                    Viewable = new Reference<IInterlisDefinition> { Target = classDef, Path = { new("Class") } },
                };

                return new InterlisEnvironment
                {
                    Version = 2.4,
                    Content =
                    {
                        { InternalModel.Interlis.Name, InternalModel.Interlis },
                        {
                            "Model",
                            new ModelDef
                            {
                                Name = "Model",
                                URI = "http://example.com",
                                Version = "1.0.0",
                                Imports =
                                {
                                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Target = InternalModel.Interlis, Path = { new(InternalModel.Interlis.Name) } }) }
                                },
                                Content =
                                {
                                    {
                                        "Topic",
                                        new TopicDef
                                        {
                                            Name = "Topic",
                                            Content =
                                            {
                                                { "Class", classDef },
                                                {
                                                    "AView",
                                                    new ViewDef
                                                    {
                                                        Name = "AView",
                                                        // The formation base is lifted into the view's namespace as an addressable base view
                                                        // (shares the formation reference; resolved to the base class).
                                                        Content =
                                                        {
                                                            { "base", baseView },
                                                        },
                                                        Formation = new ProjectionView
                                                        {
                                                            Source = baseView,
                                                        },
                                                        AllOfBases = { new Reference<BaseView> { Target = baseView, Path = { new("base") } } },
                                                    }
                                                },
                                            },
                                        }
                                    },
                                }
                            }
                        },
                    }
                };
            })));

        yield return Rule(new(
            "Projection view without base alias",
            "VIEW V PROJECTION OF Class; = ATTRIBUTE END V;",
            Description: "Projection with a plain ViewableRef (no Base '~' alias) (RefHB 3.15-38 RenamedViewableRef).",
            RefHB: "3.15-36",
            RefHB23: "2.15-31",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 44, 0, 45) },
                Content = {
                    { "Class", new BaseView { Name = "Class", NameLocations = { new RangePosition(0, 21, 0, 26) }, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "Class", NameLocations = { new RangePosition(0, 21, 0, 26) }, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "Join view",
            "VIEW V JOIN OF base1~ClassA, base2~ClassB; = ATTRIBUTE END V;",
            Description: "JOIN OF several viewables (RefHB 3.15-13 / 3.15-32).",
            RefHB: "3.15-30",
            RefHB23: "2.15-25",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 59, 0, 60) },
                Content = {
                    { "base1", new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 15, 0, 20) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } } },
                    { "base2", new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 29, 0, 34) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } } },
                },
                Formation = new JoinView
                {
                    Sources = {
                        new JoinViewSource
                        {
                            Viewable = new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 15, 0, 20) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } },
                        },
                        new JoinViewSource
                        {
                            Viewable = new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 29, 0, 34) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } },
                        },
                    },
                },
            }));

        yield return Rule(new(
            "Join view with OR NULL",
            "VIEW V JOIN OF base1~ClassA, base2~ClassB (OR NULL); = ATTRIBUTE END V;",
            Description: "JOIN with an outer-join source marked (OR NULL) (RefHB 3.15-13 / 3.15-32).",
            RefHB: "3.15-30",
            RefHB23: "2.15-25",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 69, 0, 70) },
                Content = {
                    { "base1", new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 15, 0, 20) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } } },
                    { "base2", new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 29, 0, 34) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } } },
                },
                Formation = new JoinView
                {
                    Sources = {
                        new JoinViewSource
                        {
                            Viewable = new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 15, 0, 20) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } },
                        },
                        new JoinViewSource
                        {
                            Viewable = new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 29, 0, 34) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } },
                            OrNull = true,
                        },
                    },
                },
            }));

        yield return Rule(new(
            "Join view rejects OR NULL on the base source",
            "VIEW V JOIN OF base1~ClassA (OR NULL), base2~ClassB; = ATTRIBUTE END V;",
            Description: """
                RefHB 3.15-32: '(OR NULL)' may only mark an appended join source, never the base source; the grammar
                rejects it on the base source at parse time (ili2c rejects it likewise).
                """,
            RefHB: "3.15-30",
            RefHB23: "2.15-25",
            ExpectedErrors: ["Compile error at 1:28-1:29 mismatched input '(' expecting ','."],
            AssertOutput: false));

        yield return Rule(new(
            "Union view",
            "VIEW V UNION OF base1~ClassA, base2~ClassB; = ATTRIBUTE END V;",
            Description: "UNION OF several viewables (RefHB 3.15-14 / 3.15-33).",
            RefHB: "3.15-31",
            RefHB23: "2.15-26",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 60, 0, 61) },
                Content = {
                    { "base1", new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 16, 0, 21) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } } },
                    { "base2", new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 30, 0, 35) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } } },
                },
                Formation = new UnionView
                {
                    Sources = {
                        new BaseView { Name = "base1", NameLocations = { new RangePosition(0, 16, 0, 21) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassA") } } },
                        new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 30, 0, 35) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } },
                    },
                },
            }));

        yield return Rule(new(
            "Aggregation view ALL",
            "VIEW V AGGREGATION OF base~Class ALL; = ATTRIBUTE END V;",
            Description: "AGGREGATION OF a viewable, grouping ALL objects (RefHB 3.15-15 / 3.15-34).",
            RefHB: "3.15-32",
            RefHB23: "2.15-27",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 54, 0, 55) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new AggregationView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    All = true,
                },
            }));

        yield return Rule(new(
            "Aggregation view EQUAL",
            "VIEW V AGGREGATION OF base~Class EQUAL (Attr); = ATTRIBUTE END V;",
            Description: "AGGREGATION OF a viewable, grouping by EQUAL ( UniqueEl ) (RefHB 3.15-15 / 3.15-34).",
            RefHB: "3.15-32",
            RefHB23: "2.15-27",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 63, 0, 64) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new AggregationView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 22, 0, 26) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    UniqueBy = {
                        new PathExpression
                        {
                            Reference = new Reference<IInterlisDefinition> { Path = { new("Attr") } },
                        },
                    },
                },
            }));

        yield return Rule(new(
            "Inspection view",
            "VIEW V INSPECTION OF base~Class -> Attr; = ATTRIBUTE END V;",
            Description: "INSPECTION OF a viewable following a structure attribute (RefHB 3.15-17 / 3.15-35).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 57, 0, 58) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new InspectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    Path = new Reference<AttributeDef> { Path = { new("Attr") } },
                },
            }));

        yield return Rule(new(
            "Area inspection view",
            "VIEW V AREA INSPECTION OF base~Class -> Geometry; = ATTRIBUTE END V;",
            Description: "AREA INSPECTION OF an area-partitioning viewable (RefHB 3.15-19 / 3.15-35).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 66, 0, 67) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 26, 0, 30) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new InspectionView
                {
                    IsArea = true,
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 26, 0, 30) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    Path = new Reference<AttributeDef> { Path = { new("Geometry") } },
                },
            }));

        yield return Rule(new(
            "Inspection view chained path",
            "VIEW V INSPECTION OF base~Class -> Attr1 -> Attr2; = ATTRIBUTE END V;",
            Description: "INSPECTION following a chained attribute path (-> Attr1 -> Attr2) (RefHB 3.15-35).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 67, 0, 68) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new InspectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                    Path = new Reference<AttributeDef> { Path = { new("Attr1"), new("Attr2") } },
                },
            }));

        yield return Rule(new(
            "Projection with qualified viewable ref",
            "VIEW V PROJECTION OF base~ModelX.TopicX.Class; = ATTRIBUTE END V;",
            Description: "ViewableRef qualified with Model '.' Topic '.' Name (RefHB 3.15-39).",
            RefHB: "3.15-37",
            RefHB23: "2.15-32",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 63, 0, 64) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ModelX"), new("TopicX"), new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ModelX"), new("TopicX"), new("Class") } } },
                },
            }));

        yield return Rule(new(
            "Base extension definition",
            "VIEW V PROJECTION OF base~Class; BASE base EXTENDED BY base2~ClassB = ATTRIBUTE END V;",
            Description: "BASE base EXTENDED BY RenamedViewableRef (RefHB 3.15-42).",
            RefHB: "3.15-40",
            RefHB23: "2.15-35",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 84, 0, 85) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
                BaseExtensions = {
                    new BaseExtension
                    {
                        Base = "base",
                        ExtendedBy = {
                            new BaseView { Name = "base2", NameLocations = { new RangePosition(0, 55, 0, 60) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("ClassB") } } },
                        },
                    },
                },
            }));

        yield return Rule(new(
            "View selection WHERE",
            "VIEW V PROJECTION OF base~Class; WHERE DEFINED (base->Attr); = ATTRIBUTE END V;",
            Description: "WHERE selection restricting the view's objects (RefHB 3.15-45).",
            RefHB: "3.15-43",
            RefHB23: "2.15-38",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 77, 0, 78) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
                Selections = {
                    new DefinedExpression
                    {
                        Operand = new PathExpression
                        {
                            Reference = new Reference<IInterlisDefinition> { Path = {
                                new("base"),
                                new("Attr"),
                            } },
                        },
                    },
                },
            }));

        yield return Rule(new(
            "View mandatory constraint",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE MANDATORY CONSTRAINT DEFINED (base->Attr); END V;",
            Description: "Views carry consistency constraints just like classes/structures (RefHB 3.15-46).",
            RefHB: "3.15-44",
            RefHB23: "2.15-39",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 92, 0, 93) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
                Constraints = {
                    new MandatoryConstraint
                    {
                        NameIndex = 1,
                        Condition = new DefinedExpression
                        {
                            Operand = new PathExpression
                            {
                                Reference = new Reference<IInterlisDefinition> { Path = {
                                    new("base"),
                                    new("Attr"),
                                } },
                            },
                        },
                        SourceRange = new RangePosition(0, 45, 0, 87),
                    },
                },
            }));

        yield return Rule(new(
            "View attribute ALL OF",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE ALL OF base; END V;",
            Description: "ALL OF Base view attribute, taking over all base attributes (RefHB 3.15-48).",
            RefHB: "3.15-46",
            RefHB23: "2.15-41",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 62, 0, 63) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
                AllOfBases = { new Reference<BaseView> { Path = { new("base") } } },
            }));

        yield return Rule(new(
            "View attribute defined as AttributeDef",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE NewAttr : TEXT; END V;",
            Description: "View attribute defined as a full AttributeDef (RefHB 3.15-48 AttributeDef alternative).",
            RefHB: "3.15-46",
            RefHB23: "2.15-41",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 65, 0, 66) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                    { "NewAttr", new AttributeDef
                    {
                        Name = "NewAttr",
                        NameLocations = { new RangePosition(0, 45, 0, 52) },
                        TypeDef = new TextType
                        {
                            Cardinality = new Cardinality { Min = 0, Max = 1 },
                            SourceRange = new RangePosition(0, 55, 0, 59),
                        },
                    } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "View attribute derived by assignment",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE NewAttr := base->Attr; END V;",
            Description: "View attribute derived by assignment Attr := Factor (RefHB 3.15-10 / 3.15-48 / 3.15-49).",
            RefHB: "3.15-47",
            RefHB23: "2.15-42",
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 72, 0, 73) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                    { "NewAttr", new AttributeDef
                    {
                        Name = "NewAttr",
                        NameLocations = { new RangePosition(0, 45, 0, 52) },
                        TypeDef = UndefinedType.Instance,
                        Values = {
                            new PathExpression
                            {
                                Reference = new Reference<IInterlisDefinition> { Path = {
                                    new("base"),
                                    new("Attr"),
                                } },
                            },
                        },
                    } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return Rule(new(
            "View attribute derived by a comparison expression",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE NewAttr := base->Attr > 5; END V;",
            Description: "ViewAttributes 'Attribute-Name Properties := Expression' (RefHB 3.15-6): the value is a full expression, here a comparison of a base attribute path with a constant.",
            RefHB: "3.15-6",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new ViewDef
            {
                Name = "V",
                NameLocations = { new RangePosition(0, 5, 0, 6), new RangePosition(0, 76, 0, 77) },
                Content = {
                    { "base", new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } } },
                    { "NewAttr", new AttributeDef
                    {
                        Name = "NewAttr",
                        NameLocations = { new RangePosition(0, 45, 0, 52) },
                        TypeDef = UndefinedType.Instance,
                        Values = {
                            new ComparisonExpression
                            {
                                Operator = ComparisonExpression.ComparisonOperator.Greater,
                                FirstOperand = new PathExpression
                                {
                                    Reference = new Reference<IInterlisDefinition> { Path = {
                                        new("base"),
                                        new("Attr"),
                                    } },
                                },
                                SecondOperand = new NumericConstant { Value = 5 },
                            },
                        },
                    } },
                },
                Formation = new ProjectionView
                {
                    Source = new BaseView { Name = "base", NameLocations = { new RangePosition(0, 21, 0, 25) }, IsRenamed = true, Viewable = new Reference<IInterlisDefinition> { Path = { new("Class") } } },
                },
            }));

        yield return FullFile(new(
            "Join view in a topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassA =
                        AttrA : TEXT;
                    END ClassA;
                    CLASS ClassB =
                        AttrB : TEXT;
                    END ClassB;

                    VIEW JoinView
                        JOIN OF a~ClassA, b~ClassB;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END JoinView;
                END Topic;
            END Model.
            """,
            Description: "Self-contained JOIN view (both compilers accept) (RefHB 3.15-32).",
            RefHB: "3.15-30",
            RefHB23: "2.15-25",
            AssertOutput: false));

        yield return FullFile(new(
            "Projected attribute is visible in view constraints",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS Flurname =
                        Name : TEXT*20;
                        Geometrie : MANDATORY SURFACE WITH (STRAIGHTS, ARCS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END Flurname;

                    VIEW Gueltig
                        PROJECTION OF Flurname;
                        =
                        ALL OF Flurname;
                        SET CONSTRAINT CH070501: INTERLIS.areAreas(ALL, UNDEFINED, >> Geometrie);
                    END Gueltig;
                END Topic;
            END Model.
            """,
            Description: """
                The attributes taken over with ALL OF belong to the view's namespace (RefHB 3.5.4-11), so an
                attribute-path constant in a view constraint resolves against the projected base's attributes. This is
                the DMAV pattern (e.g. DMAV_Nomenklatur_V1_0.Flurname_Gueltig: areAreas over >> Geometrie).
                """,
            RefHB: "3.15",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Attribute taken over with ALL OF is visible through a base view path",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseCover (ABSTRACT) =
                        Geometry : TEXT*20;
                    END BaseCover;
                    CLASS Cover EXTENDS BaseCover =
                    END Cover;

                    VIEW First
                        PROJECTION OF Cover;
                        =
                        ATTRIBUTE
                            ALL OF Cover;
                    END First;

                    VIEW Second
                        PROJECTION OF B ~ First;
                        =
                        ATTRIBUTE
                            Geometry := B -> Geometry;
                    END Second;
                END Topic;
            END Model.
            """,
            Description: """
                A path that descends INTO a view resolves the members the view takes over with ALL OF (RefHB 3.5.4-11),
                including attributes the ALL OF base itself only inherits. This is the RoadsExgm2ien pattern
                (Surface_Boundary2 derives 'Geometry := Base -> Geometry' from Surface_Boundary, which declares ALL OF
                LandCover).
                """,
            RefHB: "3.15",
            RefHB23: "2.15",
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection keywords in an area inspection view are accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Name : TEXT*20;
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW Boundaries
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        LeftName := THISAREA -> Name;
                        RightName := THATAREA -> Name;
                    END Boundaries;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.13-35/-43: THISAREA/THATAREA are only usable within the inspection of an area partition and
                AGGREGATES only within an aggregation view — enforced at the head of a path (mid-path keywords ride on
                an established context object and are tolerated, as ili2c does).
                """,
            RefHB: "3.13-35",
            RefHB23: "2.13-37",
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection keyword outside an area inspection is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Dummy = END Dummy;
                    VIEW ExpressionView PROJECTION OF Dummy; =
                        Attr := THISAREA;
                    END ExpressionView;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["'THISAREA' at 6:20-6:28 can only be used within the inspection of an area partition (in 'Model.Topic.ExpressionView')"],
            RefHB: "3.13-35",
            RefHB23: "2.13-37",
            AssertOutput: false));

        yield return FullFile(new(
            "AGGREGATES outside an aggregation view is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Dummy = END Dummy;
                    VIEW ExpressionView PROJECTION OF Dummy; =
                        Attr := AGGREGATES;
                    END ExpressionView;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["'AGGREGATES' at 6:20-6:30 can only be used within an aggregation view (in 'Model.Topic.ExpressionView')"],
            RefHB: "3.13-43",
            RefHB23: "2.13-50",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection view in a topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Part =
                    Name : TEXT;
                END Part;
                TOPIC Topic =
                    CLASS ClassA =
                        Parts : BAG OF Part;
                    END ClassA;

                    VIEW PartsView
                        INSPECTION OF a~ClassA -> Parts;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END PartsView;
                END Topic;
            END Model.
            """,
            Description: "Self-contained INSPECTION view over a sub-structure attribute (RefHB 3.15-35).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Chained inspection path through nested substructures",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Inner =
                    Val : TEXT;
                END Inner;
                STRUCTURE Outer =
                    Inners : BAG OF Inner;
                END Outer;
                TOPIC Topic =
                    CLASS ClassA =
                        Parts : BAG OF Outer;
                    END ClassA;

                    VIEW InnersView
                        INSPECTION OF a~ClassA -> Parts -> Inners;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END InnersView;
                END Topic;
            END Model.
            """,
            Description: """
                An inspection path descends structure by structure: the first step is a substructure attribute of the
                source viewable, each further step one of the previous step's structure (RefHB 3.15-15).
                """,
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Unknown attribute in an inspection path is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Part =
                    Name : TEXT;
                END Part;
                TOPIC Topic =
                    CLASS ClassA =
                        Parts : BAG OF Part;
                    END ClassA;

                    VIEW PartsView
                        INSPECTION OF a~ClassA -> Nope;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END PartsView;
                END Topic;
            END Model.
            """,
            Description: "Each step of an inspection path must name a member of the previous step's structure (the first of the source viewable).",
            ExpectedErrors: ["Could not resolve 'Nope' in 'Model.Topic.ClassA' at 12:38-12:42"],
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Unknown attribute in a chained inspection path is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Outer =
                    Val : TEXT;
                END Outer;
                TOPIC Topic =
                    CLASS ClassA =
                        Parts : BAG OF Outer;
                    END ClassA;

                    VIEW PartsView
                        INSPECTION OF a~ClassA -> Parts -> Nope;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END PartsView;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Could not resolve 'Nope' in 'Model.Outer' at 12:47-12:51"],
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection path can not continue after a scalar attribute",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Part =
                    Name : TEXT;
                END Part;
                TOPIC Topic =
                    CLASS ClassA =
                        Label : TEXT*10;
                        Parts : BAG OF Part;
                    END ClassA;

                    VIEW PartsView
                        INSPECTION OF a~ClassA -> Label -> Parts;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END PartsView;
                END Topic;
            END Model.
            """,
            Description: """
                Only the last step of an inspection path may be a line attribute; every earlier step must be a
                substructure attribute the walk can descend into (RefHB 3.15-15; ili2c: "Path should stop at ...").
                """,
            ExpectedErrors: ["the inspection path at 13:38-13:43 can not continue after 'Model.Topic.ClassA -> Label' because it is not a substructure attribute"],
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection of a scalar attribute is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassA =
                        Label : TEXT*10;
                    END ClassA;

                    VIEW PartsView
                        INSPECTION OF a~ClassA -> Label;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END PartsView;
                END Topic;
            END Model.
            """,
            Description: """
                The inspected attribute must be decomposable: a substructure or a line attribute (RefHB 3.15-15;
                ili2c: "can not decompose ...").
                """,
            ExpectedErrors: ["'Model.Topic.ClassA -> Label' at 9:38-9:43 can not be inspected because its type is not a substructure or a single polyline, surface or area"],
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection of a polyline attribute",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : POLYLINE WITH (STRAIGHTS) VERTEX CoordD;
                    END ClassA;

                    VIEW LinesView
                        INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END LinesView;
                END Topic;
            END Model.
            """,
            Description: "A line attribute is inspectable: the inspection yields its curve segments (RefHB 3.15-15).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection of a surface attribute",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW BoundariesView
                        INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END BoundariesView;
                END Topic;
            END Model.
            """,
            Description: "A plain INSPECTION of a surface attribute yields the boundaries of the surfaces (RefHB 3.15-16; the Anhang E Surface_Boundary pattern).",
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Chained inspection over a surface inspection view",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geometry : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW Boundaries
                        INSPECTION OF ClassA -> Geometry;
                        =
                        ATTRIBUTE
                            ALL OF ClassA;
                    END Boundaries;

                    VIEW Edges
                        INSPECTION OF Base ~ Boundaries -> Lines;
                        =
                        ATTRIBUTE
                            Geometry := Base -> Geometry;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                The Anhang E Surface_Boundary2 pattern: an inspection whose source is itself an inspection view steps
                into the ELEMENTS that view yields — a surface inspection yields the predefined SurfaceBoundary
                structure (RefHB 3.15-16), so '-> Lines' names its LIST OF SurfaceEdge attribute.
                """,
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection reaches the line attributes of the boundary lines",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW Edges
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            Attrs := a -> LineAttrs;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                An AREA INSPECTION yields the boundary lines as the predefined SurfaceEdge structure (RefHB 2.3 2.15-15),
                which in INTERLIS 2.3 carries their line attributes as 'LineAttrs: ANYSTRUCTURE' (RefHB 2.3 2.15-16,
                Anhang A-33).
                """,
            RefHB23: "2.15-16",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection has no line attributes of the boundary lines",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW Edges
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            Attrs := a -> LineAttrs;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 2.4 removed line attributes (RefHB 2.4 1.2-23), and its SurfaceEdge structure has only the
                Geometry (RefHB 2.4 Anhang A-52), so 'LineAttrs' is not a member of the inspected elements.
                """,
            RefHB: "anhang-A-52",
            Versions: [InterlisLanguage.Interlis24],
            ExpectedErrors: ["Could not resolve 'LineAttrs' in 'INTERLIS.SurfaceEdge' at 14:25-14:39"],
            Ili2cDivergenceReason: """
                ili2c accepts 'LineAttrs' on the elements of an area inspection in a 2.4 model; RefHB 2.4 Anhang A-52
                gives SurfaceEdge only the Geometry (line attributes were removed, RefHB 2.4 1.2-23), so we reject.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection reaches the declared line attributes",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    STRUCTURE LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS ClassA =
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005 LINE ATTRIBUTES LAttrs;
                    END ClassA;

                    VIEW Edges
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            Kind := a -> LineAttrs -> LArt;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                The boundary lines of an area with LINE ATTRIBUTES carry them (RefHB 2.3 2.8.13.2-2); the inspection
                yields them as SurfaceEdge.LineAttrs (RefHB 2.3 2.15-14 to 2.15-16), whose ANYSTRUCTURE stands for the
                declared structure, so a path continues into its attributes.
                """,
            RefHB23: "2.15-16",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Unknown line attribute of an inspected boundary line is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    STRUCTURE LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS ClassA =
                        Geom : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005 LINE ATTRIBUTES LAttrs;
                    END ClassA;

                    VIEW Edges
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            Kind := a -> LineAttrs -> Missing;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: "A path through SurfaceEdge.LineAttrs continues in the declared line attribute structure (RefHB 2.3 2.15-16), so an unknown attribute is reported.",
            ExpectedErrors: ["Could not resolve 'Missing' in 'Model.Topic.LAttrs' at 17:24-17:49"],
            RefHB23: "2.15-16",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection of boundary lines reaches the line attributes",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    STRUCTURE LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005 LINE ATTRIBUTES LAttrs;
                    END ClassA;

                    VIEW Boundaries
                        INSPECTION OF a~ClassA -> Geom;
                        =
                        ALL OF a;
                    END Boundaries;

                    VIEW BoundaryLines
                        INSPECTION OF b~Boundaries -> Lines;
                        =
                        ATTRIBUTE
                            Kind := b -> LineAttrs -> LArt;
                    END BoundaryLines;
                END Topic;
            END Model.
            """,
            Description: """
                The Anhang C-106 pattern (RefHB 2.3): a plain inspection yields the boundaries (SurfaceBoundary), an
                inspection of their Lines the boundary lines (SurfaceEdge, RefHB 2.3 2.15-14), whose LineAttrs stands
                for the declared line attribute structure.
                """,
            RefHB23: "2.15-14",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection reaches inherited line attributes",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    STRUCTURE LAttrs =
                        LArt : (welldefined, fuzzy);
                    END LAttrs;
                    CLASS Base =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005 LINE ATTRIBUTES LAttrs;
                    END Base;
                    CLASS Sub EXTENDS Base =
                        Geom (EXTENDED) : AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END Sub;

                    VIEW Edges
                        AREA INSPECTION OF a~Sub -> Geom;
                        =
                        ATTRIBUTE
                            Kind := a -> LineAttrs -> LArt;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                An extended surface or area that declares no line attributes keeps the inherited ones
                (RefHB 2.3 2.8.12.2-25; omitted definition parts are inherited, 2.8-5), so the boundary lines of the
                extended area still carry them (RefHB 2.3 2.15-16).
                """,
            RefHB23: "2.8.12.2-25",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c does not carry the line attributes of the base attribute into an extended area that omits
                LINE ATTRIBUTES ("Name LArt is not applicable to STRUCTURE"); RefHB 2.3 2.8.12.2-25 allows the extension
                to declare none, which keeps the inherited ones like any omitted definition part (2.8-5), so we accept.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Area inspection reaches line attributes inherited through a domain extension",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LArt : (welldefined, fuzzy);
                END LAttrs;
                DOMAIN
                    Surface = SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005 LINE ATTRIBUTES LAttrs;
                    Territory EXTENDS Surface = AREA WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : Territory;
                        UNIQUE (LOCAL) Geom: LArt;
                    END ClassA;

                    VIEW Edges
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            Kind := a -> LineAttrs -> LArt;
                    END Edges;
                END Topic;
            END Model.
            """,
            Description: """
                A domain extension that declares no line attributes keeps those of its base domain (RefHB 2.3
                2.8.12.2-25; omitted definition parts are inherited, 2.8-5), so the boundary lines of an attribute typed
                by it carry them: an inspection reaches them (RefHB 2.3 2.15-16), and so does a (LOCAL) uniqueness
                (RefHB 2.3 2.12-12).
                """,
            RefHB23: "2.15-16",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c does not carry the line attributes of a base domain into a domain extension that omits
                LINE ATTRIBUTES, and accepts no surface attribute in a (LOCAL) uniqueness; RefHB 2.3 2.8.12.2-25 (with
                2.8-5) keeps the inherited line attributes and 2.12-12 names the line attributes of SURFACE and AREA, so
                we accept.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "AREA INSPECTION of a surface attribute is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW BoundariesView
                        AREA INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END BoundariesView;
                END Topic;
            END Model.
            """,
            Description: """
                An AREA INSPECTION decomposes an area partition, so the inspected attribute must be an AREA
                (RefHB 3.15-17; ili2c: "Area decompositions can only be performed on attributes whose type is an
                area").
                """,
            ExpectedErrors: ["'Model.Topic.ClassA -> Geom' at 11:43-11:47 can not be inspected by an AREA INSPECTION because its type is not an area partition (AREA)"],
            RefHB: "3.15-33",
            RefHB23: "2.15-28",
            AssertOutput: false));

        yield return FullFile(new(
            "Inspection of a MULTISURFACE attribute is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassA =
                        Geom : MULTISURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassA;

                    VIEW BoundariesView
                        INSPECTION OF a~ClassA -> Geom;
                        =
                        ATTRIBUTE
                            ALL OF a;
                    END BoundariesView;
                END Topic;
            END Model.
            """,
            Description: """
                A MULTI... geometry is a single value, not a decomposable collection of structure elements
                (RefHB 3.8.13.3-7), so it can not be inspected — ili2c agrees ("can not decompose ...").
                """,
            ExpectedErrors: ["'Model.Topic.ClassA -> Geom' at 11:38-11:42 can not be inspected because its type is not a substructure or a single polyline, surface or area"],
            RefHB: "3.15-33",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Derived association from a join view (worked example)",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CHSurface = (a, b, c);
                FUNCTION Intersect (Surface1: CHSurface; Surface2: CHSurface): BOOLEAN;
                TOPIC Topic =
                    CLASS A =
                        a1: CHSurface;
                    END A;
                    CLASS B =
                        b1: CHSurface;
                    END B;
                    VIEW ABIntersection
                        JOIN OF A, B;
                        WHERE Intersect (A->a1, B->b1);
                        =
                    END ABIntersection;
                    ASSOCIATION IntersectedAB
                        DERIVED FROM ABIntersection =
                        ARole -- A := ABIntersection -> A;
                        BRole -- B := ABIntersection -> B;
                    END IntersectedAB;
                END Topic;
            END Model.
            """,
            Description: """
                Worked example (RefHB 3.15-51..3.15-61): a JOIN view restricted by WHERE used as the basis of a
                DERIVED FROM association. CHSurface simplified to an enumeration domain so the example parses without
                relying on SURFACE geometry detail not central to the view construct.
                """,
            RefHB: "3.15-49",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        // --- Base-name ("Basissicht") resolution and object-path checking (RefHB 3.15 / 3.5.4) ---

        yield return FullFile(new(
            "View base name and paths resolve",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : TEXT;
                    END Class;

                    VIEW V
                        PROJECTION OF b~Class;
                        WHERE DEFINED(b -> attr);
                        =
                        ATTRIBUTE
                            ALL OF b;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                The base gets a local name (explicit 'b ~' or, when omitted, the viewable's own name). The name is then
                usable to take over attributes (ALL OF) and as the head of object paths (WHERE / derived attributes).
                Both compilers accept.
                """,
            RefHB: "3.15-38",
            RefHB23: "2.15-33",
            AssertOutput: false));

        yield return FullFile(new(
            "View 'ALL OF' references an unknown base",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : TEXT;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            ALL OF NoSuchBase;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.15: 'ALL OF Base' takes over the attributes of a base, so the name must denote a base of the
                view. (Verified: ili2c rejects with "There is no alias ... for any base of VIEW".)
                """,
            ExpectedErrors: ["Could not resolve 'reference 'NoSuchBase' from Model.Topic.V' at 12:23-12:33"],
            RefHB: "3.15-38",
            RefHB23: "2.15-33",
            AssertOutput: false));

        yield return FullFile(new(
            "View object-path head is neither a base nor an attribute of the view",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : TEXT;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            x := other -> attr;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.13-39/-40: an object-path head in a view denotes a base or an attribute of the view. Here
                'other' is neither. (Verified: ili2c rejects with "Name other is not applicable to VIEW".)
                """,
            ExpectedErrors: ["Could not resolve 'other' in 'Model.Topic.V' at 12:21-12:34"],
            RefHB: "3.15-38",
            RefHB23: "2.15-33",
            AssertOutput: false));

        yield return FullFile(new(
            "View derived attribute starts at an attribute taken over with ALL OF",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                            x := attr;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                A path in a view starts at the view object (RefHB 3.13-34): an attribute name means the attribute of
                that object (3.13-40), and 'ALL OF' takes the attributes of a base over into the view (3.15-44). So
                'attr' needs no 'Class ->'.
                """,
            RefHB: "3.13-40",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View constraint starts at an attribute of the view",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            n := Class -> attr;
                        MANDATORY CONSTRAINT n > 5;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                A constraint of a view is formulated over the view object like one of a class over its object (RefHB
                3.13-33), so its path can start at a derived view attribute.
                """,
            RefHB: "3.13-40",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View attributes taken over from joined and renamed bases",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    CLASS Second =
                        sattr : 0 .. 10;
                    END Second;

                    VIEW V
                        JOIN OF B ~ Class, Second;
                        =
                        ATTRIBUTE
                            ALL OF B;
                            ALL OF Second;
                            x := attr;
                            y := sattr;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                Each 'ALL OF' takes over the attributes of one base, whatever its local name (RefHB 3.15-44), so paths
                can start at the attributes of both join bases.
                """,
            RefHB: "3.13-40",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View path starts at a base name taken over from a base view",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V1
                        PROJECTION OF b1 ~ Class;
                        =
                        ATTRIBUTE
                            ALL OF b1;
                    END V1;

                    VIEW V2
                        PROJECTION OF V1;
                        =
                        ATTRIBUTE
                            ALL OF V1;
                            x := b1 -> attr;
                    END V2;
                END Topic;
            END Model.
            """,
            Description: """
                'ALL OF V1' takes over everything V1 declares in its namespace, including its base name 'b1' (RefHB
                3.5.4, 3.15-44). Without the 'ALL OF V1', ili2c rejects 'b1' as not applicable to V2.
                """,
            RefHB: "3.13-40",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View path starts at a base attribute that is not taken over",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            n := Class -> attr;
                        MANDATORY CONSTRAINT attr > 5;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                Without 'ALL OF Class' the attributes of the base are not part of the view, so 'attr' is unknown in V
                and must be written 'Class -> attr' (RefHB 3.13-39, 3.15-44). (Verified: ili2c rejects with "Name attr
                is not applicable to VIEW".)
                """,
            ExpectedErrors: ["Could not resolve 'attr' in 'Model.Topic.V' at 13:33-13:37"],
            RefHB: "3.13-40",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View selection starts at an attribute taken over with ALL OF",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        WHERE attr > 5;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                The selection restricts the objects of the view (RefHB 3.15-41), so like the attributes and constraints
                it is formulated over the view object, and 'attr' is the attribute taken over with 'ALL OF Class'.
                """,
            RefHB: "3.15-41",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: """
                ili2c resolves names in the order of declaration and the selection precedes the ATTRIBUTE block, so it
                reports "Name attr is not applicable to VIEW"; the reference manual defines no such order, the view's
                attributes are known in the whole view.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "View declares two bases with the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : TEXT;
                    END Class;

                    VIEW V
                        JOIN OF Class, Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                Base names must be unique within the view. A JOIN over the same class twice without an explicit alias
                yields the same implicit base name 'Class' for both. (Verified: ili2c rejects with "The name ... can not
                be an alias for ... at the same time".)
                """,
            ExpectedErrors: ["Compile error at 8:13-8:14 An element with name Class already exists in the scope V."],
            RefHB: "3.5.4",
            RefHB23: "2.5.4",
            AssertOutput: false));

        yield return FullFile(new(
            "View base viewable in another topic requires a dependency",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC TopicA =
                    CLASS Class =
                        attr : TEXT;
                    END Class;
                END TopicA;
                TOPIC TopicB =
                    VIEW V
                        PROJECTION OF Model.TopicA.Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                    END V;
                END TopicB;
            END Model.
            """,
            Description: """
                RefHB 3.15: a base viewable in another topic requires a topic dependency (like a cross-topic role or
                reference). Here TopicB's view is formed over TopicA.Class without a DEPENDS ON.
                (Verified: ili2c rejects with "This reference to a viewable requires a topic dependency".)
                """,
            ExpectedErrors: ["Type check error in 'Model.TopicB.V' at 9:8-14:14: the base viewable 'Class' is in topic 'TopicA' and requires a topic dependency."],
            RefHB: "3.15-38",
            RefHB23: "2.15-33",
            AssertOutput: false));

        yield return Rule(new(
            "View attribute derived by a comparison expression is rejected",
            "VIEW V PROJECTION OF base~Class; = ATTRIBUTE NewAttr := base->Attr > 5; END V;",
            Description: """
                In RefHB 2.3 a derived view attribute is 'Attribute-Name Properties := Factor' (2.15-41; Factor 2.13-26), so
                a comparison may not stand after ':='. RefHB 2.4 allows an expression (3.15-6).
                """,
            ExpectedErrors: ["An expression other than a factor after ':=' is not available in INTERLIS 2.3 at 1:56-1:70."],
            RefHB: "3.15-6",
            RefHB23: "2.15-41",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "View over a class of the extended base topic needs no dependency",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Base =
                    CLASS Class =
                        attr : TEXT;
                    END Class;
                END Base;
                TOPIC Extended EXTENDS Base =
                    VIEW V
                        PROJECTION OF Model.Base.Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                    END V;
                END Extended;
            END Model.
            """,
            Description: """
                An extending topic inherits all names of its base topic (RefHB 3.5.4-11), so a view formed over a class
                of the base topic stays within the topic; only a viewable of a foreign topic needs DEPENDS ON
                (RefHB 3.5.2-17).
                """,
            RefHB: "3.5.4-11",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "View derived attribute with an arithmetic expression",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                            newAttr := attr + 1;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.15-6: a derived view attribute is 'Attribute-Name Properties := Expression' (RefHB 2.3 2.15-41
                allowed only a Factor), so the arithmetic over the attribute taken over with 'ALL OF Class' is accepted.
                """,
            RefHB: "3.15-6",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "we accept an expression after ':=' as RefHB 2.4 3.15-6 defines it ('Attribute-Name Properties := Expression'), ili2c 5.6.8 still parses only a factor there (the RefHB 2.3 2.15-41 rule) and rejects every operator",
            AssertOutput: false));

        yield return FullFile(new(
            "View derived attribute with an arithmetic expression is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : 0 .. 10;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            ALL OF Class;
                            newAttr := Class -> attr + 1;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                In RefHB 2.3 a derived view attribute is 'Attribute-Name Properties := Factor' (2.15-41; Factor 2.13-26),
                and '+' is no operator of a 2.3 expression (2.13-4), so both errors are reported. RefHB 2.4 allows the
                expression (3.15-6).
                """,
            ExpectedErrors:
            [
                "An expression other than a factor after ':=' is not available in INTERLIS 2.3 at 13:27-13:44.",
                "The operator '+' is not available in INTERLIS 2.3 at 13:41-13:42.",
            ],
            RefHB: "3.15-6",
            RefHB23: "2.15-41",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "View with a plain non-derived attribute",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        attr : TEXT;
                    END Class;

                    VIEW V
                        PROJECTION OF Class;
                        =
                        ATTRIBUTE
                            extra : TEXT;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                A plain (non-derived) attribute in a view: the RefHB 3.15 grammar admits a bare AttributeDef among the
                ViewAttributes, and both compilers accept it. Kept as a boundary case: our base-name/path checks stay
                silent here (there is no path and no base collision).
                """,
            RefHB: "3.15-38",
            RefHB23: "2.15-33",
            AssertOutput: false));

        yield return FullFile(new(
            "View extending itself",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    VIEW V EXTENDS V =
                        ATTRIBUTE
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                A circular EXTENDS chain makes the view transitively its own base (ili2c rejects the model too: its
                single-pass name resolution can not even resolve the self-reference).
                """,
            RefHB: "3.15-4",
            RefHB23: "2.15-4",
            ExpectedErrors: ["Type check error in 'Model.Topic.V' at 4:8-6:14: the view transitively EXTENDS itself."],
            AssertOutput: false));

    }

    private static string Wrap(string fragment) => $"""
        MODEL Model AT "http://example.com" VERSION "1.0.0" =
            TOPIC Topic =
                {fragment}
            END Topic;
        END Model.
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(ViewTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadViewDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitViewDef(p.viewDef()));
    }
}
