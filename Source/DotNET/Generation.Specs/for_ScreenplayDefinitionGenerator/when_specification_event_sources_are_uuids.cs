// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_are_uuids : given.a_specification_fixture
{
    const string Canonical = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        Snapshot(Completed(Adapter, [
            .. IdentifiedArtifacts("Uuid"),
            .. Scenario("U01", _command, [Command(Canonical), Event()]),
            .. Scenario("U02", _command, [Command(Canonical.ToUpperInvariant()), Event()]),
            .. Scenario("U03", _command, [Command($"{{{Canonical}}}"), Event()]),
            .. Scenario("U04", _command, [Command(Canonical.Replace("-", string.Empty, StringComparison.Ordinal)), Event()])])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    [Fact] void should_reject_every_spelling_but_the_lowercase_hyphenated_form() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource)
        .Select(_ => _.Subject!.Value.Replace("dotnet://Banking/Specs.", string.Empty, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .ShouldEqual("U02", "U03", "U04");

    [Fact] void should_lower_the_lowercase_hyphenated_form() => _result.Source.ShouldContain($"for \"{Canonical}\"");

    StepSpec Command(string id) =>
        new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Text, id), EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = id });

    StepSpec Event() => new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues());
}
