using PogodoweAPI.ViewModels;

namespace PogodoweAPI.Views;

public partial class CoToZnaczyPage : ContentPage
{
    private readonly CoToZnaczyViewModel _viewModel;

    public CoToZnaczyPage(CoToZnaczyViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.ZaladujZSerwisuAsync();
    }
}
