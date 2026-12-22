// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_AdapterContributionAdmission;

public class when_admitting_a_composite_yielding_to_a_concept : given.a_contribution
{
    AdapterContributionAdmissionResult _valid = null!;
    AdapterContributionAdmissionResult[] _invalid = null!;
    JsonElement _unmarked;

    void Because()
    {
        var composite = new ArtifactFact
        {
            Id = Id("composite"), Subject = ArtifactSubject, Evidence = Evidence(),
            Definition = new() { Key = ArtifactKey(ArtifactSubject, ArtifactKind.CompositeType), Name = "Value" },
            YieldsToConcept = true
        };
        _valid = Admit(contribution: Contribution([composite]));
        var key = composite.Definition.Key;
        var scope = new BackendScopeKey { Store = ExternalSubject };
        _invalid = [.. new[] { key with { Kind = ArtifactKind.Event }, key with { Scope = scope } }.Select(invalidKey =>
            Admit(contribution: Contribution([composite with { Definition = composite.Definition with { Key = invalidKey } }])))];
        _unmarked = JsonSerializer.SerializeToElement(composite with { YieldsToConcept = false });
    }

    [Fact] void should_keep_the_marker_on_the_admitted_fact() => _valid.Snapshot!.Facts.OfType<ArtifactFact>().Single().YieldsToConcept.ShouldBeTrue();
    [Fact] void should_reject_the_marker_on_wrong_kinds_or_scoped_keys() => _invalid.All(result => !result.IsAdmitted && result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch && diagnostic.Path.EndsWith(".YieldsToConcept", StringComparison.Ordinal))).ShouldBeTrue();
    [Fact] void should_not_serialize_the_marker_when_unset() => _unmarked.TryGetProperty(nameof(ArtifactFact.YieldsToConcept), out _).ShouldBeFalse();
}
