using System.Text.Json;
using JudgeAPI.DTOs;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace JudgeAPI;

/// <summary>Takes submissions from one queue and puts results on another. Run more judges to judge faster.</summary>
public class Worker(IConfiguration config, Judge judge, ILogger<Worker> logger) : BackgroundService
{
    // Same names in API/Services/JudgeQueue.cs
    private const string PendingQueue = "solutions.pending";
    private const string ResultsQueue = "solutions.results";
    private const string RunsQueue = "runs.pending";
    private const string RunResultsQueue = "runs.results";
    private const ushort MaxSubmissions = 4;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(config.GetConnectionString("RabbitMq") ?? throw new InvalidOperationException("ConnectionStrings:RabbitMq is not configured")),
            AutomaticRecoveryEnabled = false // the loop below reconnects
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(
                    publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true,
                    consumerDispatchConcurrency: MaxSubmissions), stoppingToken);
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                channel.ChannelShutdownAsync += (_, _) => { closed.TrySetResult(); return Task.CompletedTask; };

                await channel.QueueDeclareAsync(PendingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(ResultsQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, MaxSubmissions, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, message) => HandleAsync(channel, message, stoppingToken);
                await channel.BasicConsumeAsync(PendingQueue, autoAck: false, consumer, stoppingToken);

                // Runs on users' own data have a queue of their own, so they don't wait behind submissions
                await channel.QueueDeclareAsync(RunsQueue, durable: false, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(RunResultsQueue, durable: false, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                var runs = new AsyncEventingBasicConsumer(channel);
                runs.ReceivedAsync += (_, message) => HandleRunAsync(channel, message, stoppingToken);
                await channel.BasicConsumeAsync(RunsQueue, autoAck: false, runs, stoppingToken);
                logger.LogInformation("Waiting for submissions");

                await closed.Task.WaitAsync(stoppingToken);
                logger.LogWarning("Lost connection to RabbitMQ");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError("RabbitMQ is unavailable: {Message}", ex.Message);
            }
            catch (OperationCanceledException) { return; }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // Nobody waits for a run that failed for long, so it is never repeated.
    private async Task HandleRunAsync(IChannel channel, BasicDeliverEventArgs message, CancellationToken ct)
    {
        try
        {
            var job = JsonSerializer.Deserialize<RunJobDto>(message.Body.Span)!;
            RunResultDto result;
            try
            {
                result = await judge.RunAsync(job, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Run {Id} failed", job.RunId);
                result = new RunResultDto { RunId = job.RunId, UserId = job.UserId, Status = "Judge error" };
            }
            await channel.BasicPublishAsync("", RunResultsQueue, JsonSerializer.SerializeToUtf8Bytes(result), ct);
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, ct);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Dropped an unreadable run");
            await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not deliver the result of a run");
        }
    }

    // Acked only once the result is published, so a judge that dies midway loses nothing.
    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs message, CancellationToken ct)
    {
        try
        {
            var job = JsonSerializer.Deserialize<AlgTaskDto>(message.Body.Span)!;
            SolutionDto result;
            try
            {
                result = await judge.JudgeAsync(job, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Judging solution {Id} failed", job.SolutionId);
                if (!message.Redelivered)
                {
                    await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: true, ct);
                    return;
                }
                result = new SolutionDto { SolutionId = job.SolutionId, Status = "Judge error", TestGroups = [] };
            }

            await channel.BasicPublishAsync("", ResultsQueue, mandatory: true, new BasicProperties { Persistent = true },
                JsonSerializer.SerializeToUtf8Bytes(result), ct);
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, ct);
            logger.LogInformation("Solution {Id}: {Status}, {Points} points", result.SolutionId, result.Status, result.Points);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Dropped an unreadable message");
            await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not deliver a result; RabbitMQ will hand the submission out again");
        }
    }
}
