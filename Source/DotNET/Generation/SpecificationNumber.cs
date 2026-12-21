// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Recognizes numbers that Screenplay can read and reprint without loss.
/// </summary>
internal static partial class SpecificationNumber
{
    /// <summary>
    /// Parses a number into the double Screenplay reads and reprints, when that is exactly the written number.
    /// </summary>
    /// <param name="scalar">The invariant number text.</param>
    /// <param name="number">The number as Screenplay represents it.</param>
    /// <returns>True when the written number is exactly what Screenplay reprints.</returns>
    public static bool TryParse(string? scalar, out double number)
    {
        number = 0;
        if (!TryNormalize(scalar, out var written, out var isZero) ||
            !double.TryParse(written, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ||
            (isZero && scalar![0] == '-'))
        {
            return false;
        }

        if (!TryNormalize(parsed.ToString("R", CultureInfo.InvariantCulture), out var reprinted, out _) ||
            !string.Equals(written, reprinted, StringComparison.Ordinal))
        {
            return false;
        }

        number = parsed;
        return true;
    }

    // Lexically normalizes a plain decimal (optional sign, digits, optional fraction) by dropping a plus sign,
    // leading zeros, a trailing point and trailing fractional zeros. Anything else, such as an exponent or whitespace, is refused.
    static bool TryNormalize(string? text, out string normalized, out bool isZero)
    {
        normalized = string.Empty;
        isZero = false;
        var match = text is null ? null : NumberPattern().Match(text);
        if (match is not { Success: true })
        {
            return false;
        }

        var integer = match.Groups["integer"].Value.TrimStart('0');
        var fraction = match.Groups["fraction"].Value.TrimEnd('0');
        integer = integer.Length == 0 ? "0" : integer;
        isZero = integer == "0" && fraction.Length == 0;
        var sign = match.Groups["sign"].Value == "-" && !isZero ? "-" : string.Empty;
        normalized = fraction.Length == 0 ? $"{sign}{integer}" : $"{sign}{integer}.{fraction}";
        return true;
    }

    [GeneratedRegex(@"^(?<sign>[+-]?)(?<integer>[0-9]+)(\.(?<fraction>[0-9]*))?\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex NumberPattern();
}
