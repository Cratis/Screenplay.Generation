// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Reports admission diagnostics attributed to one generation fact.
/// </summary>
/// <param name="fact">The fact the diagnostics are attributed to.</param>
/// <param name="context">The admission context that collects the diagnostics.</param>
readonly struct FactDiagnosticReporter(GenerationFact fact, AdapterContributionAdmissionContext context)
{
    public void Ownership(string path, string message) =>
        Report(AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch, path, message);

    public void InvalidOperand(string path, string message) =>
        Report(AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, path, message);

    void Report(AdapterContributionAdmissionDiagnosticCode code, string path, string message) =>
        context.Add(code, path, message, fact.Id, fact.Subject);
}
