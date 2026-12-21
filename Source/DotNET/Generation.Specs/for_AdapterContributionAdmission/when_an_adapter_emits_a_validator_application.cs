// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_AdapterContributionAdmission;

public class when_an_adapter_emits_a_validator_application : given.a_contribution
{
    AdapterContributionAdmissionResult _result = null!;

    void Because() => _result = Admit(contribution: Contribution([new ValidatorApplicationFact
    {
        Id = Id("forged-application"),
        Subject = ArtifactSubject,
        Evidence = new() { Adapter = Adapter, Strength = EvidenceStrength.Exact },
        Definition = new() { Validator = ExternalSubject, EntryPoint = ArtifactSubject, Target = new() { Subject = ArtifactSubject, Kind = ArtifactKind.Command }, RuleIdentities = ["rule"] }
    }]));

    [Fact] void should_refuse_with_centrally_derived_fact_family() => _result.Diagnostics.Single().Code.ShouldEqual(AdapterContributionAdmissionDiagnosticCode.CentrallyDerivedFactFamily);
    [Fact] void should_not_freeze_the_fact() => _result.Snapshot.ShouldBeNull();
}
