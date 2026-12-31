namespace SpotFix.Mobile.Core.Offline;

public sealed record Draft(
    Guid Id,
    string Title,
    string Description,
    double? Latitude,
    double? Longitude,
    bool HasPhoto,
    DateTimeOffset SavedAt);

public interface IDraftStore
{
    Task SaveAsync(Draft draft, byte[]? photo);
    Task<IReadOnlyList<Draft>> ListAsync();
    Task<byte[]?> GetPhotoAsync(Guid draftId);
    Task DeleteAsync(Guid draftId);
}
