using System.Text;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using PortfolioService.Data;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using Shared.Events;

namespace PortfolioService;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly string _connectionString;
    private readonly IServiceProvider _serviceProvider;
    private IConnection _connection = null!;
    private IModel _channel = null!;

    public Worker(ILogger<Worker> logger, IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("RabbitMq")!;
        _serviceProvider = serviceProvider;
        InitRabbitMQ();
    }

    private void InitRabbitMQ()
    {
        var factory = new ConnectionFactory { Uri = new Uri(_connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        var exchangeName = "xp-portfolio-exchange";
        _channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Fanout);

        var queueName = "portfolio-queue";
        _channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queue: queueName, exchange: exchangeName, routingKey: "");
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PortfolioService iniciado. Escutando execuções de ordens...");

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var executedEvent = JsonSerializer.Deserialize<OrderExecutedEvent>(message);

            if (executedEvent != null)
            {
                _logger.LogInformation($"[!] Atualizando carteira do cliente {executedEvent.ClientId}");
                await UpdatePortfolioAsync(executedEvent);
            }

            _channel.BasicAck(ea.DeliveryTag, false);
        };

        _channel.BasicConsume(queue: "portfolio-queue", autoAck: false, consumer: consumer);

        return Task.CompletedTask;
    }

    private async Task UpdatePortfolioAsync(OrderExecutedEvent @event)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var portfolio = await db.Portfolios
                                .Include(p => p.Positions)
                                .FirstOrDefaultAsync(p => p.ClientId == @event.ClientId);

        // Mock: Cliente novo ganha R$ 10.000,00 de saldo inicial
        if (portfolio == null)
        {
            portfolio = new Portfolio { ClientId = @event.ClientId, Balance = 10000m };
            db.Portfolios.Add(portfolio);
        }

        var totalValue = @event.Quantity * @event.ExecutedPrice;
        var position = portfolio.Positions.FirstOrDefault(p => p.Ticker == @event.Ticker);

        if (@event.Side == "BUY")
        {
            portfolio.Balance -= totalValue;
            if (position != null) position.Quantity += @event.Quantity;
            else portfolio.Positions.Add(new Position { Ticker = @event.Ticker, Quantity = @event.Quantity });
        }
        else if (@event.Side == "SELL")
        {
            portfolio.Balance += totalValue;
            if (position != null) position.Quantity -= @event.Quantity;
        }

        await db.SaveChangesAsync();
        _logger.LogInformation($"[v] Carteira atualizada com sucesso! Novo Saldo: {portfolio.Balance:C}");
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}