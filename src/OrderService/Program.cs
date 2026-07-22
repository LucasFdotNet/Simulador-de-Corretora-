using Microsoft.EntityFrameworkCore;

using OrderService.Data;
using OrderService.Messaging;

using Shared.Events;

var builder = WebApplication.CreateBuilder(args);

// Configura EF Core In-Memory
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("OrdersDb"));

// Injeção de Dependência do nosso MessageBus
builder.Services.AddSingleton<IMessageBus, RabbitMqBus>();

// 👇 NOVA CONFIGURAÇÃO DE CORS (Restrita à Vercel)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://simulador-de-corretora.vercel.app")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// 👇 ATIVAÇÃO DO CORS
app.UseCors();

// Endpoint para enviar a ordem
app.MapPost("/api/orders", async (Order input, AppDbContext db, IMessageBus bus) =>
{
    // 1. Salva a ordem no banco como PENDING
    input.Id = Guid.NewGuid();
    input.Status = "PENDING";

    db.Orders.Add(input);
    await db.SaveChangesAsync();

    // 2. Monta o evento
    var @event = new OrderSubmittedEvent
    {
        OrderId = input.Id,
        ClientId = input.ClientId,
        Ticker = input.Ticker,
        Side = input.Side,
        Quantity = input.Quantity,
        Price = input.Price,
        CreatedAt = DateTime.UtcNow
    };

    // 3. Publica na mensageria
    bus.PublishOrderSubmitted(@event);

    return Results.Accepted($"/api/orders/{input.Id}", input);
});

// Endpoint para consultar a ordem para rastreio
app.MapGet("/api/orders/{id}", async (Guid id, AppDbContext db) =>
    await db.Orders.FindAsync(id)
        is Order order ? Results.Ok(order) : Results.NotFound());

app.Run();