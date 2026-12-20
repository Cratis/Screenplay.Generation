// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Names the subject and family of an admitted fact for the diagnostics raised about it.
/// </summary>
internal static class GenerationFactDescription
{
    public static SubjectId DiagnosticSubject(GenerationFact fact) => fact switch
    {
        ArtifactFact artifact => artifact.Definition.Key.Subject,
        ArtifactPlacementFact placement => placement.Artifact.Subject,
        ArtifactSourcePlacementCandidateFact candidate => candidate.Definition.Artifact.Subject,
        ArtifactDeclarationFact declaration => declaration.Definition.Artifact.Subject,
        _ => MemberSubject(fact)
    };

    public static string Family(GenerationFact fact) => fact switch
    {
        ArtifactFact => "artifact",
        ArtifactPlacementFact => "artifact placement",
        ArtifactSourcePlacementCandidateFact => "source-owner candidate",
        ArtifactDeclarationFact => "artifact declaration",
        _ => MemberFamily(fact)
    };

    static SubjectId MemberSubject(GenerationFact fact) => fact switch
    {
        ArtifactMemberDeclarationFact member => member.Definition.Member.Artifact.Subject,
        ArtifactMemberTypeUseFact typeUse => typeUse.Definition.Member.Artifact.Subject,
        TypeUseBindingFact binding => binding.Definition.Member.Artifact.Subject,
        ArtifactMemberRoleFact role => role.Definition.Member.Artifact.Subject,
        _ => TypeUseTargetOmissionDescription.DiagnosticSubject(fact, GenerationFactDomainDescription.DomainSubject(fact))
    };

    static string MemberFamily(GenerationFact fact) => fact switch
    {
        ArtifactMemberDeclarationFact => "artifact member declaration",
        ArtifactMemberTypeUseFact => "artifact member type use",
        TypeUseBindingFact => "type-use binding",
        ArtifactMemberRoleFact => "artifact member role",
        _ => TypeUseTargetOmissionDescription.Family(fact, GenerationFactDomainDescription.UsageFamily(fact))
    };
}
