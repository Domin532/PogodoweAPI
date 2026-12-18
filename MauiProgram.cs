using Microsoft.Extensions.Logging;
using PogodoweAPI.Services;
using PogodoweAPI.ViewModels;
using PogodoweAPI.Views;

namespace PogodoweAPI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<LokalizacjaSerwis>();
        builder.Services.AddSingleton<GiosSerwis>();
        builder.Services.AddSingleton<PowietrzeSerwis>();
        builder.Services.AddSingleton<PogodaSerwis>();

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<CoToZnaczyViewModel>();
        builder.Services.AddTransient<PogodaViewModel>();

        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<CoToZnaczyPage>();
        builder.Services.AddTransient<PogodaPage>();

        return builder.Build();
    }
}
