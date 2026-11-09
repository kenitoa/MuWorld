using System.Windows;
using System.Windows.Media;

namespace MuWorld.Native.Controls;

/// <summary>Resolution-independent menu scenery, redrawn only on resize or scene changes.</summary>
internal sealed class MenuScenery : FrameworkElement
{
    public static readonly DependencyProperty IsHomeProperty=DependencyProperty.Register(nameof(IsHome),typeof(bool),typeof(MenuScenery),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.AffectsRender));
    public bool IsHome {get=>(bool)GetValue(IsHomeProperty);set=>SetValue(IsHomeProperty,value);}
    public MenuScenery(){IsHitTestVisible=false;ClipToBounds=true;}
    static Color ColorOf(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
    static SolidColorBrush Ink(string hex,double opacity=1){var b=new SolidColorBrush(ColorOf(hex)){Opacity=opacity};b.Freeze();return b;}
    static LinearGradientBrush Gradient(params (double Stop,string Color)[] stops){var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};foreach(var (stop,color) in stops)b.GradientStops.Add(new GradientStop(ColorOf(color),stop));b.Freeze();return b;}
    static void Glow(DrawingContext dc,Point center,double rx,double ry,string hex,double opacity)
    {
        var c=ColorOf(hex);var b=new RadialGradientBrush{GradientStops=new GradientStopCollection{new(c,0),new(Color.FromArgb(110,c.R,c.G,c.B),.35),new(Color.FromArgb(0,c.R,c.G,c.B),1)},Opacity=opacity};b.Freeze();dc.DrawEllipse(b,null,center,rx,ry);
    }
    static StreamGeometry Curve(Point start,Point a,Point b,Point end)
    {
        var g=new StreamGeometry();using(var path=g.Open()){path.BeginFigure(start,false,false);path.BezierTo(a,b,end,true,false);}g.Freeze();return g;
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);if(ActualWidth<=0||ActualHeight<=0)return;
        dc.PushTransform(new ScaleTransform(ActualWidth/1600,ActualHeight/900));
        dc.DrawRectangle(Gradient((0,"#0B1020"),(.45,"#101B35"),(1,"#080D1C")),null,new Rect(0,0,1600,900));
        var intensity=IsHome?1:.55;
        Glow(dc,new Point(1320,300),640,620,"#264CB7",.78*intensity);
        Glow(dc,new Point(180,680),670,520,"#5936A4",.68*intensity);
        Glow(dc,new Point(1110,930),750,380,"#146879",.65*intensity);
        Glow(dc,new Point(1600,0),470,350,"#7659C8",.4*intensity);

        // Continuous light ribbons echo the motion of a musical phrase.
        for(int i=0;i<7;i++){
            var curve=Curve(new Point(-180,760+i*13),new Point(440,400+i*29),new Point(960,1120-i*25),new Point(1780,440+i*19));
            dc.DrawGeometry(null,new Pen(Ink(i%2==0?"#73BAFF":"#AC95F7",.07*intensity),18),curve);
            dc.DrawGeometry(null,new Pen(Ink(i%2==0?"#83C7FF":"#B7A4FF",(.42-i*.04)*intensity),i==0?2:1),curve);
        }
        // A restrained horizon grid creates depth beneath the foreground UI.
        var gridPen=new Pen(Ink("#668ABD",.10*intensity),1);
        for(int i=-8;i<=12;i++)dc.DrawLine(gridPen,new Point(800+i*34,620),new Point(800+i*260,900));
        foreach(double y in new[]{638d,664,704,763,846})dc.DrawLine(gridPen,new Point(0,y),new Point(1600,y));
        for(int i=0;i<52;i++){
            var x=(i*307+91)%1600;var y=(i*179+37)%820;
            dc.DrawEllipse(Ink("#C4D8FF",(i%4==0?.48:.18)*intensity),null,new Point(x,y),i%4==0?1.7:.9,i%4==0?1.7:.9);
        }
        // Keep the title area quiet while retaining the light around its edges.
        Glow(dc,new Point(760,410),520,285,"#080E20",IsHome?.68:.38);
        var vignette=new RadialGradientBrush{Center=new Point(.5,.43),GradientOrigin=new Point(.5,.43),RadiusX=.72,RadiusY=.82,GradientStops=new GradientStopCollection{new(Colors.Transparent,0),new(Color.FromArgb(0,3,7,17),.5),new(Color.FromArgb(190,3,7,17),1)}};vignette.Freeze();
        dc.DrawRectangle(vignette,null,new Rect(0,0,1600,900));dc.Pop();
    }
}
