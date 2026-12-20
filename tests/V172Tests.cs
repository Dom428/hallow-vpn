// Hallow VPN 1.7.2: the server ping's timed-out TCP connect no longer leaves an unobserved failed task behind
// (the 12-08 / 12-13 crash reports: NullReferenceException in TcpClient.EndConnect, rethrown by the finalizer). No network.
using System;
using System.Threading.Tasks;

namespace HallowVPN.Tests
{
    public static class V172
    {
        static int Unobserved(bool observe)
        {
            int seen = 0;
            EventHandler<UnobservedTaskExceptionEventArgs> h = (s, e) => { seen++; e.SetObserved(); };
            TaskScheduler.UnobservedTaskException += h;
            try
            {
                Make(observe);
                for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
            }
            finally { TaskScheduler.UnobservedTaskException -= h; }
            return seen;
        }
        static void Make(bool observe)   // its own method, so nothing on the stack keeps the task alive
        {
            var tcs = new TaskCompletionSource<bool>();
            var t = observe ? RealPinger.Observe(tcs.Task) : tcs.Task;
            tcs.SetException(new NullReferenceException("late EndConnect"));   // what the late connect does after the client is disposed
        }
        public static void All(Action<bool, string> ok)
        {
            ok(Unobserved(false) >= 1, "1.7.2: (the check works) a failed task nobody reads reaches UnobservedTaskException");
            ok(Unobserved(true) == 0, "1.7.2: the ping's connect is observed - its late failure never becomes a crash report");
        }
    }
}
