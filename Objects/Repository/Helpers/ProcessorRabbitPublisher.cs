using System;
using System.Threading.Tasks;

namespace NetworkMonitor.Objects.Repository.Helpers
{
    /// <summary>
    /// Publishes ProcessorAgent commands through the v2 shared topic exchange.
    /// </summary>
    public static class ProcessorRabbitPublisher
    {
        public static Task PublishAsync<T>(
            IRabbitRepo rabbitRepo,
            string routingId,
            string operation,
            T message)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(rabbitRepo);
            ArgumentNullException.ThrowIfNull(message);

            string processorRoutingId = ProcessorRabbitTopology.GetRoutingId(routingId);
            return rabbitRepo.PublishAsync(
                ProcessorRabbitTopology.CommandsExchange,
                message,
                ProcessorRabbitTopology.BuildRoutingKey(processorRoutingId, operation));
        }

        public static Task PublishAsync(
            IRabbitRepo rabbitRepo,
            string routingId,
            string operation,
            object? message)
        {
            ArgumentNullException.ThrowIfNull(rabbitRepo);

            string processorRoutingId = ProcessorRabbitTopology.GetRoutingId(routingId);
            return rabbitRepo.PublishAsync(
                ProcessorRabbitTopology.CommandsExchange,
                message,
                ProcessorRabbitTopology.BuildRoutingKey(processorRoutingId, operation));
        }
    }
}
