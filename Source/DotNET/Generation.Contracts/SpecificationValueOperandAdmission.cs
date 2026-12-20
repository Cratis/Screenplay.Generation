// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Admits the scalar and child operands a specification value carries for its kind.
/// </summary>
static class SpecificationValueOperandAdmission
{
    public static void Validate(
        SpecificationValueFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        var reporter = new FactDiagnosticReporter(fact, context);
        foreach (var (operandPath, message) in Violations(fact.Definition, $"{path}.Definition"))
        {
            reporter.InvalidOperand(operandPath, message);
        }
    }

    static IEnumerable<(string Path, string Message)> Violations(SpecificationValueDefinition definition, string path) =>
        definition.Kind switch
        {
            SpecificationValueKind.Null => NullViolations(definition, path),
            SpecificationValueKind.Text or SpecificationValueKind.Number or SpecificationValueKind.Boolean =>
                ScalarViolations(definition, path),
            SpecificationValueKind.Collection or SpecificationValueKind.Composite =>
                StructuredViolations(definition, path),
            _ => []
        };

    static IEnumerable<(string Path, string Message)> NullViolations(SpecificationValueDefinition definition, string path)
    {
        if (definition.Scalar is not null || definition.Children.Count > 0)
        {
            yield return (path, "Null values cannot carry scalar or child operands");
        }
    }

    static IEnumerable<(string Path, string Message)> ScalarViolations(SpecificationValueDefinition definition, string path)
    {
        if (InvalidScalarMessage(definition) is { } invalidScalar)
        {
            yield return ($"{path}.Scalar", invalidScalar);
        }

        if (definition.Children.Count > 0)
        {
            yield return ($"{path}.Children", $"{definition.Kind} values cannot carry child operands");
        }
    }

    static IEnumerable<(string Path, string Message)> StructuredViolations(SpecificationValueDefinition definition, string path)
    {
        if (definition.Scalar is not null)
        {
            yield return ($"{path}.Scalar", $"{definition.Kind} values cannot carry a scalar operand");
        }
    }

    static string? InvalidScalarMessage(SpecificationValueDefinition definition) =>
        definition.Kind switch
        {
            SpecificationValueKind.Text when definition.Scalar is null => "Text values require a scalar operand",
            SpecificationValueKind.Number when !IsInvariantNumber(definition.Scalar) =>
                "Number values require a valid invariant decimal scalar operand",
            SpecificationValueKind.Boolean when !IsLowercaseBoolean(definition.Scalar) =>
                "Boolean values require the lowercase scalar 'true' or 'false'",
            _ => null
        };

    // Check the operand shape, not its range or precision. The digit check excludes NaN and Infinity.
    static bool IsInvariantNumber(string? scalar) =>
        scalar?.Any(char.IsAsciiDigit) == true &&
        double.TryParse(scalar, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out _);

    static bool IsLowercaseBoolean(string? scalar) =>
        string.Equals(scalar, "true", StringComparison.Ordinal) ||
        string.Equals(scalar, "false", StringComparison.Ordinal);
}
