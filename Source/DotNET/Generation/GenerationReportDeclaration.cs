// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents one declaration in the syntax tree. Declarations that share an identity in the report stay apart here.
/// </summary>
/// <param name="Kind">The wire name of the kind.</param>
/// <param name="Address">The names of the containers, outermost first, followed by the name of the declaration.</param>
/// <param name="Id">The id of the meaning entry, or of the omission when the whole declaration is omitted.</param>
/// <param name="IsOmitted">Whether the whole declaration is omitted.</param>
internal sealed record GenerationReportDeclaration(string Kind, ImmutableArray<string> Address, string Id, bool IsOmitted);
