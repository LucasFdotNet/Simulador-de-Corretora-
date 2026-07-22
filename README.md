#  Simulador de Corretora (Event-Driven Architecture)

Uma Prova de Conceito (PoC) de uma plataforma de investimentos simulando o fluxo real de uma corretora, construída com arquitetura de Microsserviços e Mensageria (Event-Driven).

##  O Problema e a Solução
Em um ambiente de alta concorrência como o mercado financeiro, a criação de ordens de compra/venda não pode ficar travada esperando a execução e a liquidação na bolsa. 

Para resolver isso, este projeto utiliza o **RabbitMQ** para desacoplar as responsabilidades. O cliente envia a ordem, o serviço de mensageria garante a entrega em background, e o saldo/custódia do usuário é atualizado de forma assíncrona.

##  Tecnologias Utilizadas
* **Backend:** C# (.NET 8), ASP.NET Core Minimal APIs, Entity Framework Core (In-Memory).
* **Mensageria:** RabbitMQ (CloudAMQP).
* **Frontend:** React (Vite), Recharts (para visualização do portfólio), CSS Modules.

##  Arquitetura dos Microsserviços
O projeto é dividido em 3 serviços independentes e 1 frontend:

1. **OrderService (API):** Recebe a intenção de compra/venda via HTTP POST e publica um evento `OrderPlacedEvent` no RabbitMQ. Retorna imediatamente para o usuário.
2. **ExecutionService (Worker):** Consome a fila de ordens pendentes, simula o tempo de latência da B3 (bolsa) e publica um evento `OrderExecutedEvent` de sucesso.
3. **PortfolioService (Worker + API):** Consome a fila de ordens executadas, atualiza o saldo e a custódia do cliente no banco de dados. Expõe um endpoint HTTP GET para consulta da carteira.
4. **Frontend (React):** Interface do Home Broker que realiza requisições para a API e utiliza *Short Polling* para atualizar a carteira em tempo real assim que os eventos são processados no backend.

##  Como Executar Localmente
1. Configure uma instância do RabbitMQ e insira a Connection String nos arquivos `appsettings.json` dos três serviços backend.
2. Execute os três microsserviços via terminal com `dotnet run`.
3. Navegue até a pasta `frontend`, instale as dependências com `npm install` e inicie a interface com `npm run dev`.