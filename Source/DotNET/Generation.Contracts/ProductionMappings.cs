// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Defines where the value of a produced event property comes from.
/// </summary>
public enum EventPropertySourceKind
{
    /// <summary>
    /// The adapter could not determine a supported source.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// The value is a direct property of the producing command.
    /// </summary>
    CommandProperty = 0
}

/// <summary>
/// Contains one proven mapping from a source value to a property of a produced event.
/// </summary>
/// <remarks>
/// Both names are the property names contributed on the artifacts, compared ordinally.
/// </remarks>
public sealed record EventPropertyMapping
{
    /// <summary>
    /// Gets the name of the event property that receives the value.
    /// </summary>
    public required string EventProperty { get; init; }

    /// <summary>
    /// Gets the kind of source the value comes from.
    /// </summary>
    public required EventPropertySourceKind SourceKind { get; init; }

    /// <summary>
    /// Gets the name of the source property that fills the event property.
    /// </summary>
    public required string SourceProperty { get; init; }
}

/// <summary>
/// Contains every proven property mapping of one production.
/// </summary>
public sealed record ProductionMappingDefinition
{
    /// <summary>
    /// Gets the exact identity of the <see cref="RelationshipKind.Produces"/> relationship, including discriminator and scopes.
    /// </summary>
    public required RelationshipKey Production { get; init; }

    /// <summary>
    /// Gets the proven mappings; an empty list states that the adapter looked and could prove none.
    /// </summary>
    public required IReadOnlyList<EventPropertyMapping> Mappings { get; init; }
}

/// <summary>
/// States how the properties of the events a command produces are filled.
/// </summary>
public sealed record ProductionMappingFact : GenerationFact
{
    /// <summary>
    /// Gets the property mappings of the production.
    /// </summary>
    public required ProductionMappingDefinition Definition { get; init; }
}
