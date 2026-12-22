// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#pragma warning disable SYSLIB0046 // Aborting is the point: a walk that never ends grows a list until memory is exhausted.

using System.Runtime;

namespace Cratis.Screenplay.Generation.DotNet.given;

public static class a_time_limit
{
    /// <summary>Runs the action and aborts it when it does not end in time, so it cannot outlive the spec.</summary>
    public static bool Ends(Action action)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            ControlledExecution.Run(action, limit.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
