using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ludo.Bot;
using Ludo.Matchmaking;
using Ludo.Networking;

if (args.Length > 0 && args[0].Equals("--bot", StringComparison.OrdinalIgnoreCase))
{
    // CLI Bot Mode
    string name = args.Length > 1 ? args[1] : "CLI_Bot";
    int players = args.Length > 2 && int.TryParse(args[2], out int p) ? p : 2;
    string url = args.Length > 3 ? args[3] : "ws://localhost:5000/ws";

    Console.WriteLine($"=== LUDO BOT CLIENT: {name} (Seeking {players}P Match) ===");
    Console.WriteLine($"Connecting to {url}...");

    var bot = new LudoBotClient(name, players, actionDelayMs: 400);
    bot.OnLog += msg => Console.WriteLine(msg);

    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    try
    {
        await bot.ConnectAndJoinAsync(new Uri(url), cts.Token);
        Console.WriteLine($"[{name}] In queue, waiting for match to start...");
        var result = await bot.WaitForMatchEndedAsync(TimeSpan.FromMinutes(30));
        Console.WriteLine($"[{name}] Game completed! Winner: Seat {result.WinnerSeatIndex}, Reason: {result.Reason}");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine($"[{name}] Bot stopped by user.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{name}] Bot encountered error: {ex.Message}");
    }
    finally
    {
        await bot.DisposeAsync();
    }

    return;
}

// Web Server Mode
var builder = WebApplication.CreateBuilder(args);

// Register singletons
builder.Services.AddSingleton<RoomManager>();
builder.Services.AddSingleton<MessageRouter>();

var app = builder.Build();

// Configure WebSockets
var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(20)
};
app.UseWebSockets(webSocketOptions);

// WebSocket Middleware
app.UseMiddleware<WebSocketMiddleware>();

app.MapGet("/", () => "Ludo WebSocket Server is active. Connect via WebSockets at /ws");

app.Run();

public partial class Program { }
