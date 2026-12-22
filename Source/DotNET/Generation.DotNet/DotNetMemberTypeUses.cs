// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

static class DotNetMemberTypeUses
{
    // A jagged-array view lowers to a reference without a name or target, so its observed element type is not used by the member.
    public static bool NamesElementType(ArtifactMemberTypeUseFact use) => !use.Definition.UseLegacyJaggedArrayReference;
}
