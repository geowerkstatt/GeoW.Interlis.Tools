using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class ConstraintTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Set constraint worked example with WHERE and areAreas",
            "SET CONSTRAINT WHERE Art == #a: areAreas(ALL, UNDEFINED, >> Geometrie);",
            RefHB: "3.12-20",
            RefHB23: "2.12-18",
            Expected: new SetConstraint
            {
                Where = new ComparisonExpression
                {
                    Operator = ComparisonExpression.ComparisonOperator.Equal,
                    FirstOperand = new PathExpression
                    {
                        Reference = new Reference<IInterlisDefinition> { Path = { new("Art") } },
                    },
                    SecondOperand = new EnumerationConstant
                    {
                        Path = { new("a") },
                    },
                },
                Condition = new FunctionCall
                {
                    FunctionDef = new Reference<FunctionDef> { Path = { new("areAreas") } },
                    Arguments = {
                        new AllExpression
                        {
                        },
                        new UndefinedConstant
                        {
                        },
                        new AttributePathConstant
                        {
                            Attribute = new Reference<AttributeDef> { Path = { new("Geometrie") } },
                        },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 71),
            }));

        yield return Rule(new(
            "Set constraint worked example with reference path argument",
            "SET CONSTRAINT areAreas(ALL, >> Flaechen, >> F->Geometrie);",
            RefHB: "3.12-25",
            RefHB23: "2.12-20",
            Expected: new SetConstraint
            {
                Condition = new FunctionCall
                {
                    FunctionDef = new Reference<FunctionDef> { Path = { new("areAreas") } },
                    Arguments = {
                        new AllExpression
                        {
                        },
                        new AttributePathConstant
                        {
                            Attribute = new Reference<AttributeDef> { Path = { new("Flaechen") } },
                        },
                        new AttributePathConstant
                        {
                            Attribute = new Reference<AttributeDef> { Path = { new("F"), new("Geometrie") } },
                        },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 59),
            }));

        yield return Rule(new(
            "Mandatory constraint",
            "MANDATORY CONSTRAINT Check: 5 > 0;",
            RefHB: "3.12-32",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new MandatoryConstraint
            {
                Name = "Check",
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 5 }, SecondOperand = new NumericConstant { Value = 0 } },
                SourceRange = new RangePosition(0, 0, 0, 34),
            }));

        yield return Rule(new(
            "Named mandatory constraint is rejected",
            "MANDATORY CONSTRAINT Check: 5 > 0;",
            Description: "The MandatoryConstraint of RefHB 2.3 has no Constraint-Name (2.12-27); RefHB 2.4 added it (3.12-32).",
            ExpectedErrors: ["A constraint name is not available in INTERLIS 2.3 at 1:21-1:27."],
            RefHB: "3.12-32",
            RefHB23: "2.12-27",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Unnamed mandatory constraint",
            "MANDATORY CONSTRAINT 5 > 0;",
            RefHB: "3.12-32",
            RefHB23: "2.12-27",
            Expected: new MandatoryConstraint
            {
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 5 }, SecondOperand = new NumericConstant { Value = 0 } },
                SourceRange = new RangePosition(0, 0, 0, 27),
            }));

        yield return FullFile(new(
            "Constraints inside a class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        MANDATORY CONSTRAINT Value > 0;
                        UNIQUE Value;
                    END C;
                END Topic;
            END Model.
            """,
            RefHB: "3.12-32",
            RefHB23: "2.12-27",
            AssertOutput: false));

        yield return FullFile(new(
            "Comparison with an enumeration node is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Status = (in_Kraft (vorbehaltlos, nicht_vorbehaltlos), laufende_Aenderung);
                TOPIC Topic =
                    CLASS C =
                        Rechtsstatus : Status;
                        MANDATORY CONSTRAINT Rechtsstatus == #in_Kraft;
                    END C;
                END Topic;
            END Model.
            """,
            Description: "Only the leaves of an enumeration are values, not its nodes (RefHB 3.8.2-1); equality is exact (RefHB 3.13-14).",
            ExpectedErrors: ["Type check error in 'Model.Topic.C.Constraint1' at 8:49-8:58: '#in_Kraft' is a node of the enumeration, not a value; isEnumSubVal compares with its sub-values."],
            RefHB: "3.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Comparison with an unknown enumeration value is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Status = (in_Kraft (vorbehaltlos, nicht_vorbehaltlos), laufende_Aenderung);
                TOPIC Topic =
                    CLASS C =
                        Rechtsstatus : Status;
                        MANDATORY CONSTRAINT Rechtsstatus != #aufgehoben;
                    END C;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Type check error in 'Model.Topic.C.Constraint1' at 8:49-8:60: '#aufgehoben' is not a value of the enumeration."],
            RefHB: "3.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Comparison with enumeration leaves and a node in isEnumSubVal",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Status = (in_Kraft (vorbehaltlos, nicht_vorbehaltlos), laufende_Aenderung);
                TOPIC Topic =
                    CLASS C =
                        Rechtsstatus : Status;
                        MANDATORY CONSTRAINT Rechtsstatus == #in_Kraft.vorbehaltlos OR Rechtsstatus != #laufende_Aenderung OR INTERLIS.isEnumSubVal(Rechtsstatus, #in_Kraft);
                    END C;
                END Topic;
            END Model.
            """,
            Description: "A node is a valid argument of isEnumSubVal, which compares with all its sub-values (RefHB 3.13-14).",
            RefHB: "3.13-14",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return Rule(new(
            "Plausibility constraint",
            "CONSTRAINT >= 80% 5 > 0;",
            RefHB: "3.12-33",
            RefHB23: "2.12-28",
            Expected: new PlausibilityConstraint
            {
                Direction = PlausibilityConstraint.Comparison.AtLeast,
                Percentage = 80,
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 5 }, SecondOperand = new NumericConstant { Value = 0 } },
                SourceRange = new RangePosition(0, 0, 0, 24),
            }));

        yield return Rule(new(
            "Plausibility constraint at most named",
            "CONSTRAINT Check: <= 80% 5 > 0;",
            RefHB: "3.12-33",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new PlausibilityConstraint
            {
                Direction = PlausibilityConstraint.Comparison.AtMost,
                Percentage = 80,
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 5 }, SecondOperand = new NumericConstant { Value = 0 } },
                Name = "Check",
                SourceRange = new RangePosition(0, 0, 0, 31),
            }));

        yield return Rule(new(
            "Named plausibility constraint is rejected",
            "CONSTRAINT Check: <= 80% 5 > 0;",
            Description: "The PlausibilityConstraint of RefHB 2.3 has no Constraint-Name (2.12-28); RefHB 2.4 added it (3.12-33).",
            ExpectedErrors: ["A constraint name is not available in INTERLIS 2.3 at 1:11-1:17."],
            RefHB: "3.12-33",
            RefHB23: "2.12-28",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Existence constraint",
            "EXISTENCE CONSTRAINT a REQUIRED IN Other: b;",
            RefHB: "3.12-34",
            RefHB23: "2.12-29",
            Expected: new ExistenceConstraint
            {
                AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                RequiredIn =
                {
                    new ExistenceRequirement
                    {
                        Viewable = new Reference<IInterlisDefinition> { Path = { new("Other") } },
                        AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 44),
            }));

        yield return Rule(new(
            "Existence constraint with OR alternatives",
            "EXISTENCE CONSTRAINT a REQUIRED IN Other: b OR Third: c;",
            RefHB: "3.12-34",
            RefHB23: "2.12-29",
            Expected: new ExistenceConstraint
            {
                AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                RequiredIn =
                {
                    new ExistenceRequirement
                    {
                        Viewable = new Reference<IInterlisDefinition> { Path = { new("Other") } },
                        AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                    },
                    new ExistenceRequirement
                    {
                        Viewable = new Reference<IInterlisDefinition> { Path = { new("Third") } },
                        AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("c") } } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 56),
            }));

        yield return Rule(new(
            "Named existence constraint",
            "EXISTENCE CONSTRAINT Check: a REQUIRED IN Other: b;",
            RefHB: "3.12-34",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new ExistenceConstraint
            {
                Name = "Check",
                AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                RequiredIn =
                {
                    new ExistenceRequirement
                    {
                        Viewable = new Reference<IInterlisDefinition> { Path = { new("Other") } },
                        AttributePath = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 51),
            }));

        yield return Rule(new(
            "Named existence constraint is rejected",
            "EXISTENCE CONSTRAINT Check: a REQUIRED IN Other: b;",
            Description: "The ExistenceConstraint of RefHB 2.3 has no Constraint-Name (2.12-29); RefHB 2.4 added it (3.12-34).",
            ExpectedErrors: ["A constraint name is not available in INTERLIS 2.3 at 1:21-1:27."],
            RefHB: "3.12-34",
            RefHB23: "2.12-29",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Global uniqueness constraint",
            "UNIQUE a, b;",
            RefHB: "3.12-35",
            RefHB23: "2.12-30",
            Expected: new UniquenessConstraint
            {
                GlobalUnique =
                {
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                },
                SourceRange = new RangePosition(0, 0, 0, 12),
            }));

        yield return Rule(new(
            "Named global uniqueness constraint",
            "UNIQUE Check: a, b;",
            RefHB: "3.12-35",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new UniquenessConstraint
            {
                GlobalUnique =
                {
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                },
                Name = "Check",
                SourceRange = new RangePosition(0, 0, 0, 19),
            }));

        yield return Rule(new(
            "Basket uniqueness constraint",
            "UNIQUE (BASKET) a, b;",
            RefHB: "3.12-35",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new UniquenessConstraint
            {
                IsBasket = true,
                GlobalUnique =
                {
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("a") } } },
                    new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("b") } } },
                },
                SourceRange = new RangePosition(0, 0, 0, 21),
            }));

        yield return Rule(new(
            "Named global uniqueness constraint is rejected",
            "UNIQUE Check: a, b;",
            Description: "The UniquenessConstraint of RefHB 2.3 has no Constraint-Name (2.12-30); RefHB 2.4 added it (3.12-35).",
            ExpectedErrors: ["A constraint name is not available in INTERLIS 2.3 at 1:7-1:13."],
            RefHB: "3.12-35",
            RefHB23: "2.12-30",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Basket uniqueness constraint is rejected",
            "UNIQUE (BASKET) a, b;",
            Description: "The UniquenessConstraint of RefHB 2.3 has no (BASKET) (2.12-30); RefHB 2.4 added it (3.12-35).",
            ExpectedErrors: ["UNIQUE (BASKET) is not available in INTERLIS 2.3 at 1:0-1:15."],
            RefHB: "3.12-35",
            RefHB23: "2.12-30",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Uniqueness constraint worked example",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                        K: (a, b, c);
                        ID: TEXT*10;
                        UNIQUE K, ID;
                    END A;
                END Topic;
            END Model.
            """,
            RefHB: "3.12-37",
            RefHB23: "2.12-32",
            AssertOutput: false));

        yield return Rule(new(
            "Uniqueness over object attribute path",
            "UNIQUE a -> b;",
            RefHB: "3.12-37",
            RefHB23: "2.12-32",
            Expected: new UniquenessConstraint
            {
                GlobalUnique =
                {
                    new PathExpression
                    {
                        Reference = new Reference<IInterlisDefinition> { Path =
                        {
                            new("a"),
                            new("b"),
                        } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 14),
            }));

        yield return FullFile(new(
            "Local uniqueness over defined structure members is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Sub =
                    a : TEXT*10;
                    b : TEXT*10;
                END Sub;
                TOPIC Topic =
                    CLASS ClassName =
                        sub : BAG {0..*} OF Sub;
                        UNIQUE (LOCAL) sub: a, b;
                    END ClassName;
                END Topic;
            END Model.
            """,
            Description: """
                The (LOCAL) structure path and attribute names resolve like path members: the path leads through
                substructure attributes of the class, the attributes are members of the reached structure. Unknown names
                are reported (ili2c rejects them too); the bare rule cases 'Local uniqueness constraint' and 'Local
                uniqueness over nested structure path' stay unresolved fragments whose wrapped comparisons agree on the
                rejection.
                """,
            RefHB: "3.12-38",
            RefHB23: "2.12-33",
            AssertOutput: false));

        yield return FullFile(new(
            "Attribute path constant in a CONSTRAINTS OF block resolves against the target",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC Topic =
                    CLASS ClassName =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                    END ClassName;
                    CONSTRAINTS OF ClassName =
                        SET CONSTRAINT INTERLIS.areAreas(ALL, UNDEFINED, >> Geom);
                    END;
                END Topic;
            END Model.
            """,
            Description: """
                The constraints of a CONSTRAINTS OF block belong to the referenced viewable, so an attribute-path
                constant ('>> attr') in such a block resolves against the target class's members — real-world case:
                Nutzungsplanung_NWOW_V2 attaches areAreas(ALL, UNDEFINED, >> Geometrie) to a class via CONSTRAINTS OF.
                """,
            RefHB: "3.12-41",
            RefHB23: "2.12-36",
            AssertOutput: false));

        const string constraintsOfView = """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Parcel =
                        Area : 0 .. 1000;
                    END Parcel;
                    VIEW LargeParcels
                        PROJECTION OF Parcel;
                    =
                        ALL OF Parcel;
                    END LargeParcels;
                    CONSTRAINTS OF Parcel =
                        MANDATORY CONSTRAINT DEFINED(Area);
                    END;
                    CONSTRAINTS OF LargeParcels =
                        MANDATORY CONSTRAINT DEFINED(Area);
                    END;
                END Topic;
            END Model.
            """;

        yield return FullFile(new(
            "Constraints of a view",
            constraintsOfView,
            Description: "RefHB 2.4 attaches constraints to any viewable, a view as well as a class (ConstraintsDef, 3.12-42).",
            RefHB: "3.12-42",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Constraints of a view are rejected",
            constraintsOfView,
            Description: """
                RefHB 2.3 attaches constraints only to a class or an association: 'CONSTRAINTS' 'OF'
                ClassOrAssociationRef (2.12-37). A view and a class look alike until the name is resolved, so the type
                checker rejects the view; the block of the class is fine in both versions.
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.CONSTRAINTS OF LargeParcels #1' at 15:23-15:35: CONSTRAINTS OF a view is not available in INTERLIS 2.3."],
            RefHB23: "2.12-37",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        const string constraintsOfStructure = """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    STRUCTURE Measure =
                        Area : 0 .. 1000;
                    END Measure;
                    CONSTRAINTS OF Measure =
                        MANDATORY CONSTRAINT DEFINED(Area);
                    END;
                END Topic;
            END Model.
            """;

        yield return FullFile(new(
            "Constraints of a structure",
            constraintsOfStructure,
            Description: "RefHB 2.4 attaches constraints to any viewable (ConstraintsDef, 3.12-42), and a ViewableRef may name a structure (3.15-37).",
            RefHB: "3.12-42",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Constraints of a structure are rejected",
            constraintsOfStructure,
            Description: """
                RefHB 2.3 attaches constraints only to a class or an association: 'CONSTRAINTS' 'OF'
                ClassOrAssociationRef (2.12-37, 2.6.1-15). A ClassRef names a class (2.5.3-13); a structure has a rule of
                its own, StructureRef (2.5.3-14), which ConstraintsDef does not use.
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.CONSTRAINTS OF Measure #1' at 7:23-7:30: CONSTRAINTS OF a structure is not available in INTERLIS 2.3."],
            RefHB23: "2.12-37",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c 2.3 accepts CONSTRAINTS OF a structure; RefHB 2.3 2.12-37 takes only a ClassOrAssociationRef, which
                does not name a structure (2.6.1-15, 2.5.3-13/-14), so we reject.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Uniqueness path through a collection attribute is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE Sub =
                    a : TEXT*10;
                END Sub;
                TOPIC Topic =
                    CLASS ClassName =
                        sub : BAG {0..*} OF Sub;
                        UNIQUE sub -> a;
                    END ClassName;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.12: every element of a UNIQUE attribute path must contribute a single value — the path may not
                lead through a collection attribute or a role reaching several links (ili2c agrees: "unexpected
                cardinality of attribute ..."; real-world case: AdministrativeUnits_V2.CountryNamesTranslation declares
                UNIQUE Entries->Code over a LIST). The (LOCAL) form exists for exactly that — its structure path is
                exempt (see 'Local uniqueness over defined structure members is accepted'). RefHB 2.4 states it in
                3.12-15 ("Strukturattribute sind als Attribut einer Eindeutigkeitsbedingung nicht zulässig"); RefHB 2.3
                has no such sentence, but provides uniqueness over the attributes of BAG OF and LIST OF substructures
                only as LOCAL uniqueness (2.12-12), so the global form can not reach into them either.
                """,
            ExpectedErrors: ["The attribute 'Model.Topic.ClassName -> sub' at 9:19-9:27 can not be used in a UNIQUE constraint because its maximum cardinality is above 1"],
            RefHB: "3.12-15",
            RefHB23: "2.12-12",
            AssertOutput: false));

        yield return FullFile(new(
            "Uniqueness path through an unbounded role is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Owner =
                        Name : TEXT*10;
                    END Owner;
                    CLASS Item =
                    END Item;
                    ASSOCIATION Ownership =
                        ItemRole -- {0..*} Item;
                        OwnerRole -- {0..*} Owner;
                    END Ownership;
                    CONSTRAINTS OF Item =
                        UNIQUE OwnerRole -> Name;
                    END;
                END Topic;
            END Model.
            """,
            Description: """
                The role cases declare the UNIQUE in a CONSTRAINTS OF block after the association: ili2c binds a
                class's association accesses when the ASSOCIATION is parsed, so a class-inline UNIQUE over a role of a
                later association fails in ili2c with "not applicable" before its cardinality rule is even evaluated.
                A role that reaches several links denotes "die Menge der über die Rolle verbundenen Zielobjekte"
                (RefHB 2.3 2.13-60, RefHB 3.13-51), no single value a uniqueness constraint could compare.
                """,
            ExpectedErrors: ["The role 'Model.Topic.Ownership -> OwnerRole' at 14:19-14:36 can not be used in a UNIQUE constraint because its maximum cardinality is above 1"],
            RefHB: "3.12-15",
            RefHB23: "2.13-60",
            AssertOutput: false));

        yield return FullFile(new(
            "Uniqueness path through a single-target role is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Owner =
                        Name : TEXT*10;
                    END Owner;
                    CLASS Item =
                    END Item;
                    ASSOCIATION Ownership =
                        ItemRole -- {0..*} Item;
                        OwnerRole -- {0..1} Owner;
                    END Ownership;
                    CONSTRAINTS OF Item =
                        UNIQUE OwnerRole -> Name;
                    END;
                END Topic;
            END Model.
            """,
            RefHB: "3.12-15",
            RefHB23: "2.12-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Uniqueness over the association's own roles is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Owner = END Owner;
                    CLASS Item = END Item;
                    ASSOCIATION Ownership =
                        ItemRole -- {0..*} Item;
                        OwnerRole -- {0..*} Owner;
                        UNIQUE ItemRole, OwnerRole;
                    END Ownership;
                END Topic;
            END Model.
            """,
            Description: """
                The roles OF the constrained association itself are exempt: a link instance holds exactly one target
                per role, so UNIQUE over the own roles is the idiomatic identifying constraint.
                """,
            RefHB: "3.12-15",
            RefHB23: "2.12-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Local uniqueness over an unknown structure attribute is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassName =
                        UNIQUE (LOCAL) sub: a, b;
                    END ClassName;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Could not resolve 'sub' in 'Model.Topic.ClassName' at 5:27-5:30"],
            RefHB: "3.12-38",
            RefHB23: "2.12-33",
            AssertOutput: false));

        yield return FullFile(new(
            "Local uniqueness over line attributes is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LineId : TEXT*10;
                END LAttrs;
                TOPIC Topic =
                    CLASS ClassName =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                        UNIQUE (LOCAL) Geom: LineId;
                    END ClassName;
                END Topic;
            END Model.
            """,
            Description: """
                In INTERLIS 2.3 the structure elements of a (LOCAL) uniqueness may also be the boundary lines of a
                SURFACE or AREA with line attributes (RefHB 2.3 2.12-12): the surface attribute is the step, the listed
                attributes are members of the line attribute structure.
                """,
            RefHB23: "2.12-12",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: """
                ili2c rejects a surface attribute as the structure attribute of a (LOCAL) uniqueness (it accepts only
                BAG/LIST OF structure attributes); RefHB 2.3 2.12-12 names the line attributes of SURFACE and AREA
                explicitly, so we accept.
                """,
            AssertOutput: false));

        yield return FullFile(new(
            "Local uniqueness over an unknown line attribute is reported",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                STRUCTURE LAttrs =
                    LineId : TEXT*10;
                END LAttrs;
                TOPIC Topic =
                    CLASS ClassName =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES LAttrs;
                        UNIQUE (LOCAL) Geom: Missing;
                    END ClassName;
                END Topic;
            END Model.
            """,
            Description: "The listed attributes of a (LOCAL) uniqueness over line attributes are members of the line attribute structure (RefHB 2.3 2.12-12).",
            ExpectedErrors: ["Could not resolve 'Missing' in 'Model.LAttrs' at 11:33-11:40"],
            RefHB23: "2.12-12",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Local uniqueness constraint",
            "UNIQUE (LOCAL) sub: a, b;",
            RefHB: "3.12-38",
            RefHB23: "2.12-33",
            Expected: new UniquenessConstraint
            {
                Local = new LocalUniqueness
                {
                    StructurePath = new Reference<AttributeDef> { Path = { new("sub") } },
                    AttributeNames = { new Reference<AttributeDef> { Path = { new("a") } }, new Reference<AttributeDef> { Path = { new("b") } } },
                },
                SourceRange = new RangePosition(0, 0, 0, 25),
            }));

        yield return Rule(new(
            "Local uniqueness over nested structure path",
            "UNIQUE (LOCAL) sub -> deeper: a, b;",
            RefHB: "3.12-38",
            RefHB23: "2.12-33",
            Expected: new UniquenessConstraint
            {
                Local = new LocalUniqueness
                {
                    StructurePath = new Reference<AttributeDef> { Path = { new("sub"), new("deeper") } },
                    AttributeNames = { new Reference<AttributeDef> { Path = { new("a") } }, new Reference<AttributeDef> { Path = { new("b") } } },
                },
                SourceRange = new RangePosition(0, 0, 0, 35),
            }));

        yield return Rule(new(
            "Set constraint",
            "SET CONSTRAINT WHERE 5 > 0: 1 > 0;",
            RefHB: "3.12-39",
            RefHB23: "2.12-34",
            Expected: new SetConstraint
            {
                Where = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 5 }, SecondOperand = new NumericConstant { Value = 0 } },
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 1 }, SecondOperand = new NumericConstant { Value = 0 } },
                SourceRange = new RangePosition(0, 0, 0, 34),
            }));

        yield return Rule(new(
            "Named set constraint",
            "SET CONSTRAINT Check: 1 > 0;",
            RefHB: "3.12-39",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new SetConstraint
            {
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 1 }, SecondOperand = new NumericConstant { Value = 0 } },
                Name = "Check",
                SourceRange = new RangePosition(0, 0, 0, 28),
            }));

        yield return Rule(new(
            "Basket set constraint",
            "SET CONSTRAINT (BASKET) 1 > 0;",
            RefHB: "3.12-39",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new SetConstraint
            {
                IsBasket = true,
                Condition = new ComparisonExpression { Operator = ComparisonExpression.ComparisonOperator.Greater, FirstOperand = new NumericConstant { Value = 1 }, SecondOperand = new NumericConstant { Value = 0 } },
                SourceRange = new RangePosition(0, 0, 0, 30),
            }));

        yield return Rule(new(
            "Named set constraint is rejected",
            "SET CONSTRAINT Check: 1 > 0;",
            Description: "The SetConstraint of RefHB 2.3 has no Constraint-Name (2.12-34); RefHB 2.4 added it (3.12-39).",
            ExpectedErrors: ["A constraint name is not available in INTERLIS 2.3 at 1:15-1:21."],
            RefHB: "3.12-39",
            RefHB23: "2.12-34",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return Rule(new(
            "Basket set constraint is rejected",
            "SET CONSTRAINT (BASKET) 1 > 0;",
            Description: "The SetConstraint of RefHB 2.3 has no (BASKET) (2.12-34); RefHB 2.4 added it (3.12-39).",
            ExpectedErrors: ["SET CONSTRAINT (BASKET) is not available in INTERLIS 2.3 at 1:0-1:23."],
            RefHB: "3.12-39",
            RefHB23: "2.12-34",
            Versions: [InterlisLanguage.Interlis23],
            AssertOutput: false));

        yield return FullFile(new(
            "Multiple external constraints blocks for the same class, default constraint names",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        MANDATORY CONSTRAINT Value <> 50;
                    END C;
                    CONSTRAINTS OF C =
                        MANDATORY CONSTRAINT Value > 0;
                    END;
                    CONSTRAINTS OF C =
                        MANDATORY CONSTRAINT Value < 100;
                    END;
                END Topic;
            END Model.
            """,
            RefHB: "3.12-40",
            Versions: [InterlisLanguage.Interlis24],
            Expected: TestTools.Build(() =>
            {
                // Hoisted so the resolved object paths (inline and in both CONSTRAINTS OF blocks) can point at it.
                var value = new AttributeDef
                {
                    Name = "Value",
                    TypeDef = new DecimalType
                    {
                        Min = 0,
                        Max = 100,
                        Precision = 0,
                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                    },
                };
                var classC = new ClassDef
                {
                    Name = "C",
                    Content = { { "Value", value } },
                    Constraints =
                    {
                        new MandatoryConstraint
                        {
                            NameIndex = 1,
                            Condition = new ComparisonExpression
                            {
                                Operator = ComparisonExpression.ComparisonOperator.NotEqual,
                                FirstOperand = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("Value") }, Target = value }},
                                SecondOperand = new NumericConstant { Value = 50 },
                            },
                        },
                    },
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
                                                { "C", classC },
                                                {
                                                    "CONSTRAINTS OF C #1",
                                                    new ConstraintsBlockDef
                                                    {
                                                        Name = "CONSTRAINTS OF C #1",
                                                        Target = new Reference<IInterlisDefinition> { Target = classC, Path = { new("C") } },
                                                        Constraints =
                                                        {
                                                            new MandatoryConstraint
                                                            {
                                                                NameIndex = 2,
                                                                Condition = new ComparisonExpression
                                                                {
                                                                    Operator = ComparisonExpression.ComparisonOperator.Greater,
                                                                    FirstOperand = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("Value") }, Target = value }},
                                                                    SecondOperand = new NumericConstant { Value = 0 },
                                                                },
                                                            },
                                                        },
                                                    }
                                                },
                                                {
                                                    "CONSTRAINTS OF C #2",
                                                    new ConstraintsBlockDef
                                                    {
                                                        Name = "CONSTRAINTS OF C #2",
                                                        Target = new Reference<IInterlisDefinition> { Target = classC, Path = { new("C") } },
                                                        Constraints =
                                                        {
                                                            new MandatoryConstraint
                                                            {
                                                                NameIndex = 3,
                                                                Condition = new ComparisonExpression
                                                                {
                                                                    Operator = ComparisonExpression.ComparisonOperator.Less,
                                                                    FirstOperand = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("Value") }, Target = value }},
                                                                    SecondOperand = new NumericConstant { Value = 100 },
                                                                },
                                                            },
                                                        },
                                                    }
                                                },
                                            },
                                        }
                                    },
                                }
                            }
                        },
                    },
                };
            })));

        yield return FullFile(new(
            "External constraints block",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                    END C;
                    CONSTRAINTS OF C =
                        MANDATORY CONSTRAINT Value > 0;
                    END;
                END Topic;
            END Model.
            """,
            RefHB: "3.12-42",
            RefHB23: "2.12-37",
            AssertOutput: false));

        yield return FullFile(new(
            "Mandatory constraint with a non-boolean condition is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        MANDATORY CONSTRAINT 1 + 2;
                    END C;
                END Topic;
            END Model.
            """,
            Description: """
                RefHB 3.12: a constraint condition must be a boolean expression. A numeric (non-boolean) body is rejected
                (GEOW previously accepted it, unlike ili2c).
                """,
            ExpectedErrors: ["Type check error in 'Model.Topic.C.Constraint1' at 6:33-6:38: the constraint condition must be a boolean expression."],
            RefHB: "3.12-32",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Mandatory constraint with a boolean condition is accepted",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        MANDATORY CONSTRAINT Value > 0 AND DEFINED(Value);
                    END C;
                END Topic;
            END Model.
            """,
            Description: "A boolean condition (comparison / logical / DEFINED) is accepted — guards against false positives.",
            RefHB: "3.12-32",
            RefHB23: "2.12-27",
            AssertOutput: false));

        yield return FullFile(new(
            "Plausibility constraint with a non-boolean condition is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        CONSTRAINT >= 50% 1 + 2;
                    END C;
                END Topic;
            END Model.
            """,
            Description: "The plausibility constraint condition must be boolean too.",
            ExpectedErrors: ["Type check error in 'Model.Topic.C.Constraint1' at 6:30-6:35: the constraint condition must be a boolean expression."],
            RefHB: "3.12-38",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Set constraint with a non-boolean condition is rejected",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS C =
                        Value : 0 .. 100;
                        SET CONSTRAINT 1 + 2;
                    END C;
                END Topic;
            END Model.
            """,
            Description: "The set constraint condition must be boolean too.",
            ExpectedErrors: ["Type check error in 'Model.Topic.C.Constraint1' at 6:27-6:32: the constraint condition must be a boolean expression."],
            RefHB: "3.12-39",
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Boolean domain alias as constraint condition",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    flag = BOOLEAN;
                    strictFlag EXTENDS flag = MANDATORY;
                TOPIC Topic =
                    CLASS C =
                        f : flag;
                        g : strictFlag;
                        MANDATORY CONSTRAINT f;
                        MANDATORY CONSTRAINT g;
                    END C;
                END Topic;
            END Model.
            """,
            Description: """
                A bare attribute path is a valid boolean condition also when its type is boolean THROUGH a named domain
                (including a chain of domain aliases): the alias is transparent for the condition's value type.
                """,
            RefHB: "3.12-2",
            RefHB23: "2.12-2",
            Ili2cDivergenceReason: "ili2c's boolean-condition check does not see through a domain extension that only adds MANDATORY (verified: a plain alias of BOOLEAN and a direct MANDATORY BOOLEAN are both accepted, the MANDATORY extension of the alias is rejected with 'logical expression required'); such an extension only restricts the cardinality of a boolean domain (RefHB 3.8-6), its values stay boolean, so we accept.",
            AssertOutput: false));

        yield return FullFile(new(
            "Circular domain extension is reported, its condition left unchecked",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    a EXTENDS b = MANDATORY;
                    b EXTENDS a = MANDATORY;
                TOPIC Topic =
                    CLASS C =
                        attr : a;
                        MANDATORY CONSTRAINT attr;
                    END C;
                END Topic;
            END Model.
            """,
            Description: """
                Circular domain EXTENDS: each domain in the cycle is reported; the constraint condition itself stays
                unchecked (the alias can not be seen through, so its value type is unknown — and the walk must not loop).
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.a' at 4:8-4:32: the domain transitively EXTENDS itself.",
                "Type check error in 'Model.b' at 5:8-5:32: the domain transitively EXTENDS itself.",
            ],
            RefHB: "3.8.1",
            RefHB23: "2.8.1",
            AssertOutput: false));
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
        => ComparisonRows(nameof(ConstraintTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadConstraintDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitConstraintDef(p.constraintDef()));
    }
}
