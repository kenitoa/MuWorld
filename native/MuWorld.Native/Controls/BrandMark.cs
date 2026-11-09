using System.Windows;
using System.Windows.Media;

namespace MuWorld.Native.Controls;

/// <summary>Custom geometric letterforms: MUWORLD, with an integrated beat line.</summary>
public sealed class BrandMark : FrameworkElement
{
    static readonly DrawingGroup artwork=Build();
    public BrandMark(){IsHitTestVisible=false;}
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);if(ActualWidth<=0||ActualHeight<=0)return;var scale=Math.Min(ActualWidth/420,ActualHeight/98);dc.PushTransform(new TranslateTransform((ActualWidth-420*scale)/2,(ActualHeight-98*scale)/2));dc.PushTransform(new ScaleTransform(scale,scale));dc.DrawDrawing(artwork);dc.Pop();dc.Pop();
    }
    static DrawingGroup Build()
    {
        var drawing=new DrawingGroup();using(var dc=drawing.Open()){
            var gradient=new LinearGradientBrush(Ui.Brush("#F3F8FF").Color,Ui.Brush("#8CB5FF").Color,new Point(0,0),new Point(1,1));
            var pen=new Pen(gradient,6){StartLineCap=PenLineCap.Square,EndLineCap=PenLineCap.Square,LineJoin=PenLineJoin.Round};
            // Each letter is drawn as a separate, deliberately spaced vector path.
            string[] paths=["M 4,58 L 4,6 25,34 46,6 46,58","M 66,6 L 66,40 C 66,65 104,65 104,40 L 104,6","M 125,6 L 136,58 154,30 172,58 183,6","M 244,31 C 244,-5 201,-5 201,31 C 201,67 244,67 244,31 Z","M 265,58 L 265,6 285,6 C 310,6 310,31 285,31 L 266,31 M 285,31 L 307,58","M 326,6 L 326,58 354,58","M 373,58 L 373,6 386,6 C 426,6 426,58 386,58 Z"];
            foreach(var path in paths){var geometry=Geometry.Parse(path);dc.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromArgb(25,112,168,255)),12),geometry);dc.DrawGeometry(null,pen,geometry);}
            var beat=Geometry.Parse("M 132,86 L 173,86 181,77 190,94 202,72 213,86 284,86");dc.DrawGeometry(null,new Pen(Ui.Brush("#88C8FF"),2){LineJoin=PenLineJoin.Round},beat);
        }drawing.Freeze();return drawing;
    }
}
