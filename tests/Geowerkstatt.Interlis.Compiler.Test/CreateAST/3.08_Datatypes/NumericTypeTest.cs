using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class NumericTypeTest
{
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Abstract numeric",
            "NUMERIC",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new NumericType { SourceRange = new RangePosition(0, 0, 0, 7) }));

        yield return Rule(new(
            "Abstract numeric with unit",
            "NUMERIC [INTERLIS.LENGTH]",
            RefHB: "3.8.5-6",
            RefHB23: "2.8.5-7",
            Expected: new NumericType
            {
                Unit = new Reference<UnitDef> { Path = { new("INTERLIS"), new("LENGTH") } },
                SourceRange = new RangePosition(0, 0, 0, 25),
            }));

        yield return Rule(new(
            "Numeric range",
            "000..999",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType { Min = 0, Max = 999, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 8) }));

        yield return Rule(new(
            "Numeric range with positive signed bounds",
            "+5 .. +10",
            RefHB: "3.2.4-3",
            RefHB23: "2.2.4-3",
            Expected: new DecimalType { Min = 5, Max = 10, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 9) }));

        yield return Rule(new(
            "Numeric range with negative signed bounds",
            "-10 .. -5",
            RefHB: "3.2.4-3",
            RefHB23: "2.2.4-3",
            Expected: new DecimalType { Min = -10, Max = -5, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 9) }));

        yield return Rule(new(
            "Numeric range with uppercase E scaling",
            "0.10E-2 .. 0.20E-1",
            RefHB: "3.2.4-3",
            RefHB23: "2.2.4-3",
            Expected: new FloatType { MantissaLength = 2, Min = ExactNumber.Parse("0.001"), Max = ExactNumber.Parse("0.02"), SourceRange = new RangePosition(0, 0, 0, 18) }));

        yield return Rule(new(
            "Circular numeric",
            "000..999 CIRCULAR",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType { Min = 0, Max = 999, Precision = 0, Circular = true, SourceRange = new RangePosition(0, 0, 0, 17) }));

        yield return Rule(new(
            "Circular numeric with unit",
            "0.00 .. 359.99 CIRCULAR [INTERLIS.m]",
            RefHB: "3.8.5-2",
            RefHB23: "2.8.5-2",
            Expected: new DecimalType
            {
                Min = 0,
                Max = ExactNumber.Parse("359.99"),
                Precision = -2,
                Circular = true,
                Unit = new Reference<UnitDef> { Path = { new("INTERLIS"), new("m") } },
                SourceRange = new RangePosition(0, 0, 0, 36),
            }));

        yield return Rule(new(
            "Numeric with minimum greater than maximum",
            "999 .. 000",
            ExpectedErrors: ["Compile error at 1:0-1:3 Number minimum <999> must be smaller than maximum <000>."],
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType { Min = 0, Max = 999, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 10) }));

        yield return Rule(new(
            "Float range with reversed scalings is rejected",
            "0.1E10 .. 0.1E7",
            Description: """
                The handbook orders the scalings (minimum scaling smaller than maximum scaling). A REVERSED order is
                caught here through the values: with equal Stellenzahl, a larger minimum scaling makes the minimum value
                larger. Only EQUAL scalings are deliberately tolerated — they express an unambiguous fixed grid, the
                ordering is a canonical-form rule, it is undefined for a zero minimum, and ili2c does not enforce it.
                """,
            ExpectedErrors: ["Compile error at 1:0-1:6 Number minimum <0.1E10> must be smaller than maximum <0.1E7>."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 1, Min = 1000000, Max = 1000000000, SourceRange = new RangePosition(0, 0, 0, 15) }));

        yield return Rule(new(
            "Numeric with unit",
            "0 .. 100 [INTERLIS.m]",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType
            {
                Min = 0,
                Max = 100,
                Precision = 0,
                Unit = new Reference<UnitDef> { Path = { new("INTERLIS"), new("m") } },
                SourceRange = new RangePosition(0, 0, 0, 21),
            }));

        yield return Rule(new(
            "Exponential numeric",
            "0.10e-2 .. 0.20e-1",
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 2, Min = ExactNumber.Parse("0.001"), Max = ExactNumber.Parse("0.02"), SourceRange = new RangePosition(0, 0, 0, 18) }));

        yield return Rule(new(
            "Numeric with precision",
            "-1.50 .. 10.00",
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = ExactNumber.Parse("-1.5"), Max = 10, Precision = -2, SourceRange = new RangePosition(0, 0, 0, 14) }));

        yield return Rule(new(
            "Numeric with different precision",
            "0.00 .. 10.0",
            ExpectedErrors: ["Compile error at 1:0-1:4 Number minimum and maximum must have the same precision but minimum has precision <0.01> and maximum has precision <0.1>."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = 0, Max = 10, Precision = -2, SourceRange = new RangePosition(0, 0, 0, 12) }));

        yield return Rule(new(
            "Numeric with mixed exponential and decimal",
            "0.100e-2 .. 1.000",
            ExpectedErrors: ["Compile error at 1:0-1:8 Number minimum and maximum must both use mantissa (exponential) notation or both use decimal notation."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 3, Min = ExactNumber.Parse("0.001"), Max = 1, SourceRange = new RangePosition(0, 0, 0, 17) },
            Ili2cDivergenceReason: "ili2c accepts a range mixing mantissa and decimal notation (it compares only the digit counts); RefHB 3.8.5-3 requires both bounds in mantissa notation for float ranges, so we reject the mix."));

        yield return Rule(new(
            "Numeric with mixed decimal and exponential",
            "0.001 .. 0.100e1",
            Description: """
                The reverse mixing direction (decimal minimum, mantissa maximum); the Stellenzahl matches deliberately so
                only the notation mixing is reported.
                """,
            ExpectedErrors: ["Compile error at 1:0-1:5 Number minimum and maximum must both use mantissa (exponential) notation or both use decimal notation."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = ExactNumber.Parse("0.001"), Max = 1, Precision = -3, SourceRange = new RangePosition(0, 0, 0, 16) },
            Ili2cDivergenceReason: "ili2c accepts a range mixing mantissa and decimal notation (it compares only the digit counts); RefHB 3.8.5-3 requires both bounds in mantissa notation for float ranges, so we reject the mix."));

        yield return Rule(new(
            "Numeric with mixed integer and exponential",
            "0 .. 0.1e3",
            Description: """
                An integer bound mixed with a mantissa bound violates both rules: the Stellenzahl differs (0 vs 1 digits)
                and the notations are mixed.
                """,
            ExpectedErrors: [
                "Compile error at 1:0-1:1 Number minimum and maximum must have the same precision but minimum has precision <1> and maximum has precision <0.1>.",
                "Compile error at 1:0-1:1 Number minimum and maximum must both use mantissa (exponential) notation or both use decimal notation.",
            ],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = 0, Max = 100, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 10) }));

        yield return Rule(new(
            "Numeric range with fifteen decimals",
            "0.000000000000000 .. 60.000000000000000",
            Description: """
                A WGS84 latitude range as published in cantonal models (RefHB 3.8.5-3: the Stellenzahl of both bounds
                matches). The 15 decimals are recorded as the precision. The double spacing at 60 is wider than the
                step 0.000000000000001.
                """,
            ExpectedInfo: ["Compile info at 1:0-1:17 The range <0.000000000000000 .. 60.000000000000000> cannot be represented exactly by a double precision floating point number."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = 0, Max = 60, Precision = -15, SourceRange = new RangePosition(0, 0, 0, 39) }));

        yield return Rule(new(
            "Numeric range beyond double precision is kept exactly",
            "0.000000000000000 .. 9999999999999999.999999999999999",
            Description: """
                31 significant digits: the nearest double of the maximum is 1E16, but the bound is kept exactly as
                written, so a range extension can still be compared with it (RefHB 3.8.5-4).
                """,
            ExpectedInfo: ["Compile info at 1:0-1:17 The range <0.000000000000000 .. 9999999999999999.999999999999999> cannot be represented exactly by a double precision floating point number."],
            RefHB: "3.8.5-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new DecimalType { Min = 0, Max = ExactNumber.Parse("9999999999999999.999999999999999"), Precision = -15, SourceRange = new RangePosition(0, 0, 0, 53) }));

        yield return Rule(new(
            "Integer range below 2^52 is resolved by double",
            "0 .. 4503599627370495",
            Description: """
                Below 2^52 the gap between neighbouring doubles is less than the step 1.
                """,
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new DecimalType { Min = 0, Max = 4503599627370495, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 21) }));

        yield return Rule(new(
            "Integer range up to 2^53 is noted",
            "0 .. 9007199254740992",
            Description: """
                Every integer up to 2^53 is a double of its own, but the check estimates the gap between doubles as
                |x|·2^-52, which reaches the step 1 from 2^52 on. It errs on the side of the info.
                """,
            ExpectedInfo: ["Compile info at 1:0-1:1 The range <0 .. 9007199254740992> cannot be represented exactly by a double precision floating point number."],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new DecimalType { Min = 0, Max = 9007199254740992, Precision = 0, SourceRange = new RangePosition(0, 0, 0, 21) }));

        yield return Rule(new(
            "Numeric range with sixteen significant digits",
            "0.0 .. 100000000000000.0",
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new DecimalType { Min = 0, Max = 100000000000000, Precision = -1, SourceRange = new RangePosition(0, 0, 0, 24) }));

        yield return Rule(new(
            "Exponential numeric with sixteen mantissa digits is noted",
            "0.1000000000000000E1 .. 0.2000000000000000E2",
            Description: """
                Both bounds are resolved, but just below 10 the gap between doubles exceeds the step 0.000000000000001:
                9.999999999999991 and 9.999999999999992 are the same double.
                """,
            ExpectedInfo: ["Compile info at 1:0-1:20 The range <0.1000000000000000E1 .. 0.2000000000000000E2> cannot be represented exactly by a double precision floating point number."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 16, Min = 1, Max = 20, SourceRange = new RangePosition(0, 0, 0, 44) }));

        yield return Rule(new(
            "Exponential numeric with fifteen mantissa digits",
            "0.100000000000000E1 .. 0.200000000000000E3",
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 15, Min = 1, Max = 200, SourceRange = new RangePosition(0, 0, 0, 42) }));

        yield return Rule(new(
            "Float range with zero minimum mantissa",
            "0.0E5 .. 0.9E5",
            Description: """
                A mantissa of zeros is a legal Float (RefHB 3.2.4-3: '0.' (* '0' *) Scaling) and a value of 0, not an
                underflow.
                """,
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new FloatType { MantissaLength = 1, Min = 0, Max = 90000, SourceRange = new RangePosition(0, 0, 0, 14) }));

        yield return Rule(new(
            "Float range beyond double magnitude is noted",
            "0.1E400 .. 0.9E400",
            Description: """
                The language does not bound the scaling (RefHB 3.2.4-3), so the range is valid. The bounds overflow a
                double to infinity and stay exact.
                """,
            ExpectedInfo:
            [
                "Compile info at 1:0-1:7 The number '0.1E400' is outside the magnitude a double precision floating point number can hold.",
                "Compile info at 1:11-1:18 The number '0.9E400' is outside the magnitude a double precision floating point number can hold.",
            ],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new FloatType { MantissaLength = 1, Min = ExactNumber.Parse("0.1E400"), Max = ExactNumber.Parse("0.9E400"), SourceRange = new RangePosition(0, 0, 0, 18) }));

        yield return Rule(new(
            "Float range below double magnitude is noted",
            "0.1E-400 .. 0.9E-400",
            Description: """
                The counterpart of the overflow: a non-zero mantissa underflows to 0, so as doubles the range would be
                0 .. 0. The bounds stay exact.
                """,
            ExpectedInfo:
            [
                "Compile info at 1:0-1:8 The number '0.1E-400' is outside the magnitude a double precision floating point number can hold.",
                "Compile info at 1:12-1:20 The number '0.9E-400' is outside the magnitude a double precision floating point number can hold.",
            ],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new FloatType { MantissaLength = 1, Min = ExactNumber.Parse("0.1E-400"), Max = ExactNumber.Parse("0.9E-400"), SourceRange = new RangePosition(0, 0, 0, 20) }));

        yield return Rule(new(
            "Float range with subnormal bounds is noted",
            "0.1E-310 .. 0.9E-310",
            Description: """
                Below 2^-1022 doubles lose precision: neighbouring ones stay 2^-1074 apart, so the mantissa digits are
                no longer resolved, even with a single digit.
                """,
            ExpectedInfo: ["Compile info at 1:0-1:8 The range <0.1E-310 .. 0.9E-310> cannot be represented exactly by a double precision floating point number."],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new FloatType { MantissaLength = 1, Min = ExactNumber.Parse("0.1E-310"), Max = ExactNumber.Parse("0.9E-310"), SourceRange = new RangePosition(0, 0, 0, 20) }));

        yield return Rule(new(
            "Float range with an exponent beyond int is rejected",
            "0.1E99999999999 .. 0.9E99999999999",
            Description: """
                The only limit left on a number: the exponent must fit an int, the scale of an ExactNumber. ili2c, which
                holds bounds as BigDecimal, has the same limit.
                """,
            ExpectedErrors:
            [
                "Compile error at 1:0-1:15 The number '0.1E99999999999' has an exponent beyond what the compiler can represent.",
                "Compile error at 1:19-1:34 The number '0.9E99999999999' has an exponent beyond what the compiler can represent.",
            ],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new NumericType { SourceRange = new RangePosition(0, 0, 0, 34) }));

        yield return Rule(new(
            "Float range with one exponent beyond int has no bounds",
            "0.1E5 .. 0.1E99999999999",
            Description: """
                The unreadable maximum counts as missing, as in a range still being typed: the type keeps no bounds,
                so neither a second error about the order of the bounds nor a false range follows.
                """,
            ExpectedErrors: ["Compile error at 1:9-1:24 The number '0.1E99999999999' has an exponent beyond what the compiler can represent."],
            RefHB: "3.2.4-3",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new NumericType { SourceRange = new RangePosition(0, 0, 0, 24) }));

        yield return Rule(new(
            "Float range with differing mantissa digit counts is rejected",
            "0.1E7 .. 0.1000E10",
            Description: """
                The Stellenzahl of the minimum and the maximum must match. In mantissa notation the digits of the
                mantissa count, so a differing scaling can not compensate the difference.
                """,
            ExpectedErrors: ["Compile error at 1:0-1:5 Number minimum and maximum must have the same precision but minimum has precision <0.1> and maximum has precision <0.0001>."],
            RefHB: "3.8.5-3",
            RefHB23: "2.8.5-3",
            Expected: new FloatType { MantissaLength = 1, Min = 1000000, Max = 1000000000, SourceRange = new RangePosition(0, 0, 0, 18) }));

        yield return Rule(new(
            "Clockwise numeric",
            "0 .. 100 CLOCKWISE",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType { Min = 0, Max = 100, Precision = 0, Orientation = NumericType.AngleOrientation.Clockwise, SourceRange = new RangePosition(0, 0, 0, 18) }));

        yield return Rule(new(
            "Counterclockwise numeric",
            "0 .. 100 COUNTERCLOCKWISE",
            RefHB: "3.8.5-1",
            RefHB23: "2.8.5-1",
            Expected: new DecimalType { Min = 0, Max = 100, Precision = 0, Orientation = NumericType.AngleOrientation.CounterClockwise, SourceRange = new RangePosition(0, 0, 0, 25) }));

        yield return Rule(new(
            "Circular numeric with unit and clockwise orientation",
            "0.00 .. 359.99 CIRCULAR [INTERLIS.m] CLOCKWISE",
            RefHB: "3.8.5-18",
            RefHB23: "2.8.5-22",
            Expected: new DecimalType
            {
                Min = 0,
                Max = ExactNumber.Parse("359.99"),
                Precision = -2,
                Circular = true,
                Unit = new Reference<UnitDef> { Path = { new("INTERLIS"), new("m") } },
                Orientation = NumericType.AngleOrientation.Clockwise,
                SourceRange = new RangePosition(0, 0, 0, 46),
            }));

        yield return Rule(new(
            "Circular numeric with unit and counterclockwise orientation",
            "0.00 .. 359.99 CIRCULAR [INTERLIS.m] COUNTERCLOCKWISE",
            RefHB: "3.8.5-18",
            RefHB23: "2.8.5-22",
            Expected: new DecimalType
            {
                Min = 0,
                Max = ExactNumber.Parse("359.99"),
                Precision = -2,
                Circular = true,
                Unit = new Reference<UnitDef> { Path = { new("INTERLIS"), new("m") } },
                Orientation = NumericType.AngleOrientation.CounterClockwise,
                SourceRange = new RangePosition(0, 0, 0, 53),
            }));

        yield return Rule(new(
            "Numeric with coordinate-domain reference system",
            "0 .. 100 <Refsys.CoordDomain>",
            RefHB: "3.8.5-19",
            RefHB23: "2.8.5-23",
            Expected: new DecimalType
            {
                Min = 0,
                Max = 100,
                Precision = 0,
                RefSystem = new RefSys
                {
                    Value = new RefSys.CoordDomainRef
                    {
                        Domain = new Reference<DomainDef> { Path = { new("Refsys"), new("CoordDomain") } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 29),
            }));

        yield return Rule(new(
            "Numeric with coordinate-domain reference system and axis",
            "0 .. 100 <Refsys.CoordDomain[1]>",
            RefHB: "3.8.5-19",
            RefHB23: "2.8.5-23",
            Expected: new DecimalType
            {
                Min = 0,
                Max = 100,
                Precision = 0,
                RefSystem = new RefSys
                {
                    Value = new RefSys.CoordDomainRef
                    {
                        Domain = new Reference<DomainDef> { Path = { new("Refsys"), new("CoordDomain") } },
                    },
                    Axis = 1,
                },
                SourceRange = new RangePosition(0, 0, 0, 32),
            }));

        yield return Rule(new(
            "Numeric with meta-object reference system",
            "0 .. 100 {Refsys.MetaObj}",
            RefHB: "3.8.5-19",
            RefHB23: "2.8.5-23",
            Expected: new DecimalType
            {
                Min = 0,
                Max = 100,
                Precision = 0,
                RefSystem = new RefSys
                {
                    Value = new RefSys.MetaObjectRef
                    {
                        Basket = new Reference<MetaDataBasketDef> { Path = { new("Refsys") } },
                        MetaObject = new Reference<MetaObjectDeclaration> { Path = { new("MetaObj") } },
                    },
                },
                SourceRange = new RangePosition(0, 0, 0, 25),
            }));

        yield return Rule(new(
            "Numeric with meta-object reference system and axis",
            "0 .. 100 {Refsys.MetaObj[2]}",
            RefHB: "3.8.5-19",
            RefHB23: "2.8.5-23",
            Expected: new DecimalType
            {
                Min = 0,
                Max = 100,
                Precision = 0,
                RefSystem = new RefSys
                {
                    Value = new RefSys.MetaObjectRef
                    {
                        Basket = new Reference<MetaDataBasketDef> { Path = { new("Refsys") } },
                        MetaObject = new Reference<MetaObjectDeclaration> { Path = { new("MetaObj") } },
                    },
                    Axis = 2,
                },
                SourceRange = new RangePosition(0, 0, 0, 28),
            }));

        yield return FullFile(new(
            "Extension range narrowing and precision example",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Normal = 0.00 .. 7.99;
                    Genau EXTENDS Normal = 0.0000 .. 7.9949;
                    Eingeschraenkt EXTENDS Normal = 1.00 .. 6.99;
            END Model.
            """,
            Description: """
                Worked example RefHB 3.8.5-4/-5: in extensions the range may only be narrowed and the precision
                (Stellenzahl) may not be changed. The example itself marks Genau as invalid ("falsch, da Stellenzahl
                grösser"); Eingeschraenkt narrows the range at the same precision and is valid.
                """,
            ExpectedErrors: ["Type check error in 'Model.Genau' at 5:8-5:48: the precision must match the inherited precision."],
            RefHB: "3.8.5-5",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: "ili2c does not enforce the precision rule and accepts Genau although RefHB 3.8.5-5 itself marks it as invalid (falsch, da Stellenzahl grösser); we reject per RefHB 3.8.5-4.",
            AssertOutput: false));

        yield return FullFile(new(
            "Extension range narrowing and precision example of INTERLIS 2.3",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Normal = 0.00 .. 7.99;
                    Genau EXTENDS Normal = 0.0000 .. 7.9949;
                    Gerundet EXTENDS Normal = 0.0000 .. 7.9999;
                    Eingeschraenkt EXTENDS Normal = 1.00 .. 6.99;
            END Model.
            """,
            Description: """
                Worked example RefHB 2.3 2.8.5-5/-6: an extension may only narrow the range, but may change the
                precision. 'Genau' is "richtig, da auch Normal darstellbar" — rounded to two digits it is 0.00 .. 7.99 —
                and 'Gerundet' (the example's second 'Genau') "falsch, da gerundet ausserhalb Normal", since 7.9999
                rounds to 8.00.
                """,
            ExpectedErrors: ["Type check error in 'Model.Gerundet' at 6:8-6:51: the value range rounded to the inherited precision must not be wider than the inherited range."],
            RefHB23: "2.8.5-6",
            Versions: [InterlisLanguage.Interlis23],
            Ili2cDivergenceReason: "ili2c accepts 'Gerundet', although the RefHB 2.3 2.8.5-6 example itself marks it as invalid (falsch, da gerundet ausserhalb Normal); we reject.",
            AssertOutput: false));

        yield return FullFile(new(
            "Extension unit compatibility example",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                UNIT
                    foot [ft] = 0.3048 [INTERLIS.m];
                DOMAIN
                    Distanz (ABSTRACT) = NUMERIC [INTERLIS.LENGTH];
                    MeterDist (ABSTRACT) EXTENDS Distanz = NUMERIC [INTERLIS.m];
                    FussDist (ABSTRACT) EXTENDS Distanz = NUMERIC [ft];
                    KurzeMeter EXTENDS MeterDist = 0.00 .. 100.00 [INTERLIS.m];
                    KurzeFuesse EXTENDS FussDist = 0.00 .. 100.00 [ft];
                    KurzeFuesse2 (ABSTRACT) EXTENDS KurzeMeter = NUMERIC [ft];
            END Model.
            """,
            Description: """
                Worked example: the unit of an extension must be an extension of (or compatible with) the base domain's
                unit. The derived 'foot' (defined from INTERLIS.m, RefHB 3.9.2-7) counts as an extension of LENGTH, so
                FussDist is legal; the last line is doubly wrong — a bound-less NUMERIC (abstract, RefHB 3.8.5-1) can
                not extend the concrete range it inherits from KurzeMeter, and its [ft] overrides the inherited concrete
                unit m (RefHB 3.8.5-10).
                """,
            ExpectedErrors:
            [
                "Type check error in 'Model.KurzeFuesse2' at 11:8-11:66: an abstract NUMERIC can not extend a concrete numeric range.",
                "Type check error in 'Model.KurzeFuesse2' at 11:8-11:66: the inherited concrete unit 'm' can not be overridden.",
            ],
            RefHB: "3.8.5-13",
            RefHB23: "2.8.5-17",
            AssertOutput: false));

        // The refSys forms ('<Coord>' / '{Frame}') reference a reference system that must be defined;
        // they are exercised in a full reference-system context in the 3.10.3 tests, where ili2c also
        // accepts them. Standalone they diverge from ili2c (unresolved reference system).
    }

    private static string Wrap(string fragment) => $"""
        MODEL Model AT "http://example.com" VERSION "1.0.0" =
            TOPIC Topic =
                CLASS ClassName =
                    attr : {fragment};
                END ClassName;
            END Topic;
        END Model.
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(NumericTypeTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadNumericType(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitNumericType(p.numericType()));
    }
}
