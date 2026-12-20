// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// Normalizes and validates the folder and namespace names that .NET source placement is derived from.
/// </summary>
internal static class DotNetSourceNames
{
    internal static bool TryNormalizeRelativePath(string value, out string[] segments)
    {
        segments = [];
        if (!TryNormalize(value, out var normalized))
        {
            return false;
        }

        var folded = normalized.Replace('\\', '/');
        if (IsUnusablePath(folded))
        {
            return false;
        }

        var parts = folded.Split('/').Where(part => !string.IsNullOrEmpty(part) && part != ".").ToArray();
        if (parts.Length == 0 || !parts.All(IsName))
        {
            return false;
        }

        segments = parts;
        return true;
    }

    internal static bool TryNamespaceSegments(string value, out string[] segments)
    {
        segments = [];
        if (!TryNormalize(value, out var normalized))
        {
            return false;
        }

        if (string.IsNullOrEmpty(normalized))
        {
            return true;
        }

        if (normalized.Any(char.IsControl) || HasEmptyDottedSegment(normalized))
        {
            return false;
        }

        segments = normalized.Split('.');
        return segments.All(IsName);
    }

    internal static bool IsName(string value) =>
        !string.IsNullOrWhiteSpace(value) &&
        string.Equals(value, value.Trim(), StringComparison.Ordinal) &&
        !value.Any(char.IsControl) &&
        value is not "." and not "..";

    static bool TryNormalize(string value, out string normalized)
    {
        normalized = string.Empty;
        try
        {
            normalized = value.Normalize();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    static bool IsUnusablePath(string normalized) =>
        string.IsNullOrWhiteSpace(normalized) ||
        normalized.Any(char.IsControl) ||
        normalized[0] == '/' ||
        (normalized.Length >= 2 && char.IsLetter(normalized[0]) && normalized[1] == ':');

    static bool HasEmptyDottedSegment(string normalized) =>
        normalized[0] == '.' ||
        normalized[^1] == '.' ||
        normalized.Contains("..", StringComparison.Ordinal);
}
