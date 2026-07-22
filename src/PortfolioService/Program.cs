using Microsoft.EntityFrameworkCore;

using PortfolioService;
using PortfolioService.Data;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("PortfolioDb"));

builder.Services.AddHostedService<Worker>();

var app = builder.Build();

// 👇 ATIVAÇÃO DO CORS (Obrigatório antes do MapGet)
app.UseCors();

app.MapGet("/api/portfolio/{clientId}", async (string clientId, AppDbContext db) =>
{
    var portfolio = await db.Portfolios
                            .Include(p => p.Positions)
                            .FirstOrDefaultAsync(p => p.ClientId == clientId);

    if (portfolio == null)
    {
        return Results.Ok(new
        {
            ClientId = clientId,
            Balance = 10000m,
            Positions = new string[] { }
        });
    }

    return Results.Ok(portfolio);
});

app.Run();