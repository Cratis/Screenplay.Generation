// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation.given;

public class validator_facts : a_derivation
{
    protected static readonly SubjectId Validator = new() { Value = "dotnet://Ordering/RegisterCustomerValidator" };
    protected static readonly SubjectId Method = new() { Value = "dotnet://Ordering/RegisterCustomerHandler.Handle" };
    protected static readonly SubjectId OtherMethod = new() { Value = "dotnet://Ordering/RegisterCustomerHandler.HandleAnother" };

    protected static ValidatorDeclarationFact Declaration(AdapterIdentity? adapter = null, string predicate = "BeValidCode") => new()
    {
        Id = new() { Value = $"{(adapter ?? ApplicationAdapter).Id}:declaration" },
        Subject = Validator,
        Evidence = At(adapter ?? ApplicationAdapter, "Validators/RegisterCustomerValidator.cs"),
        Definition = new()
        {
            Validator = Validator,
            Library = "fluentvalidation",
            Visibility = "public",
            Rules = [new() { RuleIdentity = "customer-code", Kind = ValidatorRuleKind.NamedPredicate, Member = "customerCode", Predicate = predicate }]
        }
    };

    protected static ValidatorApplicabilityFact Applicability() => new()
    {
        Id = new() { Value = "application:applicability" },
        Subject = Validator,
        Evidence = At(ApplicationAdapter, "Validators/RegisterCustomerValidator.cs", 3),
        Definition = new() { Validator = Validator, Target = Command }
    };

    protected static EntryPointFact EntryPoint() => new()
    {
        Id = new() { Value = "application:entry" },
        Subject = Method,
        Evidence = At(ApplicationAdapter, "Handlers/RegisterCustomer.cs"),
        Definition = new() { Method = Method, Artifact = Command }
    };

    protected static ValidationActivationFact Activation(SubjectId? method = null, string library = "fluentvalidation", params string[] visibilities) => new()
    {
        Id = new() { Value = "application:activation" },
        Subject = method ?? Method,
        Evidence = At(ApplicationAdapter, "Handlers/RegisterCustomer.cs", 2),
        Definition = new() { EntryPoint = method ?? Method, Library = library, Visibilities = visibilities.Length == 0 ? ["public"] : visibilities }
    };

    protected static ValidatorApplicationFact AdapterApplication() => new()
    {
        Id = new() { Value = "application:pretend-application" },
        Subject = Method,
        Evidence = At(ApplicationAdapter, "Handlers/RegisterCustomer.cs"),
        Definition = new() { Validator = Validator, EntryPoint = Method, Target = Command, RuleIdentities = ["customer-code"] }
    };

    protected static IEnumerable<GenerationFactRecord> Applications(GenerationDerivationSnapshot snapshot) =>
        snapshot.Facts.Where(record => record.Fact is ValidatorApplicationFact);

    static Evidence At(AdapterIdentity adapter, string path, int line = 1) => new()
    {
        Adapter = adapter,
        Strength = EvidenceStrength.Exact,
        Source = new() { Path = path, StartLine = line, StartColumn = 1, EndLine = line, EndColumn = 10 }
    };
}
