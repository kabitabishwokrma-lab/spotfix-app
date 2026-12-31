using SpotFix.Mobile.Core.ViewModels;
using Xunit;

namespace SpotFix.Mobile.Tests;

public sealed class ViewModelTests
{
    private readonly FakeDraftStore _drafts = new();
    private readonly FakeDevice _device = new();

    private CreateReportViewModel NewReport() => new(_drafts, _device, _device, TimeProvider.System);

    [Fact]
    public async Task Saving_stores_the_draft_and_clears_the_form()
    {
        var model = NewReport();
        model.Title = "  Pothole on High Street ";
        await model.TakePhotoCommand.ExecuteAsync(null);
        await model.AddLocationCommand.ExecuteAsync(null);

        await model.SaveDraftCommand.ExecuteAsync(null);

        var draft = Assert.Single(_drafts.Drafts);
        Assert.Equal(("Pothole on High Street", 51.5, true), (draft.Title, draft.Latitude, draft.HasPhoto));
        Assert.Equal("", model.Title);
        Assert.False(model.HasPhoto);
        Assert.False(model.IsError);
    }

    [Fact]
    public async Task Short_title_is_not_saved()
    {
        var model = NewReport();
        model.Title = "Hi";

        await model.SaveDraftCommand.ExecuteAsync(null);

        Assert.NotNull(model.TitleError);
        Assert.Empty(_drafts.Drafts);
    }

    [Fact]
    public async Task Failed_save_keeps_the_form_and_never_claims_success()
    {
        _drafts.Fails = true;
        var model = NewReport();
        model.Title = "Pothole on High Street";

        await model.SaveDraftCommand.ExecuteAsync(null);

        Assert.True(model.IsError);
        Assert.Equal("Pothole on High Street", model.Title);
    }

    [Fact]
    public async Task Refused_permission_shows_its_message()
    {
        _device.Refusal = "Camera access is off.";
        var model = NewReport();

        await model.TakePhotoCommand.ExecuteAsync(null);

        Assert.True(model.IsError);
        Assert.Equal("Camera access is off.", model.Message);
    }

    [Fact]
    public async Task Cancelling_the_picker_keeps_the_current_photo()
    {
        var model = NewReport();
        await model.ChoosePhotoCommand.ExecuteAsync(null);
        _device.NextPhoto = null;

        await model.ChoosePhotoCommand.ExecuteAsync(null);

        Assert.True(model.HasPhoto);
    }

    [Fact]
    public async Task List_moves_between_empty_ready_and_error()
    {
        var list = new MyReportsViewModel(_drafts);
        await list.LoadCommand.ExecuteAsync(null);
        Assert.Equal(ViewState.Empty, list.State);

        var report = NewReport();
        report.Title = "Pothole on High Street";
        await report.SaveDraftCommand.ExecuteAsync(null);
        await list.LoadCommand.ExecuteAsync(null);
        Assert.Equal(ViewState.Ready, list.State);

        await list.DeleteCommand.ExecuteAsync(list.Items[0]);
        Assert.Equal(ViewState.Empty, list.State);

        _drafts.Fails = true;
        await list.LoadCommand.ExecuteAsync(null);
        Assert.Equal(ViewState.Error, list.State);
    }
}
