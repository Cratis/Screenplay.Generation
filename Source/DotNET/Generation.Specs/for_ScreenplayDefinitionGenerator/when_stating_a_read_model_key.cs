// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Semantics;
using Cratis.Screenplay.Semantics.Serialization;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_stating_a_read_model_key : given.a_lowering_fixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_compile_a_projected_read_model_without_a_keyed_query(bool granular)
    {
        var id = Property("id", "Uuid") with { IsIdentifier = !granular };
        var role = granular ? new[] { IdentifierRole() } : [];
        var result = Generate(BatchCard(id), [.. Projection(), .. role]);

        Assert.True(Compile(result.Source).Success, result.Source + "\n" + Describe(result.Diagnostics));
    }

    [Fact]
    void should_not_emit_a_key_when_no_key_is_stated()
    {
        var result = Generate(BatchCard(Property("id", "Uuid")), Projection());

        result.Source.ShouldNotContain("Uuid key");
    }

    [Fact]
    void should_preserve_the_semantic_model_when_the_query_uses_the_same_key()
    {
        var accountId = Property("accountId", "Uuid");
        var returns = (RelationshipFact)Relation(RelationshipKind.Returns, "GetBatchCard", "BatchCard");
        GenerationFact[] lookup =
        [
            .. Artifact(ArtifactKind.Query, "GetBatchCard", "View", GenerationSliceKind.StateView, 5, properties: [accountId with { IsIdentifier = true }]),
            returns with { Definition = returns.Definition with { IsOptional = true } }
        ];
        var implicitKey = Compile(Generate(BatchCard(accountId), lookup).Source);
        var explicitKey = Compile(Generate(BatchCard(accountId with { IsIdentifier = true }), lookup).Source);

        CanonicalModel(explicitKey).SequenceEqual(CanonicalModel(implicitKey)).ShouldBeTrue();
    }

    [Fact]
    void should_emit_all_parts_of_a_composite_key()
    {
        var result = Generate(BatchCard(Property("batchId", "Uuid") with { IsIdentifier = true }, Property("tenantId", "Uuid") with { IsIdentifier = true }));

        result.Source.Split('\n').Select(line => line.Trim()).Where(line => line.EndsWith(" key", StringComparison.Ordinal))
            .ShouldContainOnly("batchId Uuid key", "tenantId Uuid key");
        Assert.True(Compile(result.Source).Success, result.Source + "\n" + Describe(result.Diagnostics));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    void should_report_a_key_that_screenplay_cannot_compile(bool isCollection, bool isOptional)
    {
        var id = Property("id", "Uuid");
        var result = Generate(BatchCard(id with { IsIdentifier = true, Type = id.Type with { IsCollection = isCollection, IsOptional = isOptional } }));

        result.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldContain(GenerationDiagnosticCodes.DocumentDidNotCompile);
    }

    GenerationFact[] BatchCard(params PropertyDefinition[] keys) =>
        Artifact(ArtifactKind.ReadModel, "BatchCard", "View", GenerationSliceKind.StateView, 3, properties: [.. keys, Property("recipe", "String")]);

    GenerationFact[] Projection() =>
    [
        .. Artifact(ArtifactKind.Event, "BatchStarted", "Start", GenerationSliceKind.StateChange, 1, properties: [Property("recipe", "String")]),
        .. Artifact(ArtifactKind.Reducer, "BuildBatchCard", "View", GenerationSliceKind.StateView, 4, "Accounts/View/BuildBatchCard.cs"),
        Relation(RelationshipKind.Builds, "BuildBatchCard", "BatchCard"),
        Relation(RelationshipKind.Consumes, "BuildBatchCard", "BatchStarted")
    ];

    ArtifactMemberRoleFact IdentifierRole() => new()
    {
        Id = new() { Value = "role:batch-card-id" },
        Subject = SubjectOf("BatchCard"),
        Evidence = EvidenceAt("Accounts/View/BatchCard.cs", 3),
        Definition = new()
        {
            Member = new() { Artifact = new() { Subject = SubjectOf("BatchCard"), Kind = ArtifactKind.ReadModel }, Name = "id" },
            Role = ArtifactMemberRoleKind.Identifier
        }
    };

    GeneratedScreenplayDefinition Generate(GenerationFact[] facts, params GenerationFact[] additional) => Generator.Generate(
        Snapshot(Completed(Adapter, [.. facts, .. additional])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    static byte[] CanonicalModel(CompilationResult<SemanticCompilation> result)
    {
        Assert.True(result.Success, string.Join('\n', result.Diagnostics.Select(diagnostic => diagnostic.Message)));
        return SemanticModelSerializer.Serialize(result.Value!.Model);
    }

    static CompilationResult<SemanticCompilation> Compile(string source)
    {
        var catalog = SemanticIdentityCatalog.Empty(ApplicationIdentity.Create("Banking"));
        var document = SemanticSourceDocument.Create(catalog.ResolveDocument("model"), "model", "Model.play", source);
        return new SemanticModelCompiler().Compile("Banking", SemanticDocumentSet.Create([document], catalog));
    }
}
