using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public sealed class AsyncAutoResetEventHelper
    {
        private static readonly Task _completed = Task.FromResult(true);
        private readonly Queue<TaskCompletionSource<bool>> _waits = new();
        private bool _signaled;

        public Task WaitAsync(CancellationToken ct = default)
        {
            lock (_waits)
            {
                if (_signaled)
                {
                    _signaled = false;
                    return _completed;
                }

                var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                if (ct.CanBeCanceled)
                    ct.Register(() => tcs.TrySetCanceled(ct));
                _waits.Enqueue(tcs);
                return tcs.Task;
            }
        }

        public void Set()
        {
            TaskCompletionSource<bool>? toRelease = null;
            lock (_waits)
            {
                if (_waits.Count > 0)
                    toRelease = _waits.Dequeue();
                else if (!_signaled)
                    _signaled = true;
            }
            toRelease?.SetResult(true);
        }
    }
}
