// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_jagged_array_member_uses_the_legacy_view : given.an_atomic_enum_application
{
    readonly Dictionary<(bool Direct, bool Flags), (AdapterContribution Atomic, AdapterContribution Legacy, GeneratedScreenplayDefinition Generated)> _results = [];

    void Because()
    {
        foreach (var direct in new[] { false, true })
        {
            Observe(direct, false);
            Observe(direct, true);
        }
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    void should_nominate_only_for_an_independent_use_like_the_legacy_model(bool direct, int nominations)
    {
        var (atomic, legacy, _) = _results[(direct, false)];
        legacy.Facts.OfType<ConceptRepresentationFact>().Count().ShouldEqual(nominations);
        atomic.Facts.OfType<ConceptRepresentationFact>().Count().ShouldEqual(nominations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_omit_only_the_independent_flags_use(bool direct) => _results[(direct, true)].Atomic.Facts
        .OfType<TypeUseTargetOmittedFact>().Select(fact => fact.Definition.Member.Name)
        .ShouldContainOnly(direct ? ["item"] : []);

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    void should_lower_the_jagged_member_without_an_element_binding(bool direct, bool flags)
    {
        var result = _results[(direct, flags)].Generated;
        var codes = result.Diagnostics.Select(diagnostic => diagnostic.Code);
        codes.ShouldNotContain(GenerationDiagnosticCodes.UnsupportedTypeUseShape);
        codes.ShouldNotContain(GenerationDiagnosticCodes.InvalidTypeUseCompatibilityProjection);
        codes.ShouldNotContain(GenerationDiagnosticCodes.MissingConceptReference);
        var command = result.Graph.Artifacts.Single(artifact => artifact.Key.Kind == ArtifactKind.Command).Variants.Single().Definition;
        var type = command.Properties.Single(property => property.Name == "rows").Type;
        (type.Name, type.Subject, type.IsCollection).ShouldEqual((string.Empty, (SubjectId?)null, true));
    }

    void Observe(bool direct, bool flags)
    {
        var declaration = flags ? "[System.Flags] public enum Priority { High = 1, Low = 2 }" : "public enum Priority { High, Low }";
        var project = EnumCommand(declaration, direct ? "Priority[][] Rows, Priority Item" : "Priority[][] Rows");
        var context = new DotNetAnalysisContext([project]);
        var input = WithJaggedView(project, context);
        var atomic = DotNetEnumConceptFacts.AddToAtomic(context, input);
        _results[(direct, flags)] = (atomic, DotNetEnumConceptFacts.AddTo(context, input), Generate(atomic));
    }

    static AdapterContribution WithJaggedView(DotNetProjectCompilation project, DotNetAnalysisContext context)
    {
        var input = AtomicCommand(project);
        var property = TypeNamed(project.Compilation, "Ordering.PlaceOrder").GetMembers("Rows").OfType<IPropertySymbol>().Single();
        var use = input.Facts.OfType<ArtifactMemberTypeUseFact>().Single(fact => fact.Definition.Member.Name == "rows");
        if (!DotNetTypeUseCompatibility.TryCreateLegacyJaggedArrayMember(property.Type, context, use.Definition.Member, out var viewed))
        {
            throw new InvalidOperationException("Expected an authored jagged array with a legacy view");
        }

        return input with { Facts = [.. input.Facts.Select(fact => fact == use ? use with { Definition = viewed } : fact)] };
    }
}
