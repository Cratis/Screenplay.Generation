// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Defines how the projected meaning treats a member or form of the Screenplay syntax.
/// </summary>
internal enum GenerationReportSyntaxClassification
{
    /// <summary>
    /// The meaning, or the identity of the declaration, carries it.
    /// </summary>
    Represented = 0,

    /// <summary>
    /// The meaning does not carry it, so its presence is an omission.
    /// </summary>
    Omitted = 1,

    /// <summary>
    /// The report contract deliberately leaves it out: prose, domain, locations, formatting, source options, files,
    /// wrappers that exist only because of a file, and members computed from other members.
    /// </summary>
    Excluded = 2
}
