using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;

namespace Geowerkstatt.Interlis.Compiler;

/// <summary>
/// The predefined <c>INTERLIS</c> model of each version against Anhang A of its manual (RefHB 2.3 Anhang A-1 to A-37,
/// RefHB 2.4 Anhang A-1 to A-58).
/// </summary>
public class InternalModelTest
{
    private static ModelDef Model23 => InterlisLanguage.Interlis23.PredefinedModel;

    private static ModelDef Model24 => InterlisLanguage.Interlis24.PredefinedModel;

    /// <summary>The definitions only RefHB 2.4 Anhang A has: NOOID (A-7) and the functions of A-11, A-13 and A-14.</summary>
    private static readonly string[] OnlyIn24 = ["NOOID", "length", "multilength", "surface", "multisurface", "areAreas2", "areAreas3"];

    private static List<string> NamesOf<T>(ModelDef model) => model.Content.Values.OfType<T>().Cast<IInterlisDefinition>().Select(definition => definition.Name).ToList();

    private static DomainDef Domain(ModelDef model, string name) => (DomainDef)model.Content[name];

    private static List<int?> FormatPositions(ModelDef model, string domainName)
        => ((FormattedType)Domain(model, domainName).TypeDef).Format!.Components.OfType<FormatBaseAttribute>().Select(component => component.Position).ToList();

    [Test]
    public async Task EachLanguageHasItsOwnModel()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InternalModel.Interlis).IsSameReferenceAs(Model24);
            await Assert.That(InternalModel.Interlis23).IsSameReferenceAs(Model23);
            await Assert.That(Model23).IsNotSameReferenceAs(Model24);
        }
    }

    [Test]
    public async Task IsPredefinedRecognizesTheModelOfEitherVersion()
    {
        using (Assert.Multiple())
        {
            await Assert.That(InternalModel.IsPredefined(Model23)).IsTrue();
            await Assert.That(InternalModel.IsPredefined(Model24)).IsTrue();
            await Assert.That(InternalModel.IsPredefined(new ModelDef { Name = "INTERLIS" })).IsFalse();
        }
    }

    /// <summary>RefHB 2.3 Anhang A-3 and RefHB 2.4 Anhang A-3.</summary>
    [Test]
    [Arguments(2.3, "2005-06-16", true)]
    [Arguments(2.4, "2014-07-09", false)]
    public async Task HeaderFollowsAnhangA(double version, string modelVersion, bool contracted)
    {
        var model = InterlisLanguage.ForVersion(version).PredefinedModel;

        using (Assert.Multiple())
        {
            await Assert.That(model.Name).IsEqualTo("INTERLIS");
            await Assert.That(model.Contracted).IsEqualTo(contracted);
            await Assert.That(model.Type).IsEqualTo(ModelDef.ModelType.Type);
            await Assert.That(model.Language).IsEqualTo("en");
            await Assert.That(model.URI).IsEqualTo("http://www.interlis.ch/");
            await Assert.That(model.Version).IsEqualTo(modelVersion);
        }
    }

    [Test]
    public async Task ModelsDifferOnlyInTheDefinitionsOfRefHB24()
    {
        await Assert.That(Model23.Content.Keys).IsEquivalentTo(Model24.Content.Keys.Except(OnlyIn24), TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>RefHB 2.3 Anhang A-7 and A-28; RefHB 2.4 Anhang A-7, A-8 and A-44.</summary>
    [Test]
    public async Task DomainsFollowAnhangA()
    {
        string[] common = ["URI", "NAME", "INTERLIS_1_DATE", "BOOLEAN", "HALIGNMENT", "VALIGNMENT"];
        string[] geometryAndTime = ["LineCoord", "GregorianYear", "XMLTime", "XMLDate", "XMLDateTime"];

        using (Assert.Multiple())
        {
            await Assert.That(NamesOf<DomainDef>(Model23)).IsEquivalentTo([.. common, "ANYOID", "I32OID", "STANDARDOID", "UUIDOID", .. geometryAndTime], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(NamesOf<DomainDef>(Model24)).IsEquivalentTo([.. common, "NOOID", "ANYOID", "I32OID", "STANDARDOID", "UUIDOID", .. geometryAndTime], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
    }

    /// <summary>RefHB 2.3 Anhang A-8; RefHB 2.4 Anhang A-9 to A-14.</summary>
    [Test]
    public async Task FunctionsFollowAnhangA()
    {
        string[] common = ["myClass", "isSubClass", "isOfClass", "elementCount", "objectCount", "len", "lenM", "trim", "trimM", "isEnumSubVal", "inEnumRange", "convertUnit"];

        using (Assert.Multiple())
        {
            await Assert.That(NamesOf<FunctionDef>(Model23)).IsEquivalentTo([.. common, "areAreas"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(NamesOf<FunctionDef>(Model24)).IsEquivalentTo([.. common, "length", "multilength", "surface", "multisurface", "areAreas", "areAreas2", "areAreas3"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
    }

    /// <summary>
    /// RefHB 2.3 Anhang A-7 (2.8.9-6): <c>ANYOID = OID ANY</c> is concrete and the other three extend nothing.
    /// RefHB 2.4 Anhang A-7/A-8 (3.8.9-6 to 3.8.9-12): <c>NOOID</c> &lt;- <c>ANYOID (ABSTRACT)</c> &lt;- the other three.
    /// </summary>
    [Test]
    public async Task OidDomainsFollowAnhangA()
    {
        var anyOid23 = Domain(Model23, "ANYOID");
        var anyOid24 = Domain(Model24, "ANYOID");

        using (Assert.Multiple())
        {
            await Assert.That(anyOid23.Properties).IsEmpty();
            await Assert.That(((OidType)anyOid23.TypeDef).Value).IsTypeOf<OidType.AnyOid>();
            await Assert.That(((OidType)anyOid23.TypeDef).Extends).IsNull();

            await Assert.That(anyOid24.Properties).IsEquivalentTo([Property.Abstract]);
            await Assert.That(((OidType)anyOid24.TypeDef).Value).IsTypeOf<OidType.AnyOid>();
            await Assert.That(((OidType)anyOid24.TypeDef).Extends?.Target).IsSameReferenceAs(Model24.Content["NOOID"]);

            foreach (var name in new[] { "I32OID", "STANDARDOID", "UUIDOID" })
            {
                await Assert.That(((OidType)Domain(Model23, name).TypeDef).Extends).IsNull().Because($"{name} extends nothing in RefHB 2.3");
                await Assert.That(((OidType)Domain(Model24, name).TypeDef).Extends?.Target).IsSameReferenceAs(anyOid24).Because($"{name} extends ANYOID in RefHB 2.4");
            }
        }
    }

    /// <summary>
    /// NO OID stands for the domain <c>INTERLIS.NOOID</c> in both versions. RefHB 2.4 Anhang A-7 declares it; RefHB 2.3
    /// Anhang A-7 does not, so the 2.3 domain belongs to the 2.3 model without being part of its content.
    /// </summary>
    [Test]
    public async Task NoOidDomainIsNameableOnlyIn24()
    {
        var noOid23 = InterlisLanguage.Interlis23.NoOidDomain;
        var noOid24 = InterlisLanguage.Interlis24.NoOidDomain;

        using (Assert.Multiple())
        {
            await Assert.That(noOid24).IsSameReferenceAs(Model24.Content["NOOID"]);
            await Assert.That(Model23.Content.Values).DoesNotContain(noOid23);
            await Assert.That(noOid23.Parent).IsSameReferenceAs(Model23);
            await Assert.That(noOid23.FullyQualifiedName).IsEqualTo("INTERLIS.NOOID");
            await Assert.That(((OidType)noOid23.TypeDef).Value).IsTypeOf<OidType.NoOid>();
            await Assert.That(((OidType)noOid24.TypeDef).Value).IsTypeOf<OidType.NoOid>();
        }
    }

    /// <summary>RefHB 2.3 Anhang A-28 fixes only <c>Hours/2</c>; RefHB 2.4 Anhang A-44 fixes every part.</summary>
    [Test]
    public async Task XmlDateFormatsFixTheDigitCountsOnlyIn24()
    {
        using (Assert.Multiple())
        {
            await Assert.That(FormatPositions(Model23, "XMLTime")).IsEquivalentTo(new int?[] { 2, null, null }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(FormatPositions(Model23, "XMLDate")).IsEquivalentTo(new int?[] { null, null, null }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(FormatPositions(Model23, "XMLDateTime")).IsEquivalentTo(new int?[] { 2, null, null }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(FormatPositions(Model24, "XMLTime")).IsEquivalentTo(new int?[] { 2, 2, 2 }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(FormatPositions(Model24, "XMLDate")).IsEquivalentTo(new int?[] { 4, 2, 2 }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(FormatPositions(Model24, "XMLDateTime")).IsEquivalentTo(new int?[] { 2, 2, 2 }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
    }

    /// <summary>RefHB 2.3 Anhang A-33 has <c>LineAttrs: ANYSTRUCTURE</c>; RefHB 2.4 Anhang A-52 does not.</summary>
    [Test]
    public async Task SurfaceEdgeHasLineAttrsOnlyIn23()
    {
        var surfaceEdge23 = (ClassDef)Model23.Content["SurfaceEdge"];
        var surfaceEdge24 = (ClassDef)Model24.Content["SurfaceEdge"];

        using (Assert.Multiple())
        {
            await Assert.That(surfaceEdge23.Content.Keys).IsEquivalentTo(["Geometry", "LineAttrs"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(surfaceEdge24.Content.Keys).IsEquivalentTo(["Geometry"]);

            var lineAttrs = (AttributeDef)surfaceEdge23.Content["LineAttrs"];
            await Assert.That(lineAttrs.TypeDef).IsTypeOf<ObjectType>();
            await Assert.That((((ObjectType)lineAttrs.TypeDef).Targets.Single().Value as RestrictedRef.AnyRef)?.Kind).IsEqualTo(RestrictedRef.AnyKind.Structure);
        }
    }

    [Test]
    [Arguments("INTERLIS 2.3;", 2.3)]
    [Arguments("INTERLIS 2.4;", 2.4)]
    [Arguments("INTERLIS 2.2;", 2.4)]
    public async Task AnEnvironmentHoldsThePredefinedModelOfItsVersion(string header, double languageVersion)
    {
        var environment = new InterlisReader().ReadFile(new StringReader($"""
            {header}
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
            END Model.
            """));
        var language = InterlisLanguage.ForVersion(languageVersion);
        var model = (ModelDef)environment.Content["Model"];

        using (Assert.Multiple())
        {
            await Assert.That(environment.Content["INTERLIS"]).IsSameReferenceAs(language.PredefinedModel);
            await Assert.That(model.Imports["INTERLIS"].ModelDef.Target).IsSameReferenceAs(language.PredefinedModel);
        }
    }

    /// <summary>
    /// Versions never mix (<see cref="InterlisEnvironment.MergeFrom"/>): an environment compiled from 2.3 files holds
    /// the 2.3 model only, also with imported models merged in.
    /// </summary>
    [Test]
    public async Task AnEnvironmentNeverHoldsThePredefinedModelOfAnotherVersion()
    {
        var resolver = new SingleModelResolver("Base", """
            INTERLIS 2.3;
            MODEL Base AT "http://example.com" VERSION "1.0.0" =
            END Base.
            """);
        var environment = await new InterlisReader().ReadModelWithImportsAsync(new StringReader("""
            INTERLIS 2.3;
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                IMPORTS Base;
            END Model.
            """), resolver);

        using (Assert.Multiple())
        {
            await Assert.That(environment.Content.Keys).IsEquivalentTo(["INTERLIS", "Model", "Base"]);
            await Assert.That(environment.Content["INTERLIS"]).IsSameReferenceAs(Model23);
            await Assert.That(environment.Content.Values).DoesNotContain(Model24);
            await Assert.That(((ModelDef)environment.Content["Base"]).Imports["INTERLIS"].ModelDef.Target).IsSameReferenceAs(Model23);
        }
    }

    private sealed class SingleModelResolver(string name, string source) : IModelResolver
    {
        public ValueTask<(TextReader Reader, string? SourceUri)?> OpenModelAsync(string modelName, double? languageVersion, CancellationToken cancellationToken)
            => new(modelName == name ? (new StringReader(source), null) : null);
    }
}
