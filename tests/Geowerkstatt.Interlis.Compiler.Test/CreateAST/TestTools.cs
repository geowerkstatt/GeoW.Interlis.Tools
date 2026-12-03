using DeepEqual;
using DeepEqual.Syntax;
using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.CreateAST;
using Geowerkstatt.Interlis.Compiler.Test;
using Microsoft.Extensions.Logging;

namespace Geowerkstatt.Interlis.Compiler;

public class TestTools
{
    /// <summary>
    /// Invokes <paramref name="build"/> and returns its result. Lets an expression be built with
    /// multiple statements in place (e.g. a test case <c>Expected</c> value) without leaking the
    /// intermediate local variables into the enclosing method scope.
    /// </summary>
    internal static T Build<T>(Func<T> build) => build();

    /// <summary>
    /// Parses <paramref name="source"/> through the full pipeline and asserts that no diagnostics were reported,
    /// so a test can rely on the returned AST being complete and every reference in it resolved. For tests that
    /// read the AST directly instead of comparing it against an expectation (see <see cref="AssertReadFile"/>).
    /// </summary>
    internal static async Task<InterlisEnvironment> ReadWithoutErrors(string source, string? sourceUri = null)
    {
        var logProvider = new TestLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logProvider));
        var environment = new InterlisReader(loggerFactory).ReadFile(new StringReader(source), sourceUri);

        await Assert.That(logProvider.GetMessages()).IsEquivalentTo(Array.Empty<string>());
        return environment;
    }

    /// <summary>
    /// Renders a reference as <c>name@range.name@range -&gt; target</c> (<c>-&gt;</c> between the steps of an object
    /// path) — what navigation and rename need from it: each written segment with the span a rename of that name
    /// replaces (as <see cref="RangePosition.ToString"/> renders it, or <c>&lt;none&gt;</c> for an implied name), and
    /// what the whole reference points at. A target that is a definition is shown fully qualified, any other (a
    /// meta-object declaration) by its name, an unresolved one as <c>&lt;unresolved&gt;</c>.
    /// </summary>
    internal static string Describe(IReference reference)
    {
        var separator = reference.Resolution == ReferenceResolution.ObjectPath ? "->" : ".";
        return $"{string.Join(separator, reference.Path.Select(segment => $"{segment}@{segment.Range?.ToString() ?? "<none>"}"))} -> {Describe(reference.Target)}";
    }

    /// <summary>
    /// Renders one written name as <c>segment@range -&gt; target</c>: the segment as written (index or qualifier
    /// included), the span a rename of it replaces, and what it denotes.
    /// </summary>
    internal static string Describe(PathSegment segment)
        => $"{segment}@{segment.Range?.ToString() ?? "<none>"} -> {Describe(segment.Target)}";

    /// <summary>A target as a definition's fully qualified name, another target's (a meta-object declaration's) name, or <c>&lt;unresolved&gt;</c>.</summary>
    private static string Describe(IReferenceTarget? target)
        => target is IInterlisDefinition definition ? definition.FullyQualifiedName : target?.Name ?? "<unresolved>";

    internal static async Task AssertReadFile(CompilationTestCase data)
    {
        WriteTestCaseInfo(data);

        var logProvider = new TestLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddConsole().AddProvider(logProvider));
        var actual = new InterlisReader(loggerFactory).ReadFile(new StringReader(data.Input));

        using (Assert.Multiple())
        {
            if (data.AssertOutput)
            {
                await (VerifyOutput(data, actual) ?? AssertDeepEqual(data.Expected, actual, deepEqual => deepEqual
                        .IgnoreProperty<IInterlisDefinition>(p => p.NameLocations) // Ignore NameLocations because it adds too much clutter in tests for whole interlis files
                        .IgnoreProperty<ISourceRange>(p => p.SourceRange)
                        ));
            }

            await AssertLog(data, logProvider);
        }
    }

    internal static async Task AssertReadRule<TResult>(CompilationTestCase data, Func<Interlis24Parser, Interlis24Visitor, TResult> parseRule)
    {
        WriteTestCaseInfo(data);

        var testLogger = new TestLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddConsole().AddProvider(testLogger));
        var actual = new InterlisReader(loggerFactory).ReadRule(new StringReader(data.Input), parseRule, language: data.Versions?.Single());

        using (Assert.Multiple())
        {
            if (data.AssertOutput)
            {
                await (VerifyOutput(data, actual) ?? AssertDeepEqual(data.Expected, actual));
            }

            await AssertLog(data, testLogger);
        }
    }

    /// <summary>
    /// Asserts the messages logged by the compiler against <see cref="CompilationTestCase.ExpectedErrors"/> (error level
    /// and above), <see cref="CompilationTestCase.ExpectedWarnings"/> (warning level) and
    /// <see cref="CompilationTestCase.ExpectedInfo"/> (information level and below).
    /// </summary>
    private static async Task AssertLog(CompilationTestCase data, TestLoggerProvider logProvider)
    {
        await Assert.That(logProvider.GetMessages(level => level >= LogLevel.Error)).IsEquivalentTo(data.ExpectedErrors ?? [], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(logProvider.GetMessages(level => level == LogLevel.Warning)).IsEquivalentTo(data.ExpectedWarnings ?? [], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(logProvider.GetMessages(level => level <= LogLevel.Information)).IsEquivalentTo(data.ExpectedInfo ?? [], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>
    /// Runs the case's <see cref="CompilationTestCase.Verify"/> on <paramref name="actual"/>, or returns
    /// <see langword="null"/> when the case has none and the output is deep-compared against
    /// <see cref="CompilationTestCase.Expected"/> instead.
    /// </summary>
    private static Task? VerifyOutput(CompilationTestCase data, object? actual)
    {
        if (data.Verify is null)
        {
            return null;
        }

        if (data.Expected is not null)
        {
            throw new InvalidOperationException($"Test case '{data.Name}' sets both Verify and Expected; Verify replaces the comparison against Expected.");
        }

        return data.Verify(actual);
    }

    /// <summary>
    /// A <see cref="CompilationTestCase.Verify"/> for an output of type <typeparamref name="T"/> (an
    /// <see cref="InterlisEnvironment"/> for a full-file case), so the assertion does not have to cast.
    /// </summary>
    internal static Func<object?, Task> VerifyAs<T>(Func<T, Task> verify) => actual => verify((T)actual!);

    /// <summary>
    /// A <see cref="CompilationTestCase.Verify"/> for a full-file case asserting what the references written in the
    /// definition at <paramref name="definitionPath"/> (e.g. <c>Model.Topic.ClassName</c>) resolve to: one entry per
    /// reference in source order, each segment as <c>name -&gt; target</c>, separated by <c>", "</c> (e.g.
    /// <c>Model -&gt; Model, Farbe -&gt; Model.Farbe</c>). For what the AST comparison cannot show, because it ignores
    /// reference targets (see <see cref="BareReferenceComparison"/>).
    /// </summary>
    internal static Func<object?, Task> ReferenceTargets(string definitionPath, params string[] expected)
        => VerifyAs<InterlisEnvironment>(async environment =>
        {
            var names = definitionPath.Split('.');
            IInterlisDefinition definition = environment.Content[names[0]];
            foreach (var name in names.Skip(1))
            {
                definition = ((IInterlisDefinitionContainer)definition).Content[name];
            }

            // Compared as one text, so a failure shows every actual target, not just the first that differs.
            var actual = ((IInterlisDefinitionContainer)definition).ContainerReferences
                .Select(reference => string.Join(", ", reference.Path.Select(segment => $"{segment.Name} -> {Describe(segment.Target)}")));
            await Assert.That(string.Join("\n", actual)).IsEqualTo(string.Join("\n", expected));
        });

    /// <summary>
    /// Writes the reference handbook (2.4 and 2.3) and eCH-0117 links of the given <paramref name="data"/>, its
    /// description and the INTERLIS input to the test output.
    /// </summary>
    internal static void WriteTestCaseInfo(CompilationTestCase data)
    {
        var wroteAnything = false;

        if (data.RefHB is not null)
        {
            TestContext.Current!.Output.WriteLine($"Referenzhandbuch 2.4: {ReferenceDocument.RefHB.Link(data.RefHB)}");
            wroteAnything = true;
        }

        if (data.RefHB23 is not null)
        {
            TestContext.Current!.Output.WriteLine($"Referenzhandbuch 2.3: {ReferenceDocument.RefHB23.Link(data.RefHB23)}");
            wroteAnything = true;
        }

        if (data.Ech0117 is not null)
        {
            TestContext.Current!.Output.WriteLine($"eCH-0117 Meta-Attribute: {ReferenceDocument.Ech0117.Link(data.Ech0117)}");
            wroteAnything = true;
        }

        if (wroteAnything)
        {
            TestContext.Current!.Output.WriteLine(string.Empty);
        }

        if (data.Description is not null)
        {
            TestContext.Current!.Output.WriteLine(data.Description);
            TestContext.Current!.Output.WriteLine(string.Empty);
        }

        TestContext.Current!.Output.WriteLine(data.Input);
        TestContext.Current!.Output.WriteLine(string.Empty);
    }

    private static async Task AssertDeepEqual(object? expected, object? actual, Func<CompareSyntax<object, object?>, CompareSyntax<object, object?>>? configureDeepEqual = null)
    {
        // Assert the runtime type explicitly because DeepEqual compares structurally and would not catch a type mismatch with matching property values.
        await Assert.That(actual?.GetType()).IsEqualTo<Type>(expected?.GetType());

        if (expected is null)
        {
            return;
        }

        var deepEqualAssert = expected.WithDeepEqual(actual)
            .WithCustomComparison(new AstNodeTypeComparison()) // Nested AST nodes must also match by runtime type, not just structurally
            .WithCustomComparison(new BareReferenceComparison()) // A reference an expectation writes without a target compares by its path alone
            .IgnoreProperty<IInterlisDefinition>(d => d.Parent) // Ignore parent property to break circular references
            .IgnoreProperty(p => p.DeclaringType.IsGenericType
                    && typeof(Reference<IInterlisDefinition>).GetGenericTypeDefinition() == p.DeclaringType.GetGenericTypeDefinition()
                    && (nameof(Reference<IInterlisDefinition>.Source).Equals(p.Name) // Ignore reference source to break circular references
                        || nameof(Reference<IInterlisDefinition>.MapTarget).Equals(p.Name) // Ignore Func property
                        || nameof(Reference<IInterlisDefinition>.Resolution).Equals(p.Name) // Ignore resolution plumbing (asserted by ReferenceRegistrationTest)
                        || nameof(Reference<IInterlisDefinition>.SourceRange).Equals(p.Name))) // Derived from the segments' spans, which are ignored below
            .IgnoreProperty<IInterlisDefinition>(d => d.FullyQualifiedName) // Ignore calculated property
            .IgnoreProperty<ModelDef>(m => m.Dependencies) // Ignore calculated property (derived from Imports and TranslationOf)
            // Ignore definitions' own declaration spans (uniform clutter, like NameLocations); TypeDef spans stay compared
            .IgnoreProperty(p => nameof(ISourceRange.SourceRange).Equals(p.Name)
                    && (typeof(IInterlisDefinition).IsAssignableFrom(p.DeclaringType) || typeof(IExpression).IsAssignableFrom(p.DeclaringType)))
            .IgnoreProperty<IInterlisDefinitionContainer>(d => d.ContainerReferences) // Easy access collection for references
            // A path segment's span and target, like a definition's declaration range: uniform plumbing that would
            // clutter every expected path. The segment names stay compared, and ReferencePathSegmentTest asserts
            // the spans and targets.
            .IgnoreProperty(p => typeof(PathSegment).IsAssignableFrom(p.DeclaringType)
                    && (nameof(PathSegment.Range).Equals(p.Name) || nameof(PathSegment.Target).Equals(p.Name)))
            .IgnoreCircularReferences();

        if (configureDeepEqual != null)
        {
            deepEqualAssert = configureDeepEqual(deepEqualAssert);
        }

        try
        {
            deepEqualAssert.Assert();
        }
        catch (DeepEqualException ex)
        {
            // Route the failure through Assert.Fail so it is collected by an enclosing Assert.Multiple scope instead of throwing immediately.
            Assert.Fail(ex.Message);
        }
    }

    /// <summary>
    /// Compares a reference an expectation writes without a target — a <c>Path</c> and nothing else — by its path
    /// alone: the segment names and, for an object path, their shapes (<c>[FIRST]</c>, <c>[Assoc]</c>, a keyword).
    /// What the resolver fills in — the target, and the spans and targets of the segments — is uniform plumbing on
    /// every reference that would clutter every expected path; the direct-read tests (<c>ReferencePathSegmentTest</c>,
    /// <c>ObjectPathReferenceTest</c>) assert it. An expectation that does state a target is left to the normal
    /// structural comparison, which compares it.
    /// </summary>
    private sealed class BareReferenceComparison : IComparison
    {
        public bool CanCompare(Type leftType, Type rightType) =>
            leftType.IsGenericType && leftType.GetGenericTypeDefinition() == typeof(Reference<>)
            && rightType.IsGenericType && rightType.GetGenericTypeDefinition() == typeof(Reference<>);

        public (ComparisonResult result, IComparisonContext context) Compare(IComparisonContext context, object leftValue, object rightValue)
        {
            if (leftValue is not IReference { Target: null } expected || rightValue is not IReference actual)
            {
                return (ComparisonResult.Inconclusive, context);
            }

            var expectedPath = string.Join("->", expected.Path);
            var actualPath = string.Join("->", actual.Path);
            return expectedPath == actualPath
                ? (ComparisonResult.Pass, context)
                : (ComparisonResult.Fail, context.AddDifference(expectedPath, actualPath, nameof(IReference.Path)));
        }
    }

    /// <summary>
    /// Fails the comparison when two AST nodes have different runtime types. DeepEqual compares complex objects
    /// structurally (property by property), so two node types with the same property set — e.g.
    /// <c>ObjectType</c> vs <c>UnresolvedNamedType</c>, or two property-less <c>TypeDef</c>s or unary
    /// expressions — would otherwise compare equal. Applies only when the types differ and at least one side is a
    /// compiler AST type; equal runtime types fall through to the normal structural comparison.
    /// </summary>
    private sealed class AstNodeTypeComparison : IComparison
    {
        public bool CanCompare(Type leftType, Type rightType) =>
            leftType != rightType && (IsAstType(leftType) || IsAstType(rightType));

        public (ComparisonResult result, IComparisonContext context) Compare(IComparisonContext context, object leftValue, object rightValue) =>
            (ComparisonResult.Fail, context.AddDifference(leftValue.GetType(), rightValue.GetType(), "GetType()"));

        private static readonly string AstNamespace = typeof(IInterlisDefinition).Namespace!;

        private static bool IsAstType(Type type) =>
            type.Namespace == AstNamespace || type.Namespace?.StartsWith(AstNamespace + ".", StringComparison.Ordinal) == true;
    }
}
