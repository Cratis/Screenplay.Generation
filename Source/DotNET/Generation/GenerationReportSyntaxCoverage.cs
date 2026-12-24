// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Frozen;
using System.Collections.Immutable;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Projections;
using Cratis.Screenplay.Syntax.Specifications;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Classifies every member of the syntax types the meaning projection reads, so nothing can be left out unnoticed.
/// </summary>
/// <remarks>
/// A spec compares the classification with the Screenplay compiler, and fails when the compiler has a member, expression,
/// validation or rule kind that is not classified here. A node below an omitted member needs no classification.
/// </remarks>
internal static class GenerationReportSyntaxCoverage
{
    /// <summary>
    /// Gets the classified members of each syntax type the projection reads, without the members all nodes share.
    /// </summary>
    public static FrozenDictionary<Type, ImmutableArray<GenerationReportSyntaxMember>> Types { get; } = new Dictionary<Type, ImmutableArray<GenerationReportSyntaxMember>>
    {
        [typeof(ApplicationSyntax)] = new GenerationReportSyntaxMembers<ApplicationSyntax>()
            .Represented(nameof(ApplicationSyntax.Concepts), nameof(ApplicationSyntax.Types), nameof(ApplicationSyntax.Modules))
            .Excluded(nameof(ApplicationSyntax.Domain), nameof(ApplicationSyntax.SourceOptions), nameof(ApplicationSyntax.RetiredForms))
            .Omitted(nameof(ApplicationSyntax.Imports), node => node.Imports)
            .Omitted(nameof(ApplicationSyntax.Seeds), node => node.Seeds)
            .Omitted(nameof(ApplicationSyntax.Authentication), node => node.Authentication)
            .Omitted(nameof(ApplicationSyntax.Identity), node => node.Identity)
            .Omitted(nameof(ApplicationSyntax.Onboarding), node => node.Onboarding)
            .Omitted(nameof(ApplicationSyntax.Agents), node => node.Agents)
            .Omitted(nameof(ApplicationSyntax.ReactionProductionMode), node => node.ReactionProductionMode)
            .Omitted(nameof(ApplicationSyntax.CommandReadMode), node => node.CommandReadMode)
            .Omitted(nameof(ApplicationSyntax.TimeZone), node => node.TimeZone)
            .Omitted(nameof(ApplicationSyntax.DefaultLocale), node => node.DefaultLocale)
            .Omitted(nameof(ApplicationSyntax.Context), node => node.Context)
            .Omitted(nameof(ApplicationSyntax.Behaviors), node => node.Behaviors)
            .Omitted(nameof(ApplicationSyntax.Exposures), node => node.Exposures)
            .Omitted(nameof(ApplicationSyntax.InstanceContributions), node => node.InstanceContributions)
            .Omitted(nameof(ApplicationSyntax.StickyNotes), node => node.StickyNotes)
            .Omitted(nameof(ApplicationSyntax.FileImports), node => node.FileImports)
            .Omitted(nameof(ApplicationSyntax.Templates), node => node.Templates)
            .Omitted(nameof(ApplicationSyntax.Policies), "policy", node => node.Policies, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Personas), "persona", node => node.Personas, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.UiProfiles), "uiProfile", node => node.UiProfiles, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Themes), "theme", node => node.Themes, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Triggers), "trigger", node => node.Triggers, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Layouts), "layout", node => node.Layouts, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.DesignSystems), "designSystem", node => node.DesignSystems, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.SampleDataPacks), "sampleDataPack", node => node.SampleDataPacks, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Users), "user", node => node.Users, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Storylines), "storyline", node => node.Storylines, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Shapes), "shape", node => node.Shapes, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Screens), "screen", node => node.Screens, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Sinks), "sink", node => node.Sinks, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Secrets), "secret", node => node.Secrets, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Examples), "example", node => node.Examples, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Systems), "system", node => node.Systems, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.StateMachines), "stateMachine", node => node.StateMachines, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Workflows), "workflow", node => node.Workflows, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Purposes), "purpose", node => node.Purposes, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Provides), "provide", node => node.Provides, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Audiences), "audience", node => node.Audiences, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Availabilities), "availability", node => node.Availabilities, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Rehearsals), "rehearsal", node => node.Rehearsals, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Roles), "role", node => node.Roles, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.Groups), "group", node => node.Groups, item => item.Name)
            .Omitted(nameof(ApplicationSyntax.EventSources), "eventSource", node => node.EventSources, item => item.Name)
            .Build(),
        [typeof(ModuleSyntax)] = new GenerationReportSyntaxMembers<ModuleSyntax>()
            .Represented(nameof(ModuleSyntax.Name), nameof(ModuleSyntax.Features))
            .Excluded(nameof(ModuleSyntax.Description), nameof(ModuleSyntax.Documentation), nameof(ModuleSyntax.IsPlacement), nameof(ModuleSyntax.RetiredForms))
            .Omitted(nameof(ModuleSyntax.Contributions), node => node.Contributions)
            .Omitted(nameof(ModuleSyntax.Behaviors), node => node.Behaviors)
            .Omitted(nameof(ModuleSyntax.UsedBehaviors), node => node.UsedBehaviors)
            .Omitted(nameof(ModuleSyntax.DependsOn), node => node.DependsOn)
            .Omitted(nameof(ModuleSyntax.Authorize), node => node.Authorize)
            .Omitted(nameof(ModuleSyntax.FileImports), node => node.FileImports)
            .Omitted(nameof(ModuleSyntax.Templates), node => node.Templates)
            .Omitted(nameof(ModuleSyntax.Purposes), node => node.Purposes)
            .Omitted(nameof(ModuleSyntax.Available), node => node.Available)
            .Omitted(nameof(ModuleSyntax.Outlets), node => node.Outlets)
            .Omitted(nameof(ModuleSyntax.ScreenTemplates), "screenTemplate", node => node.ScreenTemplates, item => item.Name)
            .Omitted(nameof(ModuleSyntax.Forms), "form", node => node.Forms, item => item.Name)
            .Omitted(nameof(ModuleSyntax.DialogTemplates), "dialogTemplate", node => node.DialogTemplates, item => item.Name)
            .Omitted(nameof(ModuleSyntax.Examples), "example", node => node.Examples, item => item.Name)
            .Omitted(nameof(ModuleSyntax.Provides), "provide", node => node.Provides, item => item.Name)
            .Omitted(nameof(ModuleSyntax.Screens), "screen", node => node.Screens, item => item.Name)
            .Build(),
        [typeof(FeatureSyntax)] = new GenerationReportSyntaxMembers<FeatureSyntax>()
            .Represented(nameof(FeatureSyntax.Name), nameof(FeatureSyntax.Features), nameof(FeatureSyntax.Slices))
            .Excluded(nameof(FeatureSyntax.Description), nameof(FeatureSyntax.Documentation), nameof(FeatureSyntax.IsPlacement), nameof(FeatureSyntax.RetiredForms))
            .Omitted(nameof(FeatureSyntax.Contributions), node => node.Contributions)
            .Omitted(nameof(FeatureSyntax.Behaviors), node => node.Behaviors)
            .Omitted(nameof(FeatureSyntax.UsedBehaviors), node => node.UsedBehaviors)
            .Omitted(nameof(FeatureSyntax.DependsOn), node => node.DependsOn)
            .Omitted(nameof(FeatureSyntax.Authorize), node => node.Authorize)
            .Omitted(nameof(FeatureSyntax.FileImports), node => node.FileImports)
            .Omitted(nameof(FeatureSyntax.Templates), node => node.Templates)
            .Omitted(nameof(FeatureSyntax.Purposes), node => node.Purposes)
            .Omitted(nameof(FeatureSyntax.Available), node => node.Available)
            .Omitted(nameof(FeatureSyntax.Outlets), node => node.Outlets)
            .Omitted(nameof(FeatureSyntax.Examples), "example", node => node.Examples, item => item.Name)
            .Omitted(nameof(FeatureSyntax.Provides), "provide", node => node.Provides, item => item.Name)
            .Omitted(nameof(FeatureSyntax.Screens), "screen", node => node.Screens, item => item.Name)
            .Build(),
        [typeof(SliceSyntax)] = new GenerationReportSyntaxMembers<SliceSyntax>()
            .Represented(nameof(SliceSyntax.Type), nameof(SliceSyntax.Name), nameof(SliceSyntax.Events), nameof(SliceSyntax.Commands), nameof(SliceSyntax.Queries), nameof(SliceSyntax.ReadModels), nameof(SliceSyntax.Reducers), nameof(SliceSyntax.Specifications))
            .Excluded(nameof(SliceSyntax.Description), nameof(SliceSyntax.Documentation), nameof(SliceSyntax.DescriptionLocation), nameof(SliceSyntax.DescriptionRawLength), nameof(SliceSyntax.File), nameof(SliceSyntax.EffectiveDirection))
            .Omitted(nameof(SliceSyntax.Direction), node => node.Direction)
            .Omitted(nameof(SliceSyntax.Templates), node => node.Templates)
            .Omitted(nameof(SliceSyntax.Purposes), node => node.Purposes)
            .Omitted(nameof(SliceSyntax.Available), node => node.Available)
            .Omitted(nameof(SliceSyntax.UsedScreens), node => node.UsedScreens)
            .Omitted(nameof(SliceSyntax.Placements), node => node.Placements)
            .Omitted(nameof(SliceSyntax.Projections), "projection", node => node.Projections, item => item.Name)
            .Omitted(nameof(SliceSyntax.Captures), "capture", node => node.Captures, item => item.Name)
            .Omitted(nameof(SliceSyntax.Reactions), "reaction", node => node.Reactions, item => item.Name)
            .Omitted(nameof(SliceSyntax.Screens), "screen", node => node.Screens, item => item.Name)
            .Omitted(nameof(SliceSyntax.Constraints), "constraint", node => node.Constraints, item => item.Name)
            .Omitted(nameof(SliceSyntax.Operations), "operation", node => node.Operations, item => item.Name)
            .Omitted(nameof(SliceSyntax.Examples), "example", node => node.Examples, item => item.Name)
            .Omitted(nameof(SliceSyntax.Provides), "provide", node => node.Provides, item => item.Name)
            .Omitted(nameof(SliceSyntax.Graphs), "graph", node => node.Graphs, item => item.Name)
            .Omitted(nameof(SliceSyntax.GraphProjections), "graphProjection", node => node.GraphProjections, item => item.Name)
            .Omitted(nameof(SliceSyntax.GraphQueries), "graphQuery", node => node.GraphQueries, item => item.Name)
            .Build(),
        [typeof(ConceptSyntax)] = new GenerationReportSyntaxMembers<ConceptSyntax>()
            .Represented(nameof(ConceptSyntax.Name), nameof(ConceptSyntax.Type), nameof(ConceptSyntax.Values), nameof(ConceptSyntax.ValueNumbers))
            .Represented(nameof(ConceptSyntax.Attributes), node => node.Attributes)
            .Represented(nameof(ConceptSyntax.Validations), node => node.Validations)
            .Excluded(nameof(ConceptSyntax.Description), nameof(ConceptSyntax.File), nameof(ConceptSyntax.IsEnum), nameof(ConceptSyntax.AttributeNames))
            .Omitted(nameof(ConceptSyntax.Generation), node => node.Generation)
            .Build(),
        [typeof(ConceptAttributeSyntax)] = new GenerationReportSyntaxMembers<ConceptAttributeSyntax>()
            .Represented(nameof(ConceptAttributeSyntax.Name), nameof(ConceptAttributeSyntax.Reason))
            .Omitted(nameof(ConceptAttributeSyntax.Scope), node => node.Scope)
            .Omitted(nameof(ConceptAttributeSyntax.SpecialCategory), node => node.SpecialCategory)
            .Omitted(nameof(ConceptAttributeSyntax.Criminal), node => node.Criminal)
            .Build(),
        [typeof(TypeSyntax)] = new GenerationReportSyntaxMembers<TypeSyntax>()
            .Represented(nameof(TypeSyntax.Name))
            .Represented(nameof(TypeSyntax.Properties), node => node.Properties)
            .Excluded(nameof(TypeSyntax.Description), nameof(TypeSyntax.File))
            .Build(),
        [typeof(PropertySyntax)] = new GenerationReportSyntaxMembers<PropertySyntax>()
            .Represented(nameof(PropertySyntax.Name), nameof(PropertySyntax.IsIdentifier), nameof(PropertySyntax.IsKey))
            .Represented(nameof(PropertySyntax.Type), node => [node.Type])
            .Excluded(nameof(PropertySyntax.NameWasEscaped))
            .Omitted(nameof(PropertySyntax.IsGenerated), node => node.IsGenerated)
            .Omitted(nameof(PropertySyntax.IsSubject), node => node.IsSubject)
            .Build(),
        [typeof(TypeRefSyntax)] = new GenerationReportSyntaxMembers<TypeRefSyntax>()
            .Represented(nameof(TypeRefSyntax.Name), nameof(TypeRefSyntax.IsCollection), nameof(TypeRefSyntax.IsOptional))
            .Build(),
        [typeof(CommandSyntax)] = new GenerationReportSyntaxMembers<CommandSyntax>()
            .Represented(nameof(CommandSyntax.Name))
            .Represented(nameof(CommandSyntax.Properties), node => node.Properties)
            .Represented(nameof(CommandSyntax.Validations), node => node.Validations)
            .Represented(nameof(CommandSyntax.Produces), node => node.Produces)
            .Represented(nameof(CommandSyntax.Reads), node => node.Reads)
            .ExcludedWrapper(nameof(CommandSyntax.Handler), node => node.Handler)
            .Excluded(nameof(CommandSyntax.Description), nameof(CommandSyntax.Documentation))
            .Omitted(nameof(CommandSyntax.Authorize), node => node.Authorize)
            .Omitted(nameof(CommandSyntax.Concurrency), node => node.Concurrency)
            .Omitted(nameof(CommandSyntax.Available), node => node.Available)
            .Omitted(nameof(CommandSyntax.Response), node => node.Response)
            .Omitted(nameof(CommandSyntax.Stream), node => node.Stream)
            .Omitted(nameof(CommandSyntax.Calendar), node => node.Calendar)
            .Omitted(nameof(CommandSyntax.StreamCandidates), node => node.StreamCandidates)
            .Build(),
        [typeof(ProducesSyntax)] = new GenerationReportSyntaxMembers<ProducesSyntax>()
            .Represented(nameof(ProducesSyntax.Event))
            .Excluded(nameof(ProducesSyntax.TargetLocation))
            .Omitted(nameof(ProducesSyntax.When), node => node.When)
            .Omitted(nameof(ProducesSyntax.Mappings), node => node.Mappings)
            .Omitted(nameof(ProducesSyntax.Tags), node => node.Tags)
            .Omitted(nameof(ProducesSyntax.For), node => node.For)
            .Omitted(nameof(ProducesSyntax.InlineEvent), node => node.InlineEvent)
            .Omitted(nameof(ProducesSyntax.Stream), node => node.Stream)
            .Omitted(nameof(ProducesSyntax.InlineOperation), node => node.InlineOperation)
            .Build(),
        [typeof(ReadsSyntax)] = new GenerationReportSyntaxMembers<ReadsSyntax>()
            .Represented(nameof(ReadsSyntax.ReadModel), nameof(ReadsSyntax.By))
            .Omitted(nameof(ReadsSyntax.Alias), node => node.Alias)
            .Omitted(nameof(ReadsSyntax.ByParts), node => node.ByParts)
            .Omitted(nameof(ReadsSyntax.Stream), node => node.Stream)
            .Omitted(nameof(ReadsSyntax.AllStreams), node => node.AllStreams)
            .Omitted(nameof(ReadsSyntax.Message), node => node.Message)
            .Build(),
        [typeof(HandlerSyntax)] = new GenerationReportSyntaxMembers<HandlerSyntax>()
            .Excluded(nameof(HandlerSyntax.File))
            .Omitted(nameof(HandlerSyntax.Code), node => node.Code)
            .Omitted(nameof(HandlerSyntax.PossibleEvents), node => node.PossibleEvents)
            .Omitted(nameof(HandlerSyntax.Implementation), node => node.Implementation)
            .Build(),
        [typeof(PerformerSyntax)] = new GenerationReportSyntaxMembers<PerformerSyntax>()
            .Excluded(nameof(PerformerSyntax.File))
            .Omitted(nameof(PerformerSyntax.Code), node => node.Code)
            .Build(),
        [typeof(DeclarativeValidateSyntax)] = new GenerationReportSyntaxMembers<DeclarativeValidateSyntax>()
            .Represented(nameof(DeclarativeValidateSyntax.Rules), node => node.Rules)
            .Omitted(nameof(DeclarativeValidateSyntax.Requirements), node => node.Requirements)
            .Build(),
        [typeof(CodeValidateSyntax)] = new GenerationReportSyntaxMembers<CodeValidateSyntax>()
            .Omitted(nameof(CodeValidateSyntax.Code), node => node.Code)
            .Build(),
        [typeof(FileValidateSyntax)] = new GenerationReportSyntaxMembers<FileValidateSyntax>()
            .Excluded(nameof(FileValidateSyntax.File))
            .Build(),
        [typeof(ValidationRuleSyntax)] = new GenerationReportSyntaxMembers<ValidationRuleSyntax>()
            .Represented(nameof(ValidationRuleSyntax.Property), nameof(ValidationRuleSyntax.Rule), nameof(ValidationRuleSyntax.Value), nameof(ValidationRuleSyntax.Message))
            .Excluded(nameof(ValidationRuleSyntax.File))
            .Omitted(nameof(ValidationRuleSyntax.Severity), node => node.Severity != ValidationSeverity.Error)
            .Omitted(nameof(ValidationRuleSyntax.Code), node => node.Code)
            .Omitted(nameof(ValidationRuleSyntax.Implementation), node => node.Implementation)
            .Build(),
        [typeof(EventSyntax)] = new GenerationReportSyntaxMembers<EventSyntax>()
            .Represented(nameof(EventSyntax.Name))
            .Represented(nameof(EventSyntax.Properties), node => node.Properties)
            .Excluded(nameof(EventSyntax.File), nameof(EventSyntax.HasGenerationMarker), nameof(EventSyntax.Description), nameof(EventSyntax.Documentation))
            .Omitted(nameof(EventSyntax.Visibility), node => node.Visibility != EventVisibility.Private)
            .Omitted(nameof(EventSyntax.Generation), node => node.Generation != 1)
            .Omitted(nameof(EventSyntax.Tags), node => node.Tags)
            .Omitted(nameof(EventSyntax.Origin), node => node.Origin)
            .Omitted(nameof(EventSyntax.Id), node => node.Id)
            .Build(),
        [typeof(QuerySyntax)] = new GenerationReportSyntaxMembers<QuerySyntax>()
            .Represented(nameof(QuerySyntax.Name))
            .Represented(nameof(QuerySyntax.ReturnType), node => [node.ReturnType])
            .Represented(nameof(QuerySyntax.By), node => [node.By])
            .Represented(nameof(QuerySyntax.Filters), node => node.Filters)
            .ExcludedWrapper(nameof(QuerySyntax.Performer), node => node.Performer)
            .Excluded(nameof(QuerySyntax.Description))
            .Omitted(nameof(QuerySyntax.Authorize), node => node.Authorize)
            .Omitted(nameof(QuerySyntax.IsObservable), node => node.IsObservable)
            .Omitted(nameof(QuerySyntax.Available), node => node.Available)
            .Omitted(nameof(QuerySyntax.Scope), node => node.Scope)
            .Omitted(nameof(QuerySyntax.Tones), node => node.Tones)
            .Omitted(nameof(QuerySyntax.ByParts), node => node.ByParts)
            .Omitted(nameof(QuerySyntax.Narrow), node => node.Narrow)
            .Omitted(nameof(QuerySyntax.RowFilters), node => node.RowFilters)
            .Omitted(nameof(QuerySyntax.Calendar), node => node.Calendar)
            .Build(),
        [typeof(QueryParameterSyntax)] = new GenerationReportSyntaxMembers<QueryParameterSyntax>()
            .Represented(nameof(QueryParameterSyntax.Name))
            .Represented(nameof(QueryParameterSyntax.Type), node => [node.Type])
            .Omitted(nameof(QueryParameterSyntax.Source), node => node.Source)
            .Omitted(nameof(QueryParameterSyntax.Matching), node => node.Matching)
            .Build(),
        [typeof(ReadModelSyntax)] = new GenerationReportSyntaxMembers<ReadModelSyntax>()
            .Represented(nameof(ReadModelSyntax.Name))
            .Represented(nameof(ReadModelSyntax.Properties), node => node.Properties)
            .Excluded(nameof(ReadModelSyntax.Description), nameof(ReadModelSyntax.Documentation), nameof(ReadModelSyntax.File))
            .Omitted(nameof(ReadModelSyntax.IsPassive), node => node.IsPassive)
            .Omitted(nameof(ReadModelSyntax.Stream), node => node.Stream)
            .Omitted(nameof(ReadModelSyntax.StreamCandidates), node => node.StreamCandidates)
            .Omitted(nameof(ReadModelSyntax.Sink), node => node.Sink)
            .Build(),
        [typeof(ReducerSyntax)] = new GenerationReportSyntaxMembers<ReducerSyntax>()
            .Represented(nameof(ReducerSyntax.Name), nameof(ReducerSyntax.ReadModel))
            .Represented(nameof(ReducerSyntax.Rules), node => node.Rules)
            .Excluded(nameof(ReducerSyntax.Description))
            .Omitted(nameof(ReducerSyntax.From), node => node.From)
            .Build(),
        [typeof(ReducerRuleSyntax)] = new GenerationReportSyntaxMembers<ReducerRuleSyntax>()
            .Represented(nameof(ReducerRuleSyntax.Event))
            .Excluded(nameof(ReducerRuleSyntax.File), nameof(ReducerRuleSyntax.Description))
            .Omitted(nameof(ReducerRuleSyntax.Code), node => node.Code)
            .Build(),
        [typeof(SpecificationSyntax)] = new GenerationReportSyntaxMembers<SpecificationSyntax>()
            .Represented(nameof(SpecificationSyntax.Name))
            .Represented(nameof(SpecificationSyntax.Given), node => node.Given)
            .Represented(nameof(SpecificationSyntax.When), node => [node.When])
            .Represented(nameof(SpecificationSyntax.ThenEvents), node => node.ThenEvents)
            .Represented(nameof(SpecificationSyntax.ThenErrors), node => node.ThenErrors)
            .Represented(nameof(SpecificationSyntax.GivenReadModels), node => node.GivenReadModels)
            .Represented(nameof(SpecificationSyntax.ThenReadModels), node => node.ThenReadModels)
            .Represented(nameof(SpecificationSyntax.ThenQueries), node => node.ThenQueries)
            .Excluded(nameof(SpecificationSyntax.Description), nameof(SpecificationSyntax.SourceOptions), nameof(SpecificationSyntax.File))
            .Omitted(nameof(SpecificationSyntax.Examples), node => node.Examples)
            .Omitted(nameof(SpecificationSyntax.Parameters), node => node.Parameters)
            .Omitted(nameof(SpecificationSyntax.Cases), node => node.Cases)
            .Omitted(nameof(SpecificationSyntax.ThenAbsentReadModels), node => node.ThenAbsentReadModels)
            .Omitted(nameof(SpecificationSyntax.GivenCaller), node => node.GivenCaller)
            .Omitted(nameof(SpecificationSyntax.GivenCallerPersona), node => node.GivenCallerPersona)
            .Omitted(nameof(SpecificationSyntax.ThenDenied), node => node.ThenDenied)
            .Omitted(nameof(SpecificationSyntax.WhenAppended), node => node.WhenAppended)
            .Omitted(nameof(SpecificationSyntax.WhenRedelivered), node => node.WhenRedelivered)
            .Omitted(nameof(SpecificationSyntax.ThenEventsInAnyOrder), node => node.ThenEventsInAnyOrder)
            .Omitted(nameof(SpecificationSyntax.ThenNoEvents), node => node.ThenNoEvents)
            .Omitted(nameof(SpecificationSyntax.GivenClock), node => node.GivenClock)
            .Omitted(nameof(SpecificationSyntax.GivenTimeZone), node => node.GivenTimeZone)
            .Omitted(nameof(SpecificationSyntax.GivenCaptures), node => node.GivenCaptures)
            .Omitted(nameof(SpecificationSyntax.GivenAbilityAnswers), node => node.GivenAbilityAnswers)
            .Omitted(nameof(SpecificationSyntax.GivenGenerated), node => node.GivenGenerated)
            .Omitted(nameof(SpecificationSyntax.WhenClock), node => node.WhenClock)
            .Omitted(nameof(SpecificationSyntax.WhenTrigger), node => node.WhenTrigger)
            .Omitted(nameof(SpecificationSyntax.WhenCapture), node => node.WhenCapture)
            .Omitted(nameof(SpecificationSyntax.WhenQuery), node => node.WhenQuery)
            .Omitted(nameof(SpecificationSyntax.ThenResults), node => node.ThenResults)
            .Omitted(nameof(SpecificationSyntax.ThenNoResult), node => node.ThenNoResult)
            .Omitted(nameof(SpecificationSyntax.ThenReturns), node => node.ThenReturns)
            .Omitted(nameof(SpecificationSyntax.GivenOperationFailures), node => node.GivenOperationFailures)
            .Omitted(nameof(SpecificationSyntax.ThenOperations), node => node.ThenOperations)
            .Omitted(nameof(SpecificationSyntax.ThenCompensated), node => node.ThenCompensated)
            .Omitted(nameof(SpecificationSyntax.ThenInvocations), node => node.ThenInvocations)
            .Omitted(nameof(SpecificationSyntax.GivenGraphs), node => node.GivenGraphs)
            .Omitted(nameof(SpecificationSyntax.ThenGraphs), node => node.ThenGraphs)
            .Build(),
        [typeof(SpecificationEventSyntax)] = new GenerationReportSyntaxMembers<SpecificationEventSyntax>()
            .Represented(nameof(SpecificationEventSyntax.EventType))
            .Represented(nameof(SpecificationEventSyntax.Values), node => node.Values)
            .Represented(nameof(SpecificationEventSyntax.For), node => [node.For])
            .Excluded(nameof(SpecificationEventSyntax.InlineProperty))
            .Omitted(nameof(SpecificationEventSyntax.Stream), node => node.Stream)
            .Omitted(nameof(SpecificationEventSyntax.NoStream), node => node.NoStream)
            .Omitted(nameof(SpecificationEventSyntax.Tags), node => node.Tags)
            .Omitted(nameof(SpecificationEventSyntax.NoTags), node => node.NoTags)
            .Build(),
        [typeof(SpecificationCommandSyntax)] = new GenerationReportSyntaxMembers<SpecificationCommandSyntax>()
            .Represented(nameof(SpecificationCommandSyntax.CommandType))
            .Represented(nameof(SpecificationCommandSyntax.Values), node => node.Values)
            .Represented(nameof(SpecificationCommandSyntax.For), node => [node.For])
            .Excluded(nameof(SpecificationCommandSyntax.InlineProperty))
            .Omitted(nameof(SpecificationCommandSyntax.GeneratedValues), node => node.GeneratedValues)
            .Build(),
        [typeof(SpecificationReadModelSyntax)] = new GenerationReportSyntaxMembers<SpecificationReadModelSyntax>()
            .Represented(nameof(SpecificationReadModelSyntax.Name))
            .Represented(nameof(SpecificationReadModelSyntax.Properties), node => node.Properties)
            .Excluded(nameof(SpecificationReadModelSyntax.InlineProperty))
            .Omitted(nameof(SpecificationReadModelSyntax.Exactly), node => node.Exactly)
            .Build(),
        [typeof(SpecificationQuerySyntax)] = new GenerationReportSyntaxMembers<SpecificationQuerySyntax>()
            .Represented(nameof(SpecificationQuerySyntax.Query))
            .Represented(nameof(SpecificationQuerySyntax.Arguments), node => node.Arguments)
            .Represented(nameof(SpecificationQuerySyntax.Results), node => node.Results)
            .Omitted(nameof(SpecificationQuerySyntax.Exactly), node => node.Exactly)
            .Build(),
        [typeof(SpecificationQueryResultSyntax)] = new GenerationReportSyntaxMembers<SpecificationQueryResultSyntax>()
            .Represented(nameof(SpecificationQueryResultSyntax.Properties), node => node.Properties)
            .Omitted(nameof(SpecificationQueryResultSyntax.Exactly), node => node.Exactly)
            .Build(),
        [typeof(SpecificationErrorSyntax)] = new GenerationReportSyntaxMembers<SpecificationErrorSyntax>()
            .Represented(nameof(SpecificationErrorSyntax.Name))
            .Omitted(nameof(SpecificationErrorSyntax.CaseValue), node => node.CaseValue)
            .Build(),
        [typeof(PropertyMappingSyntax)] = new GenerationReportSyntaxMembers<PropertyMappingSyntax>()
            .Represented(nameof(PropertyMappingSyntax.Property), nameof(PropertyMappingSyntax.Source))
            .Excluded(nameof(PropertyMappingSyntax.SourceLocation), nameof(PropertyMappingSyntax.SourceLength))
            .Build(),
        [typeof(LiteralExpressionSyntax)] = new GenerationReportSyntaxMembers<LiteralExpressionSyntax>()
            .Represented(nameof(LiteralExpressionSyntax.Value))
            .Excluded(nameof(LiteralExpressionSyntax.RawLocation), nameof(LiteralExpressionSyntax.RawLength))
            .Build(),
        [typeof(PathExpressionSyntax)] = new GenerationReportSyntaxMembers<PathExpressionSyntax>()
            .Represented(nameof(PathExpressionSyntax.Path))
            .Build()
    }.ToFrozenDictionary();

    /// <summary>
    /// Gets the members all syntax nodes share. They hold locations and formatting only.
    /// </summary>
    public static ImmutableArray<GenerationReportSyntaxMember> Shared { get; } = new GenerationReportSyntaxMembers<SyntaxNode>()
        .Excluded(nameof(SyntaxNode.Location), nameof(SyntaxNode.SourceComments), nameof(SyntaxNode.DirectiveLocations), nameof(SyntaxNode.ParsedAutoMapMode))
        .Build();

    /// <summary>
    /// Gets how each kind of expression is treated as a value or an event source in a specification.
    /// </summary>
    public static FrozenDictionary<Type, GenerationReportSyntaxClassification> SpecificationExpressions { get; } = new Dictionary<Type, GenerationReportSyntaxClassification>
    {
        [typeof(LiteralExpressionSyntax)] = GenerationReportSyntaxClassification.Represented,
        [typeof(CausedByExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(EventSourceIdExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(TemplateExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(EventContextExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(RawExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(StringsExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(IdentityExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(SourceItemExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(InvocationValueExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(EnvironmentExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(CaseValueExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(ObjectExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(ArithmeticExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(RefusalExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(ContextExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(ClockOffsetExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(ListExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(DateOfExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted,
        [typeof(PathExpressionSyntax)] = GenerationReportSyntaxClassification.Omitted
    }.ToFrozenDictionary();

    /// <summary>
    /// Gets how each kind of validation rule is treated.
    /// </summary>
    public static FrozenDictionary<ValidationRuleKind, GenerationReportSyntaxClassification> ValidationRules { get; } = new Dictionary<ValidationRuleKind, GenerationReportSyntaxClassification>
    {
        [ValidationRuleKind.Rule] = GenerationReportSyntaxClassification.Represented,
        [ValidationRuleKind.NotEmpty] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Max] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Min] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.GreaterThan] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.GreaterThanOrEqual] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.LessThan] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.LessThanOrEqual] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Equal] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Length] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Matches] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.AllGreaterThan] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.AllGreaterThanOrEqual] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.NotEqual] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Checksum] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.Contains] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.NotContains] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.StartsWith] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.EndsWith] = GenerationReportSyntaxClassification.Omitted,
        [ValidationRuleKind.DecimalPlaces] = GenerationReportSyntaxClassification.Omitted
    }.ToFrozenDictionary();

    /// <summary>
    /// Gets whether the meaning can carry a node at all, whatever its own omitted members state.
    /// </summary>
    /// <param name="node">The node to check.</param>
    /// <returns>True when the node can be part of the meaning, otherwise false.</returns>
    public static bool IsRepresented(SyntaxNode node) => node switch
    {
        ExpressionSyntax expression => IsSpecificationValue(expression),
        PropertyMappingSyntax mapping => IsSpecificationValue(mapping.Source),
        ValidationRuleSyntax rule => IsNamedPredicate(rule),
        _ => Types.ContainsKey(node.GetType())
    };

    static bool IsSpecificationValue(ExpressionSyntax expression) =>
        SpecificationExpressions.TryGetValue(expression.GetType(), out var classification) &&
        classification == GenerationReportSyntaxClassification.Represented &&
        expression is LiteralExpressionSyntax { Value: null or string or bool or double };

    static bool IsNamedPredicate(ValidationRuleSyntax rule) =>
        ValidationRules.TryGetValue(rule.Rule, out var classification) &&
        classification == GenerationReportSyntaxClassification.Represented &&
        rule is { Value: PathExpressionSyntax, Severity: ValidationSeverity.Error };
}
