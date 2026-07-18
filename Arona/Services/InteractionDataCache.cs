using System.Collections.Concurrent;
using NetCord.Rest;

namespace Arona.Services;

public class InteractionDataCache
{
    private readonly ConcurrentDictionary<ulong, CacheEntry> _cache = new();
    
    public void Store<T>(ulong interactionId, T data, TimeSpan expiration, RestMessage message) where T : class
    {
        var cacheEntry = new CacheEntry(data, expiration, async () => await message.ModifyAsync(o =>
        {
            Remove(interactionId);
            o.WithComponents([]);
        }));
        cacheEntry.StartTimer();
        _cache.TryAdd(interactionId, cacheEntry);
    }

    public CacheEntry? Get(ulong interactionId)
    {
        var cacheEntry = _cache.GetValueOrDefault(interactionId);
        return cacheEntry;
    }

    private void Remove(ulong interactionId)
    {
        if (_cache.TryGetValue(interactionId, out _))
        {
            _cache.TryRemove(interactionId, out _);
        }
    }
}

public class CacheEntry(object data, TimeSpan expiration, Func<Task> onDelete)
{
    private readonly Func<Task>? _onDelete = onDelete;
    private CancellationTokenSource _cts = new();
    
    public object Data { get; } = data;
    public CancellationToken CancellationToken => _cts.Token;

    public void StartTimer()
    {
        Task.Delay(expiration, CancellationToken).ContinueWith(_ => Trigger(), CancellationToken);
    }

    public void ResetTimer()
    {
        _cts.Cancel();
        _cts.Dispose();
        _cts = new CancellationTokenSource();
        
        Task.Delay(expiration, CancellationToken).ContinueWith(_ => Trigger(), CancellationToken);
    }

    private void Trigger()
    {
        _onDelete?.Invoke();
    }
}