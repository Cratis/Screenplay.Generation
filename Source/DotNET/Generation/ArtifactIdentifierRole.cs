// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class ArtifactIdentifierRole
{
    public static ArtifactMemberRoleKind For(ArtifactKind kind) => kind == ArtifactKind.ReadModel
        ? ArtifactMemberRoleKind.Identifier
        : ArtifactMemberRoleKind.EventSourceIdentifier;
}
