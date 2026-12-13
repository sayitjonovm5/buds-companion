using System;
using System.Diagnostics;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using RedmiBudsSettings.Protocol;

namespace BudsCompanion;

public sealed partial class CaseOpening : UserControl
{
    private const int FrameCount = 36, Columns = 6, FrameSize = 256, DurationMs = 750;
    private long? started;

    public CaseOpening()
    {
        InitializeComponent();
        using var stream = typeof(CaseOpening).Assembly.GetManifestResourceStream("BudsCompanion.Buds6PlayOpening");
        if (stream is not null)
        {
            var bitmap = new BitmapImage();
            using var imageStream = stream.AsRandomAccessStream();
            bitmap.SetSource(imageStream);
            Atlas.Source = bitmap;
        }
        Unloaded += (_, _) => Stop();
    }

    internal void Play(string model, bool animate)
    {
        Stop();
        bool playModel = EarbudProfiles.ByName(model)?.HardwareTested == true && Atlas.Source is not null;
        AnimationView.Visibility = playModel ? Visibility.Visible : Visibility.Collapsed;
        ProductImage.Source = playModel ? null : ProductPhoto.GetLoaded(model);
        ProductImage.Visibility = ProductImage.Source is null ? Visibility.Collapsed : Visibility.Visible;
        DeviceIcon.Visibility = !playModel && ProductImage.Source is null ? Visibility.Visible : Visibility.Collapsed;
        if (!playModel) return;

        SetFrame(animate ? 0 : FrameCount - 1);
        if (!animate) return;
        started = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += RenderFrame;
    }

    private void RenderFrame(object? sender, object args)
    {
        if (started is not long begin) return;
        double progress = Math.Min(1, Stopwatch.GetElapsedTime(begin).TotalMilliseconds / DurationMs);
        SetFrame((int)(progress * (FrameCount - 1)));
        if (progress == 1) Stop();
    }

    private void SetFrame(int frame)
    {
        FrameOffset.X = -(frame % Columns) * FrameSize;
        FrameOffset.Y = -(frame / Columns) * FrameSize;
    }

    internal void Stop()
    {
        if (started is null) return;
        CompositionTarget.Rendering -= RenderFrame;
        started = null;
    }
}
