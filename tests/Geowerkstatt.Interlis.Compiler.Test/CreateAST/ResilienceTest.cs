using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// Verifies that the AST builder (<see cref="CreateAST.Interlis24Visitor"/>) is resilient to syntactically
/// incomplete input, as produced while a model is being typed in an editor. ANTLR error recovery leaves labeled
/// tokens and subrules null (or as synthetic "missing" tokens), so a naive visitor would throw
/// <see cref="System.NullReferenceException"/> / <see cref="System.FormatException"/> / index errors and abort the
/// whole compilation instead of reporting the syntax error. Each case therefore compiles a half-typed construct
/// through the full pipeline and asserts that it produces the expected diagnostics <em>without throwing</em>
/// (a thrown exception fails <see cref="TestTools.AssertReadFile"/>). Only the diagnostics are asserted
/// (<c>AssertOutput: false</c>): the point is that the compiler stays alive and keeps reporting, not the exact shape
/// of the partial AST.
/// </summary>
public class ResilienceTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return FullFile(new(
            "Topic without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 3:5-3:6 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.5.2-4"));

        yield return FullFile(new(
            "Class without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 4:5-4:6 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.5.3-10"));

        yield return FullFile(new(
            "View without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            VIEW
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 4:4-4:5 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.15-6"));

        yield return FullFile(new(
            "Graphic without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            GRAPHIC
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 4:7-4:8 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.16-10"));

        yield return FullFile(new(
            "Function without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            FUNCTION
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 3:8-3:9 mismatched input '<EOF>' expecting IDENTIFIER."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Function without a return type",
            """
            MODEL M AT "urn:example" VERSION "1" =
            FUNCTION f()
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 3:12-3:13 mismatched input '<EOF>' expecting ':'."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Metadata basket without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            SIGN BASKET
            """,
            Description: "Definitions whose mandatory name is not yet typed: the definition is dropped, the model survives.",
            ExpectedErrors: ["Compile error at 3:11-3:12 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.10.1-9"));

        yield return FullFile(new(
            "Attribute name after SUBDIVISION",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            SUBDIVISION
            """,
            Description: "Attribute name absent although a CONTINUOUS/SUBDIVISION prefix already committed the attribute rule.",
            ExpectedErrors: ["Compile error at 5:11-5:12 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.6.1-3"));

        yield return FullFile(new(
            "Reference attribute without a target",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            a : REFERENCE TO
            """,
            Description: "A reference attribute whose target is not yet written.",
            ExpectedErrors: ["Compile error at 5:16-5:17 mismatched input '<EOF>' expecting {'(', 'ANYCLASS', 'ANYSTRUCTURE', 'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Mandatory constraint without a condition",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            MANDATORY CONSTRAINT c:
            """,
            Description: """
                Constraints whose mandatory condition expression is not yet written: the constraint is dropped so it
                never reaches the type checker with a null condition.
                """,
            ExpectedErrors: ["Compile error at 5:23-5:24 mismatched input '<EOF>' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Set constraint without a condition",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            SET CONSTRAINT WHERE a :
            """,
            Description: """
                Constraints whose mandatory condition expression is not yet written: the constraint is dropped so it
                never reaches the type checker with a null condition.
                """,
            ExpectedErrors: ["Compile error at 5:24-5:25 mismatched input '<EOF>' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}."],
            AssertOutput: false,
            RefHB23: "2.12-34"));

        yield return FullFile(new(
            "Unique constraint without elements",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            UNIQUE ;
            """,
            Description: """
                Constraints whose mandatory condition expression is not yet written: the constraint is dropped so it
                never reaches the type checker with a null condition.
                """,
            ExpectedErrors: ["Compile error at 5:7-5:8 mismatched input ';' expecting {'(', 'AGGREGATES', 'PARENT', 'THATAREA', 'THIS', 'THISAREA', 'WHERE', IDENTIFIER, '\\\\'}."],
            AssertOutput: false,
            RefHB23: "2.12-30"));

        yield return FullFile(new(
            "Domain constraints without a name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = TEXT*10 CONSTRAINTS
            """,
            Description: """
                A domain whose restrictions (RefHB 3.8-10) are not yet written after 'CONSTRAINTS': the incomplete
                restriction is dropped, the domain survives.
                """,
            ExpectedErrors: ["Compile error at 3:30-3:31 mismatched input '<EOF>' expecting IDENTIFIER."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Domain constraints followed by END",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = TEXT*10 CONSTRAINTS
            END M.
            """,
            Description: """
                A domain whose restrictions (RefHB 3.8-10) are not yet written after 'CONSTRAINTS', followed by the
                model end: the parser skips 'END' and reads 'M' as the restriction name, so the condition is missing.
                """,
            ExpectedErrors:
            [
                "Compile error at 4:0-4:3 extraneous input 'END' expecting IDENTIFIER.",
                "Compile error at 4:5-4:6 mismatched input '.' expecting ':'.",
            ],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Domain constraint without a condition",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = TEXT*10 CONSTRAINTS c: ;
            END M.
            """,
            Description: "A domain restriction (RefHB 3.8-10) whose logical expression is not yet written: the restriction is dropped.",
            ExpectedErrors: ["Compile error at 3:34-3:35 mismatched input ';' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Domain constraint with a missing name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = TEXT*10 CONSTRAINTS : DEFINED(THIS);
            END M.
            """,
            Description: """
                A domain restriction (RefHB 3.8-10) whose name is missing: the parser conjures the name, the restriction
                cannot be keyed in its domain and is dropped.
                """,
            ExpectedErrors: ["Compile error at 3:31-3:32 missing IDENTIFIER at ':'."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Text type with '*' but no length",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = TEXT *;
            """,
            Description: "Numeric tokens that are absent or synthetic (would otherwise fail int.Parse).",
            ExpectedErrors:
            [
                "Compile error at 3:17-3:18 missing POS_NUMBER at ';'.",
                "Compile error at 3:18-3:19 extraneous input '<EOF>' expecting {'CLASS', 'CONTEXT', 'DOMAIN', 'END', 'FUNCTION', 'LINE', 'PARAMETER', 'REFSYSTEM', 'SIGN', 'STRUCTURE', 'TOPIC', 'UNIT', 'VIEW'}.",
            ],
            AssertOutput: false,
            RefHB23: "2.8.1-10"));

        yield return FullFile(new(
            "Coordinate rotation without axes",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = COORD 0.0 .. 1.0, 0.0 .. 1.0, ROTATION ->
            """,
            Description: "Numeric tokens that are absent or synthetic (would otherwise fail int.Parse).",
            ExpectedErrors:
            [
                "Compile error at 3:50-3:52 missing POS_NUMBER at '->'.",
                "Compile error at 3:52-3:53 mismatched input '<EOF>' expecting POS_NUMBER.",
            ],
            AssertOutput: false,
            RefHB23: "2.8.8-11"));

        yield return FullFile(new(
            "Numeric reference system left open",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = NUMERIC {
            """,
            Description: "Numeric tokens that are absent or synthetic (would otherwise fail int.Parse).",
            ExpectedErrors:
            [
                "Compile error at 3:20-3:21 mismatched input '<EOF>' expecting {'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}.",
                "Type check error in 'M.D' at 3:7-3:20: must be declared ABSTRACT because its type is not fully defined.",
            ],
            AssertOutput: false,
            RefHB23: "2.8.5-23"));

        yield return FullFile(new(
            "View projection without a source",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            VIEW V PROJECTION
            """,
            Description: "A view formation and a signature assignment whose operands are not yet written.",
            ExpectedErrors: ["Compile error at 4:17-4:18 mismatched input '<EOF>' expecting 'OF'."],
            AssertOutput: false,
            RefHB23: "2.15-24"));

        yield return FullFile(new(
            "Signature assignment without a value",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            GRAPHIC G =
            r : ( p := )
            """,
            Description: "A view formation and a signature assignment whose operands are not yet written.",
            ExpectedErrors:
            [
                "Compile error at 5:11-5:12 mismatched input ')' expecting {'{', '>', '>>', '#', 'ACCORDING', 'AGGREGATES', 'AREA', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}.",
                "Compile error at 5:12-5:13 mismatched input '<EOF>' expecting {';', ','}.",
                "Type check error in 'M.T.G' at 4:0-5:12: must be BASED ON a class or view, or EXTEND a graphic to inherit its base.",
                "Type check error in 'M.T.G' at 4:0-5:12: the drawing rule 'r' must specify the class of the graphic signatures it assigns ('OF ...').",
            ],
            AssertOutput: false,
            RefHB23: "2.16-14"));

        yield return FullFile(new(
            "Path with a trailing arrow",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            MANDATORY CONSTRAINT c: a ->
            """,
            Description: "An object path with a trailing '->' (the following step is not yet written).",
            ExpectedErrors:
            [
                "Compile error at 5:28-5:29 mismatched input '<EOF>' expecting {'AGGREGATES', 'PARENT', 'THATAREA', 'THIS', 'THISAREA', IDENTIFIER, '\\\\'}.",
                // The head 'a' is completely typed and names no member of C, so the path resolver reports it even
                // though the path's tail is incomplete (only the empty trailing element is exempt from the check).
                "Could not resolve 'a' in 'M.T.C' at 5:24-5:28",
            ],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Derived unit missing a factor",
            """
            MODEL M AT "urn:example" VERSION "1" =
            UNIT u = 5 *
            """,
            Description: "A derived unit whose conversion factor is not yet written.",
            ExpectedErrors: ["Compile error at 3:12-3:13 mismatched input '<EOF>' expecting {'LNBASE', 'PI', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER}."],
            AssertOutput: false,
            RefHB23: "2.9.3-6"));

        yield return FullFile(new(
            "Imports without a model name",
            """
            MODEL M AT "urn:example" VERSION "1" =
            IMPORTS
            """,
            Description: "An import whose model name is not yet written.",
            ExpectedErrors: ["Compile error at 3:7-3:8 mismatched input '<EOF>' expecting {'INTERLIS', 'UNQUALIFIED', IDENTIFIER}."],
            AssertOutput: false,
            RefHB23: "2.5.1-9"));

        yield return FullFile(new(
            "Association cardinality left open",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            ASSOCIATION A =
            r -- X;
            CARDINALITY =
            """,
            Description: "An association whose CARDINALITY clause has no bounds yet (the whole association still compiles).",
            ExpectedErrors:
            [
                "Compile error at 6:13-6:14 mismatched input '<EOF>' expecting '{'.",
                "Compile error at 4:0-4:11 Start name 'A' and end name '' do not match.",
                "Could not resolve 'reference 'X' from M.T.A' at 5:5-5:6",
            ],
            AssertOutput: false,
            RefHB23: "2.7.1-13"));

        yield return FullFile(new(
            "Role without a target followed by a path through it",
            """
            MODEL M AT "urn:example" VERSION "1" =
              TOPIC T =
                CLASS C =
                  b : BOOLEAN;
                END C;
                ASSOCIATION A =
                  r1 -- C;
                  r2 -- {1} ;
                END A;
                CONSTRAINTS OF C =
                  MANDATORY CONSTRAINT r2->b;
                END;
              END T;
            END M.
            """,
            Description: """
                A role (RefHB 3.7.1-16) whose target class is not yet written, navigated by an object path elsewhere in
                the topic: the role keeps an unresolved target, so the path ends there without a further error.
                """,
            ExpectedErrors: ["Compile error at 9:16-9:17 mismatched input ';' expecting {'ANYCLASS', 'ANYSTRUCTURE', 'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Enumeration with a trailing comma",
            """
            MODEL M AT "urn:example" VERSION "1" =
            DOMAIN D = (red,
            """,
            Description: "An enumeration with a trailing ',' whose next value is not written yet.",
            ExpectedErrors: ["Compile error at 3:16-3:17 mismatched input '<EOF>' expecting IDENTIFIER."],
            AssertOutput: false,
            RefHB23: "2.8.2-14"));

        yield return FullFile(new(
            "Existence constraint without a path",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            EXISTENCE CONSTRAINT
            """,
            Description: "An existence constraint whose checked path is not yet written.",
            ExpectedErrors: ["Compile error at 5:20-5:21 mismatched input '<EOF>' expecting {'AGGREGATES', 'PARENT', 'THATAREA', 'THIS', 'THISAREA', IDENTIFIER, '\\\\'}."],
            AssertOutput: false,
            RefHB23: "2.12-29"));

        yield return FullFile(new(
            "Runtime parameter used as a factor",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            CLASS C =
            MANDATORY CONSTRAINT k: PARAMETER
            """,
            Description: "A 'PARAMETER' runtime-parameter reference used as an expression factor, left incomplete.",
            ExpectedErrors: ["Compile error at 5:33-5:34 mismatched input '<EOF>' expecting {'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Runtime parameter without a type",
            """
            MODEL M AT "urn:example" VERSION "1" =
            PARAMETER
              MaxLength
            """,
            Description: "A runtime parameter (RefHB 3.11-3) whose ':' and type are not yet written: the parameter is dropped.",
            ExpectedErrors: ["Compile error at 4:11-4:12 mismatched input '<EOF>' expecting ':'."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Runtime parameter without a type after a complete one",
            """
            MODEL M AT "urn:example" VERSION "1" =
            PARAMETER
              p1 : TEXT;
              p2
            """,
            Description: "Only the incomplete runtime parameter (RefHB 3.11-3) is dropped, the complete one before it is kept.",
            ExpectedErrors: ["Compile error at 5:4-5:5 mismatched input '<EOF>' expecting ':'."],
            Versions: [InterlisLanguage.Interlis24],
            AssertOutput: false));

        yield return FullFile(new(
            "Derived view attribute with ':' instead of ':='",
            """
            MODEL M AT "urn:example" VERSION "1" =
            TOPIC T =
            STRUCTURE Address =
              municipality : TEXT*64;
            END Address;
            CLASS Hut =
              address : Address;
            END Hut;
            VIEW HutView
            PROJECTION OF Hut;
            =
              ALL OF Hut;
              city: Hut->address->municipality;
            END HutView;
            END T;
            END M.
            """,
            Description: """
                A derived view attribute written with ':' instead of ':='. The parser reads an attribute definition
                typed 'Hut', fails at '->' and recovers by matching the remaining path elements as view attributes
                without a viable alternative. Those nodes are not one of the implemented alternatives, but only the
                syntax error is reported, not a misleading "rule not implemented" warning.
                """,
            ExpectedErrors:
            [
                "Compile error at 14:11-14:13 mismatched input '->' expecting {';', ':='}.",
                "Type check error in 'M.T.HutView -> city' at 14:2-14:13: a class can only be referenced with REFERENCE TO.",
            ],
            AssertOutput: false,
            RefHB23: "2.15-41"));

        yield return FullFile(new(
            "Line attributes without a structure name",
            """
            MODEL M AT "urn:example" VERSION "1" =
                DOMAIN
                    C = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC T =
                    CLASS K =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX C WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES
            """,
            Description: "A LineAttrDef whose structure name is not yet written: no reference is built, the attribute survives.",
            ExpectedErrors: ["Compile error at 7:93-7:94 mismatched input '<EOF>' expecting {'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}."],
            AssertOutput: false,
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Line attributes without a structure name are rejected",
            """
            MODEL M AT "urn:example" VERSION "1" =
                DOMAIN
                    C = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC T =
                    CLASS K =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX C WITHOUT OVERLAPS > 0.001 LINE ATTRIBUTES
            """,
            Description: "The syntax version check copes with a half-typed LineAttrDef and covers what is written of it (RefHB 2.4 1.2-23).",
            ExpectedErrors:
            [
                "Compile error at 7:93-7:94 mismatched input '<EOF>' expecting {'HALIGNMENT', 'INTERLIS', 'METAOBJECT', 'NAME', 'REFSYSTEM', 'SIGN', 'URI', 'VALIGNMENT', IDENTIFIER}.",
                "LINE ATTRIBUTES is not available in INTERLIS 2.4 at 7:78-7:93.",
            ],
            AssertOutput: false,
            RefHB: "1.2-23",
            Versions: [InterlisLanguage.Interlis24]));

        yield return FullFile(new(
            "Line attributes keyword started",
            """
            MODEL M AT "urn:example" VERSION "1" =
                DOMAIN
                    C = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                TOPIC T =
                    CLASS K =
                        Geom : SURFACE WITH (STRAIGHTS) VERTEX C WITHOUT OVERLAPS > 0.001 LINE
            """,
            Description: "Only the LINE of a LineAttrDef is written: the parser reports the missing ATTRIBUTES and keeps the surface.",
            ExpectedErrors: ["Compile error at 7:82-7:83 mismatched input '<EOF>' expecting 'ATTRIBUTES'."],
            AssertOutput: false,
            RefHB23: "2.8.12.2-27",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Surface domain followed by a line form definition",
            """
            CONTRACTED MODEL M AT "urn:example" VERSION "1" =
                STRUCTURE Segment EXTENDS INTERLIS.LineSegment =
                END Segment;
                DOMAIN
                    C = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                    S = SURFACE WITH (STRAIGHTS) VERTEX C WITHOUT OVERLAPS > 0.001;
                LINE FORM
                    Bezier : Segment;
            END M.
            """,
            Description: """
                The optional LineAttrDef ends a line type with the keyword LINE, which also starts a LINE FORM definition;
                after the ';' of the domain the parser must still read LINE FORM as the next definition.
                """,
            AssertOutput: false,
            RefHB23: "2.8.12.2-27"));

        yield return FullFile(new(
            "Basket uniqueness started in an INTERLIS 2.3 model",
            """
            MODEL M AT "urn:example" VERSION "1" =
                TOPIC T =
                    CLASS K =
                        A : TEXT*10;
                        UNIQUE (BASKET
            """,
            Description: "The syntax version check copes with a half-typed (BASKET) and still reports what is written of it (RefHB 2.3 2.12-30).",
            ExpectedErrors:
            [
                "Compile error at 6:26-6:27 mismatched input '<EOF>' expecting ')'.",
                "UNIQUE (BASKET) is not available in INTERLIS 2.3 at 6:12-6:26.",
            ],
            AssertOutput: false,
            RefHB23: "2.12-30",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Named constraint without a condition in an INTERLIS 2.3 model",
            """
            MODEL M AT "urn:example" VERSION "1" =
                TOPIC T =
                    CLASS K =
                        A : TEXT*10;
                        MANDATORY CONSTRAINT C1:
            """,
            Description: "A constraint name followed by nothing: the name is still reported (RefHB 2.3 2.12-27), the missing condition is a syntax error.",
            ExpectedErrors:
            [
                "Compile error at 6:36-6:37 mismatched input '<EOF>' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}.",
                "A constraint name is not available in INTERLIS 2.3 at 6:33-6:36.",
            ],
            AssertOutput: false,
            RefHB23: "2.12-27",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Function definition with an open argument list in an INTERLIS 2.3 model",
            """
            CONTRACTED MODEL M AT "urn:example" VERSION "1" =
                FUNCTION f (
            """,
            Description: "An argument list that is opened but not closed is no empty list, so only the syntax error is reported (RefHB 2.3 2.14-16). The model is CONTRACTED, as a 2.3 model with functions must be (RefHB 2.3 2.14-1).",
            ExpectedErrors: ["Compile error at 3:16-3:17 mismatched input '<EOF>' expecting {')', IDENTIFIER}."],
            AssertOutput: false,
            RefHB23: "2.14-16",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Domain constraint without a condition in an INTERLIS 2.3 model",
            """
            MODEL M AT "urn:example" VERSION "1" =
                DOMAIN
                    D = TEXT*10 CONSTRAINTS c:
            """,
            Description: "A domain constraint whose condition is not yet typed: the check covers what is written of the clause (RefHB 2.3 2.8-10).",
            ExpectedErrors:
            [
                "Compile error at 4:34-4:35 mismatched input '<EOF>' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}.",
                "CONSTRAINTS in a domain definition is not available in INTERLIS 2.3 at 4:20-4:34.",
            ],
            AssertOutput: false,
            RefHB23: "2.8-10",
            Versions: [InterlisLanguage.Interlis23]));

        yield return FullFile(new(
            "Attribute value expression started in an INTERLIS 2.3 model",
            """
            MODEL M AT "urn:example" VERSION "1" =
                TOPIC T =
                    CLASS K =
                        A : BOOLEAN;
                        B : BOOLEAN := A AND
            """,
            Description: "A half-typed expression after ':=' is still no factor; error recovery leaves its operand missing (RefHB 2.3 2.6.1-3).",
            ExpectedErrors:
            [
                "Compile error at 6:32-6:33 mismatched input '<EOF>' expecting {'(', '>', '>>', '#', 'AGGREGATES', 'AREA', 'DEFINED', 'HALIGNMENT', 'INSPECTION', 'INTERLIS', 'LNBASE', 'METAOBJECT', 'NAME', 'NOT', 'PARAMETER', 'PARENT', 'PI', 'REFSYSTEM', 'SIGN', 'THATAREA', 'THIS', 'THISAREA', 'UNDEFINED', 'URI', 'VALIGNMENT', EXP_NUMBER, DECIMAL_NUMBER, SIGNED_NUMBER, POS_NUMBER, IDENTIFIER, DOUBLE_QUOTE_OPEN, '\\\\'}.",
                "An expression other than a factor after ':=' is not available in INTERLIS 2.3 at 6:27-6:32.",
            ],
            AssertOutput: false,
            RefHB23: "2.6.1-3",
            Versions: [InterlisLanguage.Interlis23]));
    }

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(ResilienceTest), GetCases());

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }
}
