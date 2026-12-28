using System.Text.Json;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Helpers;
using API.SignalR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace API.Services;

/// <summary>
/// Sends submissions to the judge and saves the results it sends back. The database is the source of truth:
/// whatever is still pending when RabbitMQ (re)connects is sent again, so nothing is lost while it is down.
/// </summary>
public class JudgeQueue(IConfiguration config, IServiceScopeFactory scopes, IHubContext<PresenceHub> hub, ILogger<JudgeQueue> logger) : BackgroundService
{
    // Same names in JudgeAPI/Worker.cs
    private const string PendingQueue = "solutions.pending";
    private const string ResultsQueue = "solutions.results";

    private const string RunsQueue = "runs.pending";
    private const string RunResultsQueue = "runs.results";

    private readonly SemaphoreSlim _publishLock = new(1);
    private volatile IChannel? _channel;

    /// <summary>Call after the solution is saved. Never throws: an unsent solution stays pending until the next reconnect.</summary>
    public async Task EnqueueAsync(int solutionId)
    {
        var channel = _channel;
        if (channel is null)
        {
            logger.LogWarning("RabbitMQ is unavailable, solution {Id} will be judged once it is back", solutionId);
            return;
        }

        try
        {
            await PublishAsync(channel, solutionId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send solution {Id} to the judge", solutionId);
            // Dropping the channel makes the loop below reconnect, which sends the solution again.
            try { await channel.AbortAsync(); } catch (Exception abort) { logger.LogDebug(abort, "Channel was already closed"); }
        }
    }

    /// <summary>Runs a program on the user's own data. SignalR brings the result. False when there is no connection to the judge.</summary>
    public async Task<bool> RunAsync(RunJobDto job)
    {
        if (_channel is not { } channel) return false;
        try
        {
            // Nobody waits longer than a minute, so older runs disappear from the queue
            await PublishAsync(channel, RunsQueue, new BasicProperties { Expiration = "60000" }, job, CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send a run to the judge");
            return false;
        }
    }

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
                    publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), stoppingToken);
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                channel.ChannelShutdownAsync += (_, _) => { closed.TrySetResult(); return Task.CompletedTask; };

                await channel.QueueDeclareAsync(PendingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(ResultsQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 10, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, message) => HandleResultAsync(channel, message, stoppingToken);
                await channel.BasicConsumeAsync(ResultsQueue, autoAck: false, consumer, stoppingToken);

                await channel.QueueDeclareAsync(RunsQueue, durable: false, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(RunResultsQueue, durable: false, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                var runs = new AsyncEventingBasicConsumer(channel);
                runs.ReceivedAsync += async (_, message) =>
                {
                    var result = JsonSerializer.Deserialize<RunResultDto>(message.Body.Span)!;
                    await hub.Clients.User(result.UserId.ToString()).SendAsync("RunFinished", result, stoppingToken);
                };
                await channel.BasicConsumeAsync(RunResultsQueue, autoAck: true, runs, stoppingToken);

                _channel = channel; // before looking for pending solutions, so none can slip in between
                await SendPendingAsync(channel, stoppingToken);

                await closed.Task.WaitAsync(stoppingToken);
                logger.LogWarning("Lost connection to RabbitMQ");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError("RabbitMQ is unavailable: {Message}", ex.Message);
            }
            catch (OperationCanceledException) { return; }
            finally
            {
                _channel = null;
            }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // ponytail: solutions already queued get judged twice after a restart; harmless, as only the first result is kept.
    private async Task SendPendingAsync(IChannel channel, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var ids = await scope.ServiceProvider.GetRequiredService<DataContext>().Solutions
            .Where(s => s.Status == Solution.Pending).OrderBy(s => s.Id).Select(s => s.Id).ToListAsync(ct);
        foreach (var id in ids) await PublishAsync(channel, id, ct);
    }

    private async Task PublishAsync(IChannel channel, int solutionId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var solution = await scope.ServiceProvider.GetRequiredService<DataContext>().Solutions.AsNoTracking()
            .Include(s => s.Task!.TestGroups!).ThenInclude(g => g.Tests)
            .SingleOrDefaultAsync(s => s.Id == solutionId, ct);
        if (solution is null) return;

        await PublishAsync(channel, PendingQueue, new BasicProperties { Persistent = true }, solution.ToJudgeJob(), ct);
    }

    private async Task PublishAsync<T>(IChannel channel, string queue, BasicProperties properties, T message, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        await _publishLock.WaitAsync(ct); // channels don't support concurrent publishing
        try
        {
            await channel.BasicPublishAsync("", queue, mandatory: true, properties, body, ct);
        }
        finally
        {
            _publishLock.Release();
        }
    }

    private async Task HandleResultAsync(IChannel channel, BasicDeliverEventArgs message, CancellationToken ct)
    {
        try
        {
            await SaveResultAsync(JsonSerializer.Deserialize<JudgeResultDto>(message.Body.Span)!, ct);
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // One retry. After that the solution is still pending, so the next reconnect judges it again.
            logger.LogError(ex, "Could not save a judge result");
            await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: !message.Redelivered && ex is not JsonException, ct);
        }
    }

    public async Task SaveResultAsync(JudgeResultDto result, CancellationToken ct = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var solution = await context.Solutions.SingleOrDefaultAsync(s => s.Id == result.SolutionId, ct);
        if (solution is null || solution.Status != Solution.Pending) return; // deleted meanwhile, or judged twice

        solution.Status = result.Status;
        solution.ErrorMessage = result.ErrorMessage;
        solution.Points = result.Points;
        solution.TestGroups = (result.TestGroups ?? []).ToEntities();
        await context.SaveChangesAsync(ct);

        await hub.Clients.User(solution.AuthorId.ToString()).SendAsync("SolutionJudged", solution.Id, ct);
        await scope.ServiceProvider.GetRequiredService<Duels>().NotifyAsync(solution.AuthorId, solution.TaskId);
    }
}
