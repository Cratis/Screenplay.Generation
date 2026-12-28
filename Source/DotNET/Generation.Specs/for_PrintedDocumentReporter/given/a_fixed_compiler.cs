// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Printing;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Captures;
using Cratis.Screenplay.Syntax.Projections;
using Cratis.Screenplay.Syntax.Specifications;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter.given;

/// <summary>
/// A compiler and printer that agree on one application and its text, for trees the real ones do not produce.
/// </summary>
/// <param name="fixedApplication">The application.</param>
/// <param name="fixedSource">The text of the application.</param>
/// <param name="diagnostics">The diagnostics of the compiler.</param>
/// <param name="whenPrinting">What happens to those diagnostics when the application is printed.</param>
sealed class a_fixed_compiler(ApplicationSyntax fixedApplication, string fixedSource, List<Diagnostic>? diagnostics = null, Action<List<Diagnostic>>? whenPrinting = null) : IScreenplayCompiler, IScreenplayPrinter
{
    public CompilationResult<ApplicationSyntax> Compile(string source) => new(fixedApplication, diagnostics ?? []);

    public string Print(ApplicationSyntax application)
    {
        whenPrinting?.Invoke(diagnostics!);
        return fixedSource;
    }

    public CompilationResult<TApplication> Compile<TApplication>(string source, IApplicationSyntaxVisitor<TApplication> visitor) => throw new NotSupportedException();

    public CompilationResult<ApplicationSyntax> Parse(string source, string? path = null) => throw new NotSupportedException();

    public CompilationResult<ProjectionSyntax> CompileProjection(string source) => throw new NotSupportedException();

    public CompilationResult<TProjection> CompileProjection<TProjection>(string source, IProjectionSyntaxVisitor<TProjection> visitor) => throw new NotSupportedException();

    public CompilationResult<SpecificationSyntax> CompileSpecification(string source) => throw new NotSupportedException();

    public CompilationResult<TSpecification> CompileSpecification<TSpecification>(string source, ISpecificationSyntaxVisitor<TSpecification> visitor) => throw new NotSupportedException();

    public CompilationResult<CaptureSyntax> CompileCapture(string source) => throw new NotSupportedException();

    public CompilationResult<TCapture> CompileCapture<TCapture>(string source, ICaptureSyntaxVisitor<TCapture> visitor) => throw new NotSupportedException();

    public string Print(ProjectionSyntax projection) => throw new NotSupportedException();

    public string Print(SpecificationSyntax specification) => throw new NotSupportedException();

    public string Print(CaptureSyntax capture) => throw new NotSupportedException();
}
