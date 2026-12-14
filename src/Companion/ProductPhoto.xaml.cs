using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;

namespace BudsCompanion;

public sealed partial class ProductPhoto : UserControl
{
    public static readonly DependencyProperty ModelNameProperty = DependencyProperty.Register(
        nameof(ModelName), typeof(string), typeof(ProductPhoto),
        new PropertyMetadata("", (sender, _) => ((ProductPhoto)sender).LoadPhoto()));

    private static readonly Dictionary<string, BitmapImage> LoadedPhotos = new(StringComparer.OrdinalIgnoreCase);
    private string? pendingModel;
    private bool loadFailed;
    private Canvas? lidLayer;
    private ScaleTransform? lidScale;

    internal bool IsReady => Photo.Opacity == 1;
    internal event Action? PhotoReady;

    public ProductPhoto() => InitializeComponent();

    public string ModelName
    {
        get => (string)GetValue(ModelNameProperty);
        set => SetValue(ModelNameProperty, value);
    }

    internal void RetryIfFailed()
    {
        if (loadFailed) LoadPhoto();
    }

    private void LoadPhoto()
    {
        ResetLid();
        loadFailed = false;
        pendingModel = ModelName;
        if (LoadedPhotos.TryGetValue(ModelName, out var cached))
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
        PhotoReady?.Invoke();
    }

    private void PhotoFailed(object sender, ExceptionRoutedEventArgs args)
    {
        loadFailed = true;
        Photo.Opacity = 0;
        Placeholder.Visibility = Visibility.Visible;
    }

    internal void SetLidOpening(double progress, double seam)
    {
        if (!IsReady) return;
        if (lidLayer is null)
        {
            // Slice the original picture at the hinge and scale the lid around that edge.
            double hinge = Viewport.Height * seam;
            double x = Canvas.GetLeft(Photo);
            double y = Canvas.GetTop(Photo);
            var lidPhoto = new Image
            {
                Source = Photo.Source, Stretch = Stretch.Fill, Width = Photo.Width, Height = Photo.Height
            };
            Canvas.SetLeft(lidPhoto, x);
            Canvas.SetTop(lidPhoto, y);
            lidScale = new ScaleTransform { CenterY = hinge };
            lidLayer = new Canvas
            {
                Width = Viewport.Width, Height = hinge, RenderTransform = lidScale,
                Clip = new RectangleGeometry { Rect = new Rect(0, 0, Viewport.Width, hinge) }
            };
            lidLayer.Children.Add(lidPhoto);
            Viewport.Children.Add(lidLayer);
            Photo.Clip = new RectangleGeometry
            {
                Rect = new Rect(-x, hinge - y, Viewport.Width, Viewport.Height - hinge)
            };
        }
        lidScale!.ScaleY = .02 + .98 * progress;
    }

    internal void ResetLid()
    {
        if (lidLayer is null) return;
        Viewport.Children.Remove(lidLayer);
        Photo.Clip = null;
        lidLayer = null;
        lidScale = null;
    }
}
