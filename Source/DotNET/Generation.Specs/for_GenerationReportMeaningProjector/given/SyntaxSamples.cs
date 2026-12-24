// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;

/// <summary>
/// Creates values for members of the Screenplay syntax. It throws for a type it does not know, so no member is skipped.
/// </summary>
static class SyntaxSamples
{
    static readonly Assembly _compiler = typeof(SyntaxNode).Assembly;

    public static IEnumerable<Type> ConcreteTypes(Type baseType) => _compiler.GetTypes().Where(type => !type.IsAbstract && type.IsAssignableTo(baseType));

    public static object Other(Type type, object? current)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string) || type == typeof(object)) return "Sample";
        if (type == typeof(bool)) return current is not true;
        if (type.IsPrimitive) return Convert.ChangeType(Convert.ToInt32(current ?? 1, CultureInfo.InvariantCulture) + 1, type, CultureInfo.InvariantCulture);
        if (type.IsEnum) return Enum.GetValues(type).Cast<object>().First(value => !value.Equals(current));
        if (type == typeof(IReadOnlyDictionary<string, SourceLocation>)) return new Dictionary<string, SourceLocation> { ["sample"] = new(7, 7) };
        if (type.IsGenericType && type.IsAssignableTo(typeof(IEnumerable))) return Collection(type, type.GetGenericArguments().Single());
        if (type.Assembly == _compiler && type.IsClass) return Node(type);

        throw new NotSupportedException($"No sample for '{type}'.");
    }

    static object Collection(Type type, Type itemType)
    {
        var items = Array.CreateInstance(itemType, 1);
        items.SetValue(Other(itemType, null), 0);
        if (type.IsAssignableFrom(items.GetType())) return items;
        if (type.GetGenericTypeDefinition() != typeof(ImmutableArray<>)) throw new NotSupportedException($"No sample for '{type}'.");

        return typeof(ImmutableArray).GetMethods()
            .Single(method => method.Name == nameof(ImmutableArray.Create) && method.GetParameters() is [{ ParameterType.IsArray: true }])
            .MakeGenericMethod(itemType)
            .Invoke(null, [items])!;
    }

    static object Node(Type type)
    {
        // A wrapper of a file states nothing but the file, which the report excludes.
        if (type == typeof(HandlerSyntax)) return new HandlerSyntax(new("Sample.cs", SourceLocation.Start), null, SourceLocation.Start);
        if (type == typeof(PerformerSyntax)) return new PerformerSyntax(new("Sample.cs", SourceLocation.Start), null, SourceLocation.Start);
        if (type == typeof(ExpressionSyntax)) return new PathExpressionSyntax("sample", SourceLocation.Start);
        if (type == typeof(ValidateSyntax)) return new CodeValidateSyntax(new("csharp", "sample", SourceLocation.Start), SourceLocation.Start);
        if (type.IsAbstract)
        {
            return Node(ConcreteTypes(type).OrderBy(candidate => Parameters(candidate).Count(parameter => parameter.ParameterType.IsAssignableTo(typeof(SyntaxNode)))).ThenBy(candidate => candidate.Name, StringComparer.Ordinal).First());
        }

        return Activator.CreateInstance(type, [.. Parameters(type).Select(Argument)])!;
    }

    static ParameterInfo[] Parameters(Type type) => type.GetConstructors()
        .Select(constructor => constructor.GetParameters())
        .OrderByDescending(parameters => parameters.Length)
        .FirstOrDefault() ?? throw new NotSupportedException($"No public constructor on '{type}'.");

    static object? Argument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        if (parameter.ParameterType.IsGenericType && parameter.ParameterType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            return Array.CreateInstance(parameter.ParameterType.GetGenericArguments()[0], 0);
        }

        return Other(parameter.ParameterType, null);
    }
}
