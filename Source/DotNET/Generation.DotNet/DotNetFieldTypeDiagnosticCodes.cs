// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// The diagnostic codes produced when closing an adapter's .NET field types.
/// </summary>
public static class DotNetFieldTypeDiagnosticCodes
{
    /// <summary>
    /// The field type has no faithful Screenplay representation; the member keeps its plain type name.
    /// </summary>
    public const string UnsupportedFieldType = "DOTNETFT0001";

    /// <summary>
    /// The member uses an artifact type as a value; no composite declaration is nominated for that subject.
    /// </summary>
    /// <remarks>Emitted by the symbol-only closure overload, which cannot bind members to exact artifact roles.</remarks>
    public const string ArtifactUsedAsFieldType = "DOTNETFT0002";
}
