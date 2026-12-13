using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace BudsCompanion;

public sealed partial class ProductPhoto : UserControl
{
    public static readonly DependencyProperty ModelNameProperty = DependencyProperty.Register(
        nameof(ModelName), typeof(string), typeof(ProductPhoto),
        new PropertyMetadata("", (sender, _) => ((ProductPhoto)sender).LoadPhoto()));

    // The connection popup may use a photo already loaded in Devices without making a request.
    private static readonly Dictionary<string, BitmapImage> LoadedPhotos = new(StringComparer.OrdinalIgnoreCase);
    private string? pendingModel;

    public ProductPhoto() => InitializeComponent();

    public string ModelName
    {
        get => (string)GetValue(ModelNameProperty);
        set => SetValue(ModelNameProperty, value);
    }

    internal static BitmapImage? GetLoaded(string model) => LoadedPhotos.GetValueOrDefault(model);

    private void LoadPhoto()
    {
        pendingModel = ModelName;
        if (GetLoaded(ModelName) is { } cached)
        {
            Photo.Source = cached;
            Photo.Opacity = 1;
            Placeholder.Visibility = Visibility.Collapsed;
            return;
        }

        Photo.Opacity = 0;
        Placeholder.Visibility = Visibility.Visible;
        Photo.Source = DeviceProductImages.Urls.TryGetValue(ModelName, out var url)
            ? new BitmapImage { DecodePixelWidth = 380, UriSource = new Uri(url) }
            : null;
    }

    private void PhotoOpened(object sender, RoutedEventArgs args)
    {
        if (pendingModel is not null && Photo.Source is BitmapImage bitmap)
            LoadedPhotos[pendingModel] = bitmap;
        Placeholder.Visibility = Visibility.Collapsed;
        Photo.Opacity = 1;
    }

    private void PhotoFailed(object sender, ExceptionRoutedEventArgs args)
    {
        Photo.Opacity = 0;
        Placeholder.Visibility = Visibility.Visible;
    }
}
