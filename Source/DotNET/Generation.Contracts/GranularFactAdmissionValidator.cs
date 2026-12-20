// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class GranularFactAdmissionValidator
{
    public static void Validate(
        ArtifactDeclarationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        ValidateOwnedArtifact(fact, fact.Definition.Artifact, $"{path}.Definition.Artifact", context);
        AdapterContributionAdmissionValidator.ValidateRequiredText(
            fact.Definition.Name,
            $"{path}.Definition.Name",
            (fact.Id, fact.Subject),
            context);
    }

    public static void Validate(
        ArtifactMemberRoleFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        ArtifactMemberFactAdmission.ValidateMember(fact, fact.Definition.Member, $"{path}.Definition.Member", context);
        context.Enum(
            fact.Definition.Role,
            ArtifactMemberRoleKind.Unknown,
            $"{path}.Definition.Role",
            fact.Id,
            fact.Subject);
    }

    public static void ValidateOwnedArtifact(
        GenerationFact fact,
        ArtifactKey artifact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        AdapterContributionAdmissionValidator.ValidateArtifactKey(artifact, path, fact.Id, context);
        ValidateOwner(fact, artifact.Subject, $"{path}.Subject", context);
    }

    static void ValidateOwner(
        GenerationFact fact,
        SubjectId owner,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (owner != fact.Subject)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch,
                path,
                $"Nested artifact owner '{owner.Value}' does not equal fact subject '{fact.Subject.Value}'",
                fact.Id,
                fact.Subject);
        }
    }
}
