// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// Nominates enum concepts from the exact authored .NET declarations of field types used by admitted artifacts.
/// </summary>
public static class DotNetEnumConceptFacts
{
    /// <summary>
    /// Appends enum concepts and representations in subject order and binds legacy properties to exact concept subjects.
    /// </summary>
    /// <param name="context">The analyzed projects establishing source authority and exact type subjects.</param>
    /// <param name="contribution">The adapter's contribution containing its admitted artifact fields.</param>
    /// <returns>The contribution with the surviving nominations and any enum diagnostics.</returns>
    public static AdapterContribution AddTo(DotNetAnalysisContext context, AdapterContribution contribution)
    {
        var fields = new DotNetEnumFieldReferences(context);
        var referenced = fields.ReferencedSubjects(contribution.Facts);
        var candidates = fields.EnumsIn(referenced);
        var nominations = new EnumNominations(contribution);
        foreach (var candidate in candidates)
        {
            nominations.Add(candidate);
        }

        var unique = WithoutConflictingNames([nominations.ToContribution()])[0];
        return WithoutCapturedNames([fields.Bind(unique)])[0];
    }

    /// <summary>
    /// Removes nominated enums that share a concept name with a different subject, preserving independently declared concepts.
    /// </summary>
    /// <param name="contributions">The contributions to normalize together.</param>
    /// <returns>The contributions without conflicting enum declarations and with located conflict diagnostics.</returns>
    public static IReadOnlyList<AdapterContribution> WithoutConflictingNames(IReadOnlyList<AdapterContribution> contributions) =>
        DotNetEnumNameConflicts.WithoutConflictingNames(contributions);

    /// <summary>
    /// Removes nominated enums that would capture the plain type name of a different field type.
    /// </summary>
    /// <param name="contributions">The contributions to normalize together, with legacy property references already bound.</param>
    /// <returns>The contributions without capturing enum declarations and with located conflict diagnostics.</returns>
    public static IReadOnlyList<AdapterContribution> WithoutCapturedNames(IReadOnlyList<AdapterContribution> contributions) =>
        DotNetEnumNameConflicts.WithoutCapturedNames(contributions);

    internal static string ConceptId(AdapterIdentity adapter, SubjectId subject) => $"{adapter.Id}:concept:{subject.Value}";

    internal static string RepresentationId(AdapterIdentity adapter, SubjectId subject) => $"{adapter.Id}:concept-representation:{subject.Value}";

    static EnumDeclarationSyntax? AuthoredDeclaration(INamedTypeSymbol type, DotNetProjectCompilation project) =>
        DotNetSource.AuthoredDeclarationsOf(type, project.AuthoredSyntaxTrees)
            .Where(reference => !DotNetGeneratedSource.IsGenerated(reference.SyntaxTree))
            .Select(reference => reference.GetSyntax())
            .OfType<EnumDeclarationSyntax>()
            .SingleOrDefault();

    static Evidence EvidenceFor(INamedTypeSymbol type, EnumDeclarationSyntax declaration, DotNetProjectCompilation project, AdapterIdentity adapter) => new()
    {
        Adapter = adapter,
        Strength = EvidenceStrength.Exact,
        Source = SourceFor(declaration.GetLocation(), project),
        Explanation = $"Authored enum '{type.Name}' declares its named values"
    };

    static SourceRange? SourceFor(Location location, DotNetProjectCompilation project)
    {
        if (project.SourceContext is not null)
        {
            return DotNetSource.RangeForProject(location, project);
        }

        // Match the legacy adapter's rooted range; do not turn an unmapped path into evidence.
        var root = project.SourceRoot;
        var path = location.GetLineSpan().Path;
        if (!IsFullyQualifiedPath(root) || !IsFullyQualifiedPath(path))
        {
            return null;
        }

        try
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            return IsWithinRoot(relative) ? DotNetSource.RangeForProject(location, project) : null;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    static bool IsFullyQualifiedPath([NotNullWhen(true)] string? path) =>
        !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);

    static bool IsWithinRoot(string path) =>
        !string.IsNullOrWhiteSpace(path) &&
        !string.Equals(path, ".", StringComparison.Ordinal) &&
        !string.Equals(path, "..", StringComparison.Ordinal) &&
        !path.StartsWith("../", StringComparison.Ordinal) &&
        !Path.IsPathFullyQualified(path);

    static EnumNumbering NumberingOf(SemanticModel model, EnumDeclarationSyntax declaration)
    {
        var constants = declaration.Members.Select(member => (model.GetDeclaredSymbol(member) as IFieldSymbol)?.ConstantValue).ToArray();
        if (constants.Any(value => value is null))
        {
            return new(null, "a member has no constant value");
        }

        var decimals = constants.Select(value => Convert.ToDecimal(value, CultureInfo.InvariantCulture)).ToArray();
        if (decimals.Any(number => number is < int.MinValue or > int.MaxValue))
        {
            return new(null, "a member number is outside the 32-bit signed integer range");
        }

        var numbers = decimals.Select(number => (int)number).ToArray();
        if (numbers.Distinct().Count() != numbers.Length)
        {
            return new(null, "members share a number (aliases)");
        }

        // Implicit and explicit positional values print identically, as in the original adapter.
        return new(numbers.Where((number, index) => number != index).Any() ? numbers : null, null);
    }

    static GenerationDiagnostic? OmissionOf(INamedTypeSymbol type, SubjectId subject, Evidence evidence, EnumValues enumValues)
    {
        if (DotNetSymbols.HasAttribute(type, "System.FlagsAttribute"))
        {
            return Omitted(
                DotNetEnumDiagnosticCodes.FlagsEnumOmitted,
                subject,
                evidence,
                $"Flags enum '{type.Name}' permits combinations that cannot be represented by an enumeration concept");
        }

        if (!CanLower(enumValues.Names))
        {
            return Omitted(
                DotNetEnumDiagnosticCodes.EnumValuesUnsupported,
                subject,
                evidence,
                enumValues.Names.Length == 0
                    ? $"Enum '{type.Name}' declares no named values, which an enumeration concept cannot represent"
                    : $"Enum '{type.Name}' has values that collide or are not valid Screenplay identifiers after Screenplay naming");
        }

        return enumValues.Numbering.Problem is { } problem
            ? Omitted(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, subject, evidence, $"Enum '{type.Name}' has numbering that cannot be preserved: {problem}")
            : null;
    }

    static bool CanLower(IReadOnlyList<string> values)
    {
        var lowered = values.Select(DotNetTypeShapes.PropertyName).ToArray();
        return lowered.Length > 0 && lowered.All(IsScreenplayEnumValue) && lowered.Distinct(StringComparer.Ordinal).Count() == lowered.Length;
    }

    static bool IsScreenplayEnumValue(string value) =>
        value.Length > 0 &&
        (value[0] == '_' || char.IsAsciiLetterLower(value[0])) &&
        value.Skip(1).All(character => character == '_' || char.IsLetterOrDigit(character)) &&
        !string.Equals(value, "file", StringComparison.Ordinal) &&
        !string.Equals(value, "validate", StringComparison.Ordinal);

    static GenerationDiagnostic Omitted(string code, SubjectId subject, Evidence evidence, string reason) => new()
    {
        Code = code,
        Severity = GenerationDiagnosticSeverity.Warning,
        Outcome = GenerationDiagnosticOutcome.Unsupported,
        Subject = subject,
        Source = evidence.Source,
        Message = $"{reason}; it is not declared as a concept and its uses keep the plain type name without a concept reference"
    };

    static ArtifactFact ConceptFact(SubjectId subject, string name, Evidence evidence) => new()
    {
        Id = new FactId { Value = ConceptId(evidence.Adapter, subject) },
        Subject = subject,
        Evidence = evidence,
        Definition = new ArtifactDefinition
        {
            Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept },
            Name = name,
            File = evidence.Source?.Path
        }
    };

    static ConceptRepresentationFact RepresentationFact(SubjectId subject, string[] values, EnumNumbering numbering, Evidence evidence) => new()
    {
        Id = new FactId { Value = RepresentationId(evidence.Adapter, subject) },
        Subject = subject,
        Evidence = evidence,
        Definition = new ConceptRepresentationDefinition
        {
            Concept = subject,
            Kind = ConceptRepresentationKind.Enumeration,
            EnumerationValues = values,
            EnumerationNumbers = numbering.Numbers
        }
    };

    sealed record EnumNumbering(IReadOnlyList<int>? Numbers, string? Problem);

    sealed record EnumValues(string[] Names, EnumNumbering Numbering);

    sealed class EnumNominations(AdapterContribution contribution)
    {
        readonly HashSet<SubjectId> _concepts = [.. DotNetEnumNameConflicts.ConceptsIn(contribution.Facts).Select(concept => concept.Subject)];
        readonly List<GenerationFact> _facts = [.. contribution.Facts];
        readonly List<GenerationDiagnostic> _diagnostics = [.. contribution.Diagnostics];
        readonly HashSet<SubjectId> _unnumberable = [];

        public void Add(DotNetEnumFieldReferences.SourceType candidate)
        {
            var (project, type, subject) = candidate;
            if (AuthoredDeclaration(type, project) is not { } declaration)
            {
                return;
            }

            var evidence = EvidenceFor(type, declaration, project, contribution.Adapter);
            var values = new EnumValues(
                [.. declaration.Members.Select(member => member.Identifier.ValueText)],
                NumberingOf(project.Compilation.GetSemanticModel(declaration.SyntaxTree), declaration));
            if (OmissionOf(type, subject, evidence, values) is { } omission)
            {
                RecordOmission(subject, omission);
                return;
            }

            if (_concepts.Add(subject))
            {
                _facts.Add(ConceptFact(subject, type.Name, evidence));
            }

            _facts.Add(RepresentationFact(subject, values.Names, values.Numbering, evidence));
        }

        // Numbering must survive exactly even when another convention has already declared the enum as a concept.
        public AdapterContribution ToContribution() => contribution with
        {
            Facts = DotNetEnumNameConflicts.WithoutDroppedEnums(_facts, _unnumberable),
            Diagnostics = _diagnostics
        };

        void RecordOmission(SubjectId subject, GenerationDiagnostic omission)
        {
            _diagnostics.Add(omission);
            if (omission.Code == DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)
            {
                _unnumberable.Add(subject);
            }
        }
    }
}
