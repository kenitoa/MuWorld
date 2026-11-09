using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MuWorld.Native.Audio;
using MuWorld.Native.Core;

namespace MuWorld.Native;
public partial class MainWindow : Window
{
    readonly LocalStore store;
    readonly ContentLibrary content = new();
    readonly NativeAudio audio = new();
    readonly RawKeyboard keyboard = new();
    readonly ConcurrentQueue<RawKeyEvent> keyQueue = new();
    readonly Grid root = new();
    readonly MuWorld.Native.Controls.MenuBackdrop backdrop = new();
    readonly ContentControl page = new();
    readonly Grid shell = new();
    readonly StackPanel nav = new();
    FrameworkElement? menuHeader;
    readonly TextBlock toast = Ui.Text("",13,Ui.Lime);
    readonly string[] args;
    Song selected;
    string difficulty="normal", currentPage="home",search="";
    bool onlyFavorites,starting,closed;
    int practiceRepeats=1,repeatGeneration;
    int bindingLane=-1;
    public MainWindow(string[] arguments)
    {
        args=arguments;
        var testDir=args.Contains("--capture") || args.Contains("--smoke") ? Path.Combine(Path.GetTempPath(),"MuWorldNative-QA") : null;
        store=new LocalStore(testDir);selected=content.Songs[0];
        Title="MuWorld · Native rhythm studio"; Width=Math.Min(1500,SystemParameters.WorkArea.Width-20);Height=Math.Min(920,SystemParameters.WorkArea.Height-20);MinWidth=1100;MinHeight=720;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=Ui.Brush(Ui.Bg);Foreground=Ui.Brush(Ui.TextColor);root.Background=Background;
        FontFamily=new FontFamily("pack://application:,,,/MuWorld;component/Assets/Fonts/#Pretendard, Segoe UI, Malgun Gothic");FontSize=14;
        try { Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/icon.ico")); } catch { }
        Content=root;root.Children.Add(backdrop);BuildShell();Navigate("home");
        SourceInitialized+=(_,_)=>{var handle=new WindowInteropHelper(this).Handle;var dark=1;try{DwmSetWindowAttribute(handle,20,ref dark,sizeof(int));}catch{}keyboard.KeyChanged+=e=>keyQueue.Enqueue(e);keyboard.Start(handle);};
        Loaded+=async(_,_)=>{CompositionTarget.Rendering+=OnFrame;if(args.Contains("--capture")||args.Contains("--smoke"))await RunSmokeAsync();else {try{await audio.InitializeAsync();}catch(Exception ex){Notify("오디오 초기화: "+ex.Message);}if(store.LoadWarning!=null)Notify(store.LoadWarning);}};
        Deactivated+=(_,_)=>{if(args.Contains("--smoke")||args.Contains("--capture"))return;if(engine!=null&&!paused&&!finishing)PauseGame();if(calibrating)CancelCalibration("창이 비활성화되어 보정을 중단했습니다.");};
        PreviewKeyDown+=OnWindowKey;
        audio.Faulted+=message=>Dispatcher.BeginInvoke(()=>{StopMenuPreview();if(engine!=null)FinishGame(false);if(calibrating||calibrationPreparing){CancelCalibration();Navigate("settings");}Notify("오디오 재생을 중단했습니다. 장치를 확인한 뒤 다시 시작해 주세요. "+message);});
        keyboard.Faulted+=message=>Dispatcher.BeginInvoke(()=>{if(engine!=null)FinishGame(false);if(calibrating||calibrationPreparing)CancelCalibration();Notify("키보드 입력을 시작하지 못했습니다. 앱을 다시 실행해 주세요. "+message);});
        Closed+=(_,_)=>{preciseSaveTimer?.Stop();closed=true;CompositionTarget.Rendering-=OnFrame;keyboard.Dispose();audio.Dispose();try{store.Save();}catch{}};
    }
    void BuildShell()
    {
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(132)});shell.RowDefinitions.Add(new RowDefinition());shell.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.Children.Add(shell);
        var homeButton=Ui.Button("",()=>Navigate("home"));homeButton.Content=new MuWorld.Native.Controls.BrandMark{Width=96,Height=26};homeButton.Background=Brushes.Transparent;homeButton.BorderThickness=new Thickness(0);homeButton.Padding=new Thickness(0);
        var primary=Ui.Columns([130,-1,100],homeButton,nav,Ui.Button("setting",()=>Navigate("settings")));var header=Ui.Stack(primary,Ui.Gap(12),subnav);
        menuHeader=header;nav.Orientation=Orientation.Horizontal;nav.HorizontalAlignment=HorizontalAlignment.Center;header.Margin=new Thickness(32,18,32,12);shell.Children.Add(header);
        Grid.SetRow(page,1);shell.Children.Add(page);toast.Margin=new Thickness(32,8,32,12);Grid.SetRow(toast,2);shell.Children.Add(toast);
    }
    void Navigate(string name)
    {
        if(name!="music")StopMenuPreview();
        FlushPreciseSettings();
        repeatGeneration++;
        if(calibrating||calibrationPreparing)CancelCalibration();
        if(name!="settings"&&bindingLane>=0){bindingLane=-1;Notify("");}
        if(name=="settings"&&currentPage!="settings")settingsReturnPage=currentPage;
        currentPage=name;RenderNavigation();
        bool isHome=name=="home";backdrop.IsHome=isHome;backdrop.MotionEnabled=store.Settings.MenuMotion;backdrop.SetStage(name=="music",DifficultyColor(difficulty));backdrop.Opacity=isHome?1:name=="music"?.9:.24;bool quietHeader=isHome||name=="settings";if(menuHeader!=null)menuHeader.Visibility=quietHeader?Visibility.Collapsed:Visibility.Visible;shell.RowDefinitions[0].Height=new GridLength(quietHeader?0:132);toast.Visibility=isHome?Visibility.Collapsed:Visibility.Visible;
        var body=name switch {"home"=>HomePage(),"challenge"=>ChallengePage(),"guide"=>GuidePage(),"practice"=>PracticePage(),"records"=>RecordsPage(),"arcade"=>ArcadePage(),"settings"=>SettingsPage(),_=>SongSelectPage()};
        body.Margin=new Thickness(34,12,34,20);body.LayoutTransform=new ScaleTransform(store.Settings.UiScale/100,store.Settings.UiScale/100);page.Content=isHome||name=="music"?body:new ScrollViewer{Content=body};
    }
    void RenderNavigation()
    {
        nav.Children.Clear();foreach(var (id,title) in new[]{("music","MUSIC"),("arcade","ARCADE"),("practice","PRACTICE"),("challenge","CHALLENGE"),("guide","GUIDE"),("records","RECORD")}) {
            var b=Ui.Button(title,()=>Navigate(id));b.Background=System.Windows.Media.Brushes.Transparent;b.Foreground=Ui.Brush(id==currentPage?Ui.Lime:Ui.Muted);b.FontWeight=id==currentPage?FontWeights.SemiBold:FontWeights.Normal;b.Margin=new Thickness(0,0,8,0);b.Padding=new Thickness(14,12,14,12);b.BorderThickness=new Thickness(0);nav.Children.Add(b);
        }
        RenderSubNavigation();
    }
    void Notify(string text){toast.Text=text;}
    void SaveSettings(){try{store.Save();audio.Volume=store.Settings.Volume;audio.EffectVolume=store.Settings.EffectVolume;}catch(Exception ex){Notify("설정을 저장하지 못했습니다. "+ex.Message);}}
    void OnWindowKey(object sender,KeyEventArgs e)
    {
        var key=e.Key==Key.System?e.SystemKey:e.Key;
        if(bindingLane>=0){e.Handled=true;if(key==Key.Escape){bindingLane=-1;Navigate("settings");return;}var vk=KeyInterop.VirtualKeyFromKey(key);if(key is Key.Escape or Key.F11 or Key.Tab || store.Settings.Keys.Where((_,i)=>i!=bindingLane).Contains(vk)){Notify("다른 레인과 겹치지 않는 키를 선택해 주세요.");return;}store.Settings.Keys[bindingLane]=vk;bindingLane=-1;SaveSettings();Navigate("settings");return;}
        if(key==Key.F11){WindowStyle=WindowStyle==WindowStyle.None?WindowStyle.SingleBorderWindow:WindowStyle.None;WindowState=WindowStyle==WindowStyle.None?WindowState.Maximized:WindowState.Normal;e.Handled=true;}
        if(key==Key.Escape){if(calibrating||calibrationPreparing){CancelCalibration();Navigate("settings");}else if(engine!=null){if(paused)_=ResumeGame();else PauseGame();}e.Handled=true;}
        if(engine==null&&!starting&&currentPage=="music"&&Keyboard.FocusedElement is not TextBox){
            var songs=MenuRules.Songs(content.Songs,store.Records,store.Favorites,musicFilter,difficulty,search);
            if(key is Key.Up or Key.Down or Key.Left or Key.Right){if(songs.Count>0){var index=songs.FindIndex(s=>s.Id==selected.Id);selected=songs[(Math.Max(0,index)+(key is Key.Down or Key.Right?1:songs.Count-1))%songs.Count];audio.MenuSound();Navigate("music");}e.Handled=true;}
            if(key==Key.Enter){if(songs.Any(s=>s.Id==selected.Id))_=StartGame(selected,content.GetChart(selected.Id,difficulty));e.Handled=true;}
        }
        if(engine!=null&&store.Settings.Keys.Contains(KeyInterop.VirtualKeyFromKey(key)))e.Handled=true;
    }
    string KeyName(int lane)=>KeyInterop.KeyFromVirtualKey(store.Settings.Keys[lane]).ToString();
    FrameworkElement Heading(string eyebrow,string title,string description)=>Ui.Stack(Ui.Label(eyebrow),Ui.Gap(10),Ui.Text(title,36,Ui.TextColor,true),Ui.Gap(9),Ui.Text(description,14,Ui.Muted),Ui.Gap(32));
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
}
