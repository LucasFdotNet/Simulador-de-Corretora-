using System.Text;
using System.Text.Json;

using RabbitMQ.Client;

using Shared.Events;

namespace OrderService.Messaging;

public interface IMessageBus
{
    void PublishOrderSubmitted(OrderSubmittedEvent @event);
}

public class RabbitMqBus : IMessageBus
{
    private readonly string _connectionString;

    public RabbitMqBus(IConfiguration configuration)
    {
        // Pegaremos a string de conexão do appsettings.json
        _connectionString = configuration.GetConnectionString("RabbitMq")!;
    }

    public void PublishOrderSubmitted(OrderSubmittedEvent @event)
    {
        var factory = new ConnectionFactory { Uri = new Uri(_connectionString) };
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        // Declaramos o Exchange (Roteador de mensagens)
        var exchangeName = "xp-brokerage-exchange";
        channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Fanout);

        var message = JsonSerializer.Serialize(@event);
        var body = Encoding.UTF8.GetBytes(message);

        // Publica a mensagem no Exchange
        channel.BasicPublish(exchange: exchangeName,
                             routingKey: "",
                             basicProperties: null,
                             body: body);

        Console.WriteLine($"[x] OrderSubmittedEvent publicado para a ordem {@event.OrderId}");
    }
}