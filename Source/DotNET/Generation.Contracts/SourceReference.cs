// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// A source range to admit, with the path it is reported at and the fact and subject that own it.
/// </summary>
/// <param name="Source">The source range.</param>
/// <param name="Path">The diagnostic path of the range.</param>
/// <param name="Fact">The owning fact, when there is one.</param>
/// <param name="Subject">The owning subject, when there is one.</param>
readonly record struct SourceReference(SourceRange Source, string Path, FactId? Fact, SubjectId? Subject);
