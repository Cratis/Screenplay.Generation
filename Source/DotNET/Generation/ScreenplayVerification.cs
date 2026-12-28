// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Printing;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents the outcome of compiling a Screenplay document and printing it again.
/// </summary>
/// <param name="Application">The compiled application, or null when the document did not compile.</param>
/// <param name="Diagnostics">The warnings, followed by the reasons the document is not verified.</param>
sealed record ScreenplayVerification(ApplicationSyntax? Application, ImmutableArray<GenerationDiagnostic> Diagnostics)
{
    /// <summary>
    /// Gets whether the document compiles and prints identically.
    /// </summary>
    public bool IsVerified => !Diagnostics.Any(diagnostic => diagnostic.Severity == GenerationDiagnosticSeverity.Error);

    /// <summary>
    /// Verifies a Screenplay document.
    /// </summary>
    /// <param name="source">The document text.</param>
    /// <param name="printer">The canonical Screenplay printer.</param>
    /// <param name="compiler">The canonical Screenplay compiler.</param>
    /// <returns>The outcome.</returns>
    public static ScreenplayVerification Verify(string source, IScreenplayPrinter printer, IScreenplayCompiler compiler)
    {
        var result = compiler.Compile(source);

        // The compiler owns its list and may change it while the document is printed again, so the outcome is read first.
        List<GenerationDiagnostic> diagnostics = [.. CompilationDiagnostics(result)];
        var application = result.Success ? result.Value : null;
        if (application is not null && printer.Print(application) != source)
        {
            diagnostics.Add(new GenerationDiagnostic
            {
                Code = GenerationDiagnosticCodes.UnstableRoundTrip,
                Severity = GenerationDiagnosticSeverity.Error,
                Outcome = GenerationDiagnosticOutcome.Unsupported,
                Message = "The generated Screenplay document changed after compile and canonical reprint"
            });
        }

        return new(application, [.. diagnostics]);
    }

    static IEnumerable<GenerationDiagnostic> CompilationDiagnostics(CompilationResult<ApplicationSyntax> result)
    {
        foreach (var warning in result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning))
        {
            yield return new GenerationDiagnostic
            {
                Code = warning.Code,
                Severity = GenerationDiagnosticSeverity.Warning,
                Message = warning.Message,
                Source = new SourceRange
                {
                    Path = warning.Location.Path ?? string.Empty,
                    StartLine = warning.Location.Line,
                    StartColumn = warning.Location.Column,
                    EndLine = warning.Location.Line,
                    EndColumn = warning.Location.Column
                }
            };
        }

        if (result.Success)
        {
            yield break;
        }

        var errors = result.Diagnostics.Where(_ => _.Severity == DiagnosticSeverity.Error).ToArray();
        var first = errors.FirstOrDefault();
        yield return new GenerationDiagnostic
        {
            Code = GenerationDiagnosticCodes.DocumentDidNotCompile,
            Severity = GenerationDiagnosticSeverity.Error,
            Outcome = GenerationDiagnosticOutcome.Unsupported,
            Message = first is null
                ? "The generated Screenplay document did not compile"
                : $"The generated Screenplay document did not compile: {first.Code} {first.Message}",
            Source = first is null
                ? null
                : new SourceRange
                {
                    Path = first.Location.Path ?? string.Empty,
                    StartLine = first.Location.Line,
                    StartColumn = first.Location.Column,
                    EndLine = first.Location.Line,
                    EndColumn = first.Location.Column
                }
        };
    }
}
