using SpotFix.Mobile.Core.Abstractions;
using SpotFix.Mobile.Core.Api;
using SpotFix.Mobile.Core.Offline;
using SpotFix.Mobile.Core.Security;
using SpotFix.Mobile.Core.ViewModels;
using SpotFix.Mobile.Services;
using SpotFix.Mobile.Views;

namespace SpotFix.Mobile;

public static class MauiProgram
{
    // Drafts made before signing in belong to this local account.
    private const string LocalAccount = "this-phone";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Fredoka_600SemiBold.ttf", "Heading");
                fonts.AddFont("Fredoka_700Bold.ttf", "Display");
                fonts.AddFont("Nunito_400Regular.ttf", "Body");
                fonts.AddFont("Nunito_600SemiBold.ttf", "BodySemibold");
                fonts.AddFont("Nunito_700Bold.ttf", "BodyBold");
            });

#if !ANDROID
        // Google Maps closes the app at start-up without a key. Turn this on for Android once one is added.
        builder.UseMauiMaps();
#endif
#if IOS
        // Fields draw their own outline, so remove the one iOS adds.
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
            "NoBorder", (handler, _) => handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None);
#elif ANDROID
        // Fields draw their own outline, so hide the underline Android adds.
        var clear = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
            "NoUnderline", (handler, _) => handler.PlatformView.BackgroundTintList = clear);
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping(
            "NoUnderline", (handler, _) => handler.PlatformView.BackgroundTintList = clear);
#endif

        var services = builder.Services;
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISecureStore, DeviceSecureStore>();
        services.AddSingleton<IPhotoService, DevicePhotoService>();
        services.AddSingleton<ILocationService, DeviceLocationService>();
        services.AddSingleton<AccountKeys>();
        services.AddSingleton<IDraftStore>(provider => new LazyDraftStore(async () =>
            await EncryptedDraftStore.OpenAsync(
                Path.Combine(FileSystem.AppDataDirectory, "accounts"),
                LocalAccount,
                provider.GetRequiredService<AccountKeys>())));
        services.AddSingleton(new HttpClient { BaseAddress = ApiAddress.Current, Timeout = TimeSpan.FromSeconds(5) });
        services.AddSingleton<IApiStatusClient, ApiStatusClient>();

        services.AddTransient<HomeViewModel>().AddTransient<HomePage>();
        services.AddTransient<CreateReportViewModel>().AddTransient<CreateReportPage>();
        services.AddTransient<MyReportsViewModel>().AddTransient<MyReportsPage>();
        services.AddTransient<CommunityPage>().AddTransient<ProfilePage>();
        return builder.Build();
    }
}
