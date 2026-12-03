using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;

namespace Geowerkstatt.Interlis.Compiler.CreateAST;

/// <summary>
/// Resolves various references inside the AST. The AST is modified in place.
/// </summary>
public class Interlis24AstReferenceResolverVisitor(ILoggerFactory loggerFactory) : Interlis24AstBaseVisitor<bool>
{
    private readonly ILogger logger = loggerFactory.CreateLogger<Interlis24AstReferenceResolverVisitor>();
    private readonly Scope<InterlisEnvironment> currentEnvironment = new();

    /// <summary>The INTERLIS language version of the environment being resolved; its flags guard the version-dependent rules.</summary>
    private InterlisLanguage language = InterlisLanguage.Interlis24;

    /// <summary>
    /// The running constraint counter per viewable, used to continue the <see cref="ConstraintDef.NameIndex"/>
    /// numbering across all <c>CONSTRAINTS OF</c> blocks attached to the same viewable.
    /// </summary>
    private readonly Dictionary<IConstraintContainer, int> externalConstraintIndices = new();

    /// <summary>
    /// References currently being resolved. Base containers are resolved on demand during a name lookup
    /// (<see cref="BaseOf"/>), which can re-enter <see cref="Resolve{T}"/> for the very reference whose lookup is in
    /// progress (a topic's own <c>EXTENDS</c> passes through that topic's scope level); the re-entrant call must
    /// yield "unknown" instead of recursing.
    /// </summary>
    private readonly HashSet<IReference> resolving = new();

    /// <summary>
    /// References that already failed to resolve, so an on-demand attempt (<see cref="BaseOf"/>) and the regular
    /// visit do not log the same error twice.
    /// </summary>
    private readonly HashSet<IReference> failed = new();

    /// <summary>
    /// Resolves the reference. If successful, the <see cref="Reference{T}.Target"/> is set accordingly.
    /// Accepts <see langword="null"/>: an optional clause the parser could not build (a mandatory one missing
    /// after a syntax error, an absent one) has nothing to resolve.
    /// </summary>
    /// <returns><see langword="true"/> if the <paramref name="reference"/> was resolved successfully, <see langword="false"/> otherwise.</returns>
    private bool Resolve(IReference? reference)
    {
        if (reference == null || reference.Source == null)
        {
            // Nothing to resolve
            return true;
        }

        if (reference.Target != null)
        {
            // Already resolved
            return true;
        }

        if (failed.Contains(reference) || !resolving.Add(reference))
        {
            return false;
        }

        try
        {
            if (reference.Path.Count == 0)
            {
                // References without a path can occur after parse errors, the offending input already has a compile error logged.
                logger.LogError("Could not resolve '{Reference}' at {Range}", reference, reference.GetRange());
                failed.Add(reference);
                return false;
            }

            var candidates = (reference.Resolution == ReferenceResolution.Environment ? EnvironmentCandidates(reference.Path) : CollectPotentialTargets(reference.Source!, reference.Path))
                .Where(candidate => reference.CanAccept(candidate.Target))
                .ToList();

            switch (candidates.Count)
            {
                case 0:
                    ReportUnresolved(reference);
                    failed.Add(reference);
                    return false;

                case 1:
                    var candidate = candidates.Single();
                    reference.SetTarget(candidate.Target);
                    for (var i = 0; i < candidate.Segments.Count; i++)
                    {
                        reference.Path[i].Target = candidate.Segments[i];
                    }

                    ReportMissingModelQualification(reference);
                    return true;

                default:
                    logger.LogError("Ambiguous '{Reference}' at {Range} could be resolved to multiple targets: {Targets}", reference, reference.GetRange(), string.Join(", ", candidates.Select(candidate => candidate.Target.FullyQualifiedName)));
                    failed.Add(reference);
                    return false;
            }
        }
        finally
        {
            resolving.Remove(reference);
        }
    }

    /// <summary>
    /// Logs a reference no candidate matched. In an INTERLIS 2.3 file the 14 keywords new in INTERLIS 2.4 are names
    /// (RefHB 2.3 Tabelle 1, 2.2.7-3, lacks them; the reader turns their tokens into identifiers, see
    /// <see cref="InterlisReader.RunLexer"/>), so a 2.4 construct such as <c>Geom: MULTISURFACE …</c>
    /// arrives here as a reference to an unknown name instead of failing a version check. The message then names the
    /// version the word belongs to, so the author sees the actual mistake. The hint is limited to a single-name
    /// reference: only there is the keyword-spelled name certainly the one that failed; in a qualified path such as
    /// <c>CONTEXT.Topic.Dx</c> a keyword-spelled segment may well be a declared model or topic.
    /// </summary>
    private void ReportUnresolved(IReference reference)
    {
        var keyword = reference.Path is [var single] && language.IsKeywordUsableAsName(single.Name) ? single.Name : null;
        if (keyword is null)
        {
            logger.LogError("Could not resolve '{Reference}' at {Range}", reference, reference.GetRange());
        }
        else
        {
            logger.LogError("Could not resolve '{Reference}' at {Range}; '{Keyword}' is a keyword in INTERLIS 2.4, which {Language} does not have", reference, reference.GetRange(), keyword, language.DisplayName);
        }
    }

    /// <summary>
    /// Reports a reference that resolved but is not qualified as the RefHB requires: a reference must be either an
    /// unqualified single name or fully qualified as <c>Model[.Topic].Name</c>. A qualification that starts at an
    /// enclosing topic (e.g. <c>Topic.X</c>, or an attribute-path constant's viewable in <c>Topic.Class-&gt;attr</c>)
    /// is resolved relatively for convenience so later stages have the target, but the model name is missing; this is
    /// logged as an error so the user adds it.
    /// </summary>
    private void ReportMissingModelQualification(IReference reference)
    {
        // The qualification is the whole path for a general reference; for an attribute-path constant
        // (Reference<AttributeDef>) it is the viewable prefix, since the trailing segment is the attribute member.
        var qualificationLength = reference is Reference<AttributeDef> ? reference.Path.Count - 1 : reference.Path.Count;
        if (qualificationLength <= 1)
        {
            // Unqualified single name (or bare attribute) — always valid.
            return;
        }

        var model = FindRoot<ModelDef>(reference.Source);
        var head = reference.Path[0].Name;
        if (model == null || head == model.Name || model.Imports.ContainsKey(head))
        {
            // Fully qualified from the model itself or an imported model — valid.
            return;
        }

        logger.LogError("'{Reference}' at {Range} must be fully qualified with its model name.", reference, reference.GetRange());
    }

    /// <summary>
    /// The outermost ancestor of type <typeparamref name="T"/> in the <see cref="IInterlisDefinition.Parent"/> chain of
    /// <paramref name="element"/> (inclusive), or <see langword="null"/> if there is none. Topics and models never nest,
    /// so there is at most one such ancestor: the enclosing <see cref="TopicDef"/> or the root <see cref="ModelDef"/>.
    /// </summary>
    private static T? FindRoot<T>(IInterlisDefinition? element) where T : class
    {
        T? root = null;
        for (var current = element; current != null; current = current.Parent)
        {
            if (current is T match)
            {
                root = match;
            }
        }

        return root;
    }

    /// <summary>
    /// A definition a path could resolve to, together with what each segment of the path denoted on the way there:
    /// <c>Segments[i]</c> is the definition <c>path[i]</c> named, the last one being the <see cref="Target"/>. Kept
    /// per candidate so that, once a single one is left, the segments' targets can be written without walking the
    /// path a second time.
    /// </summary>
    private sealed record Candidate(IReadOnlyList<IInterlisDefinition> Segments)
    {
        public IInterlisDefinition Target => Segments[^1];
    }

    /// <summary>
    /// The model <paramref name="path"/> names among the models of the environment (an import, a <c>TRANSLATION OF</c>;
    /// <see cref="ReferenceResolution.Environment"/>): a model is a sibling of the referencing model, not a name in
    /// its scopes. Empty without an environment (a rule-level parse) or for a model that is not there.
    /// </summary>
    private List<Candidate> EnvironmentCandidates(IReadOnlyList<PathSegment> path)
    {
        var candidates = new List<Candidate>();
        if (path.Count == 1 && currentEnvironment.Value?.Content.GetValueOrDefault(path[0].Name) is { } model)
        {
            candidates.Add(new Candidate([model]));
        }

        return candidates;
    }

    /// <summary>
    /// Collects the definitions <paramref name="path"/> could resolve to, starting from <paramref name="source"/>:
    /// relative to the enclosing scope (a single name, or a longer path descending into the element found there) or
    /// fully qualified from the root model or an import. Relative multi-segment resolution is a convenience — the
    /// resulting reference is flagged by <see cref="ReportMissingModelQualification"/> as missing its model name.
    /// </summary>
    private List<Candidate> CollectPotentialTargets(IInterlisDefinitionContainer source, IReadOnlyList<PathSegment> path)
    {
        var candidates = new List<Candidate>();

        // Resolve relative to the enclosing scope chain: a single name is the element found there; a longer path
        // descends into it (an attribute-path constant '>>Class->attr', or a topic-relative 'Topic.X'). Each scope
        // level also provides the names inherited from its EXTENDS chain (RefHB 3.5.4-11).
        // A modelling element also takes over the names of its superordinate element (a topic those of its model),
        // and a local name may coincide with a taken-over one only as an explicit extension of it (RefHB 3.5.4-11).
        // Such an extension stands for the name within the local scope — as with C (EXTENDED) there is only one
        // class C in the extending topic (RefHB 3.5.3-8) — so an outer element that the inner scope's element
        // extends is the base of that one, not a second target; any other outer namesake stays a candidate and the
        // reference is reported ambiguous, since the collision itself is illegal. The rule is about the name the
        // path starts with (path[0]), so the first segments are compared, not what a longer path descends to.
        IInterlisDefinitionContainer? current = source;
        IInterlisDefinitionContainer root = source;
        while (current != null)
        {
            root = current;
            if (LookupIncludingBases(current, path[0].Name) is { } element
                && Descend(element, path) is { } candidate
                && !candidates.Any(inner => ExtensionBases(inner.Segments[0]).Contains(candidate.Segments[0])))
            {
                candidates.Add(candidate);
            }

            current = current.Parent;
        }

        // At the root is always a model if a complete interlis model was parsed.
        if (root is ModelDef model)
        {
            // Fully qualified from the root model.
            if (path[0].Name == model.Name)
            {
                candidates.AddIfNotNull(Descend(model, path));
            }

            // Fully qualified in an imported model.
            if (model.Imports.TryGetValue(path[0].Name, out var import))
            {
                candidates.AddIfNotNull(Descend(import.ModelDef.Target, path));
            }

            // Unqualified in an import that allows it.
            if (path.Count == 1)
            {
                foreach (var unqualifiedImport in model.Imports.Values.Where(m => m.IsUnqualifiedAllowed))
                {
                    if (unqualifiedImport.ModelDef?.Target?.Content.TryGetValue(path[0].Name, out var element) == true)
                    {
                        candidates.Add(new Candidate([element]));
                    }
                }
            }
        }

        return candidates;
    }

    /// <summary>
    /// Resolves the remaining path segments (<c>path[1..]</c>) by descending through the container content —
    /// including the names each container inherits from its <c>EXTENDS</c> chain (RefHB 3.5.4-11) — starting at
    /// <paramref name="start"/>, the definition <c>path[0]</c> denotes. Records what every segment denoted: the
    /// container a name was looked up in is the one the source WRITES, so an inherited member reached through an
    /// extending topic or class is attributed to that extension, not to the base declaring it.
    /// <see langword="null"/> when a segment names nothing (or there is no start).
    /// </summary>
    private Candidate? Descend(IInterlisDefinition? start, IReadOnlyList<PathSegment> path)
    {
        if (start == null)
        {
            return null;
        }

        var segments = new List<IInterlisDefinition> { start };
        for (var i = 1; i < path.Count; i++)
        {
            if (segments[^1] is not IInterlisDefinitionContainer container || LookupIncludingBases(container, path[i].Name) is not { } next)
            {
                return null;
            }

            segments.Add(next);
        }

        return new Candidate(segments);
    }

    /// <summary>
    /// Looks up a name in the container, including the names it inherits: extending a modelling element adds all
    /// names of the base element to its namespaces (RefHB 3.5.4-11), so a topic sees the definitions of its base
    /// topic chain and a class/association the members of its base chain; a view additionally takes over the
    /// attributes of the base viewables named in <c>ALL OF</c> (RefHB 3.15). A locally defined name shadows the
    /// inherited one (breadth-first, nearest bases first). Cycle-guarded; an unresolved base contributes nothing.
    /// </summary>
    private IInterlisDefinition? LookupIncludingBases(IInterlisDefinitionContainer container, string name)
    {
        var visited = new HashSet<IInterlisDefinitionContainer>();
        var pending = new Queue<IInterlisDefinitionContainer>();
        pending.Enqueue(container);
        while (pending.TryDequeue(out var current))
        {
            if (!visited.Add(current))
            {
                continue;
            }

            if (current.Content.TryGetValue(name, out var element))
            {
                return element;
            }

            foreach (var baseContainer in BasesOf(current))
            {
                pending.Enqueue(baseContainer);
            }
        }

        return null;
    }

    /// <summary>
    /// The base containers whose names a container inherits: the <c>EXTENDS</c> base of a topic, class,
    /// association or view, and for a view also the base viewables whose attributes are taken over with
    /// <c>ALL OF</c>. A <c>CONSTRAINTS OF</c> block contributes its target viewable — the block declares no names
    /// of its own and its constraints resolve against the viewable they are attached to (RefHB 3.12-41). Base
    /// references are resolved on demand: a base living in another model may not have been visited yet when a
    /// name inside the extending element is looked up (models are resolved in load order, imports after the
    /// importing model).
    /// </summary>
    private IEnumerable<IInterlisDefinitionContainer> BasesOf(IInterlisDefinitionContainer container)
    {
        if (container is ConstraintsBlockDef { Target: { } blockTarget })
        {
            Resolve(blockTarget);
            if (blockTarget.Target is IInterlisDefinitionContainer targetViewable)
            {
                yield return targetViewable;
            }

            yield break;
        }

        if (ExtensionBaseOf(container) is IInterlisDefinitionContainer extensionBase)
        {
            yield return extensionBase;
        }

        if (container is ViewDef viewDef)
        {
            foreach (var allOf in viewDef.AllOfBases)
            {
                Resolve(allOf);
                if (allOf.Target is { Viewable: { } viewable })
                {
                    Resolve(viewable);
                    if (viewable.Target is IInterlisDefinitionContainer allOfViewable)
                    {
                        yield return allOfViewable;
                    }
                }
            }
        }
    }

    /// <summary>
    /// The definition <paramref name="definition"/> explicitly extends: the target of its <c>EXTENDS</c> clause (a
    /// domain's is the one its type extends), resolved on demand like the bases in <see cref="BasesOf"/>. A class or
    /// association marked <c>EXTENDED</c> extends the namesake its topic inherits without naming it; until
    /// <see cref="VisitClassDef"/> / <see cref="VisitAssociationDef"/> has wired that base, it is looked up here on
    /// demand, so a reference resolved before the element is visited sees the same base as one resolved after.
    /// <see langword="null"/> for a definition that extends nothing, cannot extend, or whose base is unresolved.
    /// </summary>
    private IInterlisDefinition? ExtensionBaseOf(IInterlisDefinition definition)
    {
        IExtending? extending = definition is DomainDef domain ? domain.TypeDef : definition as IExtending;
        if (extending?.Extends is { } baseReference)
        {
            Resolve(baseReference);
            return baseReference.Target as IInterlisDefinition;
        }

        return definition switch
        {
            ClassDef extendedClass when extendedClass.Properties.Contains(Property.Extended)
                => FindInheritedNamesake<ClassDef>(extendedClass),
            AssociationDef extendedAssociation when extendedAssociation.Properties.Contains(Property.Extended)
                => FindInheritedNamesake<AssociationDef>(extendedAssociation),
            _ => null,
        };
    }

    /// <summary>
    /// The definitions <paramref name="definition"/> extends, nearest base first, following the <c>EXTENDS</c>
    /// chain through <see cref="ExtensionBaseOf"/> until a definition extends nothing (or its base is unresolved).
    /// Cycle-guarded; the definition itself is not part of its own chain.
    /// </summary>
    private IEnumerable<IInterlisDefinition> ExtensionBases(IInterlisDefinition definition)
    {
        var visited = new HashSet<IInterlisDefinition> { definition };
        while (ExtensionBaseOf(definition) is { } baseDefinition && visited.Add(baseDefinition))
        {
            yield return baseDefinition;
            definition = baseDefinition;
        }
    }

    protected internal override bool DefaultResult => true;

    protected internal override bool AggregateResult(bool aggregate, bool nextResult)
    {
        return aggregate && nextResult;
    }

    public override bool VisitInterlisEnvironment([NotNull] InterlisEnvironment interlisEnvironment)
    {
        using var scopeFrame = currentEnvironment.NewFrame(interlisEnvironment);
        language = interlisEnvironment.Language;

        // Import (and translation-base) references anchor every cross-model lookup. On-demand base resolution
        // (BasesOf) can descend into a model BEFORE that model's own visit — e.g. resolving a name inside an
        // extending topic walks the base topic's classes and demands their EXTENDS references — and those
        // resolutions fail spuriously (and stick, via the failed set) when the target model's imports are not
        // resolved yet. Resolving all import references up front makes on-demand resolution independent of the
        // model visit order.
        foreach (var model in interlisEnvironment.Content.Values.OfType<ModelDef>())
        {
            foreach (var (_, importReference) in model.Imports.Values)
            {
                Resolve(importReference);
            }

            if (model.TranslationOf is { } translationOf)
            {
                Resolve(translationOf);
                if (translationOf.Target is ModelDef translationOriginal)
                {
                    LinkTranslationElements(model, translationOriginal);
                }
            }
        }

        return base.VisitInterlisEnvironment(interlisEnvironment);
    }

    /// <summary>
    /// Writes the element-level translation links of a translated container: a translation may only change names
    /// (RefHB 3.5.1-10), so its elements correspond to the original's elements by declaration position. Each
    /// element gets an unregistered reference to its original (see <see cref="IInterlisDefinition.TranslationOf"/>)
    /// and nested containers are linked recursively. Where the containers diverge structurally (different counts
    /// or kinds) the linking stops at the first mismatch; reporting such divergences is up to the type checker.
    /// </summary>
    private static void LinkTranslationElements(IInterlisDefinitionContainer container, IInterlisDefinitionContainer original)
    {
        foreach (var (element, originalElement) in container.InDeclarationOrder().Zip(original.InDeclarationOrder()))
        {
            if (element.GetType() != originalElement.GetType())
            {
                return;
            }

            element.TranslationOf = new Reference<IInterlisDefinition> { Target = originalElement };
            if (element is IInterlisDefinitionContainer childContainer && originalElement is IInterlisDefinitionContainer originalChildContainer)
            {
                LinkTranslationElements(childContainer, originalChildContainer);
            }
        }
    }

    public override bool VisitDomainDef([NotNull] DomainDef domainDef)
    {
        LinkRefSystems(domainDef.TypeDef);
        LinkFormatAttributes(domainDef.TypeDef);
        return base.VisitDomainDef(domainDef);
    }

    /// <summary>
    /// Links the attribute references of a <c>FORMAT BASED ON</c> definition to the members of its base structure
    /// (including inherited ones): the format's attributes are members of the <c>BASED ON</c> target, not scoped
    /// names, so their member references are linked here like the other anchored lookups (meta objects, basket
    /// classes). Unknown names stay unresolved without a report — format validation is a separate concern,
    /// the linked attribute serves navigation.
    /// </summary>
    private void LinkFormatAttributes(TypeDef type)
    {
        if (type is not FormattedType { BasedOn: { } basedOnReference, Format: { } format })
        {
            return;
        }

        Resolve(basedOnReference);
        if (basedOnReference.Target is not IInterlisDefinitionContainer basedOn)
        {
            return;
        }

        foreach (var component in format.Components.OfType<FormatBaseAttribute>())
        {
            if (component.Attribute is { Target: null, Path: [{ Name: var attributeName }] }
                && LookupIncludingBases(basedOn, attributeName) is AttributeDef found)
            {
                component.Attribute.SetTarget(found);
            }
        }
    }

    /// <summary>
    /// Resolves the meta-object link of the reference systems of a numeric type or the axes of a coordinate type:
    /// the declared name the <c>{[basket.]metaObject}</c> form references is not an <see cref="IInterlisDefinition"/>
    /// (a meta object is data, its declared name in the basket is its model-world anchor), so it resolves as
    /// <see cref="ReferenceResolution.Member"/> — the target of <see cref="RefSys.MetaObjectRef.MetaObject"/> is written here instead, searching the
    /// basket and its inherited definitions in the runtime order (RefHB 3.10.1-3). The basket itself is resolved on
    /// demand (it may live in a model visited later). An unqualified name is searched in the baskets visible from
    /// the writing container — those declared in its enclosing containers (and their bases), innermost first, then
    /// the model-level ones of the imports that allow unqualified names — the same visibility a scoped name has
    /// (<see cref="CollectPotentialTargets"/>). Which basket supplies the object at runtime may still differ
    /// (RefHB 3.10.1-3); the link records the declaration the model text can see.
    /// </summary>
    private void LinkRefSystems(TypeDef type)
    {
        switch (type)
        {
            case NumericType { RefSystem: { } refSystem }:
                LinkMetaObject(refSystem);
                break;

            case CoordType coord:
                foreach (var axis in coord.Axis)
                {
                    if (axis.RefSystem is { } axisRefSystem)
                    {
                        LinkMetaObject(axisRefSystem);
                    }
                }

                break;
        }
    }

    private void LinkMetaObject(RefSys refSystem)
    {
        if (refSystem.Value is not RefSys.MetaObjectRef { MetaObject: { Target: null, Path: [{ Name: var metaObjectName }] } metaObject } metaObjectRef)
        {
            return;
        }

        IEnumerable<MetaDataBasketDef> baskets;
        if (metaObjectRef.Basket is { } basketReference)
        {
            Resolve(basketReference);
            baskets = basketReference.Target is { } basket ? [basket] : [];
        }
        else
        {
            baskets = metaObject.Source == null ? [] : VisibleBaskets(metaObject.Source);
        }

        var visited = new HashSet<MetaDataBasketDef>();
        foreach (var candidate in baskets)
        {
            for (var basket = candidate; basket != null && visited.Add(basket); basket = basket.Extends?.Target)
            {
                foreach (var objects in basket.Objects)
                {
                    if (objects.MetaObjects.FirstOrDefault(declaration => declaration.Name == metaObjectName) is { } found)
                    {
                        metaObject.SetTarget(found);
                        return;
                    }
                }
            }
        }
    }

    /// <summary>
    /// The baskets an unqualified meta-object name written in <paramref name="source"/> can mean, in lookup order:
    /// those of each enclosing container and its bases, innermost first, then the model-level baskets of the
    /// imports that allow unqualified names.
    /// </summary>
    private IEnumerable<MetaDataBasketDef> VisibleBaskets(IInterlisDefinitionContainer source)
    {
        IInterlisDefinitionContainer? current = source;
        IInterlisDefinitionContainer root = source;
        while (current != null)
        {
            root = current;
            foreach (var container in new[] { current }.Concat(BasesOf(current)))
            {
                foreach (var basket in container.Content.Values.OfType<MetaDataBasketDef>())
                {
                    yield return basket;
                }
            }

            current = current.Parent;
        }

        if (root is ModelDef model)
        {
            foreach (var import in model.Imports.Values.Where(m => m.IsUnqualifiedAllowed))
            {
                foreach (var basket in import.ModelDef?.Target?.Content.Values.OfType<MetaDataBasketDef>() ?? [])
                {
                    yield return basket;
                }
            }
        }
    }

    public override bool VisitMetaDataBasketDef([NotNull] MetaDataBasketDef metaDataBasketDef)
    {
        // The OBJECTS OF classes live in the basket's topic (RefHB 3.10.1-6), not the enclosing scope, so their
        // member references are linked here against the topic's (inherited) content. Unknown names stay
        // unresolved without a report — the reference tool is lenient about basket contents, and the linked class
        // serves navigation.
        Resolve(metaDataBasketDef.Topic);
        if (metaDataBasketDef.Topic?.Target is { } topic)
        {
            foreach (var objects in metaDataBasketDef.Objects)
            {
                if (objects.Class is { Target: null, Path.Count: > 0 }
                    && LookupIncludingBases(topic, objects.Class.Path[0].Name) is ClassDef found)
                {
                    objects.Class.SetTarget(found);
                }
            }
        }

        return base.VisitMetaDataBasketDef(metaDataBasketDef);
    }

    public override bool VisitClassDef([NotNull] ClassDef classDef)
    {
        // RefHB 3.5.4-11: inside an extending topic a local name may collide with an inherited one only as an
        // explicit extension — such an EXTENDED class element extends the same-named element of the base topic
        // chain without naming it. Wire that implicit base (a synthetic target-only reference, no path); an
        // EXTENDED element without an inherited namesake keeps a null Extends and is reported by the type checker.
        if (classDef.Properties.Contains(Property.Extended) && classDef.Extends == null
            && FindInheritedNamesake<ClassDef>(classDef) is { } baseClass)
        {
            classDef.Extends = new Reference<ClassDef> { Target = baseClass, Source = classDef };
        }

        return base.VisitClassDef(classDef);
    }

    public override bool VisitAssociationDef([NotNull] AssociationDef associationDef)
    {
        // Same implicit-extension rule as for classes (RefHB 3.5.4-11).
        if (associationDef.Properties.Contains(Property.Extended) && associationDef.Extends == null
            && FindInheritedNamesake<AssociationDef>(associationDef) is { } baseAssociation)
        {
            associationDef.Extends = new Reference<AssociationDef> { Target = baseAssociation, Source = associationDef };
        }

        return base.VisitAssociationDef(associationDef);
    }

    /// <summary>
    /// The same-named element the enclosing topic inherits from its base chain, or <see langword="null"/> when the
    /// element is not inside an extending topic or no inherited namesake exists.
    /// </summary>
    private T? FindInheritedNamesake<T>(IInterlisDefinition element) where T : class, IInterlisDefinition
    {
        if (element.Parent is not TopicDef { Extends: { } topicBase })
        {
            return null;
        }

        Resolve(topicBase);
        return topicBase.Target is { } baseTopic ? LookupIncludingBases(baseTopic, element.Name) as T : null;
    }

    public override bool VisitAttributeDef([NotNull] AttributeDef attributeDef)
    {
        // Register the association accesses ("Beziehungszugang", RefHB 2.7) a class gains through this role. Only a
        // role that is NOT EXTERNAL and whose target class lives in the SAME topic as the association grants an
        // access; a cross-topic / EXTERNAL role grants none, so its target class must not become navigable.
        if (attributeDef.TypeDef is RoleType roleType
            && attributeDef.Parent is AssociationDef association
            && !attributeDef.Properties.Contains(Property.External))
        {
            var associationTopic = FindRoot<TopicDef>(association);
            foreach (var target in roleType.Targets)
            {
                if (target.Value is RestrictedRef.DefinitionRef { Reference.Target: IIdentifiable identifiable }
                    && FindRoot<TopicDef>((IInterlisDefinition)identifiable) == associationTopic)
                {
                    identifiable.AssociationAccess.TryAdd(association.Name, association);
                }
            }
        }

        LinkRefSystems(attributeDef.TypeDef);
        LinkFormatAttributes(attributeDef.TypeDef);

        // A provisional UnresolvedNamedType ('attr : Foo', the merged domain/structure/class rule) can be classified now
        // that its target reference is resolved: the enclosing container's references are visited before its content
        // (see Interlis24AstBaseVisitor), so the target is already set when the attribute is visited.
        attributeDef.TypeDef = Classify(attributeDef.TypeDef);

        return base.VisitAttributeDef(attributeDef);
    }

    /// <summary>
    /// Classifies a parameter's type. A parameter is written with the same <c>attrTypeDef</c> rule as an attribute
    /// (RefHB 3.10.2), so a named type in that position is classified identically. A <c>METAOBJECT</c> parameter has
    /// no value type and is left alone.
    /// </summary>
    public override bool VisitParameterDef([NotNull] ParameterDef parameterDef)
    {
        if (parameterDef.TypeDef is { } type)
        {
            parameterDef.TypeDef = Classify(type);
        }

        return base.VisitParameterDef(parameterDef);
    }

    /// <summary>
    /// The classified form of a resolved <see cref="UnresolvedNamedType"/>: a <see cref="TypeRef"/> alias for a domain
    /// target (the same representation a domain definition uses), or a contained-substructure <see cref="ObjectType"/>
    /// for a structure / <c>ANYSTRUCTURE</c> target. Returns <paramref name="type"/> unchanged when it is not an
    /// <see cref="UnresolvedNamedType"/>, when its target is still unresolved, or for the invalid <c>ANYCLASS</c>,
    /// restricted-domain, class and association uses, which the type checker reports (RefHB 3.6.1-12).
    /// </summary>
    private static TypeDef Classify(TypeDef type)
    {
        if (type is not UnresolvedNamedType named)
        {
            return type;
        }

        TypeDef? classified = named.Target.Value switch
        {
            RestrictedRef.DefinitionRef { Reference.Target: DomainDef domain } definitionRef when named.Target.Restrictions.Count == 0
                => new TypeRef { Extends = AsDomainReference(domain, definitionRef.Reference), SourceRange = named.SourceRange },

            RestrictedRef.DefinitionRef { Reference.Target: ClassDef { IsStructure: true } } or RestrictedRef.AnyRef { Kind: RestrictedRef.AnyKind.Structure }
                => new ObjectType { Targets = [named.Target], SourceRange = named.SourceRange },

            _ => null,
        };

        if (classified == null)
        {
            return named;
        }

        classified.Cardinality = named.Cardinality;
        foreach (var (name, constraint) in named.Constraints)
        {
            classified.Constraints.TryAdd(name, constraint);
        }

        return classified;
    }

    /// <summary>
    /// Builds the resolved <see cref="DomainDef"/> reference for a domain alias from the original merged reference,
    /// sharing its segments so go-to-definition and diagnostics keep their spans and targets.
    /// </summary>
    private static Reference<DomainDef> AsDomainReference(DomainDef domain, Reference<IInterlisDefinition> original)
    {
        var reference = new Reference<DomainDef>
        {
            Source = original.Source,
            Target = domain,
        };
        reference.Path.AddRange(original.Path);
        return reference;
    }

    /// <summary>
    /// Resolves a <see cref="ReferenceResolution.Scoped"/> reference against the lexical scopes and an
    /// <see cref="ReferenceResolution.Environment"/> one among the environment's models. A
    /// <see cref="ReferenceResolution.Member"/> reference names a member of a container its context establishes
    /// and is written by the pass that owns that context (<see cref="LinkMetaObject"/>,
    /// <see cref="VisitMetaDataBasketDef"/>, <see cref="Interlis24AstPathResolverVisitor"/>), an
    /// <see cref="ReferenceResolution.ObjectPath"/> is walked by the path resolver; resolving either here would
    /// risk binding a name to an unrelated same-named definition that happens to be in scope.
    /// </summary>
    public override bool VisitReference<T>([NotNull] Reference<T> reference)
    {
        return reference.Resolution is not (ReferenceResolution.Scoped or ReferenceResolution.Environment) || Resolve(reference);
    }

    /// <summary>
    /// Assigns the final <see cref="ConstraintDef.NameIndex"/> to the constraints of a <c>CONSTRAINTS OF</c> block.
    /// The block's <see cref="ConstraintsBlockDef.Target"/> is already resolved at this point (a container's
    /// references are visited before its content), so the target viewable's constraint counter can be continued
    /// here: the numbering starts after the viewable's inline constraints and accumulates across all
    /// <c>CONSTRAINTS OF</c> blocks for the same viewable in source order, mirroring ili2c's per-viewable counter.
    /// If the target could not be resolved, the block-local index assigned during AST construction is kept.
    /// </summary>
    public override bool VisitConstraintsBlockDef([NotNull] ConstraintsBlockDef constraintsBlockDef)
    {
        if (constraintsBlockDef.Target?.Target is IConstraintContainer owner)
        {
            var index = externalConstraintIndices.GetValueOrDefault(owner, owner.Constraints.Count);
            foreach (var constraint in constraintsBlockDef.Constraints)
            {
                constraint.NameIndex = ++index;
            }

            externalConstraintIndices[owner] = index;
        }

        return base.VisitConstraintsBlockDef(constraintsBlockDef);
    }
}
