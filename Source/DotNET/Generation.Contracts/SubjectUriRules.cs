// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// The structural rules for stable absolute subject URIs.
/// </summary>
static class SubjectUriRules
{
    public static bool IsStableAbsoluteUri(SubjectId subject) =>
        AdapterContributionText.IsNormalized(subject.Value, false) &&
        !subject.Value.Contains('\\') &&
        Uri.TryCreate(subject.Value, UriKind.Absolute, out var uri) &&
        !string.IsNullOrWhiteSpace(uri.Scheme) &&
        !HasAuthoredDotPathSegment(subject.Value);

    static bool HasAuthoredDotPathSegment(string value)
    {
        var schemeSeparator = value.IndexOf(':', StringComparison.Ordinal);
        var pathStart = schemeSeparator + 1;
        if (value.AsSpan(pathStart).StartsWith("//", StringComparison.Ordinal))
        {
            pathStart = value.IndexOf('/', pathStart + 2);
            if (pathStart < 0)
            {
                return false;
            }
        }

        var pathEnd = value.IndexOfAny(['?', '#'], pathStart);
        var path = pathEnd < 0 ? value[pathStart..] : value[pathStart..pathEnd];
        return path.Split('/').Any(IsDotSegment);
    }

    static bool IsDotSegment(string segment)
    {
        var unescaped = Uri.UnescapeDataString(segment);
        return string.Equals(unescaped, ".", StringComparison.Ordinal) || string.Equals(unescaped, "..", StringComparison.Ordinal);
    }
}
