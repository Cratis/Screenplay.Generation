// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

public class conformance_vectors : a_report_fixture
{
    protected static readonly ImmutableArray<string> CaseNames = ["all-meaning-kinds", "represented-with-loss", "derived-lineage", "without-meaning"];

    static readonly Lock _exportLock = new();
    static string? _exportedTo;

    public static IEnumerable<TheoryDataRow<string>> Cases => CaseNames.Select(name => new TheoryDataRow<string>(name));

    protected static string ContractDirectory => Path.Combine(AppContext.BaseDirectory, "ReportContract", GenerationReport.CurrentSchemaVersion);

    protected static string VectorDirectory => Path.Combine(ContractDirectory, "vectors");

    protected static Vector ReadVector(string directory) => new(
        File.ReadAllBytes(Path.Combine(directory, "report.json")),
        File.ReadAllBytes(Path.Combine(directory, "source.play")),
        File.ReadAllBytes(Path.Combine(directory, "report.sha256")));

    protected static void ExportVectors(string output, IReadOnlyDictionary<string, Vector> vectors)
    {
        var directory = new DirectoryInfo(output);
        lock (_exportLock)
        {
            // Because can run once per test case; export only once per test process.
            if (string.Equals(_exportedTo, directory.FullName, StringComparison.Ordinal))
            {
                return;
            }

            RequireScratchDirectory(directory);
            foreach (var (name, vector) in vectors)
            {
                var target = Directory.CreateDirectory(Path.Combine(directory.FullName, name));
                File.WriteAllBytes(Path.Combine(target.FullName, "report.json"), vector.Report);
                File.WriteAllBytes(Path.Combine(target.FullName, "source.play"), vector.Source);
                File.WriteAllBytes(Path.Combine(target.FullName, "report.sha256"), vector.Digest);
            }

            _exportedTo = directory.FullName;
        }
    }

    protected Vector GenerateVector(string name)
    {
        var result = GenerateReport(name);
        return new(
            [.. result.CanonicalBytes],
            Encoding.UTF8.GetBytes(result.Definition.Source),
            Encoding.UTF8.GetBytes($"{result.ReportBytes!.Value}\n"));
    }

    protected GenerationReportResult GenerateReport(string name) => Report(name switch
    {
        "all-meaning-kinds" => WithFacts(AllKinds()),
        "represented-with-loss" => Realized(),
        "derived-lineage" => DerivedLineage(),
        "without-meaning" => WithFacts(Event("AccountClosed", "Close", Property("accountId", "Uuid") with { IsIdentifier = true })),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown conformance vector.")
    });

    static void RequireScratchDirectory(DirectoryInfo directory)
    {
        // Never write into the pinned contract, even when a caller supplies its path or a symlink to it.
        if (directory.Exists || File.Exists(directory.FullName) ||
            directory.FullName.Split(Path.DirectorySeparatorChar).Contains("ReportContract", StringComparer.OrdinalIgnoreCase))
        {
            throw new IOException("Vector export requires a new directory under .ai-work.");
        }

        for (var parent = directory.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.Exists && parent.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                break;
            }

            if (parent.Name == ".ai-work")
            {
                if (parent.Parent is { } root && File.Exists(Path.Combine(root.FullName, "global.json")) &&
                    (File.Exists(Path.Combine(root.FullName, ".git")) || Directory.Exists(Path.Combine(root.FullName, ".git"))))
                {
                    return;
                }

                break;
            }
        }

        throw new IOException("Vector export requires a new directory under .ai-work at a checkout root.");
    }

    AdapterRunSnapshot DerivedLineage()
    {
        var command = new ArtifactKey { Subject = SubjectOf("Register"), Kind = ArtifactKind.Command };
        var contact = new ArtifactKey { Subject = SubjectOf("Contact"), Kind = ArtifactKind.CompositeType };
        var evidence = EvidenceAt("Register.cs", 1);
        return WithFacts(
        [
            .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, properties: [Property("accountId", "Uuid"), Property("contact", "Contact")]),
            new ArtifactFact
            {
                Id = new() { Value = "type:Contact" },
                Subject = contact.Subject,
                Evidence = EvidenceAt("Contact.cs", 1),
                Definition = new() { Key = contact, Name = "Contact", Properties = [Property("email", "String")] }
            },
            new ArtifactMemberRoleFact
            {
                Id = new() { Value = "role:accountId" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "accountId" }, Role = ArtifactMemberRoleKind.EventSourceIdentifier }
            },
            new TypeUseBindingFact
            {
                Id = new() { Value = "binding:contact" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "contact" }, Target = contact }
            }
        ]);
    }

    protected sealed record Vector(byte[] Report, byte[] Source, byte[] Digest)
    {
        public JsonElement Document()
        {
            using var document = JsonDocument.Parse(Report);
            return document.RootElement.Clone();
        }
    }
}
