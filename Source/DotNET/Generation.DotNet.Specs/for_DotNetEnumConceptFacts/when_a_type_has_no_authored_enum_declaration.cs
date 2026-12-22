// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_a_type_has_no_authored_enum_declaration : given.an_enum_application
{
    AdapterContribution[] _results;

    void Because() => _results =
    [
        Nominate(ProjectWith("public enum Priority { First, Second }", authored: false)),
        Nominate(ProjectWith("public enum Priority { First, Second }", enumPath: "Priority.g.cs")),
        Nominate(ProjectWith("public enum DayOfWeek { Different }", propertyType: "System.DayOfWeek")),
        Nominate(ProjectWith("public enum Priority { First, Second }", propertyType: "string"))
    ];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    void should_not_nominate_an_enum_by_name(int index) => _results[index].Facts.Single().Id.Value.ShouldEqual("command:PlaceOrder");

    [Fact] void should_not_report_diagnostics_about_unadmitted_candidates() => _results.SelectMany(result => result.Diagnostics).ShouldBeEmpty();
}
