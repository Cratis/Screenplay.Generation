// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Cratis.Screenplay.Generation.DotNet;

internal static class DotNetCollectionValues
{
    public static DotNetBounded<DotNetSourceValue>? TryExtract(
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        var elements = ElementsOf(expression, semanticModel);
        if (elements is null)
        {
            return null;
        }

        var state = new CollectionState(expression, semanticModel);
        state.HasUnsupportedRank = DotNetArrayShape.ValidateRank(expression, semanticModel, state.Failures);
        var typeInfo = semanticModel.GetTypeInfo(expression);
        var type = typeInfo.Type ?? typeInfo.ConvertedType;
        ValidateType(expression, typeInfo, state.Failures);
        AddRootFailures(expression, semanticModel, state.Failures);

        foreach (var element in elements)
        {
            CollectElement(element, state);
        }

        AddCompilerFailure(expression, state);
        return ResultOf(state, type);
    }

    static void AddCompilerFailure(ExpressionSyntax expression, CollectionState state)
    {
        if (state.Failures.Count == 0 &&
            DotNetSourceValues.CompilerErrorFailure(expression, state.SemanticModel, "collection") is { } compilerFailure)
        {
            DotNetSourceValues.AddFailure(state.Failures, compilerFailure);
        }
    }

    static DotNetBounded<DotNetSourceValue> ResultOf(CollectionState state, ITypeSymbol? type) =>
        state.Failures.Count == 0
            ? new DotNetKnown<DotNetSourceValue>(new DotNetCollectionValue(type, [.. state.Values]))
            : new DotNetUnknown<DotNetSourceValue>([.. state.Failures]);

    static IReadOnlyList<SyntaxNode>? ElementsOf(ExpressionSyntax expression, SemanticModel semanticModel) => expression switch
    {
        ArrayCreationExpressionSyntax collectionArray => collectionArray.Initializer?.Expressions ?? [],
        ImplicitArrayCreationExpressionSyntax { Initializer: { } initializer } => initializer.Expressions,
        InitializerExpressionSyntax initializer => initializer.Expressions,
        CollectionExpressionSyntax collection => collection.Elements,
        BaseObjectCreationExpressionSyntax { Initializer: { } initializer } collectionCreation
            when IsDirectCollectionInitializer(collectionCreation, semanticModel) => initializer.Expressions,
        _ => null
    };

    static void AddRootFailures(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures)
    {
        if (RootConversionFailure(expression, semanticModel) is { } conversionFailure)
        {
            DotNetSourceValues.AddFailure(failures, conversionFailure);
        }

        if (expression is BaseObjectCreationExpressionSyntax creation &&
            DotNetSourceValues.ConstructionRootFailure(creation, semanticModel) is { } rootFailure)
        {
            DotNetSourceValues.AddFailure(failures, rootFailure);
        }
    }

    static DotNetValueFailure? RootConversionFailure(ExpressionSyntax expression, SemanticModel semanticModel) =>
        expression is not InitializerExpressionSyntax &&
        DotNetSourceValues.ContextualConversionFailure(expression, semanticModel, "collection value", false) is { } failure &&
        ShouldReportRootConversionFailure(expression, semanticModel)
            ? failure
            : null;

    static ExpressionSyntax? ElementExpressionOf(SyntaxNode element) => element switch
    {
        ExpressionElementSyntax expressionElement => expressionElement.Expression,
        ExpressionSyntax direct => direct,
        _ => null
    };

    static void CollectElement(SyntaxNode element, CollectionState state)
    {
        if (element is SpreadElementSyntax spread)
        {
            DotNetSourceValues.AddFailure(state.Failures, new(
                DotNetValueFailureKind.OpaqueSpread,
                spread.GetLocation(),
                "A collection spread hides elements that are not authored individually"));
            CollectSpreadFailures(spread.Expression, state.SemanticModel, state.Failures);
            return;
        }

        var elementExpression = ElementExpressionOf(element);
        if (elementExpression is null)
        {
            DotNetSourceValues.AddFailure(state.Failures, new(
                DotNetValueFailureKind.Unsupported,
                element.GetLocation(),
                "The collection element shape is outside bounded extraction"));
            return;
        }

        if (elementExpression is InitializerExpressionSyntax nestedInitializer)
        {
            if (!state.IsDirectEntry(nestedInitializer))
            {
                ReportNestedInitializer(nestedInitializer, state);
                return;
            }

            elementExpression = nestedInitializer.Expressions[0];
        }

        AddExtractedElement(elementExpression, state);
    }

    static void ReportNestedInitializer(InitializerExpressionSyntax nestedInitializer, CollectionState state)
    {
        if (!state.HasUnsupportedRank)
        {
            DotNetSourceValues.AddFailure(state.Failures, new(
                DotNetValueFailureKind.Unsupported,
                nestedInitializer.GetLocation(),
                state.Expression is BaseObjectCreationExpressionSyntax
                    ? "A direct collection initializer entry must contain one authored value"
                    : "A nested collection initializer is outside bounded extraction"));
        }

        CollectInitializerFailures(
            nestedInitializer,
            state.SemanticModel,
            state.Failures,
            !state.HasUnsupportedRank);
    }

    static void AddExtractedElement(ExpressionSyntax elementExpression, CollectionState state)
    {
        var extracted = DotNetSourceValues.Extract(elementExpression, state.SemanticModel);
        if (extracted is DotNetUnknown<DotNetSourceValue> unknown)
        {
            DotNetSourceValues.AddFailures(state.Failures, unknown.Failures);
            return;
        }

        if (DotNetSourceValues.ContextualConversionFailure(
                elementExpression,
                state.SemanticModel,
                "collection element") is { } elementConversionFailure)
        {
            DotNetSourceValues.AddFailure(state.Failures, elementConversionFailure);
        }
        else if (extracted is DotNetKnown<DotNetSourceValue> known)
        {
            state.Values.Add(new(known.Value, elementExpression.GetLocation()));
        }
    }

    static bool ShouldReportRootConversionFailure(
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        if (expression is not CollectionExpressionSyntax { Elements.Count: > 0 } collection ||
            semanticModel.GetConversion(expression).IsUserDefined)
        {
            return true;
        }

        var errors = semanticModel.GetDiagnostics(expression.Span)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error &&
                diagnostic.Location.IsInSource &&
                diagnostic.Location.SourceTree == expression.SyntaxTree &&
                expression.Span.Contains(diagnostic.Location.SourceSpan))
            .ToArray();

        return errors.Length == 0 || errors.Any(diagnostic =>
            !collection.Elements.Any(element => element.Span.Contains(diagnostic.Location.SourceSpan)));
    }

    static bool IsDirectCollectionInitializer(
        BaseObjectCreationExpressionSyntax creation,
        SemanticModel semanticModel) =>
        creation.ArgumentList?.Arguments.Count is null or 0 &&
        creation.Initializer is { Expressions.Count: > 0 } &&
        creation.Initializer.Expressions.All(initializer =>
            semanticModel.GetCollectionInitializerSymbolInfo(initializer).Symbol is IMethodSymbol method &&
            string.Equals(method.Name, "Add", StringComparison.Ordinal));

    static void ValidateType(
        ExpressionSyntax expression,
        TypeInfo typeInfo,
        List<DotNetValueFailure> failures)
    {
        if (DotNetSourceValues.SemanticTypeFailure(
                expression,
                "collection type",
                true,
                typeInfo.Type,
                typeInfo.ConvertedType) is { } failure)
        {
            DotNetSourceValues.AddFailure(failures, failure);
        }
    }

    static void CollectInitializerFailures(
        InitializerExpressionSyntax initializer,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures,
        bool reportNestedShapeFailures)
    {
        foreach (var expression in initializer.Expressions)
        {
            if (expression is InitializerExpressionSyntax nested)
            {
                if (reportNestedShapeFailures)
                {
                    DotNetSourceValues.AddFailure(failures, new(
                        DotNetValueFailureKind.Unsupported,
                        nested.GetLocation(),
                        "A nested collection initializer is outside bounded extraction"));
                }

                CollectInitializerFailures(nested, semanticModel, failures, reportNestedShapeFailures);
            }
            else if (DotNetSourceValues.Extract(expression, semanticModel) is DotNetUnknown<DotNetSourceValue> unknown)
            {
                DotNetSourceValues.AddFailures(failures, unknown.Failures);
            }
        }
    }

    static void CollectSpreadFailures(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures)
    {
        if (DotNetSourceValues.Extract(expression, semanticModel) is not DotNetUnknown<DotNetSourceValue> unknown)
        {
            return;
        }

        DotNetSourceValues.AddFailures(failures, unknown.Failures);
    }

    sealed class CollectionState(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        public ExpressionSyntax Expression { get; } = expression;

        public SemanticModel SemanticModel { get; } = semanticModel;

        public bool HasUnsupportedRank { get; set; }

        public List<DotNetValueFailure> Failures { get; } = [];

        public List<DotNetCollectionElement> Values { get; } = [];

        public bool IsDirectEntry(InitializerExpressionSyntax nestedInitializer) =>
            Expression is BaseObjectCreationExpressionSyntax && nestedInitializer.Expressions.Count == 1;
    }
}
