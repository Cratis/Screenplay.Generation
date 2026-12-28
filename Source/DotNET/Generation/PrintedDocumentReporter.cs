// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Screenplay.Printing;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Reports on a Screenplay document that another generator printed.
/// </summary>
/// <remarks>
/// The document counts as verified when it compiles and the canonical printer prints it back identically. Only then does
/// the report say what the document means and which declarations represent the facts.
/// Evidence names a file only when its source range has a <see cref="SourceRange.FileIdentity"/>. A .NET host gets that by
/// setting the source context of each project; a source root alone gives line numbers without a file.
/// </remarks>
public sealed class PrintedDocumentReporter
{
    readonly IScreenplayPrinter _printer;
    readonly IScreenplayCompiler _compiler;
    readonly IReadOnlyDictionary<Type, ImmutableArray<GenerationReportSyntaxMember>> _knownSyntax;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintedDocumentReporter"/> class with the canonical printer and compiler.
    /// </summary>
    public PrintedDocumentReporter()
        : this(new ScreenplayPrinter(), new ScreenplayCompiler())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintedDocumentReporter"/> class.
    /// </summary>
    /// <param name="printer">The canonical Screenplay printer.</param>
    /// <param name="compiler">The canonical Screenplay compiler used to verify the document.</param>
    public PrintedDocumentReporter(IScreenplayPrinter printer, IScreenplayCompiler compiler)
        : this(printer, compiler, GenerationReportSyntaxCoverage.Types)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintedDocumentReporter"/> class with the syntax the report knows.
    /// </summary>
    /// <param name="printer">The canonical Screenplay printer.</param>
    /// <param name="compiler">The canonical Screenplay compiler used to verify the document.</param>
    /// <param name="knownSyntax">The classified members of each known syntax type.</param>
    internal PrintedDocumentReporter(
        IScreenplayPrinter printer,
        IScreenplayCompiler compiler,
        IReadOnlyDictionary<Type, ImmutableArray<GenerationReportSyntaxMember>> knownSyntax)
    {
        _printer = printer;
        _compiler = compiler;
        _knownSyntax = knownSyntax;
    }

    /// <summary>
    /// Reports on a printed document. Input that a report cannot represent is refused in the result.
    /// </summary>
    /// <param name="input">What the generator read, printed and reported.</param>
    /// <returns>The report, or the reasons it was refused.</returns>
    public PrintedDocumentReportResult Report(PrintedDocumentReportInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var verification = input.Source is { } source ? ScreenplayVerification.Verify(source, _printer, _compiler) : null;
        var projection = verification is { IsVerified: true, Application: { } application }
            ? GenerationReportMeaningProjector.Project(application, new(application, _knownSyntax))
            : null;
        return new PrintedDocumentReportProjector(input, projection).Project(verification?.Diagnostics ?? []);
    }
}
