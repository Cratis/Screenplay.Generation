// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_presenting_messages : given.a_report_fixture
{
    const string PaddedMessage = "  Z Cafe\u0301\n/Users/secret/Student.cs  ";
    const string OtherMessage = "a note";
    AdapterRunSnapshot _forwardSnapshot = null!;
    AdapterRunSnapshot _reverseSnapshot = null!;
    GenerationReportResult _forward = null!;
    GenerationReportResult _reverse = null!;

    void Establish()
    {
        GenerationDiagnostic[] notes = [ContributionNote with { Message = OtherMessage }, ContributionNote with { Message = PaddedMessage }];
        var missing = new AdapterContributionAdmissionDiagnostic
        {
            Code = AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
            Path = "facts[0].id",
            Message = "a missing value"
        };
        AdapterContributionAdmissionDiagnostic[] admission =
        [
            missing,
            missing with { Path = "facts[1].id", Message = "Z missing value" },
            missing with { Path = "facts[2].id" }
        ];
        var facts = Event("AccountOpened", "Open");
        _forwardSnapshot = Snapshot(Completed(Adapter, facts, notes), Rejected([.. admission]));
        _reverseSnapshot = Snapshot(Rejected([.. admission.Reverse()]), Completed(Adapter, facts, [.. notes.Reverse()]));
    }

    void Because()
    {
        _forward = Report(_forwardSnapshot);
        _reverse = Report(_reverseSnapshot);
    }

    [Fact]
    void should_have_a_message_for_every_observation() =>
        _forward.Report!.Observations.All(observation => _forward.Presentation.Any(entry => entry.ObservationId == observation.Id)).ShouldBeTrue();

    [Fact]
    void should_only_reference_reported_observations() =>
        _forward.Presentation.All(entry => _forward.Report!.Observations.Any(observation => observation.Id == entry.ObservationId)).ShouldBeTrue();

    [Fact]
    void should_keep_every_message_of_a_collapsed_observation() =>
        MessagesFor(ContributionNote.Code).ShouldEqual(PaddedMessage, OtherMessage);

    [Fact]
    void should_include_admission_messages() =>
        MessagesFor("admission.missingRequiredValue").ShouldEqual("Z missing value", "a missing value");

    [Fact] void should_keep_messages_verbatim() => _forward.Presentation.Select(entry => entry.Message).ShouldContain(PaddedMessage);

    [Fact]
    void should_sort_distinct_entries_by_id_then_message() =>
        _forward.Presentation.SequenceEqual(_forward.Presentation.Distinct()
            .OrderBy(entry => entry.ObservationId, StringComparer.Ordinal)
            .ThenBy(entry => entry.Message, StringComparer.Ordinal)).ShouldBeTrue();

    [Fact] void should_not_depend_on_input_order() => _forward.Presentation.SequenceEqual(_reverse.Presentation).ShouldBeTrue();

    IEnumerable<string> MessagesFor(string code)
    {
        var observation = _forward.Report!.Observations.Single(observation => observation.Code == code);
        return _forward.Presentation.Where(entry => entry.ObservationId == observation.Id).Select(entry => entry.Message);
    }

    static AdapterRunRecord Rejected(ImmutableArray<AdapterContributionAdmissionDiagnostic> admission) =>
        NonCompleted("rejected", new AdapterProbeApplicable(), new AdapterExecutionRejected { AdmissionDiagnostics = admission }, AdapterRunDisposition.ContributionRejected);
}
