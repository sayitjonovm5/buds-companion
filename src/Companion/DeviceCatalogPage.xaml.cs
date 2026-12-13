using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BudsCompanion;

public sealed partial class DeviceCatalogPage : UserControl
{
    private readonly DeviceCatalogViewModel viewModel = new();

    public DeviceCatalogPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void SearchChanged(object sender, TextChangedEventArgs args) =>
        viewModel.Search(((TextBox)sender).Text);

    private async void OpenBluetooth(object sender, RoutedEventArgs args) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:bluetooth"));
}
