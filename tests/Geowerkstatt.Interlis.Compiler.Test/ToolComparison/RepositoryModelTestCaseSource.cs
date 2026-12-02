using System.Globalization;
using System.Text.RegularExpressions;
using Geowerkstatt.Interlis.RepositoryCrawler;
using Geowerkstatt.Interlis.RepositoryCrawler.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Geowerkstatt.Interlis.Compiler.Test.ToolComparison;

/// <summary>
/// A single compiler-comparison case for one INTERLIS file published on a public model repository. The file under
/// test (<see cref="TargetContent"/>) is compiled together with its imported models (<see cref="Dependencies"/>),
/// which each compiler resolves natively. The repository metadata is written to the test output so a failing model
/// can be traced back to its repository file.
/// </summary>
public sealed record RepositoryModelTestCase
{
    /// <summary>The case display name, derived from the models defined in the repository file.</summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// A failure that prevented any case from being assembled (the repository crawl failed or found no models)
    /// and must fail the run, or <see langword="null"/>.
    /// </summary>
    public string? SetupError { get; init; }

    /// <summary>
    /// A reason this case is not compared, or <see langword="null"/>: the crawled repository metadata lists the model
    /// but downloading its file failed (typically a 404 — the repository no longer serves the file — or an HTML page
    /// instead of the file). The case is skipped rather than failed, because re-running the suite does not fix it and a
    /// permanent failure would only add noise; the reason keeps the skip visible and traceable in the test report.
    /// </summary>
    public string? SkipReason { get; init; }

    /// <summary>
    /// The reason listed in <see cref="RepositoryModelTestCaseSource.KnownDivergences"/> when the two compilers are
    /// known to disagree on this file, or <see langword="null"/> when they must agree. A listed file is still compared
    /// and must keep diverging.
    /// </summary>
    public string? Ili2cDivergenceReason { get; init; }

    /// <summary>The INTERLIS source of the repository file under test.</summary>
    public string? TargetContent { get; init; }

    /// <summary>The transitively imported model files that both compilers may resolve the target's imports against.</summary>
    public IReadOnlyList<ModelFile> Dependencies { get; init; } = [];

    /// <summary>The models defined in the repository file under test, formatted as "Name (Version, SchemaLanguage)".</summary>
    public IReadOnlyList<string> Models { get; init; } = [];

    /// <summary>The URL of the repository file under test.</summary>
    public string? FileUri { get; init; }

    /// <summary>The URLs of the dependency files supplied to the compilers, for traceability in the test output.</summary>
    public IReadOnlyList<string> DependencyFileUris { get; init; } = [];

    public override string ToString() => DisplayName;
}

/// <summary>
/// Discovers all publicly available INTERLIS models with <see cref="RepositorySearcher"/> and produces a
/// <see cref="RepositoryModelTestCase"/> for every published INTERLIS file, so <c>RepositoryModelsComparisonTest</c>
/// can compare the Geowerkstatt compiler against ili2c on real-world models.
/// <para>
/// Each case keeps the file under test and its transitively imported model files separate: the Geowerkstatt compiler
/// resolves the imports through an <see cref="IModelResolver"/> and ili2c through a model directory, so both exercise
/// real import resolution.
/// </para>
/// <see cref="RepositorySearcher"/> caches the crawled repository tree and the downloaded files in a local SQLite
/// database, so the tree is crawled over the network only on the first run and then reused from the cache until it
/// goes stale. The crawled repository and compared schema languages are set by the
/// <see cref="RootUri"/> and <see cref="SchemaLanguages"/> constants below.
/// </summary>
public static class RepositoryModelTestCaseSource
{
    /// <summary>The root repository crawled for the models to compare.</summary>
    private const string RootUri = "https://models.interlis.ch/";

    /// <summary>The schema languages to compare.</summary>
    private static readonly string[] SchemaLanguages = ["ili2_4", "ili2_3"];

    /// <summary>The internal INTERLIS model is built into both compilers and is never fetched from a repository.</summary>
    private const string InternalInterlisModelName = "INTERLIS";

    /// <summary>
    /// A file in an <c>obsolete</c> folder, in a <c>precursorVersion</c> folder (SIA and VSA repositories) or named
    /// <c>*_oN.ili</c> holds a superseded version of a model. An import resolves to it only when no current file
    /// provides the model.
    /// </summary>
    private static readonly Regex ObsoleteFileUri = new(@"/obsolete/|/precursorVersion/|_o\d+\.ili$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private const string OidNumericNotAbstract = """
        ours rejects the attribute of type 'OID NUMERIC' that is not declared ABSTRACT, its type is not fully defined
        (RefHB 3.8-3, 3.6.1-1); ili2c accepts it
        """;

    private const string LocalNameBesideUnqualifiedImport = """
        ours reports a name defined locally and in a model imported UNQUALIFIED (e.g. INTERLIS.UUIDOID) as ambiguous,
        RefHB 2.3 2.5.4-15 defines no precedence (pinned in NamespaceTest "Local name shadows unqualified import");
        ili2c lets the local definition win
        """;

    private const string AnyOidOnConcreteClass = """
        ours rejects OID AS ANYOID on a concrete class or topic, ANYOID is only allowed for abstract ones (RefHB 2.3
        2.8.9-7); ili2c accepts it
        """;

    private const string Coord3InIgsFunction = """
        ours rejects COORD3 as a name in IGSFunction.ili, an INTERLIS 1 word that stays reserved (RefHB 2.3 2.2.7-2/-3);
        ili2c accepts it
        """;

    private const string TopicNameBesideModelName = """
        ours reports a reference to a name defined both in the topic and on model level as ambiguous: a topic takes over
        the model-level names and a local name must not collide with them (RefHB 2.3 2.5.4-14); ili2c resolves it to the
        topic-level definition
        """;

    private const string ChangedBasketOidInTopicExtension = """
        ours rejects a topic extension that changes the inherited BASKET OID domain (RefHB 2.3 2.5.2-14); ili2c accepts
        it
        """;

    private const string NameFromTwoUnqualifiedImports = """
        ours reports a name defined in two models imported UNQUALIFIED as ambiguous, RefHB 2.3 2.5.4-15 defines no
        precedence (pinned in NamespaceTest "Ambiguous unqualified reference from multiple imports"); ili2c picks one
        """;

    private const string TranslationOfCurrentOriginal = """
        ili2c rejects the translation because it does not match its original exactly (RefHB 2.3 2.5.1-10); the
        superseded translation is compiled against the current version of the original, which it may not translate, and
        ours misses these details and accepts it
        """;

    private const string EnumComparedWithText = """
        ili2c rejects comparing an enumeration or BOOLEAN attribute with a text constant such as "AushubDep" (RefHB 2.3
        2.13-14); ours misses the check and accepts it
        """;

    private const string ReferenceWithoutTopicDependency = """
        ili2c rejects a reference attribute, mostly in a catalogue reference structure, whose class is in a topic the
        referencing topic does not depend on (RefHB 2.3 2.6.3-2); ours misses the check and accepts it
        """;

    private const string CrossTopicReferenceWithoutExternal = """
        ili2c rejects a reference attribute to a class of another topic without EXTERNAL (RefHB 2.3 2.6.3-2); ours
        misses the check and accepts it
        """;

    private const string WiderOverlapInExtension = """
        ili2c rejects a line or surface domain extension with a larger WITHOUT OVERLAPS tolerance than its base, an
        extension may only restrict (RefHB 2.3 2.8-5); ours misses the check and accepts it
        """;

    private const string NotOnNonLogicalOperand = """
        ili2c rejects NOT applied to an attribute or role path instead of a logical expression, e.g. NOT (EGID) (RefHB
        2.3 2.13-1, 2.13-7); ours misses the check and accepts it
        """;

    private const string ConcreteTopicWithAbstractClass = """
        ili2c rejects a concrete topic that contains or inherits an abstract class (e.g. Clipping); RefHB 2.3 sets no
        such rule for topics and only rules out objects of abstract classes (2.5.3-6), so ours accepts it
        """;

    private const string OverlapBelowCoordResolution = """
        ili2c rejects a WITHOUT OVERLAPS tolerance below the resolution of the vertex domain; RefHB 2.3 2.8.12.2-24 only
        asks for a number, so ours accepts it
        """;

    private const string Ili2cInternalError = """
        ili2c fails with an internal error ('Cannot invoke Domain.getType() because coord is null'); ours accepts it
        """;

    /// <summary>
    /// The repository files on which the compilers are known to disagree, with the reason: which compiler rejects what
    /// and the paragraph of the reference manual that decides it. A listed file must keep diverging, so the list only
    /// shrinks: a new divergence fails its case, and so does a listed file on which both compilers agree again.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> KnownDivergences = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["https://evd.vd.ch/geo/DGE/VD102.1_ArbresRemarquables_V1.2.0.ili"] = OidNumericNotAbstract,
        ["https://evd.vd.ch/geo/DGE/VD46.1_PompesChaleur_V1.0.1.ili"] = OidNumericNotAbstract,
        ["https://evd.vd.ch/geo/DGIP/VD14.1_SitesArcheologiques_V1.0.1.ili"] = OidNumericNotAbstract,
        ["https://models.geo.admin.ch/Swisstopo/replaced/FPDatenservice_DM.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissBOUNDARIES3D_1_1_LV03_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissBOUNDARIES3D_1_1_LV95_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissBOUNDARIES3D_1_2_LV03_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissBOUNDARIES3D_1_2_LV95_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_1_LV03_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_1_LV95_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_2_LV03_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_2_LV95_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_3_LV03_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/Swisstopo/replaced/swissTLM3D_1_3_LV95_ILI2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/MOpublic95_ili2_v1.3.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV03_24d_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV03_24f_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV03_24i_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV95_24d_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV95_24f_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/DM.01-AV-CH_LV95_24i_ili2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/MOpublic03_ili2_v1.3.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/MOpublic95_en_v1.2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/V_D/replaced/MOpublic_en_v1.2.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/obsolete/LowDistortionAreas_LV03_ili2_o0.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/obsolete/LowDistortionAreas_LV95_ili2_o0.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.ag.ch/ARE/DNP_Geobasisdatenmodell.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.gis-daten.ch/nw-ow/Gewaesser/Revitalisierung_Fliessgewaesser_MGDM_V1_2_NWOW_V1_1.ili"] = LocalNameBesideUnqualifiedImport,
        ["https://models.geo.admin.ch/BFE/DistrictHeating_V1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/BFE/WindAtlas_V1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/BFE/Windenergyplants_V1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/OfficialIndexOfAddresses_V2_2.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/OfficialIndexOfStreets_V2_2.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/replaced/OfficialIndexOfAddresses_V2.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/replaced/OfficialIndexOfAddresses_V2_1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/replaced/OfficialIndexOfStreets_V2.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/Swisstopo/replaced/OfficialIndexOfStreets_V2_1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.admin.ch/obsolete/DistrictHeating_V1_o1.ili"] = AnyOidOnConcreteClass,
        ["https://models.geo.lu.ch/Q1_Energie/SIA405_FERNWAERME_2015_LV95_C.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2015/VSADSSMINI_CHECK_FP_2015_2_d_LV95-20231031.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2020/IGSFunction.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2020/VSADSSMINI_CHECK_FP_2020_2_d_LV95-20260109.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2020/precursorVersion/VSADSSMINI_CHECK_FP_2020_2_d_LV95-20250911.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2020_1/VSADSSMINI_CHECK_FP_2020_1_2_d_LV95-20260109.ili"] = Coord3InIgsFunction,
        ["https://vsa.ch/models/2020_1/precursorVersion/VSADSSMINI_CHECK_FP_2020_1_2_d_LV95-20250911.ili"] = Coord3InIgsFunction,
        ["https://geo.so.ch/models/AFU/SO_AFU_Geotope_20200312.ili"] = TopicNameBesideModelName,
        ["https://geo.so.ch/models/ALW/SO_ALW_Strukturverbesserungen_20190912.ili"] = TopicNameBesideModelName,
        ["https://models.geo.admin.ch/ENSI/Zones_for_Emergency_Planning_V1_1.ili"] = TopicNameBesideModelName,
        ["https://models.geo.admin.ch/ENSI/replaced/Zones_for_Emergency_Planning_20110906.ili"] = TopicNameBesideModelName,
        ["https://models.geo.zg.ch/AFW/ZG_Waldgrenzen_V1_2.ili"] = ChangedBasketOidInTopicExtension,
        ["https://models.geo.zg.ch/ARV/ZG_Nutzungsplanung_V1_2.ili"] = ChangedBasketOidInTopicExtension,
        ["https://models.geo.admin.ch/Swisstopo/replaced/Historische_Karten_V1.ili"] = NameFromTwoUnqualifiedImports,
        ["https://models.geo.admin.ch/Swisstopo/replaced/Pixelkarten_V1.ili"] = NameFromTwoUnqualifiedImports,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V2_0_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DegreDeSensibiliteAuBruit_V1_1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DegreDeSensibiliteAuBruit_V1_1_o2.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DegreDeSensibiliteAuBruit_V1_1_o3.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DistancesParRapportALaForet_V1_1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DistancesParRapportALaForet_V1_1_o2.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DistancesParRapportALaForet_V1_1_o3.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/DistancesParRapportALaForet_V1_2_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/InstallationsTransportCables_V1_2_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/LimitesDeLaForet_V1_1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/LimitesDeLaForet_V1_2_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/LineeDiDistanzaDallaForesta_V1_2_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/MarginiDellaForesta_V1_2_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/PlansDAffectation_V1_1_o2.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/PlansDAffectation_V1_1_o3.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/PlansDAffectation_V1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_1_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_2_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_3_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_3_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_3_o2.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ReseauFerre_V1_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/ZoneDiPianificazione_V1_1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/Zones_reservees_V1_1_o1.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/Zones_reservees_V1_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://models.interlis.ch/obsolete/SIA405_Base_f-20140618_o0.ili"] = TranslationOfCurrentOriginal,
        ["https://vsa.ch/models/2020/precursorVersion/SIA405_Eaux_usees_2020_2_f_LV95-20230807.ili"] = TranslationOfCurrentOriginal,
        ["https://vsa.ch/models/2020/precursorVersion/VSA_SDEE_2020_2_f_LV95-20230807.ili"] = TranslationOfCurrentOriginal,
        ["https://vsa.ch/models/2020_1/precursorVersion/SIA405_Eaux_usees_2020_1_2_f_LV95-20231106.ili"] = TranslationOfCurrentOriginal,
        ["https://vsa.ch/models/2020_1/precursorVersion/VSA_IVI_2020_1_2_f_LV95-20231030.ili"] = TranslationOfCurrentOriginal,
        ["https://vsa.ch/models/2020_1/precursorVersion/VSA_SDEE_2020_1_2_f_LV95-20231106.ili"] = TranslationOfCurrentOriginal,
        ["https://models.geo.admin.ch/obsolete/Abfallanlagen_MatEntnahmestellen_V1_1_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/Abfallanlagen_MatEntnahmestellen_V1_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_1_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_1_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_2_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_2_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_3_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_3_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_3_o2.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_3_o3.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/ArretsTP_V1_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/Bew_Freisetzungsversuche_V1_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_1_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_2_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_3_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_3_o1.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_3_o2.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/HaltestellenOeV_V1_o0.ili"] = EnumComparedWithText,
        ["https://models.geo.admin.ch/obsolete/AGNES_V1_1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/AGNES_V1_o1.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/Axis_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/BaseModel_SectoralPlans_V1_2_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/BaseModel_SectoralPlans_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/CHBaseEx_V1_o1.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/DM_NonVectorData_LG_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/DamsUnderSupervisionByFederalGovernment_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/DamsUnderSupervisionByFederalGovernment_V2_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/NuclearPowerPlants_V1_1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/NuclearPowerPlants_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/RevitalisierungGewaesser_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/SanierungWasserkraft_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/SanierungWasserkraft_V1_o1.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/StatisticsOfHydropowerPlants_WASTA_V1_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/StatisticsOfHydropowerPlants_WASTA_V2_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/bewirtschaftungseinheit_20120601_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/klimaeignungskarte_20120601_o0.ili"] = ReferenceWithoutTopicDependency,
        ["https://models.geo.admin.ch/obsolete/Amphibien_Laichgebiete_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Auengebiete_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Biotopflaechen_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Biotoplinien_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Biotoppunkte_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Hochmoore_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Hydrologische_Messnetze_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/Jagdbanngebiete_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/LBK_Haupt_uebrigeStrassen_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/WZVV_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/kt_Amphibien_Laichgebiete_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/kt_Amphibien_Wanderobjekte_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/kt_Auen_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/kt_Flachmoore_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/kt_Hochmoore_V1_o0.ili"] = CrossTopicReferenceWithoutExternal,
        ["https://models.geo.admin.ch/obsolete/bewirtschaftungseinheit_20140701_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/bewirtschaftungseinheit_20140701_o1.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/elemente_mit_landschaftsqualitaet_20140701_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/perimeter_ln_soemmerung_20120601_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/perimeter_ln_soemmerungsflaechen_20140701_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/perimeter_terrassenreben_20120601_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/perimeter_terrassenreben_20140701_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/rebbaukataster_20120601_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/rebbaukataster_20140701_o0.ili"] = WiderOverlapInExtension,
        ["https://models.geo.admin.ch/obsolete/DBGZ_NADUF_V1_1_o1.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/DBGZ_NADUF_V1_o2.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/ERKAS_Betrieb_V1_o0.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/Hydrologische_Messnetze_V1_o1.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/Kant_Hydrologische_Messnetze_V1_o0.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/Messorte_V1_o1.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.sz.ch/AFU/replaced/SZ_Risikokataster_2019-12-13_o000.ili"] = NotOnNonLogicalOperand,
        ["https://models.geo.admin.ch/obsolete/AeronauticalCharts_V1_1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/AeronauticalCharts_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/LBK_Nationale_Uebersicht_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/LFI_Vegetationshoehenmodell_Relief_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/LFI_Vegetationshoehenmodell_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/LFI_Waldmischungsgrad_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/Luftbelastungskarten_V1_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/zonengrenzen_20120601_o0.ili"] = ConcreteTopicWithAbstractClass,
        ["https://models.geo.admin.ch/obsolete/Abfallanlagen_MatEntnahmestellen_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Bew_Freisetzungsversuche_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/CHBase_Part1_GEOMETRY_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/CadastreOfObstacleLimitationSurfaces_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/DBGZ_NADUF_V1_1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/DBGZ_NADUF_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Hazard_Mapping_V1_1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/ISOS_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/ISOS_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/IVS_V2_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/KbS_V1_1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/KbS_V1_2_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/KbS_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Paerke_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/PlanerischerGewaesserschutz_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/SOLID_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Trockenwiesen_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Waldreservate_V1_o1.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/Wildruhezonen_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/kt_Trockenwiesen_V1_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/oerebkrm09azg_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/oerebkrm09trsfr_o0.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.sz.ch/AFU/replaced/SZ_KatasterBelasteterStandorte_2017-02-02.ili"] = OverlapBelowCoordResolution,
        ["https://models.geo.admin.ch/obsolete/DegreDeSensibiliteAuBruit_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/Fruchtfolgeflaechen_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/Laermempfindlichkeitsstufen_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/Nutzungsplanung_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/PlansDAffectation_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V1_o1.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V2_1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V2_1_o1.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V2_2_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V2_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/ProjectPlanningZones_V2_o1.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/SafetyZonePlan_V1_1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/SafetyZonePlan_V1_1_o1.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/SafetyZonePlan_V1_o0.ili"] = Ili2cInternalError,
        ["https://models.geo.admin.ch/obsolete/SafetyZonePlan_V1_o1.ili"] = Ili2cInternalError,
        ["https://models.geo.sz.ch/ARE/replaced/SZ_Laermempfindlichkeitsstufen_2016-02-09_ili2_o000.ili"] = Ili2cInternalError,
        ["https://models.geo.sz.ch/ARE/replaced/SZ_Nutzungsplanung_2016-01-25_ili2_o000.ili"] = Ili2cInternalError,
        ["https://models.geo.sz.ch/AWN/replaced/SZ_Waldabstandslinien_2016-10-21_o000.ili"] = Ili2cInternalError,
        ["https://models.geo.sz.ch/AWN/replaced/SZ_Waldgrenzen_2016-10-26.ili"] = Ili2cInternalError,
        ["https://models.geo.bs.ch/Leitungskataster/LK_SIA405_LKMap_LV95.ili"] = """
            ili2c rejects the file because the bare '!!' at the end of line 86 swallows the next line; ours ends the
            line comment at the line end (RefHB 2.3 2.2.8.1-1) and accepts it
            """,
        ["https://models.geo.sz.ch/AFG/Neophyt.ili"] = """
            ours rejects DATE as a domain name, a reserved word of INTERLIS 2.3 (RefHB 2.3 2.2.7-2/-3, Tabelle 1); ili2c
            accepts it
            """,
        ["https://models.geo.sz.ch/ARE/replaced/SZ_Nutzungsplanung_kantonal_2017-02-16.ili"] = """
            ili2c rejects the role r_Vorschrift because class Typ_Kt already reaches a role of that name through another
            association; RefHB 2.3 only demands that a path naming the role is unambiguous and offers the association
            name to qualify it (2.13-44), so ours accepts it
            """,
    };

    private static readonly Lazy<Task<IReadOnlyList<RepositoryModelTestCase>>> LazyCases = new(BuildCasesAsync);

    /// <summary>
    /// The comparison cases for all publicly available INTERLIS models. The repository tree is searched once per
    /// test run on first access (the shared task is awaited by every caller); when the search fails, a single
    /// placeholder case is returned instead so the suite never breaks test discovery.
    /// </summary>
    public static Task<IReadOnlyList<RepositoryModelTestCase>> GetCasesAsync() => LazyCases.Value;

    private static bool IsObsolete(string fileUri) => ObsoleteFileUri.IsMatch(fileUri);

    /// <summary>
    /// Whether the downloaded <paramref name="file"/> can be an INTERLIS file. Some repositories answer a file request
    /// with an HTML page (status 200), which is treated like a failed download: such a file is neither compared nor
    /// supplied as a dependency, where ili2c would fail to scan it while the Geowerkstatt compiler never opens it.
    /// </summary>
    private static bool IsInterlisFile(InterlisFile? file)
        => file is not null && !file.Content.TrimStart('\uFEFF', ' ', '\t', '\r', '\n').StartsWith('<');

    private static async Task<IReadOnlyList<RepositoryModelTestCase>> BuildCasesAsync()
    {
        try
        {
            return await CrawlCases();
        }
        catch (Exception ex)
        {
            return
            [
                new RepositoryModelTestCase
                {
                    DisplayName = "Repository crawl failed",
                    SetupError = $"Crawling the INTERLIS model repositories failed, no models could be compared: {ex}",
                },
            ];
        }
    }

    private static async Task<IReadOnlyList<RepositoryModelTestCase>> CrawlCases()
    {
        Console.WriteLine($"Searching INTERLIS models from <{RootUri}> for schema language(s) {string.Join(", ", SchemaLanguages)} (using the RepositorySearcher cache)...");

        using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Warning));
        using var httpClient = new HttpClient();
        var searcher = CreateSearcher(loggerFactory, httpClient);

        // The searcher crawls the tree (cached) and downloads the matching files (cached), populating Model.FileContent.
        // Dependencies are resolved to models of the same schema language, so the compared-language set already contains
        // every file a case needs; there is no need to fetch the whole tree.
        var searchResult = await searcher.SearchModels(model => SchemaLanguages.Contains(model.SchemaLanguage));

        var allModels = searchResult
            .Where(model => model.Uri is not null && !InternalInterlisModelName.Equals(model.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (allModels.Count == 0)
        {
            return
            [
                new RepositoryModelTestCase
                {
                    DisplayName = "No matching models found",
                    SetupError = $"No models with schema language(s) {string.Join(", ", SchemaLanguages)} were found in the repository tree at <{RootUri}>. The repository may be unreachable or contain no such models.",
                },
            ];
        }

        var resolver = new DependencyResolver(allModels);

        // Group the models by their file URL once (a file can define multiple models); both the file-content lookup
        // and the per-file comparison cases are derived from this single grouping.
        var fileGroups = allModels
            .GroupBy(model => model.Uri!.AbsoluteUri, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToList();

        var fileContents = fileGroups.ToDictionary(
            group => group.Key,
            group => group.Select(model => model.FileContent).FirstOrDefault(IsInterlisFile),
            StringComparer.Ordinal);

        var repositoryCount = allModels.Select(model => model.ModelRepository).Distinct().Count();
        Console.WriteLine($"Found {allModels.Count} models across {repositoryCount} repositories; comparing {fileGroups.Count} INTERLIS files.");

        var cases = fileGroups
            .Select(group => CreateCase(group.Key, group.ToList(), CollectDependencyClosure(group.Key, resolver), resolver, fileContents))
            .ToList();

        return MakeDisplayNamesUnique(cases);
    }

    /// <summary>
    /// Creates a <see cref="RepositorySearcher"/> for the comparison suite: it crawls <see cref="RootUri"/> and caches
    /// the repository tree and downloaded files in <see cref="CacheDbFolder"/> for <see cref="StaleTime"/>, using the
    /// caller-owned <paramref name="httpClient"/>.
    /// </summary>
    private static RepositorySearcher CreateSearcher(ILoggerFactory loggerFactory, HttpClient httpClient)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{RepositoryCrawlerOptions.SectionName}:{nameof(RepositoryCrawlerOptions.RootRepositoryUri)}"] = RootUri,
                [$"{RepositoryCrawlerOptions.SectionName}:{nameof(RepositoryCrawlerOptions.StaleTime)}"] = TimeSpan.FromDays(1).ToString(),
            })
            .Build();

        var crawler = new RepositoryCrawler.RepositoryCrawler(loggerFactory, httpClient);
        return new RepositorySearcher(crawler, configuration, loggerFactory);
    }

    /// <summary>
    /// Collects the URLs of the files transitively imported by the file at <paramref name="targetFileUri"/> (the
    /// target file itself is excluded). Dependencies are resolved by model name through the repository metadata; a
    /// dependency name that resolves to no model with a matching schema language is skipped, so both compilers report
    /// the missing import and still agree. Duplicate definitions and import cycles need no special handling here: the
    /// Geowerkstatt loader de-duplicates models by name and ili2c resolves from the model directory.
    /// </summary>
    private static IReadOnlyList<string> CollectDependencyClosure(string targetFileUri, DependencyResolver resolver)
    {
        var dependencyFiles = new List<string>();
        var visitedFiles = new HashSet<string>(StringComparer.Ordinal) { targetFileUri };
        var stack = new Stack<string>();
        stack.Push(targetFileUri);

        while (stack.Count > 0)
        {
            var fileUri = stack.Pop();
            foreach (var model in resolver.ModelsInFile(fileUri))
            {
                foreach (var dependencyName in model.DependsOnModel.Distinct(StringComparer.Ordinal))
                {
                    if (InternalInterlisModelName.Equals(dependencyName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var dependency = resolver.Resolve(dependencyName, model);
                    if (dependency is null)
                    {
                        continue;
                    }

                    var dependencyUri = dependency.Uri!.AbsoluteUri;
                    if (visitedFiles.Add(dependencyUri))
                    {
                        stack.Push(dependencyUri);
                        dependencyFiles.Add(dependencyUri);
                    }
                }
            }
        }

        dependencyFiles.Sort(StringComparer.Ordinal);
        return dependencyFiles;
    }

    private static RepositoryModelTestCase CreateCase(
        string fileUri,
        IReadOnlyList<Model> targetModels,
        IReadOnlyList<string> dependencyFileUris,
        DependencyResolver resolver,
        IReadOnlyDictionary<string, InterlisFile?> fileContents)
    {
        var testCase = new RepositoryModelTestCase
        {
            DisplayName = string.Join(", ", targetModels.Select(m => string.IsNullOrEmpty(m.Version) ? m.Name : $"{m.Name}[{m.Version}]").Order(StringComparer.Ordinal)),
            FileUri = fileUri,
            Ili2cDivergenceReason = KnownDivergences.GetValueOrDefault(fileUri),
            Models = targetModels
                .Select(model => $"{model.Name} ({model.Version}, {model.SchemaLanguage})")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList(),
            DependencyFileUris = dependencyFileUris,
        };

        var targetFile = fileContents.GetValueOrDefault(fileUri);
        if (targetFile is null)
        {
            return testCase with { SkipReason = $"The model file <{fileUri}> could not be downloaded (the repository lists the model but does not serve the file, or serves an HTML page instead)." };
        }

        // A dependency file that could not be downloaded is simply omitted; both compilers then report its models as
        // missing imports and still agree.
        var dependencies = dependencyFileUris
            .Select(uri => (Uri: uri, File: fileContents.GetValueOrDefault(uri)))
            .Where(dependency => dependency.File is not null)
            .Select(dependency => new ModelFile(
                resolver.ModelsInFile(dependency.Uri).Select(model => model.Name).Distinct(StringComparer.Ordinal).ToList(),
                dependency.File!.Content,
                dependency.Uri))
            .ToList();

        return testCase with { TargetContent = targetFile.Content, Dependencies = dependencies };
    }

    /// <summary>
    /// Disambiguates duplicate display names (the same model name and version published under multiple file URLs)
    /// by appending the file URL, so every test case remains individually identifiable.
    /// </summary>
    private static IReadOnlyList<RepositoryModelTestCase> MakeDisplayNamesUnique(IReadOnlyList<RepositoryModelTestCase> cases)
        => cases
            .GroupBy(testCase => testCase.DisplayName, StringComparer.Ordinal)
            .SelectMany(group => group.Count() == 1
                ? group
                : group.Select(testCase => testCase with { DisplayName = $"{testCase.DisplayName} ({testCase.FileUri})" }))
            .OrderBy(testCase => testCase.DisplayName, StringComparer.Ordinal)
            .ToList();

    /// <summary>Resolves model names to the published models and files that define them, based on the crawled repository metadata.</summary>
    private sealed class DependencyResolver
    {
        private readonly ILookup<string, Model> modelsByName;
        private readonly ILookup<string, Model> modelsByFileUri;

        public DependencyResolver(IReadOnlyCollection<Model> models)
        {
            modelsByName = models.ToLookup(model => model.Name, StringComparer.Ordinal);
            modelsByFileUri = models.ToLookup(model => model.Uri!.AbsoluteUri, StringComparer.Ordinal);
        }

        /// <summary>All models that the crawled metadata places in the file at <paramref name="fileUri"/>.</summary>
        public IReadOnlyList<Model> ModelsInFile(string fileUri) => modelsByFileUri[fileUri].ToList();

        /// <summary>
        /// Resolves the model that provides the dependency <paramref name="name"/> for <paramref name="importer"/>:
        /// the schema language must match, a current file wins over an obsolete one, then the latest version wins (see
        /// <see cref="VersionSortKey"/>). Preferring current files matters because a superseded file may carry a
        /// newer-looking version than the current one, and a translation (TRANSLATION OF) would then be compiled
        /// against a base model version it does not translate.
        /// </summary>
        public Model? Resolve(string name, Model importer)
            => modelsByName[name]
                .Where(candidate => candidate.SchemaLanguage.Equals(importer.SchemaLanguage, StringComparison.OrdinalIgnoreCase))
                .OrderBy(candidate => IsObsolete(candidate.Uri!.AbsoluteUri))
                .ThenByDescending(candidate => VersionSortKey(candidate.Version), StringComparer.Ordinal)
                .ThenBy(candidate => candidate.Uri!.AbsoluteUri, StringComparer.Ordinal)
                .FirstOrDefault();

        /// <summary>
        /// The <paramref name="version"/> in a form whose ordinal order is the chronological one: a date version
        /// (<c>18.6.2014</c>, <c>05.10.2018</c>, <c>2018-10-05</c>) becomes <c>yyyy-MM-dd</c>, so "05.10.2018" sorts
        /// after "18.06.2014"; any other version is compared as it is written.
        /// </summary>
        private static string VersionSortKey(string version)
            => DateOnly.TryParseExact(version, DateVersionFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : version;

        private static readonly string[] DateVersionFormats = ["d.M.yyyy", "yyyy-M-d"];
    }
}
