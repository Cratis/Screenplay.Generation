// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_projecting_compiled_text : a_meaning_projection
{
    const string Source =
        """
        domain Sales

        concept OrderId : Uuid
        concept Email : String
          validate
            not empty message "Required"
            rule BeFromAnAllowedDomain message "Not allowed"

        policy Managers
          require role "Manager"

        module Sales
          feature Orders
            slice StateChange Place
              command PlaceOrder
                orderId OrderId identifier
                email   Email
                backup  Email
                amount  Int
                authorize Managers
                validate
                  require amount > 0
                    message "Must order something"
                  email not empty message "Required"
                  email == backup message "Must match"
                  amount max 10 message "Too many"
                  email rule BeReachable severity warning message "Not reachable"
                  email rule BeUnused message "In use"
                produces OrderPlaced
                  orderId = orderId

              command CancelOrder
                orderId OrderId identifier
                validate
                  ```csharp
                  yield return "No";
                  ```
                produces OrderCancelled
                  orderId = orderId

              event OrderPlaced
                tag sales
                orderId OrderId

              event OrderCancelled
                orderId OrderId

              specification PlacingAnOrder
                given caller
                  authenticated
                  role "Manager"
                given OrderPlaced
                  for $env.ORDER
                  orderId = $env.ORDER
                when PlaceOrder
                  for "9c858901-8a57-4791-81fe-4c455b099bc9"
                  orderId = other.path
                  email   = "a@b.c"
                  backup  = $context.tenant
                  amount  = 2
                then OrderPlaced
                  orderId = $strings.order

            slice StateView List
              readmodel OrderRow
                orderId OrderId

              query AllOrders => OrderRow[]
                authorize Managers

              projection Orders => OrderRow
                from OrderPlaced key orderId
                  orderId = orderId

          feature Later
            slice StateChange Nothing
        """;

    CompilationResult<ApplicationSyntax> _compiled = null!;
    Projection _projection = null!;

    void Establish() => _compiled = new ScreenplayCompiler().Compile(Source);

    void Because() => _projection = Project(_compiled.Value!);

    [Fact] void should_compile() => _compiled.Success.ShouldBeTrue();

    [Fact]
    void should_represent_only_the_named_rule() => _projection.Meaning["command:Sales.Orders.Place.PlaceOrder"]
        .ShouldContain("\"validations\":[{\"message\":\"In use\",\"predicate\":\"BeUnused\",\"property\":\"email\"}]");

    [Fact]
    void should_list_everything_the_meaning_leaves_out() => _projection.Omissions.ShouldContainOnly(
        "command:Sales.Orders.Place.CancelOrder#produces.mappings",
        "command:Sales.Orders.Place.CancelOrder#validations.code",
        "command:Sales.Orders.Place.PlaceOrder#authorize",
        "command:Sales.Orders.Place.PlaceOrder#produces.mappings",
        "command:Sales.Orders.Place.PlaceOrder#validations.requirements",
        "command:Sales.Orders.Place.PlaceOrder#validations.rules",
        "command:Sales.Orders.Place.PlaceOrder#validations.rules.severity",
        "concept:Email#validations.rules",
        "event:Sales.Orders.Place.OrderPlaced#tags",
        "feature:Sales.Later",
        "policy:Managers",
        "projection:Sales.Orders.List.Orders",
        "query:Sales.Orders.List.AllOrders#authorize",
        "slice:Sales.Later.Nothing",
        "specification:Sales.Orders.Place.PlacingAnOrder#given.for",
        "specification:Sales.Orders.Place.PlacingAnOrder#given.values",
        "specification:Sales.Orders.Place.PlacingAnOrder#givenCaller",
        "specification:Sales.Orders.Place.PlacingAnOrder#thenEvents.values",
        "specification:Sales.Orders.Place.PlacingAnOrder#when.values");
}
