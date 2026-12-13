using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI;

namespace BudsCompanion;

public enum EarbudShape { Compact, Stem, Open, Clip }

public sealed partial class EarbudArtwork : UserControl
{
    public static readonly DependencyProperty ModelNameProperty = DependencyProperty.Register(
        nameof(ModelName), typeof(string), typeof(EarbudArtwork), new PropertyMetadata("", ModelChanged));
    private Storyboard? opening;

    public EarbudArtwork()
    {
        InitializeComponent();
        DrawModel();
        OpenCase(false);
    }

    public string ModelName
    {
        get => (string)GetValue(ModelNameProperty);
        set => SetValue(ModelNameProperty, value);
    }

    private static void ModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((EarbudArtwork)sender).DrawModel();

    private void DrawModel()
    {
        var appearance = DeviceCatalog.Find(ModelName)?.Appearance ?? DeviceCatalog.DefaultAppearance;
        Color light = appearance.Color(1.17);
        Color mid = appearance.Color(1);
        Color dark = appearance.Color(.72);
        Color edge = appearance.Color(.57);
        Shell.Fill = Shade(light, mid, dark);
        Shell.Stroke = TrayBack.Stroke = LidShell.Stroke = new SolidColorBrush(edge);
        TrayBack.Fill = Shade(edge, dark, mid);
        LidShell.Fill = Shade(light, mid, dark);
        LeftBud.Fill = RightBud.Fill = Shade(light, mid, dark);
        string outline = appearance.Shape switch
        {
            EarbudShape.Stem => "M97,98 C97,83 111,77 126,81 C140,84 147,97 138,106 L131,110 L125,132 Q123,138 117,136 L112,135 Q107,134 109,128 L112,113 C103,110 97,106 97,98 Z",
            EarbudShape.Open => "M96,104 C87,98 89,82 100,77 C118,69 142,78 146,96 C149,108 143,120 136,120 C129,121 128,115 131,110 C137,97 128,88 117,90 C112,91 114,99 111,103 C107,108 101,108 96,104 Z",
            EarbudShape.Clip => "M97,100 C94,88 103,80 116,83 C125,79 138,81 144,88 C150,96 146,110 139,114 C136,122 126,125 121,120 C115,116 118,106 124,104 C130,102 136,102 137,97 C136,90 130,89 124,91 C126,102 117,109 108,108 C103,108 99,105 97,100 Z",
            _ => "M97,101 C95,88 105,79 118,79 C135,79 145,87 144,98 C143,105 138,108 133,110 C126,118 121,119 112,116 C104,114 98,109 97,101 Z"
        };
        LeftBud.Data = Geometry(outline);
        RightBud.Data = Geometry(outline);
        RightBud.RenderTransform = new ScaleTransform { ScaleX = -1, CenterX = 160 };
    }

    private static Geometry Geometry(string path)
    {
        var source = (Microsoft.UI.Xaml.Shapes.Path)Microsoft.UI.Xaml.Markup.XamlReader.Load(
            $"""<Path xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Data="{path}" />""");
        var data = source.Data;
        source.ClearValue(Microsoft.UI.Xaml.Shapes.Path.DataProperty);
        return data;
    }

    private static LinearGradientBrush Shade(Color top, Color middle, Color bottom)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(.25, 1) };
        brush.GradientStops.Add(new GradientStop { Color = top, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = middle, Offset = .43 });
        brush.GradientStops.Add(new GradientStop { Color = bottom, Offset = 1 });
        return brush;
    }

    internal void OpenCase(bool animate)
    {
        opening?.Stop();
        Hinge.RotationX = 140;
        BudLift.Y = -5;
        Buds.Opacity = 1;
        if (!animate) return;

        Hinge.RotationX = 0;
        BudLift.Y = 12;
        Buds.Opacity = 0;
        opening = new Storyboard();
        Animate(Hinge, nameof(PlaneProjection.RotationX), 0, 140, 590);
        Animate(BudLift, nameof(TranslateTransform.Y), 12, -5, 470, 150);
        Animate(Buds, "Opacity", 0, 1, 320, 135);
        opening.Begin();
    }

    private void Animate(DependencyObject target, string property, double from, double to, int duration, int delay = 0)
    {
        var animation = new DoubleAnimation
        {
            From = from, To = to, BeginTime = TimeSpan.FromMilliseconds(delay),
            Duration = new Duration(TimeSpan.FromMilliseconds(duration)),
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        opening!.Children.Add(animation);
    }
}
