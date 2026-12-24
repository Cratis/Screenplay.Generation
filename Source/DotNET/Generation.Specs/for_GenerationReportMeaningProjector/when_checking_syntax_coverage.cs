// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using System.Reflection;
using Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_checking_syntax_coverage : a_meaning_projection
{
    readonly List<string> _checked = [];
    readonly List<string> _misclassified = [];

    static IEnumerable<string> Classified => GenerationReportSyntaxCoverage.Types
        .SelectMany(type => type.Value.Select(member => $"{type.Key.Name}.{member.Name}"));

    void Because()
    {
        foreach (var (type, members) in GenerationReportSyntaxCoverage.Types)
        {
            foreach (var member in members)
            {
                Check(type, member);
            }
        }

        foreach (var member in GenerationReportSyntaxCoverage.Shared)
        {
            Check(typeof(CommandSyntax), member);
        }
    }

    [Fact]
    void should_classify_exactly_the_members_the_compiler_has() => Classified
        .ShouldContainOnly([.. GenerationReportSyntaxCoverage.Types.Keys.SelectMany(type => Members(type).Where(member => member.DeclaringType != typeof(SyntaxNode)).Select(member => $"{type.Name}.{member.Name}"))]);

    [Fact]
    void should_classify_exactly_the_members_all_nodes_share() => GenerationReportSyntaxCoverage.Shared.Select(member => member.Name)
        .ShouldContainOnly([.. Members(typeof(SyntaxNode)).Select(member => member.Name)]);

    [Fact]
    void should_classify_every_type_the_meaning_represents() => Represented()
        .Where(type => !GenerationReportSyntaxCoverage.Types.ContainsKey(type))
        .ShouldBeEmpty();

    [Fact]
    void should_classify_every_validation() => SyntaxSamples.ConcreteTypes(typeof(ValidateSyntax))
        .Where(type => !GenerationReportSyntaxCoverage.Types.ContainsKey(type))
        .ShouldBeEmpty();

    [Fact]
    void should_classify_every_expression() => GenerationReportSyntaxCoverage.SpecificationExpressions.Keys
        .ShouldContainOnly([.. SyntaxSamples.ConcreteTypes(typeof(ExpressionSyntax))]);

    [Fact]
    void should_classify_every_validation_rule() => GenerationReportSyntaxCoverage.ValidationRules.Keys.ShouldContainOnly(Enum.GetValues<ValidationRuleKind>());

    [Fact] void should_treat_every_member_as_classified() => _misclassified.ShouldBeEmpty();
    [Fact] void should_check_every_member() => _checked.Count.ShouldEqual(Classified.Count() + GenerationReportSyntaxCoverage.Shared.Length);

    static PropertyInfo[] Members(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

    // Expressions are classified by kind, because what they hold depends on where they are used.
    static HashSet<Type> Represented()
    {
        var types = new HashSet<Type>();
        var pending = new Queue<Type>([typeof(ApplicationSyntax)]);
        while (pending.TryDequeue(out var type))
        {
            if (!types.Add(type) || !GenerationReportSyntaxCoverage.Types.TryGetValue(type, out var members))
            {
                continue;
            }

            var reached = members
                .Where(member => member.Classification == GenerationReportSyntaxClassification.Represented)
                .Select(member => type.GetProperty(member.Name)!.PropertyType)
                .Select(property => property.IsGenericType ? property.GetGenericArguments()[0] : property)
                .Where(property => property.IsAssignableTo(typeof(SyntaxNode)) && !property.IsAssignableTo(typeof(ExpressionSyntax)))
                .SelectMany(SyntaxSamples.ConcreteTypes);
            foreach (var next in reached)
            {
                pending.Enqueue(next);
            }
        }

        return types;
    }

    static SyntaxNode Find(SyntaxNode root, Type type)
    {
        var pending = new Queue<SyntaxNode>([root]);
        while (pending.TryDequeue(out var node))
        {
            if (node.GetType() == type)
            {
                return node;
            }

            foreach (var value in Members(node.GetType()).Select(member => member.GetValue(node)))
            {
                foreach (var child in value is IEnumerable items and not string ? items.OfType<SyntaxNode>() : new[] { value }.OfType<SyntaxNode>())
                {
                    pending.Enqueue(child);
                }
            }
        }

        throw new InvalidOperationException($"The baseline has no '{type.Name}'.");
    }

    void Check(Type type, GenerationReportSyntaxMember member)
    {
        var name = $"{type.Name}.{member.Name}";
        _checked.Add(name);
        var property = type.GetProperty(member.Name);
        if (property is null)
        {
            _misclassified.Add($"{name} does not exist");
            return;
        }

        var isExcluded = member.Classification == GenerationReportSyntaxClassification.Excluded;
        if (!property.CanWrite)
        {
            if (!isExcluded)
            {
                _misclassified.Add($"{name} is computed");
            }

            return;
        }

        var application = Baseline();
        var node = Find(application, type);
        var before = Project(application).Snapshot();
        var current = property.GetValue(node);
        var isRequired = member.Classification == GenerationReportSyntaxClassification.Omitted && current is SyntaxNode;
        property.SetValue(node, isRequired ? null : SyntaxSamples.Other(property.PropertyType, current));
        var hasChanged = Project(application).Snapshot() != before;
        if (hasChanged == isExcluded)
        {
            _misclassified.Add($"{name} is {member.Classification}, but {(hasChanged ? "changes" : "does not change")} the projection");
        }
    }
}
