using GhaylShield.Modules.Multitenancy.Services;
using Integration.Tests.Infrastructure;
using Microsoft.Extensions.Caching.Hybrid;

namespace Integration.Tests.Tests.Multitenancy;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class TenantThemeCacheTests(GhaylWebApplicationFactory factory)
{
    [Fact]
    public async Task SharedThemeFillCompletesAfterRequestScopeDisposal()
    {
        var delayed = new DeferredCache();
        Task[] pending;
        await using (var request = factory.Services.CreateAsyncScope())
        {
            var theme = ActivatorUtilities.CreateInstance<TenantThemeService>(request.ServiceProvider, delayed);
            pending = [theme.GetThemeAsync(TestConstants.RootTenantId), theme.GetDefaultThemeAsync()];
        }

        // Release both factories only after the request context has been disposed.
        pending.ShouldAllBe(task => !task.IsCompleted);
        delayed.Resume.SetResult();
        await Task.WhenAll(pending);
        pending.ShouldAllBe(task => task.IsCompletedSuccessfully);
    }

    private sealed class DeferredCache : HybridCache
    {
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<T> GetOrCreateAsync<TState, T>(string key, TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory, HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null, CancellationToken cancellationToken = default)
        {
            await Resume.Task.WaitAsync(cancellationToken);
            return await factory(state, cancellationToken);
        }

        public override ValueTask SetAsync<T>(string key, T value, HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
