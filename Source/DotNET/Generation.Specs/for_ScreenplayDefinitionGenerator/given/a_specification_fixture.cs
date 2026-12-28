// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Semantics;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.given;

public class a_specification_fixture : a_lowering_fixture
{
    protected readonly ArtifactKey _command = new() { Subject = new SubjectId { Value = "dotnet://Banking/RegisterAccount" }, Kind = ArtifactKind.Command };
    protected readonly ArtifactKey _event = new() { Subject = new SubjectId { Value = "dotnet://Banking/AccountRegistered" }, Kind = ArtifactKind.Event };
    protected readonly ArtifactKey _readModel = new() { Subject = new SubjectId { Value = "dotnet://Banking/AccountView" }, Kind = ArtifactKind.ReadModel };
    protected readonly ArtifactKey _query = new() { Subject = new SubjectId { Value = "dotnet://Banking/GetAccount" }, Kind = ArtifactKind.Query };

    protected GenerationFact[] BankingArtifacts() =>
    [
        .. Artifact(ArtifactKind.Command, "RegisterAccount", "Register", GenerationSliceKind.StateChange, 1, properties: [Field("name", "String"), Field("count", "Int"), Field("flag", "Bool")]),
        .. Artifact(ArtifactKind.Event, "AccountRegistered", "Register", GenerationSliceKind.StateChange, 2, properties: [Field("name", "String")]),
        .. Artifact(ArtifactKind.ReadModel, "AccountView", "View", GenerationSliceKind.StateView, 3, properties: [Field("name", "String")]),
        .. Artifact(ArtifactKind.Query, "GetAccount", "View", GenerationSliceKind.StateView, 4),
        Relation(RelationshipKind.Returns, "GetAccount", "AccountView")
    ];

    /// <summary>
    /// Banking artifacts whose command identifies its event source with an identifier of the given type and produces the event.
    /// </summary>
    protected GenerationFact[] IdentifiedArtifacts(string identifierType = "String") =>
        IdentifiedArtifacts(new TypeReferenceDefinition { Name = identifierType });

    /// <summary>
    /// Banking artifacts whose command identifies its event source with an identifier of the given type reference and produces the event.
    /// </summary>
    protected GenerationFact[] IdentifiedArtifacts(TypeReferenceDefinition identifierType) =>
    [
        .. Artifact(ArtifactKind.Command, "RegisterAccount", "Register", GenerationSliceKind.StateChange, 1, properties: [new() { Name = "id", Type = identifierType, IsIdentifier = true }, Field("name", "String"), Field("count", "Int"), Field("flag", "Bool")]),
        .. Artifact(ArtifactKind.Event, "AccountRegistered", "Register", GenerationSliceKind.StateChange, 2, properties: [Field("name", "String")]),
        .. Artifact(ArtifactKind.ReadModel, "AccountView", "View", GenerationSliceKind.StateView, 3, properties: [Field("name", "String")]),
        .. Artifact(ArtifactKind.Query, "GetAccount", "View", GenerationSliceKind.StateView, 4),
        Relation(RelationshipKind.Returns, "GetAccount", "AccountView"),
        Relation(RelationshipKind.Produces, "RegisterAccount", "AccountRegistered")
    ];

    /// <summary>
    /// Gets the number of semantic errors Screenplay reports inside any specification block of the source.
    /// </summary>
    /// <param name="source">The Screenplay source.</param>
    /// <returns>The error count.</returns>
    protected static int SpecificationErrors(string source)
    {
        var catalog = SemanticIdentityCatalog.Empty(ApplicationIdentity.Create("Banking"));
        var document = SemanticSourceDocument.Create(catalog.ResolveDocument("model"), "model", "Model.play", source);
        var result = new SemanticModelCompiler().Compile("Banking", SemanticDocumentSet.Create([document], catalog));
        var lines = source.Split('\n');
        var inside = new bool[lines.Length + 1];
        var indent = -1;
        for (var line = 1; line <= lines.Length; line++)
        {
            var text = lines[line - 1];
            var depth = text.Length - text.TrimStart().Length;
            if (indent >= 0 && text.Trim().Length > 0 && depth <= indent)
            {
                indent = -1;
            }

            if (indent < 0 && text.TrimStart().StartsWith("specification ", StringComparison.Ordinal))
            {
                indent = depth;
            }

            inside[line] = indent >= 0;
        }

        return result.Diagnostics.Count(_ => _.Severity == DiagnosticSeverity.Error && _.Location.Line >= 1 && _.Location.Line <= lines.Length && inside[_.Location.Line]);
    }

    /// <summary>
    /// Gets complete payload values for the identified command, so Screenplay reports no missing inputs.
    /// </summary>
    /// <param name="idKind">The kind of the identifier value.</param>
    /// <param name="id">The identifier scalar.</param>
    /// <returns>The values.</returns>
    protected static ValueSpec[] CommandValues(SpecificationValueKind idKind, string id) =>
    [
        new("id", idKind, id),
        new("name", SpecificationValueKind.Text, "Bob"),
        new("count", SpecificationValueKind.Number, "1"),
        new("flag", SpecificationValueKind.Boolean, "true")
    ];

    protected static ValueSpec[] EventValues() => [new("name", SpecificationValueKind.Text, "Bob")];

    protected GenerationFact[] SourcedEventScenario() =>
    [
        .. Artifact(ArtifactKind.Command, "CheckAccount", "Register", GenerationSliceKind.StateChange, 6),
        .. Scenario(
            "Replay",
            _event,
            [
                new(SpecificationStepPhase.Given, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-1" }),
                new(SpecificationStepPhase.When, SpecificationStepKind.Command, new() { Subject = SubjectOf("CheckAccount"), Kind = ArtifactKind.Command }),
                new(SpecificationStepPhase.Then, SpecificationStepKind.Error, null, ErrorMessage: "Account already registered")
            ])
    ];

    static PropertyDefinition Field(string name, string type) => new() { Name = name, Type = new TypeReferenceDefinition { Name = type } };

    protected static IEnumerable<GenerationFact> Tweak<T>(IEnumerable<GenerationFact> facts, Func<T, T> change)
        where T : GenerationFact
    {
        var changed = false;
        foreach (var fact in facts)
        {
            if (!changed && fact is T target)
            {
                changed = true;
                yield return change(target);
            }
            else
            {
                yield return fact;
            }
        }
    }

    protected GenerationFact[] Scenario(string id, ArtifactKey target, StepSpec[] steps)
    {
        var subject = new SubjectId { Value = $"dotnet://Banking/Specs.{id}" };
        var scenarioKey = new SpecificationScenarioKey { Scenario = subject };
        var stepKeys = steps.Select((_, index) => new SpecificationStepKey { Scenario = scenarioKey, Index = index }).ToArray();
        var facts = new List<GenerationFact>
        {
            new SpecificationScenarioFact
            {
                Id = new FactId { Value = $"spec:{id}" },
                Subject = subject,
                Evidence = EvidenceAt($"Specs/{id}.cs", 7),
                Definition = new SpecificationScenarioDefinition
                {
                    Key = scenarioKey,
                    Name = $"Scenario{id}",
                    TargetArtifact = target,
                    Steps = stepKeys
                }
            }
        };
        for (var index = 0; index < steps.Length; index++)
        {
            facts.AddRange(StepFacts(id, subject, stepKeys, index, steps[index]));
        }

        return [.. facts];
    }

    List<GenerationFact> StepFacts(string id, SubjectId scenario, SpecificationStepKey[] stepKeys, int index, StepSpec step)
    {
        var key = stepKeys[index];
        var values = step.Values ?? [];
        var valueKeys = values.Select(_ => ValueKey(stepKeys, index, _)).ToArray();
        var facts = new List<GenerationFact>
        {
            new SpecificationStepFact
            {
                Id = new FactId { Value = $"spec:{id}:step:{index}" },
                Subject = new SubjectId { Value = $"{scenario.Value}/step/{index}" },
                Evidence = EvidenceAt($"Specs/{id}.cs", 8 + index),
                Definition = new SpecificationStepDefinition
                {
                    Key = key,
                    Phase = step.Phase,
                    Kind = step.Kind,
                    Artifact = step.Artifact,
                    ErrorCode = step.ErrorCode,
                    ErrorMessage = step.ErrorMessage,
                    Values = valueKeys,
                    EventSource = step.EventSource
                }
            }
        };
        for (var position = 0; position < values.Length; position++)
        {
            facts.AddRange(ValueFacts(id, scenario, stepKeys, index, values[position], valueKeys[position]));
        }

        return facts;
    }

    static SpecificationValueKey ValueKey(SpecificationStepKey[] stepKeys, int index, ValueSpec value) => new()
    {
        Step = value.OtherStep is { } other ? stepKeys[other] : stepKeys[index],
        Path = value.Path ?? (value.PathDepth == 2 ? ["nested", "name"] : [value.Name])
    };

    List<GenerationFact> ValueFacts(string id, SubjectId scenario, SpecificationStepKey[] stepKeys, int index, ValueSpec value, SpecificationValueKey key)
    {
        var childSpecs = value.Children ?? [];
        var children = childSpecs
            .Select(_ => new SpecificationValueKey
            {
                Step = stepKeys[index],
                Path = _.SelfPath ? key.Path : [.. key.Path, _.Name]
            })
            .ToArray();
        var facts = new List<GenerationFact>
        {
            new SpecificationValueFact
            {
                Id = new FactId { Value = $"spec:{id}:value:{index}:{string.Join('.', key.Path)}" },
                Subject = new SubjectId { Value = $"{scenario.Value}/value/{index}/{string.Join('.', key.Path)}" },
                Evidence = EvidenceAt($"Specs/{id}.cs", 20 + index),
                Definition = new SpecificationValueDefinition
                {
                    Key = key,
                    Kind = value.Kind,
                    Scalar = value.Scalar,
                    Children = children
                }
            }
        };
        for (var position = 0; position < childSpecs.Length; position++)
        {
            if (!childSpecs[position].SelfPath)
            {
                facts.AddRange(ValueFacts(id, scenario, stepKeys, index, childSpecs[position], children[position]));
            }
        }

        return facts;
    }

    protected sealed record StepSpec(
        SpecificationStepPhase Phase,
        SpecificationStepKind Kind,
        ArtifactKey? Artifact,
        string? ErrorCode = null,
        string? ErrorMessage = null,
        ValueSpec[]? Values = null,
        SpecificationEventSource? EventSource = null);

    protected sealed record ValueSpec(
        string Name,
        SpecificationValueKind Kind,
        string? Scalar = null,
        ValueSpec[]? Children = null,
        int PathDepth = 1,
        bool SelfPath = false,
        int? OtherStep = null,
        string[]? Path = null);
}
