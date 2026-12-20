// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_AdapterContributionAdmission;

public class when_a_validator_declaration_has_a_mismatched_subject : given.a_contribution
{
    AdapterContributionAdmissionResult _result = null!;

    void Because() => _result = Admit(Descriptor(GenerationFactCapability.ValidatorDeclaration), Contribution([new ValidatorDeclarationFact
    {
        Id = Id("validator"),
        Subject = ArtifactSubject,
        Evidence = new() { Adapter = Adapter, Strength = EvidenceStrength.Exact, Source = new() { Path = "Validators/Command.cs", StartLine = 1, StartColumn = 1, EndLine = 1, EndColumn = 15 } },
        Definition = new() { Validator = ExternalSubject, Library = "fluentvalidation", Visibility = "public", Rules = [] }
    }]));

    [Fact] void should_report_ownership_mismatch() => _result.Diagnostics.Single().Code.ShouldEqual(AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch);
}
