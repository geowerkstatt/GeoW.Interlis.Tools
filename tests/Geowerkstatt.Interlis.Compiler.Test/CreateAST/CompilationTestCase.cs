namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// A single data-driven compiler test case. The same instance can drive an AST/log assertion
/// (<see cref="TestTools.AssertReadFile"/> / <see cref="TestTools.AssertReadRule"/>) and the ili2c
/// comparison (<c>CompilerComparisonTest</c>), so some members only apply to one of those usages.
/// Authored through the <see cref="Rule"/> / <see cref="FullFile"/> factories (pulled in with
/// <c>using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;</c>) in a class's chapter-ordered <c>GetCases()</c>.
/// </summary>
/// <param name="Name">The case display name, shown in the test output and used by the comparison (with a per-class prefix).</param>
/// <param name="Input">
/// The INTERLIS source to compile, without the <c>INTERLIS x.y;</c> header line: a complete file for the full-file
/// test and the ili2c comparison, or a fragment for the rule-level test, i.e. the text of a single parser rule such
/// as an attribute or a model. Each generated test puts the header of its INTERLIS version on line 1 (for a fragment,
/// line 1 of the scaffold), so line numbers in expected messages count it. A case about the header itself writes the
/// whole file and sets <c>Versions: AsWritten</c>.
/// </param>
/// <param name="Description">
/// Optional prose explaining what the case covers and why it is expected to behave the way it does — the INTERLIS
/// rule under test, the reason an input is rejected, the RefHB argument behind an expectation. Written to the test
/// output verbatim, so it shows up next to a failing test instead of only in the source. Purely informational and
/// optional; a case whose <paramref name="Name"/> already says everything needs none.
/// </param>
/// <param name="ExpectedErrors">
/// The messages the Geowerkstatt compiler is expected to log at error level or above, in order.
/// <see langword="null"/> is treated as "no errors" (an empty list). Used by the AST/log assertions; ignored by
/// the ili2c comparison, which only looks at whether each compiler produced any errors at all.
/// </param>
/// <param name="ExpectedWarnings">
/// The messages the Geowerkstatt compiler is expected to log at warning level, in order;
/// <see langword="null"/> is treated as "no warnings". Asserted separately from <paramref name="ExpectedErrors"/>, so a case shows at a glance that its input is
/// accepted. Ignored by the ili2c comparison, for which a warning does not make an input invalid.
/// </param>
/// <param name="ExpectedInfo">
/// The messages the Geowerkstatt compiler is expected to log at information level or below, in order;
/// <see langword="null"/> is treated as "no messages". Asserted separately from <paramref name="ExpectedWarnings"/>, so a
/// case shows whether a message is a warning or only a note. Ignored by the ili2c comparison.
/// </param>
/// <param name="Expected">
/// The expected AST the parsed result is deep-compared against when <paramref name="AssertOutput"/> is
/// <see langword="true"/> and no <paramref name="Verify"/> is given. <see langword="null"/> asserts the produced AST
/// is also <see langword="null"/>. Ignored by the ili2c comparison.
/// </param>
/// <param name="AssertOutput">
/// Whether to check the produced AST, against <paramref name="Expected"/> or with <paramref name="Verify"/>. Set to
/// <see langword="false"/> when only the emitted diagnostics matter (e.g. error cases, or large files whose
/// full AST is not worth spelling out). Ignored by the ili2c comparison.
/// </param>
/// <param name="Verify">
/// Asserts on the produced AST instead of the deep comparison against <paramref name="Expected"/>, for a case where
/// only a detail matters that the comparison ignores or that would be lost in a full expected AST, e.g. what a
/// reference resolves to (<see cref="TestTools.ReferenceTargets"/>). Receives the result of the full-file or
/// rule-level parse. Leave <paramref name="Expected"/> unset and <paramref name="AssertOutput"/> on when using it.
/// Ignored by the ili2c comparison.
/// </param>
/// <param name="RefHB">
/// Optional INTERLIS 2.4 reference-handbook paragraph tag in digit form (e.g. <c>"3.5.3-4"</c>), written to the
/// test output as a clickable link for traceability. Purely informational.
/// </param>
/// <param name="RefHB23">
/// Optional INTERLIS 2.3 reference-handbook paragraph tag in digit form (e.g. <c>"2.5.3-4"</c>), written to the
/// test output as a clickable link. A case tested with INTERLIS 2.3 (see <paramref name="Versions"/>) cites
/// the RefHB 2.3 paragraph that backs its expectation here, next to the 2.4 paragraph in <paramref name="RefHB"/>;
/// a 2.3-only case cites only this one. Purely informational.
/// </param>
/// <param name="Ech0117">
/// Optional eCH-0117 meta-attribute tag, written to the test output as a clickable link. Purely informational.
/// </param>
/// <param name="Ili2cDivergenceReason">
/// The reason ili2c is known to disagree with the Geowerkstatt compiler on this input — one compiler accepts it
/// while the other rejects it — or <see langword="null"/> when both compilers agree (the default). When set, the
/// ili2c comparison asserts that the two compilers DIVERGE instead of agree, so the test turns red if a future
/// ili2c version changes its behaviour for this input — surfacing the change rather than silently masking it —
/// and the reason is written to the test output. State the direction (which compiler accepts/rejects) and, where
/// relevant, the RefHB rule that backs our behaviour.
/// </param>
/// <param name="IsFullFile">
/// Whether <paramref name="Input"/> is a complete file (full-file parse) rather than a parser-rule fragment
/// (rule-level parse). Not set by hand: the <see cref="Rule"/> / <see cref="FullFile"/> factories set it, and the
/// data sources <see cref="RuleRows"/>, <see cref="FullFileRows"/> and <see cref="ComparisonRows"/> use it to pick
/// their cases.
/// </param>
/// <param name="Versions">
/// The INTERLIS versions to test the case with; each version becomes a test of its own, named <c>Name [2.3]</c>.
/// <see langword="null"/> (the default) means INTERLIS 2.4 only, with the name unchanged; a case opts in with
/// <c>Versions: InterlisLanguage.All</c> or <c>Versions: [InterlisLanguage.Interlis23]</c>. The expectations must hold
/// for every listed version, so list 2.3 only where RefHB 2.3 states the same rule (cite it in
/// <paramref name="RefHB23"/>); a construct whose versions differ needs a case per version. <see cref="AsWritten"/>
/// tests a file that has its own header once, as written. Inside a generated test, <c>Versions</c> holds only the
/// version under test, which the rule-level test passes to the reader.
/// </param>
public record CompilationTestCase(
    string Name,
    string Input,
    string? Description = null,
    List<string>? ExpectedErrors = null,
    List<string>? ExpectedWarnings = null,
    List<string>? ExpectedInfo = null,
    object? Expected = null,
    bool AssertOutput = true,
    Func<object?, Task>? Verify = null,
    string? RefHB = null,
    string? RefHB23 = null,
    string? Ech0117 = null,
    string? Ili2cDivergenceReason = null,
    bool IsFullFile = false,
    IReadOnlyList<InterlisLanguage>? Versions = null)
{
    /// <summary>
    /// <see cref="Versions"/> for a full-file case about the header itself: its <see cref="Input"/> has its own header,
    /// or deliberately none, and is tested once, unchanged, with no version in the test name.
    /// </summary>
    public static readonly IReadOnlyList<InterlisLanguage> AsWritten = [];

    /// <summary>The versions of a case without <see cref="Versions"/>: INTERLIS 2.4 only.</summary>
    private static readonly IReadOnlyList<InterlisLanguage> DefaultVersions = [InterlisLanguage.Interlis24];

    /// <summary>The <c>INTERLIS x.y;</c> header line of <paramref name="language"/> (RefHB 2.4 3.3-1, RefHB 2.3 2.3-1).</summary>
    public static string Header(InterlisLanguage language) => $"{language.DisplayName};";

    /// <summary>
    /// Marks <paramref name="testCase"/> as a rule-level fragment: verified by the rule parse and compared against
    /// ili2c once the class scaffold wraps it into a complete file (see <see cref="ComparisonRows"/>).
    /// </summary>
    public static CompilationTestCase Rule(CompilationTestCase testCase)
        => testCase with { IsFullFile = false };

    /// <summary>
    /// Marks <paramref name="testCase"/> as a complete file: verified by the full-file parse and compared against
    /// ili2c as-is. For scenarios a single fragment cannot express, e.g. multiple models or definitions that need
    /// surrounding context.
    /// </summary>
    public static CompilationTestCase FullFile(CompilationTestCase testCase)
        => testCase with { IsFullFile = true };

    /// <summary>The tests for the rule-level test method (<c>ReadXxxDef</c>): one per fragment case and version.</summary>
    public static IEnumerable<TestDataRow<CompilationTestCase>> RuleRows(IEnumerable<CompilationTestCase> cases)
        => Rows(cases.Where(testCase => !testCase.IsFullFile), (testCase, _) => testCase.Input);

    /// <summary>
    /// The tests for <c>ReadFullFile</c>: one per full-file case and version, the file with the header of that version.
    /// </summary>
    public static IEnumerable<TestDataRow<CompilationTestCase>> FullFileRows(IEnumerable<CompilationTestCase> cases)
        => Rows(cases.Where(testCase => testCase.IsFullFile), (testCase, language) => WithHeader(testCase.Input, language));

    /// <summary>
    /// The tests for the ili2c comparison (each class's <c>GetFullTestCases</c>, which <c>CompilerComparisonTest</c>
    /// collects): one per case and version, as a complete file with the header of that version — a fragment wrapped
    /// by <paramref name="wrap"/>, a full file as written — and with the class name in front of the test name.
    /// </summary>
    /// <param name="wrap">Scaffold wrapping a fragment into a complete file without the header; required only if the class has fragment cases.</param>
    public static IEnumerable<TestDataRow<CompilationTestCase>> ComparisonRows(
        string className,
        IEnumerable<CompilationTestCase> cases,
        Func<string, string>? wrap = null)
        => ComparisonRows(className, cases, wrap is null ? null : (fragment, _) => wrap(fragment));

    /// <summary>
    /// Overload whose <paramref name="wrap"/> scaffold also receives the case <see cref="Name"/>, letting a class
    /// pick the wrapping per case — e.g. route boolean vs numeric fragments to different constraint contexts by a
    /// name prefix so that a valid fragment is accepted (not just trivially rejected) by both compilers.
    /// </summary>
    /// <param name="wrap">Scaffold wrapping a fragment into a complete file without the header, given the fragment and the case name.</param>
    public static IEnumerable<TestDataRow<CompilationTestCase>> ComparisonRows(
        string className,
        IEnumerable<CompilationTestCase> cases,
        Func<string, string, string>? wrap)
        => Rows(
            cases,
            (testCase, language) => WithHeader(
                testCase.IsFullFile
                    ? testCase.Input
                    : (wrap ?? throw new InvalidOperationException(
                        $"{className}: a rule-level case feeds the comparison but no scaffold was supplied to wrap it into a complete file."))(testCase.Input, testCase.Name),
                language),
            displayNamePrefix: className + ": ",
            categories: ["Comparison"]);

    /// <summary>
    /// Turns each case into one test per version: <paramref name="input"/> builds the input for that version, and
    /// <see cref="Versions"/> holds only that version; a case with explicit <see cref="Versions"/> gets the version at
    /// the end of its test name. A case with <see cref="AsWritten"/> becomes a single test, input and name unchanged.
    /// </summary>
    private static IEnumerable<TestDataRow<CompilationTestCase>> Rows(
        IEnumerable<CompilationTestCase> cases,
        Func<CompilationTestCase, InterlisLanguage, string> input,
        string displayNamePrefix = "",
        string[]? categories = null)
    {
        foreach (var testCase in cases)
        {
            if (testCase.Versions is [])
            {
                if (!testCase.IsFullFile)
                {
                    throw new InvalidOperationException($"{testCase.Name}: only a full file can bring its own header ({nameof(AsWritten)}); a fragment has none.");
                }

                yield return new(testCase, DisplayName: displayNamePrefix + testCase.Name, Categories: categories);
                continue;
            }

            if (testCase.IsFullFile && testCase.Input.StartsWith("INTERLIS ", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"{testCase.Name}: write the file without its INTERLIS header, which each generated test adds for its version, or use {nameof(Versions)}: {nameof(AsWritten)} for a case about the header itself.");
            }

            foreach (var language in testCase.Versions ?? DefaultVersions)
            {
                var displayName = displayNamePrefix + testCase.Name;
                if (testCase.Versions is not null)
                {
                    displayName += $" [{language.Version.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}]";
                }

                yield return new(
                    testCase with { Input = input(testCase, language), Versions = [language] },
                    DisplayName: displayName,
                    Categories: categories);
            }
        }
    }

    /// <summary><paramref name="input"/> with the <see cref="Header"/> of <paramref name="language"/> as line 1.</summary>
    private static string WithHeader(string input, InterlisLanguage language) => $"{Header(language)}\n{input}";
}
