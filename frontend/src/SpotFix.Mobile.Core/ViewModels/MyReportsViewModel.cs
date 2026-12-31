using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpotFix.Mobile.Core.Offline;

namespace SpotFix.Mobile.Core.ViewModels;

public enum ViewState
{
    Loading,
    Empty,
    Error,
    Ready,
}

public sealed record DraftItem(Guid Id, string Title, string SavedText, byte[]? Photo);

public sealed partial class MyReportsViewModel(IDraftStore drafts) : ObservableObject
{
    public ObservableCollection<DraftItem> Items { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading), nameof(IsEmpty), nameof(IsError), nameof(IsReady))]
    public partial ViewState State { get; set; } = ViewState.Loading;

    public bool IsLoading => State == ViewState.Loading;
    public bool IsEmpty => State == ViewState.Empty;
    public bool IsError => State == ViewState.Error;
    public bool IsReady => State == ViewState.Ready;

    [RelayCommand]
    private async Task LoadAsync()
    {
        State = ViewState.Loading;
        try
        {
            var items = new List<DraftItem>();
            foreach (var draft in await drafts.ListAsync())
            {
                var photo = draft.HasPhoto ? await drafts.GetPhotoAsync(draft.Id) : null;
                items.Add(new DraftItem(draft.Id, draft.Title, $"Saved {draft.SavedAt.ToLocalTime():d MMM yyyy, HH:mm}", photo));
            }
            Items.Clear();
            foreach (var item in items) Items.Add(item);
            State = Items.Count == 0 ? ViewState.Empty : ViewState.Ready;
        }
        catch (Exception)
        {
            State = ViewState.Error;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(DraftItem item)
    {
        try
        {
            await drafts.DeleteAsync(item.Id);
        }
        catch (Exception)
        {
            State = ViewState.Error;
            return;
        }
        Items.Remove(item);
        if (Items.Count == 0) State = ViewState.Empty;
    }
}
