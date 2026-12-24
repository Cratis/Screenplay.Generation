// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_projecting_empty_text : given.a_meaning_projection
{
    Projection _projection = null!;

    void Because()
    {
        var application = Baseline();
        var concept = application.Concepts.Single();
        _projection = Project(application with { Concepts = [concept with { Attributes = [concept.Attributes.Single() with { SpecialCategory = string.Empty }] }] });
    }

    [Fact] void should_list_it_as_stated() => _projection.Omissions.ShouldContain("concept:Status#attributes.specialCategory");
}
