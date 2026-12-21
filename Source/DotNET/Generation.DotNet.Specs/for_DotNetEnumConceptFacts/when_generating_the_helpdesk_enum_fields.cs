// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_generating_the_helpdesk_enum_fields : given.an_enum_application
{
    const string EnumSource = """
        namespace Ordering;
        public enum IncidentStatus { Pending = 1, Resolved = 8, ResolutionAcknowledgedByCustomer = 16, Closed = 32 }
        public enum IncidentCategory { Software, Hardware, Network, Database }
        public enum IncidentPriority { Critical, High, Medium, Low }
        public enum ResolutionType { Temporary, Permanent, NotAnIncident }
        """;

    // The enum section of CritterStack's canonical Helpdesk golden, using the fixture's source path.
    const string Golden = """
        concept IncidentCategory : Enum
          file Ordering/Incident.cs
          software
          hardware
          network
          database

        concept IncidentPriority : Enum
          file Ordering/Incident.cs
          critical
          high
          medium
          low

        concept IncidentStatus : Enum
          file Ordering/Incident.cs
          pending = 1
          resolved = 8
          resolutionAcknowledgedByCustomer = 16
          closed = 32

        concept ResolutionType : Enum
          file Ordering/Incident.cs
          temporary
          permanent
          notAnIncident
        """;
    AdapterContribution _result;
    GeneratedScreenplayDefinition _generated;

    void Because()
    {
        var project = ProjectWith(true,
            new SourceFile("/workspace/Ordering/Incident.cs", EnumSource),
            new SourceFile("/workspace/Ordering/PlaceOrder.cs", """
                namespace Ordering;
                public sealed record PlaceOrder(IncidentStatus Status, ResolutionType Resolution, IncidentPriority Priority, IncidentCategory Category);
                """));
        var context = new DotNetAnalysisContext([project]);
        var command = Command(project);
        var members = DotNetTypeUseFacts.Emit(TypeNamed(project.Compilation, "Ordering.PlaceOrder"), command.Definition.Key, context, command.Evidence);
        _result = Nominate(project, [command with { Definition = command.Definition with { Properties = [] } }, .. members]);
        _generated = Generate(_result);
    }

    [Fact] void should_match_the_canonical_concept_output() => _generated.Source.ShouldContain(Golden);
    [Fact] void should_resolve_every_granular_field() => _generated.Diagnostics.ShouldBeEmpty();
    [Fact] void should_preserve_subject_order_in_the_contribution() => _result.Facts.OfType<ConceptRepresentationFact>().Select(fact => fact.Subject.Value).ShouldEqual(
        ["dotnet://Ordering/Ordering/Ordering.IncidentCategory", "dotnet://Ordering/Ordering/Ordering.IncidentPriority", "dotnet://Ordering/Ordering/Ordering.IncidentStatus", "dotnet://Ordering/Ordering/Ordering.ResolutionType"]);
}
