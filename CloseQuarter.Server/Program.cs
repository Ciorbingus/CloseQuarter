using CloseQuarter.Server.Data;
using CloseQuarter.Server.Networking;

Console.WriteLine("CloseQuarter Game Server Starting...");

using (var db = new AppDbContext())
{
    db.Database.EnsureCreated();
    Console.WriteLine("[DB] Database ready!");
}

var server = new NetworkServer(tcpPort: 5000, udpPort: 5001);
server.Start();

Console.WriteLine("[Server] Press Ctrl+C to stop...");

var tcs = new TaskCompletionSource();
AppDomain.CurrentDomain.ProcessExit += (s, e) => tcs.TrySetResult();
Console.CancelKeyPress += (s, e) =>
{
    e.Cancel = true;
    tcs.TrySetResult();
};

await tcs.Task;
server.Stop();
Console.WriteLine("[Server] Stopped gracefully.");