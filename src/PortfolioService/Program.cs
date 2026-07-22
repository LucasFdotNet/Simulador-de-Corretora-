using Microsoft.EntityFrameworkCore;

using PortfolioService;
using PortfolioService.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Adiciona o serviço do CORS na etapa de Build
builder.Services.AddCors();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("PortfolioDb"));

builder.Services.AddHostedService<Worker>();

var app = builder.Build();

// 2. Ativa o middleware do CORS (OBRIGATÓRIO SER ANTES DO app.MapGet)
app.UseCors(x => x.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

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