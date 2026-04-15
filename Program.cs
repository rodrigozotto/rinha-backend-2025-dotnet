using Dapper;
using Npgsql;
using StackExchange.Redis;
using System.Net.Http.Json;
using System.Threading.Channels;

ThreadPool.SetMinThreads(500, 500);

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();

// --- LEITURA DINÂMICA DO AMBIENTE ---
var redisHost = Environment.GetEnvironmentVariable("REDIS_CONNECTION") ?? "127.0.0.1:6379";
var pgConn = Environment.GetEnvironmentVariable("DB_CONNECTION") ?? "Host=127.0.0.1;Database=rinha;Username=admin;Password=123;Maximum Pool Size=300;";
var processorUrl = Environment.GetEnvironmentVariable("PROCESSOR_URL") ?? "http://127.0.0.1:8001/payments";

// --- CONFIGURAÇÃO DE INFRA ---
var redis = ConnectionMultiplexer.Connect($"{redisHost},abortConnect=false,syncTimeout=5000");
builder.Services.AddSingleton<IConnectionMultiplexer>(redis);

var paymentChannel = Channel.CreateUnbounded<PaymentTask>(new UnboundedChannelOptions { SingleReader = true });
builder.Services.AddSingleton(paymentChannel);

var handler = new HttpClientHandler { UseProxy = false, CheckCertificateRevocationList = false, UseCookies = false };
builder.Services.AddHttpClient("Processor", c => {
    c.Timeout = TimeSpan.FromSeconds(2);
}).ConfigurePrimaryHttpMessageHandler(() => handler);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5218, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });
    options.Limits.MaxConcurrentConnections = 20000;
});

var app = builder.Build();

// --- WORKER ASSÍNCRONO ---
_ = Task.Run(async () =>
{
    var reader = paymentChannel.Reader;
    var client = app.Services.GetRequiredService<IHttpClientFactory>().CreateClient("Processor");

    await foreach (var task in reader.ReadAllAsync())
    {
        try
        {
            _ = client.PostAsJsonAsync(task.Url, task.Payload);

            using var conn = new NpgsqlConnection(pgConn);
            const string sql = "INSERT INTO payments (correlationid, amount, processor, requested_at) VALUES (@id, @amount, @proc, @at) ON CONFLICT DO NOTHING";

            var p = (dynamic)task.Payload;
            await conn.ExecuteAsync(sql, new { id = p.correlationId, amount = p.amount, proc = task.Processor, at = DateTime.UtcNow });
        }
        catch { }
    }
});

// --- ENDPOINTS ---
app.MapPost("/payments", async (PaymentRequest request, Channel<PaymentTask> channel, IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var key = "summary:default";

    var t1 = db.HashIncrementAsync(key, "totalRequests", 1);
    var t2 = db.HashIncrementAsync(key, "totalAmount", (double)request.Amount);

    channel.Writer.TryWrite(new PaymentTask(processorUrl, "default",
        new { correlationId = request.CorrelationId, amount = request.Amount }));

    await Task.WhenAll(t1, t2);
    return Results.Ok();
});

app.MapGet("/payments-summary", async (IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var d = await db.HashGetAllAsync("summary:default");
    var dict = d.ToDictionary(x => x.Name.ToString(), x => x.Value);

    return Results.Ok(new
    {
        @default = new
        {
            totalRequests = (int)dict.GetValueOrDefault("totalRequests", 0),
            totalAmount = (decimal)dict.GetValueOrDefault("totalAmount", 0)
        },
        fallback = new { totalRequests = 0, totalAmount = 0 }
    });
});

app.Run();

public record PaymentRequest(Guid CorrelationId, decimal Amount);
public record PaymentTask(string Url, string Processor, object Payload);