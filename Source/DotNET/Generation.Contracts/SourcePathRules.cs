// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// The structural rules for source ranges and portable relative paths.
/// </summary>
static class SourcePathRules
{
    public static bool IsValidSourceRange(SourceRange source) =>
        IsPortableRelativePath(source.Path) &&
        HasPositiveCoordinates(source) &&
        IsOrdered(source) &&
        (source.FileIdentity is null || IsFileIdentity(source.FileIdentity));

    public static bool IsPortableRelativePath(string? value)
    {
        if (!IsNormalizedPath(value))
        {
            return false;
        }

        var path = value!;
        if (IsRootedOrBackslashed(path))
        {
            return false;
        }

        var segments = path.Split('/');
        for (var index = 0; index < segments.Length; index++)
        {
            if (!IsPortableSegment(segments[index], index == 0))
            {
                return false;
            }
        }

        return true;
    }

    static bool HasPositiveCoordinates(SourceRange source) =>
        source.StartLine >= 1 &&
        source.StartColumn >= 1 &&
        source.EndLine >= 1 &&
        source.EndColumn >= 1;

    static bool IsOrdered(SourceRange source) =>
        source.EndLine > source.StartLine ||
        (source.EndLine == source.StartLine && source.EndColumn >= source.StartColumn);

    static bool IsNormalizedPath(string? value)
    {
        if (!AdapterContributionText.IsNormalized(value, true))
        {
            return false;
        }

        var normalizedPath = value!;
        try
        {
            return string.Equals(normalizedPath, normalizedPath.Normalize(NormalizationForm.FormC), StringComparison.Ordinal);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    static bool IsFileIdentity(SourceFileIdentity identity) =>
        AdapterContributionText.IsNormalized(identity.Project, true) &&
        IsPortableRelativePath(identity.Path);

    static bool IsRootedOrBackslashed(string path) =>
        path[0] == '/' || path.Contains('\\') || IsDriveRooted(path);

    static bool IsPortableSegment(string segment, bool isFirst)
    {
        if (string.IsNullOrEmpty(segment) || !TryDecodeSegment(segment, out var decoded))
        {
            return false;
        }

        return !IsDotSegmentText(decoded) &&
               !decoded.Contains('/') &&
               !decoded.Contains('\\') &&
               !(isFirst && IsDriveRooted(decoded));
    }

    static bool IsDotSegmentText(string decoded) =>
        string.Equals(decoded, ".", StringComparison.Ordinal) || string.Equals(decoded, "..", StringComparison.Ordinal);

    static bool TryDecodeSegment(string segment, out string decoded)
    {
        decoded = segment;
        try
        {
            while (true)
            {
                var unescaped = Uri.UnescapeDataString(decoded);
                if (string.Equals(unescaped, decoded, StringComparison.Ordinal))
                {
                    return true;
                }

                decoded = unescaped;
            }
        }
        catch (UriFormatException)
        {
            return false;
        }
    }

    static bool IsDriveRooted(string path) =>
        path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':';
}
