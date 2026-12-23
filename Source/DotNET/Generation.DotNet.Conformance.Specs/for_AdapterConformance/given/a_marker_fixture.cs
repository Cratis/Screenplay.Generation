// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance.given;

public class a_marker_fixture : Specification
{
    protected const string Unsupported = "MARKER001";
    protected const string Expected = """
        domain Banking

        concept AccountNumber : String
          file Concepts.cs

        concept CustomerNumber : String
          file Concepts.cs
        """;

    protected AdapterConformanceFixture Fixture = null!;
    protected MarkerAdapter Adapter = null!;
    protected AdapterConformanceResult Result = null!;

    void Establish()
    {
        var project = AdapterConformanceProject.Create(
            "Banking",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Concepts.cs"] = """
                    sealed class ConceptAttribute : System.Attribute;

                    [Concept] sealed class AccountNumber;
                    [Concept] sealed class CustomerNumber;
                    """
            },
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        Fixture = new() { Name = "Banking", Domain = "Banking", Projects = [project], ExpectedScreenplay = Expected };
        Adapter = new();
    }

    protected AdapterConformanceResult Run(params AdapterConformanceFixture[] fixtures) =>
        AdapterConformance.Run([DotNetAdapterRegistration.For(Adapter)], fixtures);

    protected sealed class MarkerAdapter(string id = "marker", string attribute = "ConceptAttribute") : IDescribedDotNetScreenplayAdapter
    {
        public AdapterDescriptor Descriptor { get; init; } = new()
        {
            Identity = new() { Id = id, Version = "1.0.0" },
            Category = AdapterCategory.Concepts,
            SourceLanguage = AdapterSourceLanguage.CSharp,
            EmittedFactCapabilities = [GenerationFactCapability.Artifact, GenerationFactCapability.ConceptRepresentation]
        };

        public int ProbeCount { get; private set; }
        public Func<DotNetProjectCompilation, bool> ThrowWhen { get; set; } = _ => false;
        public Func<DotNetProjectCompilation, bool> SkipWhen { get; set; } = _ => false;
        public GenerationDiagnosticSeverity? ReportSeverity { get; set; }

        public AdapterProbeResult Probe(DotNetAnalysisContext context)
        {
            ProbeCount++;
            return context.Projects.Any(project => project.Compilation.GetTypeByMetadataName(attribute) is not null)
                ? new AdapterProbeApplicable()
                : new AdapterProbeNotApplicable();
        }

        public AdapterContribution Analyze(DotNetAnalysisContext context, DotNetAdapterOptions options) => new()
        {
            Adapter = Descriptor.Identity,
            Facts = [.. context.Projects.SelectMany(AnalyzeProject)],
            Diagnostics = ReportSeverity is { } severity
                ? [new() { Code = Unsupported, Severity = severity, Message = "The marker's extended behavior was not generated." }]
                : []
        };

        IEnumerable<GenerationFact> AnalyzeProject(DotNetProjectCompilation project)
        {
            if (ThrowWhen(project))
            {
                throw new InvalidOperationException("The marker adapter could not analyze the project.");
            }

            if (SkipWhen(project))
            {
                return [];
            }

            return project.AuthoredSyntaxTrees.SelectMany(tree => RecognizeConcepts(project, tree));
        }

        IEnumerable<GenerationFact> RecognizeConcepts(DotNetProjectCompilation project, SyntaxTree tree)
        {
            var semanticModel = project.Compilation.GetSemanticModel(tree);
            var marker = project.Compilation.GetTypeByMetadataName(attribute);
            var backing = project.Compilation.GetSpecialType(SpecialType.System_String);
            return tree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>()
                .Select(declaration => semanticModel.GetDeclaredSymbol(declaration))
                .OfType<INamedTypeSymbol>()
                .Where(type => type.GetAttributes().Any(data => SymbolEqualityComparer.Default.Equals(data.AttributeClass, marker)))
                .SelectMany(type => DotNetConceptFacts.Emit(type, backing, project.SubjectForType(type), new()
                {
                    Adapter = Descriptor.Identity,
                    Strength = EvidenceStrength.Exact,
                    Source = DotNetSource.RangeForProject(type.Locations[0], project)
                }));
        }
    }
}
