using Antlr4.Runtime;
using Geowerkstatt.Interlis.Compiler.Test;
using Microsoft.Extensions.Logging;

namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// The lexer knows the reserved words of INTERLIS 2.4; <see cref="InterlisReader.RunLexer"/>
/// turns the tokens of the words the file's language does not reserve (<see cref="InterlisLanguage.KeywordsUsableAsNames"/>)
/// into identifiers, so that an INTERLIS 2.3 file may use them as names (RefHB 2.3 Tabelle 1, 2.2.7-3).
/// </summary>
public class KeywordRewriteTest
{
    private const string Input = "CONTEXT : MULTISURFACE; !! CONTEXT in a comment\nDate : DATE;";

    [Test]
    public async Task RewritesTheKeywordsNewIn24ToIdentifiersFor23()
    {
        var logProvider = new TestLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logProvider));
        var reader = new InterlisReader(loggerFactory);
        var tokenStream = reader.RunLexer(new StringReader(Input), language: InterlisLanguage.Interlis23);

        using (Assert.Multiple())
        {
            await Assert.That(DefaultChannelTypes(tokenStream)).IsEquivalentTo(
            [
                Interlis24Lexer.IDENTIFIER, Interlis24Lexer.COLON, Interlis24Lexer.IDENTIFIER, Interlis24Lexer.SEMICOLON,
                Interlis24Lexer.IDENTIFIER, Interlis24Lexer.COLON, Interlis24Lexer.DATE, Interlis24Lexer.SEMICOLON,
                Interlis24Lexer.Eof,
            ]);
            await Assert.That(logProvider.GetMessages()).IsEquivalentTo(
            [
                "'CONTEXT' at 1:0-1:7 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                "'MULTISURFACE' at 1:10-1:22 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
            ]);
        }
    }

    /// <summary>The message carries the token's range with the source URI of the stream, like every other diagnostic of the reader.</summary>
    [Test]
    public async Task MessageCarriesTheRangeWithTheSourceUri()
    {
        var collector = new DiagnosticCollector(LogLevel.Information);
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(collector));
        var reader = new InterlisReader(loggerFactory);
        reader.RunLexer(new StringReader("CONTEXT"), sourceUri: "file:///model.ili", language: InterlisLanguage.Interlis23);

        await Assert.That(collector.Diagnostics).IsEquivalentTo(
        [
            new CollectedDiagnostic(
                LogLevel.Information,
                "'CONTEXT' at 1:0-1:7 is a keyword in INTERLIS 2.4; rename it to ease the transition to INTERLIS 2.4.",
                new AST.RangePosition(0, 0, 0, 7, "file:///model.ili")),
        ]);
    }

    private static List<int> DefaultChannelTypes(CommonTokenStream tokenStream)
        => tokenStream.GetTokens().Where(token => token.Channel == TokenConstants.DefaultChannel).Select(token => token.Type).ToList();
}
