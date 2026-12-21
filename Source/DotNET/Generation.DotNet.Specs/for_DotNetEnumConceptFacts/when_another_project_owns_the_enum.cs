// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_another_project_owns_the_enum : given.an_enum_application
{
    AdapterContribution _forward;
    AdapterContribution _reverse;
    AdapterContribution _withoutOwner;

    static ConceptRepresentationFact Representation(AdapterContribution contribution) => contribution.Facts.OfType<ConceptRepresentationFact>().Single();

    void Because()
    {
        var contracts = ProjectWith(true, new SourceFile("/workspace/Ordering/Priority.cs", "namespace Ordering; public enum Priority { Urgent = 9, Normal = 1 }"));
        contracts = contracts with { Name = "Contracts", Compilation = contracts.Compilation.WithAssemblyName("Contracts") };
        var application = ProjectWith(true, new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public sealed record PlaceOrder(Priority Priority);"));
        application = application with { Compilation = application.Compilation.AddReferences(contracts.Compilation.ToMetadataReference()) };
        var contribution = new AdapterContribution { Adapter = Adapter, Facts = [Command(application)] };
        _forward = DotNetEnumConceptFacts.AddTo(new([application, contracts]), contribution);
        _reverse = DotNetEnumConceptFacts.AddTo(new([contracts, application]), contribution);
        _withoutOwner = DotNetEnumConceptFacts.AddTo(new([application]), contribution);
    }

    [Fact] void should_use_the_declaration_from_the_exact_owner() => Representation(_forward).Id.Value.ShouldEqual(
        "cratis.critter-stack:concept-representation:dotnet://Contracts/Contracts/Ordering.Priority");

    [Fact] void should_bind_the_consumer_to_that_owner() => ((ArtifactFact)_forward.Facts[0]).Definition.Properties.Single().Type.Subject.Value.ShouldEqual(
        "dotnet://Contracts/Contracts/Ordering.Priority");

    [Fact] void should_be_independent_of_project_order() => Representation(_forward).Id.ShouldEqual(Representation(_reverse).Id);

    [Fact] void should_not_infer_authored_origin_from_an_unanalyzed_reference() => _withoutOwner.Facts.Single().Id.Value.ShouldEqual("command:PlaceOrder");
}
