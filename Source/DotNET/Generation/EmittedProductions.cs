// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides which of a command's production relationships are emitted as Screenplay 'produces' lines.
/// </summary>
internal static class EmittedProductions
{
    /// <summary>
    /// Gets the declarative productions of a command; an imperative production suppresses all of them.
    /// </summary>
    /// <param name="productions">Every production relationship of one command.</param>
    /// <returns>The productions emitted as 'produces' lines.</returns>
    public static RelationshipDefinition[] Of(IEnumerable<RelationshipDefinition> productions)
    {
        var all = productions.ToArray();
        return all.Any(_ => _.Key.Discriminator == "imperative")
            ? []
            : [.. all.Where(_ => _.Key.Discriminator != "imperative")];
    }
}
