using SpotFix.Mobile.Core.Abstractions;
using SpotFix.Mobile.Core.Offline;

namespace SpotFix.Mobile.Tests;

internal sealed class MemorySecureStore : ISecureStore
{
    private readonly Dictionary<string, string> _values = [];

    public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));

    public Task SetAsync(string key, string value)
    {
        _values[key] = value;
        return Task.CompletedTask;
    }
}

internal sealed class FakeDraftStore : IDraftStore
{
    public List<Draft> Drafts { get; } = [];
    public bool Fails { get; set; }

    public Task SaveAsync(Draft draft, byte[]? photo) => Run(() => Drafts.Add(draft));
    public Task DeleteAsync(Guid draftId) => Run(() => Drafts.RemoveAll(d => d.Id == draftId));
    public Task<byte[]?> GetPhotoAsync(Guid draftId) => Task.FromResult<byte[]?>([1]);

    public async Task<IReadOnlyList<Draft>> ListAsync()
    {
        await Run(() => { });
        return [.. Drafts];
    }

    private Task Run(Action action)
    {
        if (Fails) return Task.FromException(new IOException("Disk full"));
        action();
        return Task.CompletedTask;
    }
}

internal sealed class FakeDevice : IPhotoService, ILocationService
{
    public byte[]? NextPhoto { get; set; } = [1, 2, 3];
    public string? Refusal { get; set; }

    public Task<byte[]?> TakeAsync() => Result(NextPhoto);
    public Task<byte[]?> ChooseAsync() => Result(NextPhoto);
    public Task<DeviceLocation> GetCurrentAsync() => Result(new DeviceLocation(51.5, -0.12, 10));

    private Task<T> Result<T>(T value) =>
        Refusal is null ? Task.FromResult(value) : Task.FromException<T>(new DeviceFeatureException(Refusal));
}
