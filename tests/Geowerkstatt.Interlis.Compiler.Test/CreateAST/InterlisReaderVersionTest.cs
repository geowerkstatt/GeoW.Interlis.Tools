namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// The version of the <c>INTERLIS x.y;</c> header (RefHB 2.4 3.3-4, RefHB 2.3 2.3-4) is read from the token stream
/// before parsing and decides the <see cref="InterlisLanguage"/> the input is read as.
/// </summary>
public class InterlisReaderVersionTest
{
    [Test]
    [Arguments("INTERLIS 2.3;", 2.3)]
    [Arguments("INTERLIS 2.4;", 2.4)]
    [Arguments("INTERLIS 2;", 2.0)]
    [Arguments("/* comment */ !! line comment\n  INTERLIS 2.3;\nMODEL M AT \"foo:test\" VERSION \"1\" = END M.", 2.3)]
    [Arguments("INTERLIS 2.3", 2.3)]
    [Arguments("", null)]
    [Arguments("INTERLIS;", null)]
    [Arguments("INTERLIS \"2.3\";", null)]
    [Arguments("MODEL M AT \"foo:test\" VERSION \"1\" = END M.", null)]
    public async Task ReadVersionReadsTheHeader(string input, double? expectedVersion)
    {
        var tokenStream = new InterlisReader().RunLexer(new StringReader(input));

        await Assert.That(InterlisReader.ReadVersion(tokenStream)).IsEqualTo(expectedVersion);
    }

    [Test]
    public async Task ReadRuleReadsAFileAsTheLanguageOfItsHeader()
    {
        var language = new InterlisReader().ReadRule(new StringReader("INTERLIS 2.3;"), (parser, visitor) =>
        {
            visitor.VisitInterlis(parser.interlis());
            return visitor.Language;
        });

        await Assert.That(language).IsSameReferenceAs(InterlisLanguage.Interlis23);
    }

    [Test]
    public async Task ReadRuleReadsAFragmentAs24ByDefault()
    {
        var language = ReadClassFragment(language: null);

        await Assert.That(language).IsSameReferenceAs(InterlisLanguage.Interlis24);
    }

    [Test]
    public async Task ReadRuleReadsAFragmentAsTheGivenLanguage()
    {
        var language = ReadClassFragment(InterlisLanguage.Interlis23);

        await Assert.That(language).IsSameReferenceAs(InterlisLanguage.Interlis23);
    }

    private static InterlisLanguage ReadClassFragment(InterlisLanguage? language)
        => new InterlisReader().ReadRule(new StringReader("CLASS A = END A;"), (parser, visitor) =>
        {
            visitor.VisitClassDef(parser.classDef());
            return visitor.Language;
        }, language: language);
}
