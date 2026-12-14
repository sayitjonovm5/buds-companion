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
    private const double PlayLidSeam = .55;
    private enum Motion { OfflineOpening, PhotoOpening, PhotoReveal }
    private Motion motion;
    private long? started;
    private bool waitingForPhoto;
    private bool animate;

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
        ProductImage.PhotoReady += OnPhotoReady;
        Unloaded += (_, _) => Stop();
    }

    internal void Play(string model, bool animate)
    {
        Stop();
        this.animate = animate;
        var name = EarbudProfiles.ByName(model)?.Name ?? model;
        ProductImage.ModelName = name;
        ProductImage.RetryIfFailed();
        waitingForPhoto = !ProductImage.IsReady;

        bool playModel = name == "Redmi Buds 6 Play";
        bool useFallback = playModel && waitingForPhoto && Atlas.Source is not null;
        AnimationView.Opacity = 1;
        AnimationView.Visibility = useFallback ? Visibility.Visible : Visibility.Collapsed;
        ProductImage.Opacity = useFallback ? 0 : 1;
        PhotoOffset.Y = 0;
        if (useFallback)
        {
            SetFrame(animate ? 0 : FrameCount - 1);
            if (animate) Start(Motion.OfflineOpening);
        }
        else if (!waitingForPhoto && animate)
        {
            if (playModel)
            {
                ProductImage.SetLidOpening(0, PlayLidSeam);
                Start(Motion.PhotoOpening);
            }
            else RevealPhoto();
        }
    }

    private void OnPhotoReady()
    {
        if (!waitingForPhoto || (started.HasValue && motion == Motion.OfflineOpening)) return;
        waitingForPhoto = false;
        RevealPhoto();
    }

    private void RevealPhoto()
    {
        ProductImage.Opacity = animate ? 0 : 1;
        PhotoOffset.Y = animate ? 6 : 0;
        if (animate) Start(Motion.PhotoReveal);
        else AnimationView.Visibility = Visibility.Collapsed;
    }

    private void Start(Motion next)
    {
        motion = next;
        started = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += RenderFrame;
    }

    private void RenderFrame(object? sender, object args)
    {
        if (started is not long begin) return;
        int duration = motion == Motion.PhotoReveal ? 240 : DurationMs;
        double progress = Math.Min(1, Stopwatch.GetElapsedTime(begin).TotalMilliseconds / duration);
        double eased = progress * progress * (3 - 2 * progress);
        switch (motion)
        {
            case Motion.OfflineOpening:
                SetFrame((int)(progress * (FrameCount - 1)));
                break;
            case Motion.PhotoOpening:
                ProductImage.SetLidOpening(eased, PlayLidSeam);
                break;
            case Motion.PhotoReveal:
                ProductImage.Opacity = eased;
                PhotoOffset.Y = 6 * (1 - eased);
                AnimationView.Opacity = 1 - eased;
                break;
        }
        if (progress < 1) return;

        EndMotion();
        if (motion == Motion.PhotoReveal) AnimationView.Visibility = Visibility.Collapsed;
        if (motion == Motion.OfflineOpening && ProductImage.IsReady) OnPhotoReady();
    }

    private void SetFrame(int frame)
    {
        FrameOffset.X = -(frame % Columns) * FrameSize;
        FrameOffset.Y = -(frame / Columns) * FrameSize;
    }

    internal void Stop()
    {
        waitingForPhoto = false;
        EndMotion();
    }

    private void EndMotion()
    {
        if (started is null) return;
        CompositionTarget.Rendering -= RenderFrame;
        started = null;
        ProductImage.ResetLid();
    }
}
