namespace LocalTranslate.Core.Screen;

public readonly record struct TextLine(string Text, double Left, double Top, double Width, double Height)
{
    public double Bottom => Top + Height;
}
