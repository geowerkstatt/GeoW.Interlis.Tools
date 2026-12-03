using Antlr4.Runtime;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Geowerkstatt.Interlis.Compiler;

public class InterlisLanguageTest
{
    /// <summary>The reserved word a lexer token type stands for, as the lexer grammar spells it.</summary>
    private static string Word(int tokenType) => Interlis24Lexer.DefaultVocabulary.GetLiteralName(tokenType).Trim('\'');

    /// <summary>
    /// Tabelle 1 of RefHB 2.3 (2.2.7-3), typed from the manual: the 154 words INTERLIS 2.3 reserves (2.2.7-2),
    /// including the words kept from INTERLIS 1.
    /// </summary>
    private static readonly string[] ReservedWordsOfRefHB23 =
    [
        "ABSTRACT", "ACCORDING", "AGGREGATES", "AGGREGATION", "ALL", "AND", "ANY", "ANYCLASS",
        "ANYSTRUCTURE", "ARCS", "AREA", "AS", "ASSOCIATION", "AT", "ATTRIBUTE", "ATTRIBUTES",
        "BAG", "BASE", "BASED", "BASKET", "BINARY", "BLACKBOX", "BLANK", "BOOLEAN",
        "BY", "CARDINALITY", "CIRCULAR", "CLASS", "CLOCKWISE", "CODE", "CONSTRAINT", "CONSTRAINTS",
        "CONTINUE", "CONTINUOUS", "CONTOUR", "CONTRACTED", "COORD", "COORD2", "COORD3", "COUNTERCLOCKWISE",
        "DATE", "DEFAULT", "DEFINED", "DEGREES", "DEPENDS", "DERIVATIVES", "DERIVED", "DIM1",
        "DIM2", "DIRECTED", "DOMAIN", "END", "ENUMTREEVAL", "ENUMVAL", "EQUAL", "EXISTENCE",
        "EXTENDED", "EXTENDS", "EXTERNAL", "FINAL", "FIRST", "FIX", "FONT", "FORM",
        "FORMAT", "FREE", "FROM", "FUNCTION", "GRADS", "GRAPHIC", "HALIGNMENT", "HIDING",
        "I16", "I32", "IDENT", "IMPORTS", "IN", "INHERITANCE", "INSPECTION", "INTERLIS",
        "JOIN", "LAST", "LINE", "LINEATTR", "LINESIZE", "LIST", "LNBASE", "LOCAL",
        "MANDATORY", "METAOBJECT", "MODEL", "MTEXT", "NAME", "NO", "NOT", "NULL",
        "NUMERIC", "OBJECT", "OBJECTS", "OF", "OID", "ON", "OPTIONAL", "OR",
        "ORDERED", "OTHERS", "OVERLAPS", "PARAMETER", "PARENT", "PERIPHERY", "PI", "POLYLINE",
        "PROJECTION", "RADIANS", "REFERENCE", "REFSYSTEM", "REQUIRED", "RESTRICTION", "ROTATION", "SET",
        "SIGN", "STRAIGHTS", "STRUCTURE", "SUBDIVISION", "SURFACE", "SYMBOLOGY", "TABLE", "TEXT",
        "THATAREA", "THIS", "THISAREA", "TID", "TIDSIZE", "TO", "TOPIC", "TRANSFER",
        "TRANSIENT", "TRANSLATION", "TYPE", "UNDEFINED", "UNION", "UNIQUE", "UNIT", "UNQUALIFIED",
        "URI", "VALIGNMENT", "VERSION", "VERTEX", "VERTEXINFO", "VIEW", "WHEN", "WHERE",
        "WITH", "WITHOUT",
    ];

    /// <summary>
    /// Tabelle 1 of RefHB 2.4 (3.2.7-3 to 3.2.7-5), typed from the manual: the 168 words INTERLIS 2.4 reserves (3.2.7-2).
    /// </summary>
    private static readonly string[] ReservedWordsOfRefHB24 =
    [
        "ABSTRACT", "ACCORDING", "AGGREGATES", "AGGREGATION", "ALL", "AND", "ANY", "ANYCLASS",
        "ANYSTRUCTURE", "ARCS", "AREA", "AS", "ASSOCIATION", "AT", "ATTRIBUTE", "ATTRIBUTES",
        "BAG", "BASE", "BASED", "BASKET", "BINARY", "BLACKBOX", "BLANK", "BOOLEAN",
        "BY", "CARDINALITY", "CHARSET", "CIRCULAR", "CLASS", "CLOCKWISE", "CODE", "CONSTRAINT",
        "CONSTRAINTS", "CONTEXT", "CONTINUE", "CONTINUOUS", "CONTOUR", "CONTRACTED", "COORD", "COORD2",
        "COORD3", "COUNTERCLOCKWISE", "DATE", "DATETIME", "DEFAULT", "DEFERRED", "DEFINED", "DEGREES",
        "DEPENDS", "DERIVATIVES", "DERIVED", "DIM1", "DIM2", "DIRECTED", "DOMAIN", "END",
        "ENUMTREEVAL", "ENUMVAL", "EQUAL", "EXISTENCE", "EXTENDED", "EXTENDS", "EXTERNAL", "FINAL",
        "FIRST", "FIX", "FONT", "FORM", "FORMAT", "FREE", "FROM", "FUNCTION",
        "GENERIC", "GENERICS", "GRADS", "GRAPHIC", "HALIGNMENT", "HIDING", "I16", "I32",
        "IDENT", "IMPORTS", "IN", "INHERITANCE", "INSPECTION", "INTERLIS", "JOIN", "LAST",
        "LINE", "LINEATTR", "LINESIZE", "LIST", "LNBASE", "LOCAL", "MANDATORY", "METAOBJECT",
        "MODEL", "MTEXT", "MULTIAREA", "MULTICOORD", "MULTIPOLYLINE", "MULTISURFACE", "NAME", "NO",
        "NOINCREMENTALTRANSFER", "NOT", "NULL", "NUMERIC", "OBJECT", "OBJECTS", "OF", "OID",
        "ON", "OPTIONAL", "OR", "ORDERED", "OTHERS", "OVERLAPS", "PARAMETER", "PARENT",
        "PERIPHERY", "PI", "POLYLINE", "PROJECTION", "RADIANS", "REFERENCE", "REFSYS", "REFSYSTEM",
        "REQUIRED", "RESTRICTION", "ROTATION", "SET", "SIGN", "STRAIGHTS", "STRUCTURE", "SUBDIVISION",
        "SURFACE", "SYMBOLOGY", "TABLE", "TEXT", "THATAREA", "THIS", "THISAREA", "TID",
        "TIDSIZE", "TIMEOFDAY", "TO", "TOPIC", "TRANSFER", "TRANSIENT", "TRANSLATION", "TYPE",
        "UNDEFINED", "UNION", "UNIQUE", "UNIT", "UNQUALIFIED", "URI", "VALIGNMENT", "VERSION",
        "VERTEX", "VERTEXINFO", "VIEW", "WHEN", "WHERE", "WITH", "WITHOUT", "XMLNS",
    ];

    /// <summary>
    /// <c>XML</c> is a keyword of both versions (BlackboxType: RefHB 2.3 2.8.10-3, RefHB 2.4 3.8.10-3) that neither
    /// Tabelle 1 lists. The lexer reserves it like the listed words, and it is reserved in both versions.
    /// </summary>
    private static readonly string[] KeywordsMissingFromBothTables = ["XML"];

    /// <summary>
    /// The token types of all keywords of the lexer: every token whose fixed text is a word in capitals, such as
    /// <c>'CLASS'</c>; symbols such as <c>';'</c> and tokens without fixed text such as <c>IDENTIFIER</c> are left out.
    /// Read from the generated lexer, so a keyword added to the grammar reaches these tests without being typed here.
    /// </summary>
    private static List<int> LexerKeywords()
        => Enumerable.Range(1, ((Vocabulary)Interlis24Lexer.DefaultVocabulary).getMaxTokenType())
            .Where(tokenType => Interlis24Lexer.DefaultVocabulary.GetLiteralName(tokenType) is { } literal && Regex.IsMatch(literal, "^'[A-Z][A-Z0-9]*'$"))
            .ToList();

    [Test]
    [Arguments(2.3, 2.3)]
    [Arguments(2.4, 2.4)]
    [Arguments(2.2, 2.4)]
    [Arguments(null, 2.4)]
    public async Task ForVersionMapsSupportedVersionsAndFallsBackTo24(double? version, double expectedLanguageVersion)
    {
        await Assert.That(InterlisLanguage.ForVersion(version).Version).IsEqualTo(expectedLanguageVersion);
    }

    [Test]
    public async Task FindVersionDoesNotFallBack()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InterlisLanguage.FindVersion(2.3)).IsSameReferenceAs(InterlisLanguage.Interlis23);
            await Assert.That(InterlisLanguage.FindVersion(2.4)).IsSameReferenceAs(InterlisLanguage.Interlis24);
            await Assert.That(InterlisLanguage.FindVersion(2.2)).IsNull();
            await Assert.That(InterlisLanguage.FindVersion(null)).IsNull();
        }
    }

    [Test]
    public async Task DisplayNameShowsTheVersion()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InterlisLanguage.Interlis23.DisplayName).IsEqualTo("INTERLIS 2.3");
            await Assert.That(InterlisLanguage.Interlis24.ToString()).IsEqualTo("INTERLIS 2.4");
        }
    }

    /// <summary>
    /// A flag exists only for a difference between the versions: one that is equal in both instances is not a
    /// difference and must not exist (it would never guard anything).
    /// </summary>
    [Test]
    public async Task EveryFlagDiffersBetweenTheVersions()
    {
        var flags = typeof(InterlisLanguage)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(bool))
            .ToList();

        using (Assert.Multiple())
        {
            await Assert.That(flags).IsNotEmpty();
            foreach (var flag in flags)
            {
                var in23 = (bool)flag.GetValue(InterlisLanguage.Interlis23)!;
                var in24 = (bool)flag.GetValue(InterlisLanguage.Interlis24)!;
                await Assert.That(in23).IsNotEqualTo(in24).Because($"{flag.Name} is equal in both versions and therefore not a difference");
            }
        }
    }

    /// <summary>RefHB 2.3 2.2.7-2 reserves DATE for INTERLIS 1 compatibility; RefHB 2.4 3.8.7-3 only gives it a use again.</summary>
    [Test]
    public async Task DateIsAFormerInterlis1KeywordNotA24Keyword()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InterlisLanguage.FormerInterlis1Keywords).Contains(Interlis24Lexer.DATE);
            await Assert.That(InterlisLanguage.KeywordsNewInInterlis24).DoesNotContain(Interlis24Lexer.DATE);
        }
    }

    [Test]
    public async Task LexerKeywordsAreTabelle1OfRefHB24PlusXml()
    {
        await Assert.That(LexerKeywords().Select(Word).Order())
            .IsEquivalentTo(ReservedWordsOfRefHB24.Concat(KeywordsMissingFromBothTables).Order());
    }

    [Test]
    public async Task Tabelle1OfRefHB24AddsTheFourteenWordsToTabelle1OfRefHB23()
    {
        using (Assert.Multiple())
        {
            await Assert.That(ReservedWordsOfRefHB24.Except(ReservedWordsOfRefHB23).Order())
                .IsEquivalentTo(InterlisLanguage.KeywordsNewInInterlis24.Select(Word).Order());
            await Assert.That(ReservedWordsOfRefHB23.Except(ReservedWordsOfRefHB24)).IsEmpty();
        }
    }

    [Test]
    public async Task FormerInterlis1KeywordsStandInBothTables()
    {
        var formerKeywords = InterlisLanguage.FormerInterlis1Keywords.Select(Word).ToList();

        using (Assert.Multiple())
        {
            await Assert.That(formerKeywords.Except(ReservedWordsOfRefHB23)).IsEmpty();
            await Assert.That(formerKeywords.Except(ReservedWordsOfRefHB24)).IsEmpty();
        }
    }

    /// <summary>
    /// Every keyword of the lexer falls into exactly one class: reserved in both versions (in Tabelle 1 of RefHB 2.3,
    /// or XML, and not kept from INTERLIS 1), new in INTERLIS 2.4 (<see cref="InterlisLanguage.KeywordsNewInInterlis24"/>),
    /// or a former INTERLIS 1 keyword (<see cref="InterlisLanguage.FormerInterlis1Keywords"/>). A keyword added to the
    /// grammar without a place in the table fails here.
    /// </summary>
    [Test]
    public async Task EveryLexerKeywordIsClassified()
    {
        var reservedInBothVersions = ReservedWordsOfRefHB23.Concat(KeywordsMissingFromBothTables).ToHashSet(StringComparer.Ordinal);

        using (Assert.Multiple())
        {
            foreach (var tokenType in LexerKeywords())
            {
                var classes = new[]
                {
                    reservedInBothVersions.Contains(Word(tokenType)) && !InterlisLanguage.FormerInterlis1Keywords.Contains(tokenType),
                    InterlisLanguage.KeywordsNewInInterlis24.Contains(tokenType),
                    InterlisLanguage.FormerInterlis1Keywords.Contains(tokenType),
                };
                await Assert.That(classes.Count(isInClass => isInClass)).IsEqualTo(1).Because($"{Word(tokenType)} must be reserved in both versions, new in 2.4 or a former INTERLIS 1 keyword");
            }
        }
    }

    [Test]
    public async Task IsKeywordUsableAsNameMatchesTheSpelling()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InterlisLanguage.Interlis23.IsKeywordUsableAsName("MULTISURFACE")).IsTrue();
            await Assert.That(InterlisLanguage.Interlis23.IsKeywordUsableAsName("Multisurface")).IsFalse();
            await Assert.That(InterlisLanguage.Interlis23.IsKeywordUsableAsName("DATE")).IsFalse();
            await Assert.That(InterlisLanguage.Interlis24.IsKeywordUsableAsName("MULTISURFACE")).IsFalse();
        }
    }
}
