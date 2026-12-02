namespace Geowerkstatt.Interlis.Compiler.Test.ToolComparison;

/// <summary>
/// Compares the Geowerkstatt compiler against ili2c on every publicly available INTERLIS model, discovered by
/// crawling the public model repository tree (see <see cref="RepositoryModelTestCaseSource"/> for how the cases are
/// assembled and configured). The crawled repository is cached, so after the first run the models are reused from the
/// cache rather than re-downloaded. <c>--test-parameter SkipRepositoryComparison=true</c> skips the comparison without
/// crawling, as CI does on every branch except <c>main</c>.
/// </summary>
public class RepositoryModelsComparisonTest
{
    private const string SkipParameter = "SkipRepositoryComparison";

    private static CompilerComparison? comparison;

    [Before(Class)]
    public static void Initialize()
    {
        comparison = new CompilerComparison();
    }

    [After(Class)]
    public static async Task Cleanup()
    {
        if (comparison is not null)
        {
            await comparison.DisposeAsync();
        }
    }

    /// <summary>
    /// The comparison cases, or a single skipped case when <see cref="SkipParameter"/> is <c>true</c>. TUnit evaluates
    /// data sources at discovery, so the check must happen here to avoid the crawl.
    /// </summary>
    public static async IAsyncEnumerable<TestDataRow<RepositoryModelTestCase>> GetRepositoryModelCases()
    {
        var skip = TestContext.Parameters.TryGetValue(SkipParameter, out var values) && bool.TryParse(values[^1], out var value) && value;
        IReadOnlyList<RepositoryModelTestCase> cases = skip
            ? [new RepositoryModelTestCase { DisplayName = "Repository comparison skipped", SkipReason = $"Skipped by --test-parameter {SkipParameter}=true." }]
            : await RepositoryModelTestCaseSource.GetCasesAsync();

        foreach (var testCase in cases)
        {
            yield return new TestDataRow<RepositoryModelTestCase>(testCase, DisplayName: testCase.DisplayName, Categories: ["RepositoryComparison"]);
        }
    }

    [Test]
    [ParallelLimiter<CompilerComparisonTest.ProcessorCountLimit>]
    [MethodDataSource(nameof(GetRepositoryModelCases))]
    public async Task CompareCompilers(RepositoryModelTestCase data)
    {
        WriteTestCaseInfo(data);

        if (data.SkipReason is not null)
        {
            Skip.Test(data.SkipReason);
        }

        if (data.SetupError is not null)
        {
            Assert.Fail(data.SetupError);
        }

        await comparison!.CompareCompilersAsync(data.TargetContent!, data.Dependencies, data.Ili2cDivergenceReason);
    }

    /// <summary>Writes the repository metadata of the given <paramref name="data"/> to the test output, so a failing model can be traced back to its repository file.</summary>
    private static void WriteTestCaseInfo(RepositoryModelTestCase data)
    {
        var output = TestContext.Current!.Output;

        if (data.FileUri is not null)
        {
            output.WriteLine($"Repository file: {data.FileUri}");
        }

        if (data.Models.Count > 0)
        {
            output.WriteLine($"Models: {string.Join(", ", data.Models)}");
        }

        if (data.DependencyFileUris.Count > 0)
        {
            output.WriteLine("Imported dependency files supplied to both compilers:");
            foreach (var dependencyFile in data.DependencyFileUris)
            {
                output.WriteLine($"  {dependencyFile}");
            }
        }

        output.WriteLine(string.Empty);
    }
}
