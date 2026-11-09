using System.Windows;
using System.Windows.Media;

namespace MuWorld.Native.Controls;

/// <summary>Lightweight vector stage. Beat position comes from the WASAPI preview clock.</summary>
public sealed class RhythmStage : FrameworkElement
{
    string accent=Ui.Lime;
    double beat;
    public bool MotionEnabled {get;set;}=true;
    public string Accent {get=>accent;set{accent=value;InvalidateVisual();}}
    public double Beat {get=>beat;set{beat=value;if(MotionEnabled)InvalidateVisual();}}
    static SolidColorBrush Ink(Color c,double alpha){var b=new SolidColorBrush(c){Opacity=Math.Clamp(alpha,0,1)};b.Freeze();return b;}
    protected override void OnRender(DrawingContext dc)
    {
        var w=ActualWidth;var h=ActualHeight;if(w<=0||h<=0)return;
        var color=(Color)ColorConverter.ConvertFromString(accent);
        var pulse=MotionEnabled?Math.Pow(1-(beat-Math.Floor(beat)),3):.25;
        var glow=new RadialGradientBrush(color,Colors.Transparent){Opacity=.12+pulse*.09,RadiusX=.65,RadiusY=.7};
        dc.DrawRectangle(glow,null,new Rect(0,0,w,h));
        var horizon=h*.65;var cx=w*.5;
        dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
        for(int i=-12;i<=12;i++)dc.DrawLine(new Pen(Ink(color,.09),1),new Point(cx+i*23,horizon),new Point(cx+i*w*.13,h));
        for(int i=0;i<9;i++){
            var t=(i+(MotionEnabled?(beat*.14)%1:0))/9d;var y=horizon+(h-horizon)*t*t;
            dc.DrawLine(new Pen(Ink(color,.08+t*.09),1),new Point(0,y),new Point(w,y));
        }
        // Four rails and an expanding beat ring echo the four-key playfield.
        for(int i=0;i<4;i++){
            double x=w*(.38+i*.08);
            var beam=new LinearGradientBrush(Colors.Transparent,color,90){Opacity=.04+pulse*.06};
            dc.DrawRectangle(beam,null,new Rect(x-1,h*.12,2,h*.6));
        }
        dc.DrawEllipse(null,new Pen(Ink(color,.12+pulse*.2),1.5),new Point(cx,h*.5),w*(.2+pulse*.015),h*(.32+pulse*.02));
        dc.DrawLine(new Pen(Ink(color,.2+pulse*.35),2),new Point(w*.24,horizon),new Point(w*.76,horizon));
        // Small equalizer bars frame the lower edge without competing with text.
        for(int i=0;i<56;i++){
            var amount=MotionEnabled?.35+.65*Math.Abs(Math.Sin(i*1.73+beat*1.4)):.4;
            dc.DrawRectangle(Ink(color,.12+pulse*.14),null,new Rect(w*.2+i*w*.6/56,h*.94-amount*24,3,amount*24));
        }
        dc.Pop();
    }
}
