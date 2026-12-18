using PogodoweAPI.ViewModels;

namespace PogodoweAPI.Views;

public partial class PogodaPage : ContentPage
{
    private readonly PogodaViewModel _viewModel;

    public PogodaPage(PogodaViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.ZaladujPrzyWejsciuAsync();
    }
}
