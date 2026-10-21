using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class ClassTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Class with single property set",
            """
            CLASS A (ABSTRACT) =
            END A;
            """,
            RefHB: "3.2.5-6",
            RefHB23: "2.2.5-7",
            Expected: new ClassDef
            {
                Name = "A",
                NameLocations = { new RangePosition(0, 6, 0, 7), new RangePosition(1, 4, 1, 5) },
                Properties = { Property.Abstract },
            }));

        yield return Rule(new(
            "Class with multiple property set",
            """
            CLASS A (EXTENDED, FINAL) =
            END A;
            """,
            RefHB: "3.2.5-6",
            RefHB23: "2.2.5-7",
            Expected: new ClassDef
            {
                Name = "A",
                NameLocations = { new RangePosition(0, 6, 0, 7), new RangePosition(1, 4, 1, 5) },
                Properties = { Property.Extended, Property.Final },
            }));

        // Cases that need multiple definitions, cross-topic extension or model level placement
        // cannot be parsed with the classDef rule, they are only used for the compiler comparison.
        yield return FullFile(new(
            "Multiple classes in a topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassA =
                    END ClassA;
                    CLASS ClassB =
                    END ClassB;
                END Topic;
            END Model.
            """,
            RefHB: "3.5.3",
            RefHB23: "2.5.3",
            AssertOutput: false));

        yield return Rule(new(
            "Class definition",
            """
            CLASS Test =
            END Test;
            """,
            RefHB: "3.5.3-1",
            RefHB23: "2.5.3-1",
            Expected: new ClassDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 10),
                    new RangePosition(1, 4, 1, 8)
                },
            }));

        yield return FullFile(new(
            "Class extends another class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseClass =
                    END BaseClass;
                    CLASS SubClass EXTENDS BaseClass =
                    END SubClass;
                END Topic;
            END Model.
            """,
            RefHB: "3.5.3-1",
            RefHB23: "2.5.3-1",
            AssertOutput: false));

        yield return FullFile(new(
            "Class extends final class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseClass (FINAL) =
                    END BaseClass;
                    CLASS SubClass EXTENDS BaseClass =
                    END SubClass;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.Topic.SubClass' at 6:8-7:21: can not extend 'Model.Topic.BaseClass' because it is declared FINAL."],
            RefHB: "3.5.3-1",
            RefHB23: "2.5.3-1",
            AssertOutput: false));

        yield return FullFile(new(
            "Class at model level",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                CLASS ClassName =
                END ClassName;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.ClassName' at 3:4-4:18: must be declared ABSTRACT because it is not part of a topic."],
            RefHB: "3.5.3-1",
            RefHB23: "2.5.3-1",
            AssertOutput: false));

        yield return Rule(new(
            "Class with OID AS",
            """
            CLASS ClassName =
                OID AS INTERLIS.UUIDOID;
            END ClassName;
            """,
            RefHB: "3.5.3-2",
            RefHB23: "2.5.3-2",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(2, 4, 2, 13)
                },
                OidType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("UUIDOID") } },
            }));

        yield return Rule(new(
            "Class with NO OID",
            """
            CLASS ClassName =
                NO OID;
            END ClassName;
            """,
            RefHB: "3.5.3-2",
            RefHB23: "2.5.3-2",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(2, 4, 2, 13)
                },
                OidType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("NOOID") } },
            }));

        yield return FullFile(new(
            "Reference to class with no oid",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    OID AS INTERLIS.UUIDOID;
                    CLASS ClassNoId =
                        NO OID;
                    END ClassNoId;
                    CLASS Other =
                        Attr : REFERENCE TO ClassNoId;
                    END Other;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.Topic.Other -> Attr' at 9:12-9:42: can not reference 'ClassNoId' because it has no stable object identification (NO OID)."],
            Ili2cDivergenceReason: """
                ili2c accepts references to classes declared with NO OID; RefHB 3.5.3-2 states such references can
                not be defined, so we reject.
                """,
            RefHB: "3.5.3-2",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        const string noOidExtendedWithAnyOid = """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic (ABSTRACT) =
                    CLASS BaseClass =
                        NO OID;
                    END BaseClass;
                    CLASS SubClass (ABSTRACT) EXTENDS BaseClass =
                        OID AS INTERLIS.ANYOID;
                    END SubClass;
                END Topic;
            END Model.
            """;

        yield return FullFile(new(
            "Extend No OID with ANYOID",
            noOidExtendedWithAnyOid,
            ExpectedErrors: [],
            RefHB: "3.5.3-2",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Extend No OID with ANYOID is rejected",
            noOidExtendedWithAnyOid,
            Description: """
                RefHB 2.3 2.5.3-2 allows only one replacement of an inherited OID definition, "dass ein geerbtes ANY durch
                eine konkrete Definition ersetzt wird"; the step from NO OID to ANY is new in RefHB 2.4 3.5.3-2.
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.SubClass' at 7:8-9:21: the inherited NO OID can not be replaced by 'ANYOID' in INTERLIS 2.3."],
            RefHB23: "2.5.3-2",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: "ili2c does not check OID redefinitions; RefHB 2.3 2.5.3-2 allows replacing only an inherited ANY, so we reject the replacement of NO OID.",
            AssertOutput: false));

        yield return FullFile(new(
            "Extend ANYOID with concrete OID definition",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseClass (ABSTRACT) =
                        OID AS INTERLIS.ANYOID;
                    END BaseClass;
                    CLASS SubClass EXTENDS BaseClass =
                        OID AS INTERLIS.STANDARDOID;
                    END SubClass;
                END Topic;
            END Model.
            """,
            Description: "RefHB 2.3 2.5.3-2 allows the same replacement: \"ausser dass ein geerbtes ANY durch eine konkrete Definition ersetzt wird\".",
            ExpectedErrors: [],
            RefHB: "3.5.3-2",
            RefHB23: "2.5.3-2",
            AssertOutput: false));

        yield return FullFile(new(
            "Extend ANYOID with NO OID",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseClass (ABSTRACT) =
                        OID AS INTERLIS.ANYOID;
                    END BaseClass;
                    CLASS SubClass EXTENDS BaseClass =
                        NO OID;
                    END SubClass;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.Topic.SubClass' at 7:8-9:21: the inherited OID definition 'ANYOID' can not be replaced by NO OID."],
            Ili2cDivergenceReason: """
                ili2c does not check OID redefinitions; RefHB 3.5.3-2 (RefHB 2.3 2.5.3-2) states an inherited
                ANYOID can not be replaced by NO OID, so we reject.
                """,
            RefHB: "3.5.3-2",
            RefHB23: "2.5.3-2",
            AssertOutput: false));

        yield return Rule(new(
            "Class with consistency constraint",
            """
            CLASS Test =
                MANDATORY CONSTRAINT TRUE;
            END Test;
            """,
            RefHB: "3.5.3-3",
            RefHB23: "2.5.3-3",
            Expected: new ClassDef
            {
                Name = "Test",
                NameLocations = { new RangePosition(0, 6, 0, 10), new RangePosition(2, 4, 2, 8) },
                Constraints =
                {
                    new MandatoryConstraint
                    {
                        NameIndex = 1,
                        Condition = new PathExpression
                        {
                            Reference = new Reference<IInterlisDefinition> { Path =
                            {
                                new("TRUE"),
                            } },
                        },
                        SourceRange = new RangePosition(1, 4, 1, 30),
                    },
                },
            }));

        yield return Rule(new(
            "Empty structure definition",
            """
            STRUCTURE StructureName =
            END StructureName;
            """,
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-4",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(1, 4, 1, 17)
                },
                IsStructure = true,
            }));

        yield return Rule(new(
            "Structure with OID (invalid)",
            """
            STRUCTURE StructureName =
                OID AS INTERLIS.UUIDOID;
            END StructureName;
            """,
            ExpectedErrors: ["Compile error at 2:4-2:7 Structure 'StructureName' cannot have an OID definition."],
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-11",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(2, 4, 2, 17)
                },
                IsStructure = true,
                OidType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("UUIDOID") } },
            },
            Ili2cDivergenceReason: "RefHB 3.5.3-12 (StructureDef) has no OID clause (only ClassDef 3.5.3-10 does), so we reject this; ili2c leniently accepts it"));

        yield return Rule(new(
            "Structure with NO OID (invalid)",
            """
            STRUCTURE StructureName =
                NO OID;
            END StructureName;
            """,
            ExpectedErrors: ["Compile error at 2:7-2:10 Structure 'StructureName' cannot have an OID definition."],
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-11",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(2, 4, 2, 17)
                },
                IsStructure = true,
                OidType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("NOOID") } },
            },
            Ili2cDivergenceReason: "RefHB 3.5.3-12 (StructureDef) has no OID clause (only ClassDef 3.5.3-10 does), so we reject this; ili2c leniently accepts it"));

        yield return FullFile(new(
            "Structure extends another structure",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    STRUCTURE BaseStructure =
                    END BaseStructure;
                    STRUCTURE SubStructure EXTENDS BaseStructure =
                    END SubStructure;
                END Topic;
            END Model.
            """,
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-4",
            AssertOutput: false));

        yield return FullFile(new(
            "Class extends a structure",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    STRUCTURE BaseStructure =
                    END BaseStructure;
                    CLASS SubClass EXTENDS BaseStructure =
                    END SubClass;
                END Topic;
            END Model.
            """,
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-10",
            AssertOutput: false));

        yield return FullFile(new(
            "Structure extends a class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS BaseClass =
                    END BaseClass;
                    STRUCTURE SubStructure EXTENDS BaseClass =
                    END SubStructure;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.Topic.SubStructure' at 6:8-7:25: a structure can not extend a class."],
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-11",
            AssertOutput: false));

        yield return FullFile(new(
            "Structure at model level",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE StructureName =
                END StructureName;
            END Model.
            """,
            RefHB: "3.5.3-4",
            RefHB23: "2.5.3-4",
            AssertOutput: false));

        yield return Rule(new(
            "Missing abstract property",
            """
            CLASS ClassName =
                Attr (ABSTRACT) : NUMERIC;
            END ClassName;
            """,
            RefHB: "3.5.3-6",
            RefHB23: "2.5.3-6",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(2, 4, 2, 13)
                },
                Content =
                {
                    {
                        "Attr",
                        new AttributeDef
                        {
                            Name = "Attr",
                            NameLocations = { new RangePosition(1, 4, 1, 8) },
                            TypeDef = new NumericType { Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(1, 22, 1, 29) },
                            Properties = { Property.Abstract },
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Final class",
            """
            CLASS ClassName (FINAL) =
            END ClassName;
            """,
            RefHB: "3.5.3-6",
            RefHB23: "2.5.3-6",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(1, 4, 1, 13)
                },
                Properties = { Property.Final },
            }));

        yield return Rule(new(
            "Class with conflicting properties ABSTRACT and FINAL",
            """
            CLASS ClassName (ABSTRACT, FINAL) =
            END ClassName;
            """,
            RefHB: "3.5.3-6",
            RefHB23: "2.5.3-6",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(1, 4, 1, 13)
                },
                Properties = { Property.Abstract, Property.Final },
            }));

        yield return Rule(new(
            "Class with invalid property GENERIC",
            """
            CLASS ClassName (GENERIC) =
            END ClassName;
            """,
            ExpectedErrors: ["Compile error at 1:17-1:24 Property 'GENERIC' is not one of the allowed properties ('ABSTRACT', 'EXTENDED', 'FINAL')."],
            RefHB: "3.5.3-6",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(1, 4, 1, 13)
                },
                Properties = { Property.Generic },
            }));

        yield return Rule(new(
            "Abstract structure",
            """
            STRUCTURE StructureName (ABSTRACT) =
            END StructureName;
            """,
            RefHB: "3.5.3-6",
            RefHB23: "2.5.3-6",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(1, 4, 1, 17)
                },
                IsStructure = true,
                Properties = { Property.Abstract },
            }));

        yield return Rule(new(
            "Final structure",
            """
            STRUCTURE StructureName (FINAL) =
            END StructureName;
            """,
            RefHB: "3.5.3-6",
            RefHB23: "2.5.3-6",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(1, 4, 1, 17)
                },
                IsStructure = true,
                Properties = { Property.Final },
            }));

        yield return FullFile(new(
            "Extended class in extended topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC BaseTopic (ABSTRACT) =
                    CLASS BaseClass (ABSTRACT) =
                        Attr : TEXT*20;
                    END BaseClass;
                END BaseTopic;
                TOPIC SubTopic EXTENDS BaseTopic =
                    CLASS BaseClass (EXTENDED) =
                        Attr (EXTENDED) : MANDATORY TEXT*10;
                    END BaseClass;
                END SubTopic;
            END Model.
            """,
            RefHB: "3.5.3-8",
            RefHB23: "2.5.3-8",
            AssertOutput: false));

        yield return FullFile(new(
            "Extended and extends from the same baseclass",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC BaseTopic (ABSTRACT) =
                    CLASS BaseClass (ABSTRACT) =
                        Attr : TEXT*20;
                    END BaseClass;
                END BaseTopic;
                TOPIC SubTopic EXTENDS BaseTopic =
                    CLASS BaseClass (EXTENDED) =
                        Attr (EXTENDED) : MANDATORY TEXT*10;
                    END BaseClass;
                    CLASS SubClass EXTENDS Model.BaseTopic.BaseClass =
                        Attr (EXTENDED) : MANDATORY TEXT*5;
                    END SubClass;
                END SubTopic;
            END Model.
            """,
            RefHB: "3.5.3-8",
            RefHB23: "2.5.3-8",
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB 3.5.3-8 extension rules: we accept this EXTENDED/EXTENDS combination, ili2c rejects it"));

        yield return FullFile(new(
            "Extended and extends in baseclass",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC BaseTopic (ABSTRACT) =
                    CLASS BaseClass (ABSTRACT) =
                        Attr : TEXT*20;
                    END BaseClass;
                    CLASS SubClass EXTENDS BaseClass =
                        Attr (EXTENDED) : MANDATORY TEXT*5;
                    END SubClass;
                END BaseTopic;
                TOPIC SubTopic EXTENDS BaseTopic =
                    CLASS BaseClass (EXTENDED) =
                        Attr (EXTENDED) : MANDATORY TEXT*10;
                    END BaseClass;
                END SubTopic;
            END Model.
            """,
            RefHB: "3.5.3-8",
            RefHB23: "2.5.3-8",
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB 3.5.3-8 extension rules: we accept this EXTENDED/EXTENDS combination, ili2c rejects it"));

        yield return FullFile(new(
            "Extended and Extends on a class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC BaseTopic (ABSTRACT) =
                    CLASS BaseClass (ABSTRACT) =
                    END BaseClass;
                END BaseTopic;
                TOPIC SubTopic EXTENDS BaseTopic =
                    CLASS BaseClass (EXTENDED) EXTENDS Model.BaseTopic.BaseClass =
                    END BaseClass;
                END SubTopic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.SubTopic.BaseClass' at 8:8-9:22: can not use both EXTENDED and EXTENDS."],
            RefHB: "3.5.3-8",
            RefHB23: "2.5.3-8",
            AssertOutput: false));

        yield return Rule(new(
            "Class definition complete",
            """
            !!@ key=value
            /** Doc-Comment */
            CLASS Test_A (ABSTRACT, EXTENDED) EXTENDS Test_B =
                OID AS INTERLIS.UUIDOID;
            END Test_A;
            """,
            RefHB: "3.5.3-10",
            RefHB23: "2.5.3-10",
            Expected: new ClassDef
            {
                Name = "Test_A",
                NameLocations =
                {
                    new RangePosition(2, 6, 2, 12),
                    new RangePosition(4, 4, 4, 10)
                },
                DocComments = { "/** Doc-Comment */" },
                MetaAttributes = { { "key", "value" } },
                Extends = new Reference<ClassDef> { Path = { new("Test_B") } },
                OidType = new Reference<DomainDef> { Path = { new("INTERLIS"), new("UUIDOID") } },
                Properties = { Property.Abstract, Property.Extended },
            }));

        yield return Rule(new(
            "Class with mismatched end name",
            """
            CLASS ClassName =
            END WrongName;
            """,
            ExpectedErrors: ["Compile error at 2:4-2:13 Start name 'ClassName' and end name 'WrongName' do not match."],
            RefHB: "3.5.3-10",
            RefHB23: "2.5.3-10",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(1, 4, 1, 13)
                },
            }));

        yield return Rule(new(
            "Structure with attributes",
            """
            STRUCTURE Test =
                Attr : MANDATORY TEXT*12;
                Other : 0 .. 100;
            END Test;
            """,
            RefHB: "3.5.3-11",
            RefHB23: "2.5.3-11",
            Expected: new ClassDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 14),
                    new RangePosition(3, 4, 3, 8)
                },
                IsStructure = true,
                Content =
                {
                    {
                        "Attr",
                        new AttributeDef
                        {
                            Name = "Attr",
                            NameLocations = { new RangePosition(1, 4, 1, 8) },
                            TypeDef = new TextType { Length = 12, Cardinality = new Cardinality { Min = 1, Max = 1 }, SourceRange = new RangePosition(1, 21, 1, 28) }
                        }
                    },
                    {
                        "Other",
                        new AttributeDef
                        {
                            Name = "Other",
                            NameLocations = { new RangePosition(2, 4, 2, 9) },
                            TypeDef = new DecimalType { Min = 0, Max = 100, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(2, 12, 2, 20) }
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Structure with mismatched end name",
            """
            STRUCTURE StructureName =
            END WrongName;
            """,
            ExpectedErrors: ["Compile error at 2:4-2:13 Start name 'StructureName' and end name 'WrongName' do not match."],
            RefHB: "3.5.3-11",
            RefHB23: "2.5.3-11",
            Expected: new ClassDef
            {
                Name = "StructureName",
                NameLocations =
                {
                    new RangePosition(0, 10, 0, 23),
                    new RangePosition(1, 4, 1, 13)
                },
                IsStructure = true,
            }));

        yield return Rule(new(
            "Class with attributes",
            """
            CLASS Test =
                Attr : MANDATORY TEXT*12;
                Other : 0 .. 100;
            END Test;
            """,
            RefHB: "3.5.3-12",
            RefHB23: "2.5.3-12",
            Expected: new ClassDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 10),
                    new RangePosition(3, 4, 3, 8)
                },
                Content =
                {
                    {
                        "Attr",
                        new AttributeDef
                        {
                            Name = "Attr",
                            NameLocations = { new RangePosition(1, 4, 1, 8) },
                            TypeDef = new TextType { Length = 12, Cardinality = new Cardinality { Min = 1, Max = 1 }, SourceRange = new RangePosition(1, 21, 1, 28) }
                        }
                    },
                    {
                        "Other",
                        new AttributeDef
                        {
                            Name = "Other",
                            NameLocations = { new RangePosition(2, 4, 2, 9) },
                            TypeDef = new DecimalType { Min = 0, Max = 100, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(2, 12, 2, 20) }
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Class with ATTRIBUTE keyword",
            """
            CLASS ClassName =
            ATTRIBUTE
                Attr : TEXT*20;
            END ClassName;
            """,
            RefHB: "3.5.3-12",
            RefHB23: "2.5.3-12",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(3, 4, 3, 13)
                },
                Content =
                {
                    {
                        "Attr",
                        new AttributeDef
                        {
                            Name = "Attr",
                            NameLocations = { new RangePosition(2, 4, 2, 8) },
                            TypeDef = new TextType { Length = 20, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(2, 11, 2, 18) }
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Class with parameter",
            """
            CLASS ClassName =
                PARAMETER
                    Scale : 1 .. 1000;
            END ClassName;
            """,
            RefHB: "3.5.3-12",
            RefHB23: "2.5.3-12",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(3, 4, 3, 13)
                },
                Content =
                {
                    {
                        "Scale",
                        new ParameterDef
                        {
                            Name = "Scale",
                            NameLocations = { new RangePosition(2, 8, 2, 13) },
                            TypeDef = new DecimalType { Min = 1, Max = 1000, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(2, 16, 2, 25) },
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Class with multiple parameters",
            """
            CLASS ClassName =
                PARAMETER
                    ParamA : 0 .. 100;
                    ParamB : 0 .. 100;
            END ClassName;
            """,
            RefHB: "3.5.3-12",
            RefHB23: "2.5.3-12",
            Expected: new ClassDef
            {
                Name = "ClassName",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 15),
                    new RangePosition(4, 4, 4, 13)
                },
                Content =
                {
                    {
                        "ParamA",
                        new ParameterDef
                        {
                            Name = "ParamA",
                            NameLocations = { new RangePosition(2, 8, 2, 14) },
                            TypeDef = new DecimalType { Min = 0, Max = 100, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(2, 17, 2, 25) },
                        }
                    },
                    {
                        "ParamB",
                        new ParameterDef
                        {
                            Name = "ParamB",
                            NameLocations = { new RangePosition(3, 8, 3, 14) },
                            TypeDef = new DecimalType { Min = 0, Max = 100, Precision = 0, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(3, 17, 3, 25) },
                        }
                    },
                }
            }));

        yield return Rule(new(
            "Class extends qualified class reference",
            """
            CLASS SubClass EXTENDS Other.Topic.Base =
            END SubClass;
            """,
            RefHB: "3.5.3-13",
            RefHB23: "2.5.3-13",
            Expected: new ClassDef
            {
                Name = "SubClass",
                NameLocations = { new RangePosition(0, 6, 0, 14), new RangePosition(1, 4, 1, 12) },
                Extends = new Reference<ClassDef> { Path = { new("Other"), new("Topic"), new("Base") } },
            }));

        yield return Rule(new(
            "Structure extends qualified structure reference",
            """
            STRUCTURE Sub EXTENDS Other.Topic.Base =
            END Sub;
            """,
            RefHB: "3.5.3-14",
            RefHB23: "2.5.3-14",
            Expected: new ClassDef
            {
                Name = "Sub",
                NameLocations = { new RangePosition(0, 10, 0, 13), new RangePosition(1, 4, 1, 7) },
                Extends = new Reference<ClassDef> { Path = { new("Other"), new("Topic"), new("Base") } },
                IsStructure = true,
            }));

        yield return Rule(new(
            "Class extends nonexistent class",
            """
            CLASS SubClass EXTENDS NonExistent =
            END SubClass;
            """,
            RefHB: "3.5.3-15",
            RefHB23: "2.5.3-15",
            Expected: new ClassDef
            {
                Name = "SubClass",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 14),
                    new RangePosition(1, 4, 1, 12)
                },
                Extends = new Reference<ClassDef> { Path = { new("NonExistent") } },
            }));

        yield return FullFile(new(
            "Class and structure extending themselves",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE S EXTENDS S =
                END S;
                TOPIC Topic =
                    CLASS A EXTENDS A =
                    END A;
                END Topic;
            END Model.
            """,
            Description: """
                A circular EXTENDS chain makes the definition transitively its own base — it extends nothing and
                every walk along its base chain would loop (ili2c rejects the models too: its single-pass name
                resolution can not even resolve the self-reference).
                """,
            RefHB: "3.5.3-13",
            RefHB23: "2.5.3-13",
            ExpectedErrors:
            [
                "Type check error in 'Model.S' at 3:4-4:10: the structure transitively EXTENDS itself.",
                "Type check error in 'Model.Topic.A' at 6:8-7:14: the class transitively EXTENDS itself.",
            ],
            AssertOutput: false));


        const string oidLadder = """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                        NO OID;
                    END A;
                    CLASS B (ABSTRACT) EXTENDS A =
                        OID AS INTERLIS.ANYOID;
                    END B;
                    CLASS C EXTENDS B =
                        OID AS INTERLIS.STANDARDOID;
                    END C;
                    CLASS D EXTENDS C =
                        OID AS INTERLIS.STANDARDOID;
                    END D;
                END Topic;
            END Model.
            """;

        yield return FullFile(new(
            "OID definitions concretized along the predefined ladder",
            oidLadder,
            Description: """
                RefHB 3.5.3-2: an inherited NO OID may be replaced by ANYOID and an inherited ANYOID by a concrete
                definition — the ladder is the predefined domain hierarchy NOOID <- ANYOID <- STANDARDOID
                (RefHB 3.8.9-6/-8), and repeating an inherited definition unchanged is no replacement at all.
                """,
            RefHB: "3.5.3-2",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "OID definitions concretized from NO OID are rejected",
            oidLadder,
            Description: """
                In RefHB 2.3 an inherited NO OID stays (2.5.3-2 allows replacing only an inherited ANY), so 'B' may not
                assign ANYOID; replacing the ANYOID of 'B' by STANDARDOID and repeating it are fine.
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.B' at 7:8-9:14: the inherited NO OID can not be replaced by 'ANYOID' in INTERLIS 2.3."],
            RefHB23: "2.5.3-2",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: "ili2c does not check OID redefinitions; RefHB 2.3 2.5.3-2 allows replacing only an inherited ANY, so we reject the replacement of NO OID.",
            AssertOutput: false));

        yield return FullFile(new(
            "OID definitions replaced against the predefined ladder",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        OID AS INTERLIS.STANDARDOID;
                    END C;
                    CLASS D EXTENDS C =
                        OID AS INTERLIS.I32OID;
                    END D;
                END Topic;
            END Model.
            """,
            Description: """
                A concrete OID definition can not be replaced by a different concrete one — I32OID does not extend
                the inherited STANDARDOID. RefHB 2.3 2.5.3-2 allows only an inherited ANY to be replaced.
                """,
            RefHB: "3.5.3-2",
            RefHB23: "2.5.3-2",
            ExpectedErrors: ["Type check error in 'Model.Topic.D' at 7:8-9:14: the inherited OID definition 'STANDARDOID' is concrete and can not be changed."],
            Ili2cDivergenceReason: """
                ili2c does not check OID redefinitions at all; RefHB 3.5.3-2 (RefHB 2.3 2.5.3-2) and 3.8.9-13 only
                allow replacing an inherited definition by an extension of it, so we reject.
                """,
            AssertOutput: false));


        yield return FullFile(new(
            "Concrete class with an open OID definition",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                        OID AS INTERLIS.ANYOID;
                    END A;
                END Topic;
            END Model.
            """,
            Description: """
                An ANYOID assignment declares that identifications are expected while their exact definition is
                still open — only an abstract class can leave that undecided (RefHB 3.8.9-14, RefHB 2.3 2.8.9-7). NO OID
                needs no abstractness: it declares the identification unstable, not undecided. The rule reads the
                OID state, so it holds for the concrete 'ANYOID = OID ANY' of RefHB 2.3 Anhang A-7 as well.
                """,
            RefHB: "3.8.9-14",
            RefHB23: "2.8.9-7",
            ExpectedErrors: ["Type check error in 'Model.Topic.A' at 4:8-6:14: must be declared ABSTRACT because its OID definition 'ANYOID' is still open."],
            Ili2cDivergenceReason: """
                ili2c accepts ANYOID assignments on concrete classes and topics in both versions; RefHB 3.8.9-14 and
                RefHB 2.3 2.8.9-7 reserve ANYOID for abstract topics and classes (otherwise it is only usable as an
                attribute value range), so we reject.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "ANYOID as an attribute value range of a concrete class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Link =
                        Other : INTERLIS.ANYOID;
                    END Link;
                END Topic;
            END Model.
            """,
            Description: """
                Outside an abstract topic or class ANYOID "kann nur als Wertebereich von Attributen verwendet werden";
                the attribute value then carries the concrete OID value range as well (RefHB 2.3 2.8.9-7). In 2.3
                ANYOID is a concrete domain (RefHB 2.3 Anhang A-7). RefHB 2.4 3.8.9-14 has the same sentence, but
                declares ANYOID ABSTRACT (Anhang A-7), and our compiler applies the rule for abstract domains to it, so
                the 2.4 row is still missing (an open 2.4 question, not a version difference).
                """,
            RefHB23: "2.8.9-7",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c 2.3 rejects the attribute ("DomainDef ANYOID is abstract"), although RefHB 2.3 Anhang A-7 declares
                ANYOID = OID ANY without ABSTRACT and 2.8.9-7 allows it as an attribute value range, so we accept.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Written NOOID assignment",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                        OID AS INTERLIS.NOOID;
                    END A;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 2.4 Anhang A-7 declares NOOID (RefHB 3.8.9-6), so it can be assigned like any OID domain; it
                means the same as NO OID.
                """,
            RefHB: "3.8.9-6",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: """
                ili2c's predefined model does not contain the NOOID domain RefHB 2.4 Anhang A-7 declares, so it
                rejects the reference; we accept it.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Written NOOID assignment is unknown",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                        OID AS INTERLIS.NOOID;
                    END A;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 2.3 Anhang A-7 (2.8.9-6) declares no NOOID; INTERLIS 2.3 has only the keyword NO OID
                (RefHB 2.3 2.5.3-2), which still works (see "Class with NO OID").
                """,
            RefHB23: "2.8.9-6",
            Versions: [InterlisLanguage.Interlis23],
            ExpectedErrors: ["Could not resolve 'reference 'INTERLIS.NOOID' from Model.Topic' at 5:19-5:33"],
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
        => ComparisonRows(nameof(ClassTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadClassDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitClassDef(p.classDef()));
    }
}
