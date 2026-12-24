// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Lists the verified syntax that the projected meaning does not carry.
/// </summary>
/// <param name="ids">The meaning identity of each projected syntax node, by reference.</param>
internal sealed class GenerationReportOmissionProjector(IReadOnlyDictionary<object, string> ids)
{
    public ImmutableArray<GenerationReportOmission> Project(ApplicationSyntax application) =>
    [
        .. Container(application, "application", [], true)
            .Concat(application.Concepts.SelectMany(concept => Declaration(concept, "concept")))
            .Concat((application.Types ?? []).SelectMany(type => Declaration(type, "type")))
            .Concat(application.Modules.SelectMany(Module))
            .DistinctBy(omission => omission.Id, StringComparer.Ordinal)
            .OrderBy(omission => omission.Id, StringComparer.Ordinal)
    ];

    static GenerationReportOmission Omission(string declaration, string kind, string? part = null) =>
        new() { Declaration = declaration, Kind = kind, Part = part };

    // Container and declaration names are not checked as meaning identifiers, and no name may refuse a report.
    // The id starts with its kind, so only its end can carry outer whitespace.
    static string Writable(string id)
    {
        var escaped = new StringBuilder(id.Length);
        for (var index = 0; index < id.Length; index++)
        {
            if (char.IsSurrogatePair(id, index))
            {
                escaped.Append(id, index++, 2);
            }
            else if (IsUnwritable(id[index]))
            {
                escaped.Append(Escape(id[index]));
            }
            else
            {
                escaped.Append(id[index]);
            }
        }

        // Normalize throws for lone surrogates and U+FFFE, so they are escaped first.
        var normalized = escaped.ToString().Normalize(NormalizationForm.FormC);
        var trimmed = normalized.TrimEnd();
        return trimmed + string.Concat(normalized[trimmed.Length..].Select(Escape));
    }

    // Only reached for a surrogate that is not part of a pair.
    static bool IsUnwritable(char character) => char.IsControl(character) || char.IsSurrogate(character) || character == '\uFFFE';

    static string Escape(char character) => $"\\u{(int)character:X4}";

    static bool HasMeaning(FeatureSyntax feature) => feature.Features.Any(HasMeaning) || feature.Slices.Any(slice => Declarations(slice).Any());

    static IEnumerable<(SyntaxNode Node, string Kind)> Declarations(SliceSyntax slice) =>
        slice.Commands.Select(command => ((SyntaxNode)command, "command"))
            .Concat(slice.Events.Select(item => ((SyntaxNode)item, "event")))
            .Concat(slice.Queries.Select(query => ((SyntaxNode)query, "query")))
            .Concat((slice.ReadModels ?? []).Select(model => ((SyntaxNode)model, "readModel")))
            .Concat((slice.Reducers ?? []).Select(reducer => ((SyntaxNode)reducer, "reducer")))
            .Concat(slice.Specifications.Select(specification => ((SyntaxNode)specification, "specification")));

    // Containers have no meaning entry. Their names only reach the meaning through the ids of the declarations below them.
    static IEnumerable<GenerationReportOmission> Container(SyntaxNode node, string kind, string[] scope, bool hasMeaning)
    {
        var id = scope.Length == 0 ? kind : Writable($"{kind}:{string.Join('.', scope)}");
        return (hasMeaning ? [] : new[] { Omission(id, kind) })
            .Concat(Parts(node, []).Select(part => Omission(id, kind, part)))
            .Concat(Members(node)
                .Where(member => member.DeclarationKind is not null)
                .SelectMany(member => member.DeclarationNames(node)
                    .Select(name => Omission(Writable($"{member.DeclarationKind}:{string.Join('.', scope.Append(name))}"), member.DeclarationKind!))));
    }

    static IEnumerable<string> Parts(SyntaxNode node, string[] path) => Members(node).SelectMany(member =>
    {
        string[] memberPath = [.. path, member.Part];
        return (member.IsPresent(node) ? [string.Join('.', memberPath)] : Enumerable.Empty<string>())
            .Concat(member.Nodes(node).SelectMany(child => (GenerationReportSyntaxCoverage.IsRepresented(child) ? [] : new[] { string.Join('.', memberPath) })
                .Concat(Parts(child, memberPath))));
    });

    static ImmutableArray<GenerationReportSyntaxMember> Members(SyntaxNode node) =>
        GenerationReportSyntaxCoverage.Types.TryGetValue(node.GetType(), out var members) ? members : [];

    IEnumerable<GenerationReportOmission> Declaration(SyntaxNode node, string kind) =>
        Parts(node, []).Select(part => Omission(ids[node], kind, part));

    IEnumerable<GenerationReportOmission> Module(ModuleSyntax module) =>
        Container(module, "module", [module.Name], module.Features.Any(HasMeaning))
            .Concat(module.Features.SelectMany(feature => Feature(feature, [module.Name])));

    IEnumerable<GenerationReportOmission> Feature(FeatureSyntax feature, string[] parent)
    {
        string[] scope = [.. parent, feature.Name];
        return Container(feature, "feature", scope, HasMeaning(feature))
            .Concat(feature.Features.SelectMany(child => Feature(child, scope)))
            .Concat(feature.Slices.SelectMany(slice => Slice(slice, [.. scope, slice.Name])));
    }

    IEnumerable<GenerationReportOmission> Slice(SliceSyntax slice, string[] scope)
    {
        var declarations = Declarations(slice).ToArray();
        return Container(slice, "slice", scope, declarations.Length > 0)
            .Concat(declarations.SelectMany(declaration => Declaration(declaration.Node, declaration.Kind)));
    }
}
