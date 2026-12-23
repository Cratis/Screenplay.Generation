// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Cratis.Screenplay.Conformance;
using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Semantics;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

static class ConformanceModels
{
    public static bool TryCompile(
        string application,
        string source,
        [NotNullWhen(true)] out CompiledConformanceModel? model,
        [NotNullWhen(false)] out string? problem)
    {
        try
        {
            var catalog = SemanticIdentityCatalog.Empty(ApplicationIdentity.Create(application));
            var document = SemanticSourceDocument.Create(catalog.ResolveDocument("model"), "model", "Model.play", source);
            var result = new SemanticModelCompiler().Compile(application, SemanticDocumentSet.Create([document], catalog));
            if (!result.Success)
            {
                model = null;
                problem = string.Join(' ', result.Diagnostics.Select(DescribeDiagnostic));
                return false;
            }

            model = new(
                SemanticModelNormalizer.Normalize(result.Value!.Model),
                ConformanceOmissions.Collect(result.Diagnostics, source));
            problem = null;
            return true;
        }
        catch (Exception exception)
        {
            model = null;
            problem = $"{exception.GetType().Name}: {exception.Message}";
            return false;
        }
    }

    static string DescribeDiagnostic(Diagnostic diagnostic) => string.Create(
        CultureInfo.InvariantCulture,
        $"{diagnostic.Code} at {diagnostic.Location.Path ?? "Model.play"}:{diagnostic.Location.Line}:{diagnostic.Location.Column}: {diagnostic.Message}");
}

sealed record CompiledConformanceModel(NormalizedSemanticModel Model, ImmutableArray<ConformanceOmission> Omissions);
