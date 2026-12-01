using Geowerkstatt.Interlis.Compiler.AST;
using System.Text.RegularExpressions;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;

namespace Geowerkstatt.Interlis.Compiler;

public class CommentTest
{
    // Two kinds of cases, ordered by reference-handbook chapter:
    //  - FullFile cases are complete files; comments standing on their own between top-level tokens are verified
    //    with the main interlis rule (ReadComment).
    //  - Rule cases are modelDef fragments; documentation comments and meta attributes attached to a definition
    //    are verified with the modelDef rule (ReadDefinitionComment) and wrapped into a complete file for the comparison.
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        yield return Rule(new(
            "Explanation after model version",
            """
            MODEL Test AT "http://foo.test" VERSION "123" //an explanation// =
            END Test.
            """,
            RefHB: "3.2.6-3",
            RefHB23: "2.2.6-3",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations = { new RangePosition(0, 6, 0, 10), new RangePosition(1, 4, 1, 8) },
                Imports =
                {
                    { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) },
                },
                URI = "http://foo.test",
                Version = "123",
                Explanation = "an explanation",
            }));

        yield return Rule(new(
            "Explanation terminates at first double slash",
            """
            MODEL Test AT "http://foo.test" VERSION "123" //bad // inside// =
            END Test.
            """,
            ExpectedErrors: ["Compile error at 1:55-1:61 mismatched input 'inside' expecting {'=', 'TRANSLATION'}."],
            RefHB: "3.2.6-1",
            RefHB23: "2.2.6-1",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations = { new RangePosition(0, 6, 0, 10) },
                Imports =
                {
                    { "INTERLIS", (false, new Reference<ModelDef> { Path = { new("INTERLIS") } }) },
                },
                URI = "http://foo.test",
                Version = "123",
                Explanation = "bad ",
            }));

        yield return FullFile(new(
            "Line comment",
            """
            !! a line comment

            """,
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return FullFile(new(
            "Bare line comment at end of file",
            """
            !!
            """,
            Description: "A line comment without text and without a trailing line break ends at the end of the file.",
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return Rule(new(
            "Bare line comment with LF line endings",
            Regex.Replace("""
            MODEL Test AT "http://foo.test" VERSION "123" =
            !!
            END Test.
            """, @"(\r\n|\r|\n)", "\n"),
            Description: """
                A line comment ends at the line end, also when nothing follows the '!!', so the next line is
                not part of the comment (the lexer used to take the LF as comment text and swallow the next line).
                """,
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Ili2cDivergenceReason: """
                we accept this model, ili2c rejects it: its line comment rule takes the LF after a bare '!!'
                as comment text and swallows 'END Test.'; RefHB 3.2.8.1-1 ends a line comment at the line end
                """,
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 10),
                    new RangePosition(2, 4, 2, 8)
                },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Bare line comment with CRLF line endings",
            Regex.Replace("""
            MODEL Test AT "http://foo.test" VERSION "123" =
            !!
            END Test.
            """, @"(\r\n|\r|\n)", "\r\n"),
            Description: "A line comment ends at the line end, also when nothing follows the '!!'.",
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(0, 6, 0, 10),
                    new RangePosition(2, 4, 2, 8)
                },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Line comment with only spaces",
            "!!   \nMODEL Test AT \"http://foo.test\" VERSION \"123\" =\nEND Test.",
            Description: "A line comment consisting of trailing spaces only ends at the line end.",
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(1, 6, 1, 10),
                    new RangePosition(2, 4, 2, 8)
                },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Bare line comment before meta attributes",
            Regex.Replace("""
            !!
            !!@ key = value
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """, @"(\r\n|\r|\n)", "\n"),
            Description: """
                The bare line comment ends at its line end, so the next line is a meta attribute
                (a line comment starting with '!!@') and not part of the bare comment.
                ili2c accepts the file too, but its line comment rule swallows the '!!@' line in an LF file.
                """,
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Ech0117: "3-3",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(2, 6, 2, 10),
                    new RangePosition(3, 4, 3, 8)
                },
                MetaAttributes = { { "key", "value" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "With meta attributes",
            """
            !!@ key1 = "value with spaces and escapes: \" \\ \u00f8 \uD83D\uDE0E"; key2 = #ff1234/256.0e-10
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """,
            RefHB: "3.2.8.1-1",
            RefHB23: "2.2.8.1-1",
            Ech0117: "4.2-2",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(1, 6, 1, 10),
                    new RangePosition(2, 4, 2, 8)
                },
                MetaAttributes = { { "key1", "value with spaces and escapes: \" \\ ø \U0001F60E" }, { "key2", "#ff1234/256.0e-10" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Duplicate meta attributes",
            """
            !!@ KEY_A = red; KEY_B = 1; KEY_B = 2
            !!@ OTHER_KEY = "value"; KEY_A = green
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """,
            ExpectedInfo:
            [
                "Compile info at 1:28-1:33 Duplicate meta attribute 'KEY_B', only the last value is used.",
                "Compile info at 2:25-2:30 Duplicate meta attribute 'KEY_A', only the last value is used.",
                "Compile info at 3:0-3:5 modelDef has meta attributes with duplicate keys: 'KEY_A', 'KEY_B'.",
            ],
            RefHB: "3.2.8.1-1",
            RefHB23: "2.2.8.1-1",
            Ech0117: "2.1-3",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(2, 6, 2, 10),
                    new RangePosition(3, 4, 3, 8)
                },
                MetaAttributes = { { "KEY_A", "green" }, { "KEY_B", "2" }, { "OTHER_KEY", "value" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Unclosed meta comment string",
            Regex.Replace("""
            !!@ key = "value
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """, @"(\r\n|\r|\n)", "\r\n"),
            Description: """
                The line comment, and with it the meta attribute, ends at the line end (RefHB 3.2.8.1-1, eCH-0117 3-2).
                A malformed meta attribute is only noted: it lives in a comment, so the model stays valid (eCH-0117 3-1).
                """,
            ExpectedInfo: [@"Compile info at 1:16-2:0 Malformed meta attribute: extraneous input '\r\n' expecting {DOUBLE_QUOTE_CLOSE, LITERAL_NEWLINE, LITERAL_TEXT, '\\', '\""', UNICODE, INVALID_UNICODE, UNKNOWN_ESCAPE}."],
            RefHB: "3.2.8.1-1",
            RefHB23: "2.2.8.1-1",
            Ech0117: "4.2-9",
            Ili2cDivergenceReason: "ili2c rejects a meta attribute it cannot parse (\"failed to parse Metavalue\"); the '!!@' line is a line comment (RefHB 3.2.8.1-1), so the model is valid INTERLIS and we only note the malformed meta attribute (eCH-0117 3-1).",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(1, 6, 1, 10),
                    new RangePosition(2, 4, 2, 8)
                },
                MetaAttributes = { { "key", "value" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Meta comment string continued on the next meta comment line",
            Regex.Replace("""
            !!@ key = "value continued on the
            !!@ next meta comment line"; other = 1
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """, @"(\r\n|\r|\n)", "\r\n"),
            Description: """
                A meta attribute ends with its line comment at the line end (eCH-0117 3-1/3-2, RefHB 3.2.8.1-1), so a
                string value cannot continue on the next line: the string is unclosed and the next '!!@' line is a
                malformed meta attribute of its own (every '!!@' starts a new 'Name = Value', eCH-0117 4.2-2). The model
                itself is valid INTERLIS, so the malformed meta attributes are only noted. ili2c joins consecutive '!!@'
                lines with ';' and reads the value "value continued on the;next meta comment line".
                """,
            ExpectedInfo:
            [
                @"Compile info at 1:33-2:0 Malformed meta attribute: extraneous input '\r\n' expecting {DOUBLE_QUOTE_CLOSE, LITERAL_NEWLINE, LITERAL_TEXT, '\\', '\""', UNICODE, INVALID_UNICODE, UNKNOWN_ESCAPE}.",
                "Compile info at 2:9-2:13 Malformed meta attribute: missing '=' at 'meta'.",
                "Compile info at 2:14-2:21 Malformed meta attribute: mismatched input 'comment' expecting {';', META_COMMENT_CLOSE}.",
            ],
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Ech0117: "3-2",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(2, 6, 2, 10),
                    new RangePosition(3, 4, 3, 8)
                },
                MetaAttributes = { { "key", "value continued on the" }, { "next", "meta" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Empty meta comment line",
            Regex.Replace("""
            !!@ technicalContact=mailto:info@foo.test
            !!@

            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """, @"(\r\n|\r|\n)", "\r\n"),
            Description: """
                '!!@' with nothing after it is a line comment (RefHB 3.2.8.1-1) that contains no meta attribute: eCH-0117
                adds meta attributes inside line comments without changing the language (3-1), so the empty comment is
                accepted and contributes nothing.
                """,
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Ech0117: "3-1",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(3, 6, 3, 10),
                    new RangePosition(4, 4, 4, 8)
                },
                MetaAttributes = { { "technicalContact", "mailto:info@foo.test" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return Rule(new(
            "Empty meta comment between meta attributes",
            """
            !!@ key1 = a
            !!@
            !!@ key2 = "b"
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """,
            Description: "The empty meta comment neither ends the meta attribute block nor contributes to it (RefHB 3.2.8.1-1, eCH-0117 3-1).",
            RefHB: "3.2.8.1-1",
            Versions: [InterlisLanguage.Interlis24],
            Ech0117: "3-1",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(3, 6, 3, 10),
                    new RangePosition(4, 4, 4, 8)
                },
                MetaAttributes = { { "key1", "a" }, { "key2", "b" } },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));

        yield return FullFile(new(
            "Block comment",
            """
            /* Block comment */
            """,
            RefHB: "3.2.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return FullFile(new(
            "Nested block comments",
            """
            /* Block comment /* nested block comment */ end of Block comment */
            """,
            RefHB: "3.2.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return FullFile(new(
            "Multi-line block comment",
            """
            /* Block comment
            spanning multiple
            lines */
            """,
            RefHB: "3.2.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return FullFile(new(
            "Block comment containing line comment",
            """
            /* Block comment
            !! a line comment inside block
            */
            """,
            RefHB: "3.2.8.2-1",
            Versions: [InterlisLanguage.Interlis24],
            Expected: new InterlisEnvironment
            {
                Version = 2.4,
                Content = { { InternalModel.Interlis.Name, InternalModel.Interlis } },
            }));

        yield return Rule(new(
            "With documentation comment",
            Regex.Replace("""
            /**
             * Documentation String
             */
            MODEL Test AT "http://foo.test" VERSION "123" =
            END Test.
            """, @"(\r\n|\r|\n)", "\r\n"),
            RefHB: "3.2.8.2-1",
            RefHB23: "2.2.8.2-1",
            Expected: new ModelDef
            {
                Name = "Test",
                NameLocations =
                {
                    new RangePosition(3, 6, 3, 10),
                    new RangePosition(4, 4, 4, 8)
                },
                DocComments = { string.Join("\r\n", "/**", " * Documentation String", " */") },
                URI = "http://foo.test",
                Version = "123",
                Imports =
                {
                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) }
                },
            }));
    }

    private static string Wrap(string fragment) => $"""
        {fragment}
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(CommentTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadComment(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitInterlis(p.interlis()));
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadDefinitionComment(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitModelDef(p.modelDef()));
    }
}
