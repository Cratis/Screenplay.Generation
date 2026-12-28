// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Immutable;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Collects the member classifications of one syntax type.
/// </summary>
/// <typeparam name="TNode">The syntax type.</typeparam>
internal sealed class GenerationReportSyntaxMembers<TNode>
    where TNode : SyntaxNode
{
    readonly ImmutableArray<GenerationReportSyntaxMember>.Builder _members = ImmutableArray.CreateBuilder<GenerationReportSyntaxMember>();

    public GenerationReportSyntaxMembers<TNode> Represented(params string[] names) => Add(GenerationReportSyntaxClassification.Represented, names);

    public GenerationReportSyntaxMembers<TNode> Represented(string name, Func<TNode, IEnumerable<SyntaxNode?>?> nodes) =>
        Add(new(name, GenerationReportSyntaxClassification.Represented) { Nodes = Nodes(nodes) });

    public GenerationReportSyntaxMembers<TNode> Excluded(params string[] names) => Add(GenerationReportSyntaxClassification.Excluded, names);

    public GenerationReportSyntaxMembers<TNode> ExcludedWrapper(string name, Func<TNode, SyntaxNode?> node) =>
        Add(new(name, GenerationReportSyntaxClassification.Excluded) { IsWrapper = true, Nodes = Nodes(item => [node(item)]) });

    public GenerationReportSyntaxMembers<TNode> Omitted(string name, Func<TNode, object?> value) =>
        Add(new(name, GenerationReportSyntaxClassification.Omitted) { IsPresent = node => IsStated(value((TNode)node)) });

    public GenerationReportSyntaxMembers<TNode> Omitted<TDeclaration>(
        string name,
        string kind,
        Func<TNode, IEnumerable<TDeclaration>?> declarations,
        Func<TDeclaration, string> declarationName) =>
        Add(new(name, GenerationReportSyntaxClassification.Omitted)
        {
            DeclarationKind = kind,
            DeclarationNames = node => (declarations((TNode)node) ?? []).Select(declarationName)
        });

    public ImmutableArray<GenerationReportSyntaxMember> Build() => _members.ToImmutable();

    static Func<SyntaxNode, IEnumerable<SyntaxNode>> Nodes(Func<TNode, IEnumerable<SyntaxNode?>?> nodes) =>
        node => (nodes((TNode)node) ?? []).OfType<SyntaxNode>();

    static bool IsStated(object? value) => value switch
    {
        null => false,
        bool flag => flag,
        string => true,
        IEnumerable items => items.Cast<object?>().Any(),
        _ => true
    };

    GenerationReportSyntaxMembers<TNode> Add(GenerationReportSyntaxClassification classification, string[] names)
    {
        _members.AddRange(names.Select(name => new GenerationReportSyntaxMember(name, classification)));
        return this;
    }

    GenerationReportSyntaxMembers<TNode> Add(GenerationReportSyntaxMember member)
    {
        _members.Add(member);
        return this;
    }
}
