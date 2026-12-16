
using ServiceA.Services;
using ServiceA.Data;
using ServiceA.Models;
using ServiceA.Security;
using ServiceA.Soap.Services;
using Grpc.Core;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Channels;
using CoreWCF.Description;
using System.Net.WebSockets;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServiceModelServices()
                .AddServiceModelMetadata();

builder.Services.AddTransient<AvailabilitySoapService>();

builder.Services.AddSingleton<CapacityClient>();
builder.Services.AddSingleton<TransactionStore>();
builder.Services.AddSingleton<TransactionWebSocketManager>();

builder.Services.AddOpenApi();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = JwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = JwtSettings.Audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = JwtSettings.GetSigningKey()
        };

        // Read JWT from query string for WebSocket handshake.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken =
                    context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/ws"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();

var serviceMetadataBehavior =
    app.Services.GetRequiredService<ServiceMetadataBehavior>();

serviceMetadataBehavior.HttpGetEnabled = true;

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Development-only demo login endpoint.
// Replace hardcoded credentials with a real user store before production.
app.MapPost("/auth/token", (LoginRequest request) =>
{
    if (request.Username == "admin" &&
        request.Password == "Admin123!")
    {
        var token = JwtSettings.GenerateToken("admin", "Admin");
        return Results.Ok(new { accessToken = token });
    }

    if (request.Username == "user" &&
        request.Password == "User123!")
    {
        var token = JwtSettings.GenerateToken("user", "User");
        return Results.Ok(new { accessToken = token });
    }

    return Results.Unauthorized();
})
.AllowAnonymous();

// WebSocket Endpoint
app.Map("/ws", async (
    HttpContext context,
    TransactionWebSocketManager manager) =>
{
    // Require a valid JWT before accepting the WebSocket.
    if (context.User.Identity?.IsAuthenticated != true)
    {
        context.Response.StatusCode = 401;
        return;
    }

    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync(
            "WebSocket connection required.");
        return;
    }

    using var socket =
        await context.WebSockets.AcceptWebSocketAsync();

    var clientId = manager.AddClient(socket);
    var buffer = new byte[4096];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            using var messageStream = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    if (socket.State == WebSocketState.CloseReceived)
                    {
                        await socket.CloseOutputAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Connection closed",
                            CancellationToken.None);
                    }

                    return;
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.InvalidMessageType,
                        "Only text messages are supported.",
                        CancellationToken.None);
                    return;
                }

                messageStream.Write(buffer, 0, result.Count);

                if (messageStream.Length > 4096)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.MessageTooBig,
                        "Message too large.",
                        CancellationToken.None);
                    return;
                }

            } while (!result.EndOfMessage);

            try
            {
                using var document =
                    JsonDocument.Parse(messageStream.ToArray());

                var root = document.RootElement;

                if (!root.TryGetProperty("type", out var typeElement) ||
                    typeElement.ValueKind != JsonValueKind.String ||
                    typeElement.GetString() != "subscribe")
                {
                    var error = JsonSerializer.SerializeToUtf8Bytes(
                        new
                        {
                            type = "error",
                            message = "Expected subscribe message."
                        });

                    await manager.SendToClientAsync(clientId, error);
                    continue;
                }

                string? resourceId = null;

                if (root.TryGetProperty(
                    "resourceId",
                    out var resourceElement))
                {
                    if (resourceElement.ValueKind != JsonValueKind.String)
                    {
                        var error = JsonSerializer.SerializeToUtf8Bytes(
                            new
                            {
                                type = "error",
                                message = "Invalid resourceId."
                            });

                        await manager.SendToClientAsync(clientId, error);
                        continue;
                    }

                    resourceId = resourceElement.GetString();

                    if (string.IsNullOrWhiteSpace(resourceId))
                    {
                        var error = JsonSerializer.SerializeToUtf8Bytes(
                            new
                            {
                                type = "error",
                                message = "Invalid resourceId."
                            });

                        await manager.SendToClientAsync(clientId, error);
                        continue;
                    }
                }

                if (string.IsNullOrWhiteSpace(resourceId))
                {
                    var error = JsonSerializer.SerializeToUtf8Bytes(
                        new
                        {
                            type = "error",
                            message = "resourceId is required."
                        });

                    await manager.SendToClientAsync(clientId, error);
                    continue;
                }

                manager.Subscribe(clientId, resourceId);

                var ack = JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        type = "ack",
                        message = "Subscription successful.",
                        resourceId
                    });

                await manager.SendToClientAsync(clientId, ack);
            }
            catch (JsonException)
            {
                var error = JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        type = "error",
                        message = "Invalid JSON message."
                    });

                await manager.SendToClientAsync(clientId, error);
            }
        }
    }
    catch (WebSocketException)
    {
        // Client disconnected unexpectedly.
    }
    finally
    {
        await manager.RemoveClientAsync(clientId);
    }
});

// Weather Forecast
var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild",
    "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();

    return forecast;
})
.WithName("GetWeatherForecast");

// Get resource availability through gRPC
app.MapGet("/availability/{resourceId}", async (
    string resourceId,
    CapacityClient capacityClient) =>
{
    try
    {
        var result = await capacityClient.GetAvailabilityAsync(resourceId);

        if (!result.Success)
        {
            return Results.NotFound(new
            {
                message = result.Message,
                resourceId
            });
        }

        return Results.Ok(new
        {
            resourceId = result.ResourceId,
            totalCapacity = result.TotalCapacity,
            availableCapacity = result.AvailableCapacity,
            message = result.Message
        });
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "Capacity Service unavailable",
            statusCode: 503
        );
    }
})
.RequireAuthorization();

// Create a new enrolment transaction
app.MapPost("/transactions", async (
    Transaction transaction,
    TransactionStore store,
    CapacityClient capacityClient,
    TransactionWebSocketManager manager) =>
{
    if (string.IsNullOrWhiteSpace(transaction.TeamId) ||
        string.IsNullOrWhiteSpace(transaction.CourseId) ||
        string.IsNullOrWhiteSpace(transaction.ResourceId))
    {
        return Results.BadRequest(new
        {
            message = "TeamId, CourseId, and ResourceId are required."
        });
    }

    if (transaction.Seats < 1 || transaction.Seats > 5)
    {
        return Results.BadRequest(new
        {
            message = "Seats must be between 1 and 5."
        });
    }

    if (store.HasActiveEnrolment(
        transaction.TeamId,
        transaction.CourseId))
    {
        return Results.Conflict(new
        {
            message = "This team already has an active enrolment in this course."
        });
    }

    transaction.Id = Guid.NewGuid().ToString();
    transaction.Status = "Active";

    try
    {
        var reservation = await capacityClient.ReserveSeatsAsync(
            transaction.Id,
            transaction.ResourceId,
            transaction.Seats);

        if (!reservation.Success)
        {
            if (reservation.Message == "Resource not found.")
            {
                return Results.NotFound(new
                {
                    message = reservation.Message,
                    resourceId = transaction.ResourceId
                });
            }

            return Results.BadRequest(new
            {
                message = reservation.Message
            });
        }

        store.Add(transaction);

        await manager.NotifyAsync(
            transaction.Id,
            transaction.ResourceId,
            "created",
            reservation.RemainingCapacity);

        return Results.Created(
            $"/transactions/{transaction.Id}",
            transaction);
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "Capacity Service unavailable",
            statusCode: 503
        );
    }
})
.RequireAuthorization();

// Get all transactions
app.MapGet("/transactions", (TransactionStore store) =>
{
    return Results.Ok(store.GetAll());
})
.RequireAuthorization();

// Get transaction by ID
app.MapGet("/transactions/{id}", (
    string id,
    TransactionStore store) =>
{
    var transaction = store.GetById(id);

    if (transaction == null)
    {
        return Results.NotFound(new
        {
            message = "Transaction not found."
        });
    }

    return Results.Ok(transaction);
})
.RequireAuthorization();

// Update an existing enrolment transaction
app.MapPut("/transactions/{id}", async (
    string id,
    Transaction updatedTransaction,
    TransactionStore store,
    CapacityClient capacityClient,
    TransactionWebSocketManager manager) =>
{
    var existing = store.GetById(id);

    if (existing == null)
    {
        return Results.NotFound(new
        {
            message = "Transaction not found."
        });
    }

    if (updatedTransaction.Seats < 1 ||
        updatedTransaction.Seats > 5)
    {
        return Results.BadRequest(new
        {
            message = "Seats must be between 1 and 5."
        });
    }

    try
    {
        var result = await capacityClient.AdjustReservationAsync(
            id,
            updatedTransaction.Seats);

        if (!result.Success)
        {
            return Results.BadRequest(new
            {
                message = result.Message
            });
        }

        existing.TeamId = updatedTransaction.TeamId;
        existing.CourseId = updatedTransaction.CourseId;
        existing.Seats = updatedTransaction.Seats;

        // Keep original ResourceId because the gRPC reservation
        // remains associated with that resource.
        store.Update(existing);

        await manager.NotifyAsync(
            existing.Id,
            existing.ResourceId,
            "updated",
            result.RemainingCapacity);

        return Results.Ok(existing);
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "Capacity Service unavailable",
            statusCode: 503
        );
    }
})
.RequireAuthorization("AdminOnly");

// Delete an enrolment transaction and release reserved seats
app.MapDelete("/transactions/{id}", async (
    string id,
    TransactionStore store,
    CapacityClient capacityClient,
    TransactionWebSocketManager manager) =>
{
    var transaction = store.GetById(id);

    if (transaction == null)
    {
        return Results.NotFound(new
        {
            message = "Transaction not found."
        });
    }

    try
    {
        var result = await capacityClient.ReleaseSeatsAsync(id);

        if (!result.Success)
        {
            return Results.BadRequest(new
            {
                message = result.Message
            });
        }

        store.Delete(id);

        await manager.NotifyAsync(
            transaction.Id,
            transaction.ResourceId,
            "cancelled",
            result.RemainingCapacity);

        return Results.Ok(new
        {
            message = "Transaction deleted and seats released successfully.",
            transactionId = id,
            remainingCapacity = result.RemainingCapacity
        });
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "Capacity Service unavailable",
            statusCode: 503
        );
    }
})
.RequireAuthorization("AdminOnly");

// SOAP Endpoint - remains internal, without JWT.
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AvailabilitySoapService>();

    serviceBuilder.AddServiceEndpoint<
        AvailabilitySoapService,
        IAvailabilitySoapService>(
        new BasicHttpBinding(BasicHttpSecurityMode.None),
        "/AvailabilityService.svc");
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
