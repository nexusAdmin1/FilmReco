using System.Threading.Channels;
using FilmReco.Application.Abstractions;
using FilmReco.Domain.Common;

namespace FilmReco.Infrastructure.Matching;

internal sealed class ChannelMatchingQueue : IMatchingQueue
{
    private readonly Channel<UserId> _channel = Channel.CreateUnbounded<UserId>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<UserId> Reader => _channel.Reader;

    public void Enqueue(UserId userId) => _channel.Writer.TryWrite(userId);
}
