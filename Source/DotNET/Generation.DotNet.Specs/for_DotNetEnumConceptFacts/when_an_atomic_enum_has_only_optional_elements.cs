// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_has_only_optional_elements : given.an_atomic_enum_application
{
    DotNetProjectCompilation _project = null!;
    AdapterContribution _contribution = null!;
    GeneratedScreenplayDefinition _exact = null!;
    GeneratedScreenplayDefinition _compatible = null!;

    void Establish()
    {
        _project = EnumCommand("public enum Priority { High, Low }", "List<Priority?> Elements");
        _contribution = AtomicCommand(_project);
    }

    void Because()
    {
        _exact = Generate(DotNetEnumConceptFacts.AddToAtomic(new([_project]), _contribution));
        _compatible = Generate(DotNetEnumConceptFacts.AddToAtomic(new([_project]), WithOptionalElementView(_project, _contribution)));
    }

    [Fact] void should_report_the_unsupported_exact_shape() =>
        _exact.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldContain(GenerationDiagnosticCodes.UnsupportedTypeUseShape);

    [Fact] void should_generate_when_the_adapter_supplies_a_compatibility_view() => _compatible.IsSuccess.ShouldBeTrue();

    [Fact] void should_not_nominate_the_hidden_enum() =>
        _compatible.Graph.Artifacts.Any(artifact => artifact.Key.Kind == ArtifactKind.Concept).ShouldBeFalse();

    [Fact] void should_leave_the_compatible_collection_unbound() =>
        _compatible.Graph.Artifacts.Single(artifact => artifact.Key.Kind == ArtifactKind.Command).Variants.Single().Definition.Properties.Single().Type.Subject.ShouldBeNull();
}
