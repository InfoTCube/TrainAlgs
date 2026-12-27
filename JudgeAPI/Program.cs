using JudgeAPI;

// A queue worker, not a web API: it listens on no port, so jobs can only arrive through RabbitMQ.
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<Sandbox>();
builder.Services.AddSingleton<Judge>();
builder.Services.AddHostedService<Worker>();
await builder.Build().RunAsync();
