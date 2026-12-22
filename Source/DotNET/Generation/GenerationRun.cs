// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

sealed record GenerationRun(
    GeneratedScreenplayDefinition Definition,
    ImmutableArray<GenerationDiagnostic> HostDiagnostics,
    ImmutableArray<GenerationDiagnostic> ResolutionDiagnostics,
    ImmutableArray<GenerationDiagnostic> LoweringDiagnostics,
    ImmutableArray<GenerationDiagnostic> VerificationDiagnostics,
    ImmutableArray<GenerationDiagnostic> DispositionDiagnostics,
    bool IsVerified,
    ScreenplayLoweringCoverage Coverage);
