// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Cratis.Screenplay.Generation.DotNet;

internal static class DotNetArrayShape
{
    static readonly HashSet<SpecialType> _integralDimensionTypes =
    [
        SpecialType.System_SByte,
        SpecialType.System_Byte,
        SpecialType.System_Int16,
        SpecialType.System_UInt16,
        SpecialType.System_Int32,
        SpecialType.System_UInt32,
        SpecialType.System_Int64,
        SpecialType.System_UInt64,
        SpecialType.System_Char,
        SpecialType.System_IntPtr,
        SpecialType.System_UIntPtr
    ];

    static readonly HashSet<Type> _integralPrimitiveTypes =
    [
        typeof(sbyte),
        typeof(byte),
        typeof(short),
        typeof(ushort),
        typeof(int),
        typeof(uint),
        typeof(long),
        typeof(ulong)
    ];

    internal static bool ValidateRank(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures) => expression switch
        {
            ArrayCreationExpressionSyntax array => ValidateArray(array, semanticModel, failures),
            ImplicitArrayCreationExpressionSyntax { Commas.Count: > 0 } implicitMultidimensional =>
                ReportMultidimensional(implicitMultidimensional, failures),
            _ => false
        };

    static bool ValidateArray(
        ArrayCreationExpressionSyntax array,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures)
    {
        if (array.Initializer is null)
        {
            DotNetSourceValues.AddFailure(failures, new(
                DotNetValueFailureKind.Unsupported,
                array.GetLocation(),
                "An array without an initializer has no individually authored elements"));
        }

        return ValidateDimensions(array, semanticModel, failures);
    }

    static bool ReportMultidimensional(
        ImplicitArrayCreationExpressionSyntax implicitMultidimensional,
        List<DotNetValueFailure> failures)
    {
        DotNetSourceValues.AddFailure(failures, new(
            DotNetValueFailureKind.Unsupported,
            implicitMultidimensional.GetLocation(),
            "Only one-dimensional arrays are supported by bounded collection extraction"));
        return true;
    }

    static bool ValidateDimensions(
        ArrayCreationExpressionSyntax array,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures)
    {
        var outerRank = array.Type.RankSpecifiers.FirstOrDefault();
        if (outerRank is null || outerRank.Sizes.Count != 1)
        {
            DotNetSourceValues.AddFailure(failures, new(
                DotNetValueFailureKind.Unsupported,
                array.Type.GetLocation(),
                "Only one-dimensional outer arrays are supported by bounded collection extraction"));

            return true;
        }

        if (outerRank.Sizes[0] is not OmittedArraySizeExpressionSyntax)
        {
            ValidateDimension(array, outerRank.Sizes[0], semanticModel, failures);
        }

        return false;
    }

    static void ValidateDimension(
        ArrayCreationExpressionSyntax array,
        ExpressionSyntax size,
        SemanticModel semanticModel,
        List<DotNetValueFailure> failures)
    {
        if (DimensionFailure(array, size, semanticModel) is { } failure)
        {
            DotNetSourceValues.AddFailure(failures, failure);
        }
    }

    static DotNetValueFailure? DimensionFailure(
        ArrayCreationExpressionSyntax array,
        ExpressionSyntax size,
        SemanticModel semanticModel)
    {
        if (DotNetSourceValues.ConditionalExpressionWithin(size) is { } conditionalDimension)
        {
            return new(
                DotNetValueFailureKind.Conditional,
                conditionalDimension.GetLocation(),
                "The array dimension depends on a condition");
        }

        if (!TryGetExactArrayLength(size, semanticModel, out var length))
        {
            return new(
                DotNetValueFailureKind.Computed,
                size.GetLocation(),
                "The array dimension is not one exact non-negative constant");
        }

        return (array.Initializer?.Expressions.Count ?? 0) == length
            ? null
            : new(
                DotNetValueFailureKind.Unsupported,
                size.GetLocation(),
                "The explicit array dimension does not match its authored initializer elements");
    }

    static bool TryGetExactArrayLength(
        ExpressionSyntax size,
        SemanticModel semanticModel,
        out int length)
    {
        length = default;
        var operation = semanticModel.GetOperation(size);
        var typeInfo = semanticModel.GetTypeInfo(size);
        var dimensionType = typeInfo.ConvertedType ?? operation?.Type ?? typeInfo.Type;
        if (!IsExactDimension(size, semanticModel, operation, dimensionType))
        {
            return false;
        }

        var constant = ConstantOf(size, semanticModel, operation);
        return constant.HasValue && TryGetNonNegativeInt32(constant.Value, out length);
    }

    static Optional<object?> ConstantOf(ExpressionSyntax size, SemanticModel semanticModel, IOperation? operation) =>
        operation is { ConstantValue.HasValue: true }
            ? operation.ConstantValue
            : semanticModel.GetConstantValue(size);

    static bool IsExactDimension(
        ExpressionSyntax size,
        SemanticModel semanticModel,
        IOperation? operation,
        ITypeSymbol? dimensionType) =>
        IsIntegralDimensionType(dimensionType) &&
        !DotNetSourceValues.HasInvalidOperation(operation) &&
        DotNetSourceValues.IsSupportedContextualConversion(semanticModel.GetConversion(size));

    static bool IsIntegralDimensionType(ITypeSymbol? type) =>
        type is not null && _integralDimensionTypes.Contains(type.SpecialType);

    static bool TryGetNonNegativeInt32(object? value, out int length)
    {
        var exact = ExactValueOf(value);
        var isLength = exact is >= 0 and <= int.MaxValue;
        length = isLength ? (int)exact!.Value : default;
        return isLength;
    }

    static decimal? ExactValueOf(object? value) => value switch
    {
        char typed => typed,
        IntPtr typed => typed,
        UIntPtr typed => typed,
        not null when _integralPrimitiveTypes.Contains(value.GetType()) => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
        _ => null
    };
}
