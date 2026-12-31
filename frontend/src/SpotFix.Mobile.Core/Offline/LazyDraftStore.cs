namespace SpotFix.Mobile.Core.Offline;

/// <summary>Opens the real store on first use and tries again if opening failed.</summary>
public sealed class LazyDraftStore(Func<Task<IDraftStore>> open) : IDraftStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IDraftStore? _store;

    public async Task SaveAsync(Draft draft, byte[]? photo) => await (await StoreAsync()).SaveAsync(draft, photo);
    public async Task<IReadOnlyList<Draft>> ListAsync() => await (await StoreAsync()).ListAsync();
    public async Task<byte[]?> GetPhotoAsync(Guid draftId) => await (await StoreAsync()).GetPhotoAsync(draftId);
    public async Task DeleteAsync(Guid draftId) => await (await StoreAsync()).DeleteAsync(draftId);

    private async Task<IDraftStore> StoreAsync()
    {
        await _gate.WaitAsync();
        try
        {
            return _store ??= await open();
        }
        finally
        {
            _gate.Release();
        }
    }
}
