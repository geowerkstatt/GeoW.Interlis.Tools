using System.Reflection;

namespace Geowerkstatt.Interlis.Compiler;

public class InterlisLanguageTest
{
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

    [Test]
    public async Task KeywordSetsAreDisjoint()
    {
        await Assert.That(InterlisLanguage.KeywordsNewInInterlis24.Intersect(InterlisLanguage.FormerInterlis1Keywords)).IsEmpty();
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
