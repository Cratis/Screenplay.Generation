// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// The diagnostic codes produced when nominating authored .NET enum concepts.
/// </summary>
/// <remarks><c>DOTNETENUM0004</c> is intentionally unused: CritterStack's 0004 is for slice-kind splitting, not enum nomination.</remarks>
public static class DotNetEnumDiagnosticCodes
{
    /// <summary>A flags enum permits combinations that Screenplay cannot represent as an enumeration.</summary>
    public const string FlagsEnumOmitted = "DOTNETENUM0001";

    /// <summary>An enumeration has no values or its values are invalid or collide after Screenplay naming.</summary>
    public const string EnumValuesUnsupported = "DOTNETENUM0002";

    /// <summary>An enum concept name collides with another concept or captures an unrelated field type name.</summary>
    public const string EnumConceptNameConflict = "DOTNETENUM0003";

    /// <summary>The member numbers cannot be preserved as distinct signed 32-bit integers.</summary>
    public const string EnumNumbersNotPreserved = "DOTNETENUM0005";
}
