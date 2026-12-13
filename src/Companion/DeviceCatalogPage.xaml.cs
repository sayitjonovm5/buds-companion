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

    private void ShowDetails(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement { DataContext: CatalogDevice model }) return;
        ModelDetails.DataContext = model;
        Gallery.Visibility = Visibility.Collapsed;
        ModelDetails.Visibility = Visibility.Visible;
        DispatcherQueue.TryEnqueue(() => DetailsBack.Focus(FocusState.Programmatic));
    }

    private void ShowGallery(object sender, RoutedEventArgs args)
    {
        ModelDetails.Visibility = Visibility.Collapsed;
        Gallery.Visibility = Visibility.Visible;
        DispatcherQueue.TryEnqueue(() => SearchBox.Focus(FocusState.Programmatic));
    }

    private async void OpenBluetooth(object sender, RoutedEventArgs args) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:bluetooth"));
}
