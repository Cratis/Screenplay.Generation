// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Serialization;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Finds syntax that the host's Screenplay compiler has and the coverage table does not.
/// </summary>
/// <remarks>
/// The table describes the compiler this package was built with, but a host can load a newer one. The compiler's own typed
/// JSON names every structural member and node kind it knows, so it shows what the table lacks. It leaves out locations,
/// formatting and computed members, so new members of those kinds are not found.
/// </remarks>
internal sealed class GenerationReportUnknownSyntax
{
    /// <summary>
    /// The part of the application that is listed when its syntax could not be checked.
    /// </summary>
    public const string Unchecked = "uncheckedSyntax";

    readonly Dictionary<object, JsonElement> _nodes = [with(ReferenceEqualityComparer.Instance)];
    readonly FrozenDictionary<string, FrozenDictionary<string, GenerationReportSyntaxMember>> _known;
    readonly ApplicationSyntax _application;
    readonly bool _isChecked;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenerationReportUnknownSyntax"/> class.
    /// </summary>
    /// <param name="application">The verified application.</param>
    /// <param name="known">The classified members of each known syntax type.</param>
    public GenerationReportUnknownSyntax(ApplicationSyntax application, IReadOnlyDictionary<Type, ImmutableArray<GenerationReportSyntaxMember>> known)
    {
        _application = application;
        _known = known.ToFrozenDictionary(
            type => type.Key.Name,
            type => type.Value.ToFrozenDictionary(JsonName, StringComparer.Ordinal),
            StringComparer.Ordinal);
        try
        {
            _isChecked = Index(application, SyntaxJson.Serialize(application));
        }
        catch (InvalidSyntaxJson)
        {
            // The compiler accepts trees its JSON does not, such as very deep ones. The report then says that it did not check.
        }
    }

    /// <summary>
    /// Gets the unknown parts of a container, without the declarations and containers in it.
    /// </summary>
    /// <param name="node">The container.</param>
    /// <returns>The part names.</returns>
    public IEnumerable<string> ContainerParts(SyntaxNode node)
    {
        if (!_isChecked)
        {
            return ReferenceEquals(node, _application) ? [Unchecked] : [];
        }

        return Members(_nodes[node])
            .Where(member => member.Known is null && IsStated(member.Value))
            .Select(member => member.Name);
    }

    /// <summary>
    /// Gets the unknown parts of a declaration, including those of the nodes the meaning reads below it.
    /// </summary>
    /// <param name="node">The declaration.</param>
    /// <returns>The part names.</returns>
    public IEnumerable<string> DeclarationParts(SyntaxNode node) => _isChecked ? Parts(_nodes[node], []) : [];

    // The discriminator is named "kind", so the compiler writes a member with that name as "syntaxKind".
    static string JsonName(GenerationReportSyntaxMember member) => member.Name == "Kind" ? "syntaxKind" : member.Part;

    // False counts, because the default of an unknown flag is unknown too.
    static bool IsStated(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => false,
        JsonValueKind.Array => value.GetArrayLength() > 0,
        _ => true
    };

    static string? Kind(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty("kind", out var kind) ? kind.GetString() : null;

    static JsonElement[] Items(JsonElement value) => value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray()] : [value];

    static IEnumerable<(string Member, IEnumerable<SyntaxNode> Nodes)> Children(SyntaxNode node) => node switch
    {
        ApplicationSyntax application => [("concepts", application.Concepts), ("types", application.Types ?? []), ("modules", application.Modules)],
        ModuleSyntax module => [("features", module.Features)],
        FeatureSyntax feature => [("features", feature.Features), ("slices", feature.Slices)],
        SliceSyntax slice =>
        [
            ("commands", slice.Commands),
            ("events", slice.Events),
            ("queries", slice.Queries),
            ("readModels", slice.ReadModels ?? []),
            ("reducers", slice.Reducers ?? []),
            ("specifications", slice.Specifications)
        ],
        _ => []
    };

    static bool IsKnownExpression(string kind) =>
        GenerationReportSyntaxCoverage.SpecificationExpressions.Keys.Any(type => type.Name == kind);

    // Returns false when the JSON does not hold every node of the tree, because its shape is then not the known one.
    bool Index(SyntaxNode node, JsonElement json)
    {
        _nodes[node] = json;
        foreach (var (member, nodes) in Children(node))
        {
            SyntaxNode[] children = [.. nodes];
            var items = json.TryGetProperty(member, out var value) ? Items(value) : [];
            if (children.Length != items.Length || !children.Zip(items).All(pair => Index(pair.First, pair.Second)))
            {
                return false;
            }
        }

        return true;
    }

    IEnumerable<string> Parts(JsonElement node, string[] path) => Members(node).SelectMany(member =>
    {
        string[] memberPath = [.. path, member.Known?.Part ?? member.Name];
        string[] self = [string.Join('.', memberPath)];
        return member.Known switch
        {
            null => IsStated(member.Value) ? self : [],

            // The table decides on its own what an omitted member or an excluded value states.
            { Classification: GenerationReportSyntaxClassification.Represented } or { IsWrapper: true } => Items(member.Value).SelectMany(item => Kind(item) switch
            {
                null => [],
                { } kind when _known.ContainsKey(kind) => Parts(item, memberPath),
                { } kind => IsKnownExpression(kind) ? [] : self
            }),
            _ => []
        };
    });

    IEnumerable<(string Name, JsonElement Value, GenerationReportSyntaxMember? Known)> Members(JsonElement node)
    {
        var known = _known.GetValueOrDefault(Kind(node) ?? string.Empty);
        return node.EnumerateObject()
            .Where(property => property.Name != "kind")
            .Select(property => (property.Name, property.Value, known?.GetValueOrDefault(property.Name)));
    }
}
