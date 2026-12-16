
using ServiceB.Data;
using ServiceB.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddSingleton<CapacityStore>();

var app = builder.Build();

app.MapGrpcService<CapacityGrpcService>();

app.MapGet("/", () =>
    "Capacity Service is running. Use a gRPC client to communicate.");

app.Run();
