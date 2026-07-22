using System.Text;
using System.Text.Json;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using Shared.Events;

namespace ExecutionService;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly string _connectionString;
    private IConnection _connection = null!;
    private IModel _channel = null!;

    public Worker(ILogger<Worker> logger, IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("RabbitMq")!;
        InitRabbitMQ();
    }

    private void InitRabbitMQ()
    {
        var factory = new ConnectionFactory { Uri = new Uri(_connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // 1. Declara o Exchange para ESCUTAR ordens recebidas
        var exchangeName = "xp-brokerage-exchange";
        _channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Fanout);

        // 2. Declara a Fila específica deste serviço e liga ao Exchange
        var queueName = "execution-queue";
        _channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queue: queueName, exchange: exchangeName, routingKey: "");

        // 3. NOVO: Declara o Exchange para PUBLICAR as ordens executadas
        _channel.ExchangeDeclare(exchange: "xp-portfolio-exchange", type: ExchangeType.Fanout);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExecutionService iniciado. Aguardando ordens...");

        var consumer = new EventingBasicConsumer(_channel);
        
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var orderEvent = JsonSerializer.Deserialize<OrderSubmittedEvent>(message);

            if (orderEvent != null)
            {
                _logger.LogInformation($"[!] Ordem Recebida: {orderEvent.Side} {orderEvent.Quantity}x {orderEvent.Ticker} (ID: {orderEvent.OrderId})");
                
                // Simula o tempo de execução na bolsa (B3)
                await Task.Delay(2000, stoppingToken);
                
                _logger.LogInformation($"[v] Ordem Executada com sucesso a {orderEvent.Price:C}");
                
                // NOVO: Monta e publica o novo evento de Ordem Executada
                var executedEvent = new OrderExecutedEvent
                {
                    OrderId = orderEvent.OrderId,
                    ClientId = orderEvent.ClientId,
                    Ticker = orderEvent.Ticker,
                    Side = orderEvent.Side,
                    Quantity = orderEvent.Quantity,
                    ExecutedPrice = orderEvent.Price,
                    ExecutedAt = DateTime.UtcNow
                };

                var executedBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(executedEvent));
                
                // Publica no novo exchange criado no InitRabbitMQ
                _channel.BasicPublish(exchange: "xp-portfolio-exchange",
                                      routingKey: "",
                                      basicProperties: null,
                                      body: executedBody);
                                      
                _logger.LogInformation($"[x] OrderExecutedEvent publicado (ID: {executedEvent.OrderId})");
            }

            // Confirma (ACK) para o RabbitMQ que a mensagem foi processada e pode sair da fila
            _channel.BasicAck(ea.DeliveryTag, false);
        };

        _channel.BasicConsume(queue: "execution-queue", autoAck: false, consumer: consumer);

        await Task.CompletedTask;
    }
    public override void Dispose()
    {
        _channel.Close();
        _connection.Close();
        base.Dispose();
    }
}