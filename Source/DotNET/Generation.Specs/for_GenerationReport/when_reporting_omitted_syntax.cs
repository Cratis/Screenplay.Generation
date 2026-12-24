// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Generation.for_GenerationReport.given;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_reporting_omitted_syntax : a_report_fixture
{
    const string Source =
        """
        domain Sales

        policy Managers
          require role "Manager"

        module Sales
          feature Orders
            slice StateChange Place
              command PlaceOrder
                orderId Uuid identifier
                authorize Managers

                produces OrderPlaced
                  orderId = orderId

              event OrderPlaced
                orderId Uuid

            slice StateView List
              readmodel OrderRow
                orderId Uuid

              projection Orders => OrderRow
                from OrderPlaced key orderId
                  orderId = orderId
        """;

    CompilationResult<ApplicationSyntax> _compiled = null!;
    JsonElement _report;
    IReadOnlyList<string> _schemaErrors = [];
    string[] _omissions = [];

    void Establish() => _compiled = new ScreenplayCompiler().Compile(Source);

    void Because()
    {
        // The neutral lowerer cannot state any of this, so the verified syntax is replaced on a real run.
        var run = Generator.Run(Realized(), Options);
        var result = GenerationReportProjector.Project(run with { Definition = run.Definition with { Application = _compiled.Value! } });
        using var document = JsonDocument.Parse(result.CanonicalBytes.AsMemory());
        _report = document.RootElement.Clone();
        using var schema = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(
            AppContext.BaseDirectory, "ReportContract", GenerationReport.CurrentSchemaVersion, "generation-report.schema.json")));
        _schemaErrors = new json_schema_validator(schema.RootElement.Clone()).Validate(_report);
        _omissions = [.. _report.GetProperty("omissions").EnumerateArray().Select(omission => omission.GetProperty("id").GetString()!)];
    }

    [Fact] void should_compile() => _compiled.Success.ShouldBeTrue();
    [Fact] void should_validate_against_the_schema() => _schemaErrors.ShouldBeEmpty();
    [Fact] void should_list_the_command_authorization() => _omissions.ShouldContain("command:Sales.Orders.Place.PlaceOrder#authorize");
    [Fact] void should_list_the_projection() => _omissions.ShouldContain("projection:Sales.Orders.List.Orders");
    [Fact] void should_list_the_policy() => _omissions.ShouldContain("policy:Managers");
}
