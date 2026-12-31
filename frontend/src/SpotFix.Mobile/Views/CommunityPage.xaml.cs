#if !ANDROID
using Microsoft.Maui.Maps;
using Map = Microsoft.Maui.Controls.Maps.Map;
#endif

namespace SpotFix.Mobile.Views;

public partial class CommunityPage : ContentPage
{
    public CommunityPage()
    {
        InitializeComponent();
#if !ANDROID
        // Android keeps the message until it has a Google Maps key.
        var london = new Location(51.5074, -0.1278);
        var map = new Map(MapSpan.FromCenterAndRadius(london, Distance.FromKilometers(5)));
        SemanticProperties.SetDescription(map, "Map of community reports");
        MapFrame.Content = map;
#endif
    }
}
