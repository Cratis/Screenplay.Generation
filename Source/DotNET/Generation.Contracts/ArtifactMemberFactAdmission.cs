// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class ArtifactMemberFactAdmission
{
    public static void Validate(
        ArtifactMemberDeclarationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        ValidateMember(fact, fact.Definition.Member, $"{path}.Definition.Member", context);
        if (fact.Definition.DeclarationOrder < 0)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidDeclarationOrder,
                $"{path}.Definition.DeclarationOrder",
                $"Artifact member declaration order '{fact.Definition.DeclarationOrder}' must not be negative",
                fact.Id,
                fact.Subject);
        }
    }

    public static void Validate(
        ArtifactMemberTypeUseFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        ValidateMember(fact, fact.Definition.Member, $"{path}.Definition.Member", context);
        var typePath = $"{path}.Definition.Type";
        AdapterContributionAdmissionValidator.ValidateRequiredText(
            fact.Definition.Type.Name,
            $"{typePath}.Name",
            (fact.Id, fact.Subject),
            context);
        BackendScopeFactAdmissionValidator.ValidateObserved((fact.Definition.Type.ObservedScope, fact.Definition.Type.ObservedTypeSubject), $"{typePath}.ObservedScope", fact, context);
        if (fact.Definition.Type.ObservedTypeSubject is not null)
        {
            AdapterContributionAdmissionValidator.ValidateSubject(
                fact.Definition.Type.ObservedTypeSubject,
                $"{typePath}.ObservedTypeSubject",
                fact.Id,
                context);
        }

        ValidateShape(fact, fact.Definition.Type.Shape, $"{typePath}.Shape", context);
    }

    public static void Validate(
        TypeUseTargetOmittedFact fact,
        string path,
        AdapterContributionAdmissionContext context) =>
        ValidateMember(fact, fact.Definition.Member, $"{path}.Definition.Member", context);

    public static void Validate(
        TypeUseBindingFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        ValidateMember(fact, fact.Definition.Member, $"{path}.Definition.Member", context);
        AdapterContributionAdmissionValidator.ValidateArtifactKey(
            fact.Definition.Target,
            $"{path}.Definition.Target",
            fact.Id,
            context);
    }

    public static void ValidateMember(
        GenerationFact fact,
        ArtifactMemberKey member,
        string path,
        AdapterContributionAdmissionContext context)
    {
        GranularFactAdmissionValidator.ValidateOwnedArtifact(fact, member.Artifact, $"{path}.Artifact", context);
        AdapterContributionAdmissionValidator.ValidateRequiredText(
            member.Name,
            $"{path}.Name",
            (fact.Id, fact.Subject),
            context);
    }

    static void ValidateShape(
        GenerationFact fact,
        IReadOnlyList<TypeUseShapeKind> shape,
        string path,
        AdapterContributionAdmissionContext context)
    {
        for (var index = 0; index < shape.Count; index++)
        {
            context.Enum(shape[index], TypeUseShapeKind.Unknown, $"{path}[{index}]", fact.Id, fact.Subject);
        }

        var allNodesAreDefined = shape.All(node => node != TypeUseShapeKind.Unknown && Enum.IsDefined(node));
        var hasExactNamedTerminal = shape.Count > 0 &&
                                    shape[^1] == TypeUseShapeKind.Named &&
                                    shape.Take(shape.Count - 1).All(node => node != TypeUseShapeKind.Named);
        if (allNodesAreDefined && !hasExactNamedTerminal)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidTypeUseShape,
                path,
                "A type-use shape must contain wrappers followed by exactly one terminal named type",
                fact.Id,
                fact.Subject);
        }
    }
}
