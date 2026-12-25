using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace LocalTranslate.App.Views;

public sealed class StrokeIcon : Control
{
    private const double GridSize = 24;
    private const double StandardSize = 18;
    private const double Thickness = 1.8;

    public static readonly StyledProperty<Geometry?> DataProperty = AvaloniaProperty.Register<StrokeIcon, Geometry?>(nameof(Data));
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<StrokeIcon>();

    static StrokeIcon()
    {
        AffectsRender<StrokeIcon>(DataProperty, ForegroundProperty);
        WidthProperty.OverrideDefaultValue<StrokeIcon>(StandardSize);
        HeightProperty.OverrideDefaultValue<StrokeIcon>(StandardSize);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data)
        {
            return;
        }

        using var scale = context.PushTransform(Matrix.CreateScale(Bounds.Width / GridSize, Bounds.Height / GridSize));
        context.DrawGeometry(null, new Pen(Foreground, Thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), data);
    }
}
