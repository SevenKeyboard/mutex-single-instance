using System.Diagnostics;
using System.Security.Principal;
using SevenKeyboard;

const string name = @"Local\SevenKeyboard.MutexSingleInstance.ElevationProbe";
using var identity = WindowsIdentity.GetCurrent();
bool elevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
using var close = new ManualResetEventSlim();
try
{
    if (args is ["owner"] or ["ignore"])
    {
        if (!elevated || MutexSingleInstance.IsAlreadyExisting(name) ||
            !MutexSingleInstance.Register(close.Set, name))
            return 2;
        Console.WriteLine("Ready. Run the signed probe with replace in a normal console.");
        if (!close.Wait(TimeSpan.FromMinutes(2)))
            return 3;
        Console.WriteLine("Close request received.");
        Thread.Sleep(args[0] == "ignore" ? 1500 : 200);
        return 0;
    }

    if (args is not ["replace"] || elevated || MutexSingleInstance.GetExistingHwnd(name) == 0)
        return 2;
    var timer = Stopwatch.StartNew();
    bool owned = MutexSingleInstance.Register(close.Set, name, previousExitTimeout: 1);
    Console.WriteLine($"Acquired={owned}, elapsed={timer.ElapsedMilliseconds}ms");
    return owned && timer.ElapsedMilliseconds >= 175 ? 0 : 1;
}
finally
{
    MutexSingleInstance.Unregister();
}
