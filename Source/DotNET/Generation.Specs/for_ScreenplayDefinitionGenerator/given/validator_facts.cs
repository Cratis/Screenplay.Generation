// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.given;

public class validator_facts : a_generator
{
    const string RuleIdentity = "account-number";

    protected const string Predicate = "BeValidAccountNumber";
    protected static readonly SubjectId Method = new() { Value = "dotnet://Banking/RegisterAccountHandler.Handle" };
    protected static readonly SubjectId OtherMethod = new() { Value = "dotnet://Banking/OtherRegisterAccountHandler.Handle" };
    protected static readonly SubjectId Validator = new() { Value = "dotnet://Banking/RegisterAccountValidator" };
    protected static readonly ArtifactKey Target = new() { Kind = ArtifactKind.Command, Subject = new() { Value = "dotnet://Banking/RegisterAccount" } };
    protected GeneratedScreenplayDefinition Result = null!;

    protected void Generate(string? member, bool multipleEntries = false, bool activateBoth = false, string predicate = Predicate, string? file = "Validation/BeValidAccountNumber.cs", ValidatorRuleKind kind = ValidatorRuleKind.NamedPredicate)
    {
        GenerationFact[] facts = [.. Facts(member, predicate, file, kind), Activation(Method)];
        if (multipleEntries)
        {
            facts = activateBoth ? [.. facts, Entry(OtherMethod), Activation(OtherMethod)] : [.. facts, Entry(OtherMethod)];
        }

        Result = Generator.Generate(Snapshot(Completed(Adapter, facts)), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    protected void GenerateWithForgedApplication()
    {
        var forged = new ValidatorApplicationFact
        {
            Id = Id("forged-application"),
            Subject = Method,
            Evidence = At("RegisterAccountHandler.cs"),
            Definition = new() { Validator = Validator, Target = Target, EntryPoint = Method, RuleIdentities = [RuleIdentity] }
        };
        Result = Generator.Generate(
            [Contribution([.. Facts("number", Predicate, null, ValidatorRuleKind.NamedPredicate), forged])],
            new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    protected IEnumerable<GenerationFactRecord> Applications => Result.AdapterRun.Derivation.Facts.Where(record => record.Fact is ValidatorApplicationFact);

    protected IEnumerable<ValidationRuleSyntax> Rules => Result.Application.Modules.SelectMany(module => module.Features)
        .SelectMany(feature => feature.Slices).SelectMany(slice => slice.Commands).Single().Validations
        .OfType<DeclarativeValidateSyntax>().SelectMany(validation => validation.Rules);

    GenerationFact[] Facts(string? member, string predicate, string? file, ValidatorRuleKind kind) =>
        [
            new ArtifactFact
            {
                Id = Id("command"), Subject = Target.Subject, Evidence = At("RegisterAccount.cs"),
                Definition = new() { Key = Target, Name = "RegisterAccount", File = "RegisterAccount.cs", Properties = [Property("number", "String")] }
            },
            new ArtifactPlacementFact
            {
                Id = Id("placement"), Subject = Target.Subject, Evidence = At("RegisterAccount.cs"), Artifact = Target,
                Placement = new() { Module = "Banking", Features = ["Accounts"], Slice = "RegisterAccount", SliceKind = GenerationSliceKind.StateChange }
            },
            new ValidatorDeclarationFact
            {
                Id = Id("declaration"), Subject = Validator, Evidence = At("Validation/RegisterAccountValidator.cs"),
                Definition = new()
                {
                    Validator = Validator, Library = "fluentvalidation", Visibility = "public",
                    Rules = [new() { RuleIdentity = RuleIdentity, Member = member, Kind = kind, Predicate = predicate, ImplementationFile = file }]
                }
            },
            new ValidatorApplicabilityFact
            {
                Id = Id("applicability"), Subject = Validator, Evidence = At("Validation/RegisterAccountValidator.cs"),
                Definition = new() { Target = Target, Validator = Validator }
            },
            Entry(Method)
        ];

    EntryPointFact Entry(SubjectId method) => new()
    {
        Id = Id($"entry:{method.Value}"), Subject = method, Evidence = At("RegisterAccountHandler.cs"),
        Definition = new() { Artifact = Target, Method = method }
    };

    ValidationActivationFact Activation(SubjectId method) => new()
    {
        Id = Id($"activation:{method.Value}"), Subject = method, Evidence = At("RegisterAccountHandler.cs"),
        Definition = new() { EntryPoint = method, Library = "fluentvalidation", Visibilities = ["public"] }
    };

    Evidence At(string path) => new()
    {
        Adapter = Adapter, Strength = EvidenceStrength.Exact,
        Source = new() { Path = path, StartLine = 1, StartColumn = 1, EndLine = 1, EndColumn = 10 }
    };

    FactId Id(string value) => new() { Value = $"{Adapter.Id}:{value}" };
}
