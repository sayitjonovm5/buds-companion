using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;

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
            ShowPhoto(cached);
            return;
        }

        Photo.Opacity = 0;
        Placeholder.Visibility = Visibility.Visible;
        Photo.Source = DeviceProductImages.Images.TryGetValue(ModelName, out var image)
            ? new BitmapImage { DecodePixelWidth = 520, UriSource = new Uri(image.Url) }
            : null;
    }

    private void PhotoOpened(object sender, RoutedEventArgs args)
    {
        if (pendingModel is null || Photo.Source is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmap) return;
        LoadedPhotos[pendingModel] = bitmap;
        ShowPhoto(bitmap);
    }

    private void ShowPhoto(BitmapImage bitmap)
    {
        if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0 ||
            !DeviceProductImages.Images.TryGetValue(ModelName, out var image)) return;

        var bounds = image.Bounds;
        Photo.Width = bitmap.PixelWidth;
        Photo.Height = bitmap.PixelHeight;
        Viewport.Width = bounds.Width * Photo.Width;
        Viewport.Height = bounds.Height * Photo.Height;
        CropClip.Rect = new Rect(0, 0, Viewport.Width, Viewport.Height);
        Canvas.SetLeft(Photo, -bounds.X * Photo.Width);
        Canvas.SetTop(Photo, -bounds.Y * Photo.Height);
        Placeholder.Visibility = Visibility.Collapsed;
        Photo.Opacity = 1;
    }

    private void PhotoFailed(object sender, ExceptionRoutedEventArgs args)
    {
        Photo.Opacity = 0;
        Placeholder.Visibility = Visibility.Visible;
    }
}
