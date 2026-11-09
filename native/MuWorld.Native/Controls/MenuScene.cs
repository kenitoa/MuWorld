using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace MuWorld.Native.Controls;

public sealed class MenuBackdrop : Grid
{
    readonly MenuScenery scenery=new();
    readonly RhythmStage stage=new(){Visibility=Visibility.Collapsed};
    readonly Viewport3D viewport;
    readonly List<AnimationClock> clocks=[];
    bool home,motionEnabled=true;
    public bool MotionEnabled {get=>motionEnabled;set{motionEnabled=value;UpdateMotion();}}
    public bool IsHome {get=>home;set{home=value;scenery.IsHome=value;}}
    internal bool MotionPaused {get;private set;}=true;
    public void SetStage(bool enabled,string accent){stage.Visibility=enabled?Visibility.Visible:Visibility.Collapsed;viewport.Visibility=enabled?Visibility.Collapsed:Visibility.Visible;stage.Accent=accent;stage.MotionEnabled=MotionEnabled;}
    public void SetBeat(double beat){stage.MotionEnabled=MotionEnabled;stage.Beat=beat;}
    public MenuBackdrop()
    {
        IsHitTestVisible=false;ClipToBounds=true;Children.Add(scenery);
        viewport=new Viewport3D{ClipToBounds=true,IsHitTestVisible=false,Opacity=.78,Camera=new PerspectiveCamera(new Point3D(0,0,9),new Vector3D(0,0,-1),new Vector3D(0,1,0),48)};
        var scene=new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(45,53,88)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(152,209,255),new Vector3D(-2,-2,-3)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(163,119,248),new Vector3D(2,1,-1)));
        var orbit=new Model3DGroup();
        string[] colors=["#83CFFF","#A99BFF","#5788ED"];
        for(int i=0;i<3;i++){
            var ring=new GeometryModel3D(Torus(1.5+i*.24,.024-i*.003),Material(colors[i],true));ring.BackMaterial=ring.Material;
            var transform=new Transform3DGroup();transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1,0,0),42+i*29)));
            var spin=new AxisAngleRotation3D(new Vector3D(.2,1,.35),i*63);transform.Children.Add(new RotateTransform3D(spin));ring.Transform=transform;Spin(spin,i*63,i*63+(i%2==0?360:-360),32+i*9);orbit.Children.Add(ring);
        }
        var core=new GeometryModel3D(Sphere(.55),Material("#91B7EC",false));
        var coreSpin=new AxisAngleRotation3D(new Vector3D(.4,1,.2),0);core.Transform=new RotateTransform3D(coreSpin);Spin(coreSpin,0,360,42);orbit.Children.Add(core);
        // Satellites make the front/back depth and orbital movement visible.
        for(int i=0;i<3;i++){
            var satellite=new GeometryModel3D(Sphere(.055+i*.012),Material(colors[i],true));
            var transform=new Transform3DGroup();transform.Children.Add(new TranslateTransform3D(1.5+i*.24,0,0));
            var spin=new AxisAngleRotation3D(new Vector3D(.35,1,.45),i*120);transform.Children.Add(new RotateTransform3D(spin));satellite.Transform=transform;Spin(spin,i*120,i*120+360,22+i*8);orbit.Children.Add(satellite);
        }
        var position=new Transform3DGroup();position.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),-20)));
        var drift=new TranslateTransform3D(2.6,.25,-1);position.Children.Add(drift);orbit.Transform=position;
        Animate(drift,TranslateTransform3D.OffsetYProperty,new DoubleAnimation(.12,.42,TimeSpan.FromSeconds(7)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
        scene.Children.Add(orbit);viewport.Children.Add(new ModelVisual3D{Content=scene});Children.Add(viewport);Children.Add(stage);
        Loaded+=(_,_)=>UpdateMotion();Unloaded+=(_,_)=>PauseMotion();IsVisibleChanged+=(_,_)=>UpdateMotion();
        PauseMotion();
    }
    void Spin(AxisAngleRotation3D rotation,double from,double to,double seconds)=>Animate(rotation,AxisAngleRotation3D.AngleProperty,new DoubleAnimation(from,to,TimeSpan.FromSeconds(seconds)){RepeatBehavior=RepeatBehavior.Forever});
    void Animate(Animatable target,DependencyProperty property,DoubleAnimation animation){var clock=(AnimationClock)animation.CreateClock(true);target.ApplyAnimationClock(property,clock);clocks.Add(clock);}
    void PauseMotion(){foreach(var clock in clocks)clock.Controller!.Pause();MotionPaused=true;}
    void UpdateMotion(){if(!IsLoaded||!IsVisible||!MotionEnabled){PauseMotion();return;}foreach(var clock in clocks)clock.Controller!.Resume();MotionPaused=false;}
    static Material Material(string color,bool light)
    {
        var brush=Ui.Brush(color);var group=new MaterialGroup();group.Children.Add(new DiffuseMaterial(brush));group.Children.Add(new SpecularMaterial(Ui.Brush("#D4E8FF"),75));
        if(light)group.Children.Add(new EmissiveMaterial(new SolidColorBrush(brush.Color){Opacity=.22}));group.Freeze();return group;
    }
    static MeshGeometry3D Torus(double radius,double thickness)
    {
        const int segments=80,sides=8;var mesh=new MeshGeometry3D();
        for(int i=0;i<=segments;i++){var u=i*Math.Tau/segments;for(int j=0;j<=sides;j++){var v=j*Math.Tau/sides;var c=Math.Cos(v);mesh.Positions.Add(new Point3D((radius+thickness*c)*Math.Cos(u),thickness*Math.Sin(v),(radius+thickness*c)*Math.Sin(u)));mesh.Normals.Add(new Vector3D(c*Math.Cos(u),Math.Sin(v),c*Math.Sin(u)));}}
        for(int i=0;i<segments;i++)for(int j=0;j<sides;j++){int a=i*(sides+1)+j,b=a+sides+1;mesh.TriangleIndices.Add(a);mesh.TriangleIndices.Add(b);mesh.TriangleIndices.Add(a+1);mesh.TriangleIndices.Add(a+1);mesh.TriangleIndices.Add(b);mesh.TriangleIndices.Add(b+1);}mesh.Freeze();return mesh;
    }
    static MeshGeometry3D Sphere(double radius)
    {
        const int bands=16,segments=32;var mesh=new MeshGeometry3D();
        for(int i=0;i<=bands;i++){var v=Math.PI*i/bands;for(int j=0;j<=segments;j++){var u=Math.Tau*j/segments;var normal=new Vector3D(Math.Sin(v)*Math.Cos(u),Math.Cos(v),Math.Sin(v)*Math.Sin(u));mesh.Positions.Add(new Point3D(normal.X*radius,normal.Y*radius,normal.Z*radius));mesh.Normals.Add(normal);}}
        for(int i=0;i<bands;i++)for(int j=0;j<segments;j++){int a=i*(segments+1)+j,b=a+segments+1;mesh.TriangleIndices.Add(a);mesh.TriangleIndices.Add(a+1);mesh.TriangleIndices.Add(b);mesh.TriangleIndices.Add(a+1);mesh.TriangleIndices.Add(b+1);mesh.TriangleIndices.Add(b);}mesh.Freeze();return mesh;
    }
}
