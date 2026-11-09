using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MuWorld.Native.Controls;
using MuWorld.Native.Core;

namespace MuWorld.Native;
public partial class MainWindow
{
    FrameworkElement HomePage()
    {
        var title=new BrandMark{Width=540,Height=126,HorizontalAlignment=HorizontalAlignment.Center};
        var menus=Ui.Row();menus.HorizontalAlignment=HorizontalAlignment.Center;
        foreach(var (label,target) in new[]{("SETTINGS","settings"),("PLAY  →","music"),("RECORDS","records")}){
            var button=Ui.Button(label,()=>Navigate(target));button.FontSize=20;button.MinWidth=145;button.Padding=new Thickness(24,16,24,16);button.Margin=new Thickness(8,0,8,0);button.Background=System.Windows.Media.Brushes.Transparent;button.BorderThickness=new Thickness(0);menus.Children.Add(button);
        }
        var tagline=Ui.Text("FOUR KEYS. YOUR UNIVERSE.",12,Ui.Lime,true);tagline.HorizontalAlignment=HorizontalAlignment.Center;
        var center=Ui.Stack(title,Ui.Gap(18),tagline,Ui.Gap(30),menus);center.HorizontalAlignment=HorizontalAlignment.Center;center.VerticalAlignment=VerticalAlignment.Center;
        var layout=new Grid();layout.Children.Add(center);return layout;
    }
    static string DifficultyColor(string id)=>id switch {"easy"=>"#74E8C2","hard"=>"#FF8AAE",_=>"#8AB4FF"};
    static Border StagePanel(UIElement child,string accent,double padding=24)=>new(){Child=child,Padding=new Thickness(padding),Background=Ui.Brush("#DC101724"),BorderBrush=Ui.Brush(accent),BorderThickness=new Thickness(1,1,1,3),CornerRadius=new CornerRadius(8)};
    static void Reveal(FrameworkElement element,bool motion)
    {
        if(!motion)return;
        element.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(260)));
        var transform=new TranslateTransform(0,12);element.RenderTransform=transform;
        transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(12,0,TimeSpan.FromMilliseconds(320)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    FrameworkElement SongSelectPage()
    {
        search="";
        var songs=MenuRules.Songs(content.Songs,store.Records,store.Favorites,musicFilter,difficulty,search);
        var layout=new Grid();
        if(songs.Count==0){
            StopMenuPreview();
            var empty=Ui.Stack(Ui.Text("조건에 맞는 곡이 없어요.",20,Ui.Muted),Ui.Gap(24),Ui.Button("전체 음악",()=>{musicFilter="all";Navigate("music");}));empty.HorizontalAlignment=HorizontalAlignment.Center;empty.VerticalAlignment=VerticalAlignment.Center;layout.Children.Add(empty);return layout;
        }
        if(!songs.Any(song=>song.Id==selected.Id))selected=songs[0];
        var accent=DifficultyColor(difficulty);backdrop.SetStage(true,accent);
        var chart=content.GetChart(selected.Id,difficulty);
        var runs=store.Records.Where(r=>r.SongId==selected.Id&&r.ChartId==chart.Id&&r.Completed&&!r.Interrupted&&r.Mode=="standard"&&r.Rate==1&&r.Settings.WindowScale==1).ToList();
        var best=runs.OrderByDescending(r=>r.Summary.Accuracy).FirstOrDefault();
        var fullCombo=runs.Any(MenuRules.FullCombo);
        var compact=ActualWidth/(store.Settings.UiScale/100)<1250;

        var trackList=Ui.Stack(Ui.Label("TRACK LIBRARY"),Ui.Gap(8),Ui.Text($"{songs.Count:00} ORIGINAL TRACKS",12,accent,true),Ui.Gap(16));
        foreach(var song in songs){
            var active=song.Id==selected.Id;
            var past=store.Records.Where(r=>r.SongId==song.Id&&r.Difficulty==difficulty&&r.Completed&&!r.Interrupted&&r.Mode=="standard").ToList();
            var status=past.Any(MenuRules.FullCombo)?"FULL COMBO":past.Count>0?"PLAYED":"UNPLAYED";
            var trackName=Ui.Text(song.Title,compact?16:active?20:17,active?Ui.TextColor:Ui.Muted,true);trackName.TextWrapping=TextWrapping.NoWrap;trackName.TextTrimming=TextTrimming.CharacterEllipsis;
            var trackMeta=Ui.Text($"{song.Bpm} BPM  ·  {status}",10,active?accent:Ui.Dim);trackMeta.TextWrapping=TextWrapping.NoWrap;trackMeta.TextTrimming=TextTrimming.CharacterEllipsis;
            var info=Ui.Stack(trackName,Ui.Gap(7),trackMeta);
            var level=Ui.Text(song.Level.GetValueOrDefault(difficulty).ToString("00"),compact?21:25,active?accent:Ui.Dim,true);level.HorizontalAlignment=HorizontalAlignment.Right;
            var artSize=compact?32:44;
            var row=Ui.Columns([artSize,compact?8:12,-1,compact?28:35],new AlbumArtwork{Song=song,Width=artSize,Height=artSize},new Border(),info,level);
            var button=Ui.Button("",()=>{if(selected.Id!=song.Id){selected=song;audio.MenuSound();Navigate("music");}});
            button.Content=row;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Padding=new Thickness(12,10,12,10);button.Margin=new Thickness(0,0,0,7);
            button.Background=Ui.Brush(active?"#26344F":"#111927");button.BorderBrush=Ui.Brush(active?accent:"#263044");button.BorderThickness=new Thickness(active?3:1,1,1,1);trackList.Children.Add(button);
            if(active)button.Loaded+=(_,_)=>button.BringIntoView();
        }
        var listScroll=new ScrollViewer{Content=trackList,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var library=StagePanel(listScroll,"#2D3B55",18);

        var cover=new AlbumArtwork{Song=selected,Width=300,Height=300,HorizontalAlignment=HorizontalAlignment.Center};
        var artFrame=StagePanel(cover,accent,8);artFrame.HorizontalAlignment=HorizontalAlignment.Center;
        var favorite=Ui.Button(store.Favorites.Contains(selected.Id)?"♥":"♡",()=>{if(!store.Favorites.Add(selected.Id))store.Favorites.Remove(selected.Id);store.Save();Navigate("music");});favorite.ToolTip="즐겨찾기";favorite.Background=Brushes.Transparent;favorite.BorderThickness=new Thickness(0);favorite.FontSize=22;favorite.Padding=new Thickness(12,0,0,0);
        var songTitle=Ui.Row(Ui.Text(selected.Title,38,Ui.TextColor,true),favorite);songTitle.HorizontalAlignment=HorizontalAlignment.Center;
        var metadata=Ui.Text($"{selected.Artist}  /  {selected.Genre}  ·  {selected.Bpm} BPM",12,Ui.Muted);metadata.HorizontalAlignment=HorizontalAlignment.Center;
        previewStatus=Ui.Text("●  PREVIEW LOADING",10,accent,true);previewStatus.HorizontalAlignment=HorizontalAlignment.Center;
        var previewButton=Ui.Button(previewMuted?"미리듣기 켜기":"미리듣기 끄기",()=>{previewMuted=!previewMuted;if(previewMuted)StopMenuPreview();Navigate("music");});previewButton.FontSize=10;previewButton.Padding=new Thickness(10,5,10,5);previewButton.Background=Brushes.Transparent;previewButton.BorderThickness=new Thickness(0);previewButton.HorizontalAlignment=HorizontalAlignment.Center;
        var center=Ui.Stack(previewStatus,Ui.Gap(16),artFrame,Ui.Gap(22),songTitle,Ui.Gap(9),metadata,Ui.Gap(12),previewButton);
        center.VerticalAlignment=VerticalAlignment.Center;
        var hero=new Viewbox{Child=center,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(12)};

        var levels=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        foreach(var id in new[]{"easy","normal","hard"}){
            var color=DifficultyColor(id);var active=id==difficulty;
            var label=Ui.Text(id.ToUpper(),10,active?color:Ui.Dim,true);label.HorizontalAlignment=HorizontalAlignment.Center;
            var number=Ui.Text(selected.Level.GetValueOrDefault(id).ToString("00"),34,active?color:Ui.Muted,true);number.HorizontalAlignment=HorizontalAlignment.Center;
            var button=Ui.Button("",()=>{difficulty=id;audio.MenuSound();Navigate("music");});button.Content=Ui.Stack(label,Ui.Gap(6),number);button.Padding=new Thickness(5,13,5,13);button.Margin=new Thickness(0,0,6,0);button.Background=Ui.Brush(active?"#283349":"#151E2C");button.BorderBrush=Ui.Brush(active?color:"#303A4D");button.BorderThickness=new Thickness(1,1,1,active?4:1);levels.Children.Add(button);
        }
        var statusText=fullCombo?"◆ FULL COMBO":best!=null?"✓ STAGE CLEAR":"◇ NEW CHALLENGE";
        var details=Ui.Stack(Ui.Label("SELECT DIFFICULTY"),Ui.Gap(14),levels,Ui.Gap(22),Ui.Text(statusText,13,accent,true),Ui.Gap(18),Ui.Metric("PERSONAL BEST",best!=null?$"{best.Summary.Accuracy:0.00}%":"—","일반 · 100% 속도",accent),Ui.Gap(18),Ui.Columns([-1,-1],Ui.Metric("MAX COMBO",runs.Count>0?runs.Max(r=>r.Summary.MaxCombo).ToString():"—"),Ui.Metric("NOTES",chart.Notes.Count.ToString())),Ui.Gap(18),Ui.Text($"{Ui.Time(selected.DurationSec)}  DURATION   /   4 KEYS",11,Ui.Muted),Ui.Gap(22));
        var start=Ui.Button("PLAY TRACK    →",()=>_=StartGame(selected,chart),true);start.FontSize=17;start.Padding=new Thickness(14,18,14,18);start.Background=Ui.Brush(accent);start.BorderBrush=Ui.Brush(accent);details.Children.Add(start);details.Children.Add(Ui.Gap(12));details.Children.Add(Ui.Text("↑ ↓  곡 선택    ENTER  시작",10,Ui.Dim));
        details.Width=320;
        var right=StagePanel(new Viewbox{Child=details,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,VerticalAlignment=VerticalAlignment.Center},accent,22);
        layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(48)});layout.RowDefinitions.Add(new RowDefinition());layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(30)});
        var heading=Ui.Columns([-1,-1],Ui.Text("SELECT YOUR NEXT STAGE",15,Ui.TextColor,true),Ui.Text($"{songs.FindIndex(s=>s.Id==selected.Id)+1:00} / {songs.Count:00}   ·   {difficulty.ToUpper()} SERIES",11,accent,true));((TextBlock)heading.Children[1]).HorizontalAlignment=HorizontalAlignment.Right;layout.Children.Add(heading);
        var columns=Ui.Columns([-1,22,-1.35,22,-1],library,new Border(),hero,new Border(),right);Grid.SetRow(columns,1);layout.Children.Add(columns);
        var footer=Ui.Text("MUWORLD ORIGINALS     /     FIND YOUR FLOW. CHASE YOUR BEST.",10,Ui.Dim);footer.VerticalAlignment=VerticalAlignment.Bottom;Grid.SetRow(footer,2);layout.Children.Add(footer);
        Reveal(hero,store.Settings.MenuMotion);QueueMenuPreview();return layout;
    }
    void StepSong(int direction)
    {
        var songs=MenuRules.Songs(content.Songs,store.Records,store.Favorites,musicFilter,difficulty,search);if(songs.Count==0)return;
        var index=songs.FindIndex(song=>song.Id==selected.Id);selected=songs[(Math.Max(0,index)+direction+songs.Count)%songs.Count];Navigate("music");
    }
    void ShowResult(PlayRecord record,bool replay=false)
    {
        StopMenuPreview();currentPage="records";RenderNavigation();
        var s=record.Summary;var song=content.Songs.FirstOrDefault(t=>t.Id==record.SongId);var accent=DifficultyColor(record.Difficulty);
        backdrop.SetStage(true,accent);backdrop.Opacity=.8;
        var previous=Analytics.CompareRuns(store.Records.Where(r=>r.Id!=record.Id&&r.CreatedAt<=record.CreatedAt).Append(record)).FirstOrDefault(g=>g.Any(r=>r.Id==record.Id))?.Where(r=>r.Id!=record.Id).OrderByDescending(r=>r.Summary.Accuracy).FirstOrDefault();
        var eligible=record.Mode=="standard"&&record.Completed&&!record.Interrupted;
        var newBest=eligible&&!replay&&(previous==null||s.Accuracy>previous.Summary.Accuracy);
        var fullCombo=MenuRules.FullCombo(record);
        var grade=!record.Completed?"—":s.Accuracy>=99?"SS":s.Accuracy>=95?"S":s.Accuracy>=90?"A":s.Accuracy>=80?"B":"C";
        var status=fullCombo?"FULL COMBO":record.Completed?"STAGE CLEAR":"SESSION ENDED";
        var title=Ui.Stack(Ui.Label(replay?"REPLAY RESULT":"TRACK COMPLETE / RESULT"),Ui.Gap(10),Ui.Text(status,36,fullCombo?"#74E8C2":Ui.TextColor,true),Ui.Gap(8),Ui.Text($"{song?.Title??record.ChartId}  /  {record.Difficulty.ToUpper()}  /  {ModeName(record.Mode)} · {record.Rate*100:0}%",14,Ui.Muted),Ui.Gap(25));
        var rank=Ui.Text(grade,120,accent,true);rank.HorizontalAlignment=HorizontalAlignment.Center;
        var rankLabel=Ui.Text("PERFORMANCE RANK",10,Ui.Dim,true);rankLabel.HorizontalAlignment=HorizontalAlignment.Center;
        var badge=Ui.Text(fullCombo?(newBest?"◆ FULL COMBO  /  ↑ NEW BEST":"◆ EVERY NOTE. ONE FLOW."):newBest?"↑ NEW PERSONAL BEST":"KEEP THE RHYTHM",12,fullCombo?"#74E8C2":accent,true);badge.HorizontalAlignment=HorizontalAlignment.Center;
        var rankPanel=Ui.Stack(rankLabel,rank,Ui.Gap(8),badge,Ui.Gap(20));rankPanel.VerticalAlignment=VerticalAlignment.Center;
        var metrics=Ui.Stack(Ui.Metric("ACCURACY",$"{s.Accuracy:0.00}%","",accent),Ui.Gap(10),Ui.Columns([-1,-1],Ui.Metric("MAX COMBO",s.MaxCombo.ToString()),Ui.Metric("SCORE",s.Score.ToString("N0"))),Ui.Gap(18));
        var delta=previous==null?(eligible?"첫 비교 기록을 남겼어요.":"완료한 일반 플레이에서 최고 기록을 비교해요."):$"이전 최고 {previous.Summary.Accuracy:0.00}%   →   {(s.Accuracy-previous.Summary.Accuracy):+0.00;-0.00;0.00}%p";
        metrics.Children.Add(Ui.Text(delta,14,newBest?"#74E8C2":Ui.Muted,true));
        if(record.Interrupted)metrics.Children.Add(Ui.Margin(Ui.Text("일시정지 / 중단 포함",11,Ui.Dim),0,10));
        if(record.Environment.TryGetValue("challenge",out var target))metrics.Children.Add(Ui.Margin(Ui.Text(MenuRules.ChallengePassed(target,record)?"◆ CHALLENGE COMPLETE":"CHALLENGE · 다음 판에 다시 도전하세요",14,accent,true),0,12));
        var result=StagePanel(Ui.Columns([-1,32,-1.7],rankPanel,new Border(),metrics),accent,30);
        var judgments=new System.Windows.Controls.Primitives.UniformGrid{Columns=5};
        foreach(var g in new[]{"PERFECT","GREAT","GOOD","BAD","MISS"}){
            var color=g=="MISS"?"#FF8AAE":g=="PERFECT"?"#74E8C2":Ui.Muted;
            judgments.Children.Add(StagePanel(Ui.Stack(Ui.Text(g,10,color,true),Ui.Gap(8),Ui.Text(s.Counts.GetValueOrDefault(g).ToString("N0"),26,color,true)),"#2D3B55",14));
        }
        var actions=Ui.Columns([-1,14,-1,14,-1],Ui.Button("RETRY TRACK    ↻",()=>ReplayChart(record,false),true),new Border(),Ui.Button("NEXT TRACK    →",()=>Navigate("music")),new Border(),Ui.Button("상세 기록 보기",()=>ShowAnalysis(record,replay)));
        var body=Ui.Stack(title,result,Ui.Gap(14),judgments,Ui.Gap(22),actions);body.Width=1100;
        page.Content=new Viewbox{Child=body,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(34,12,34,22)};Reveal(body,store.Settings.MenuMotion);
        if(newBest||fullCombo){
            if(store.Settings.MenuMotion){
                rank.RenderTransformOrigin=new Point(.5,.5);var scale=new ScaleTransform(.65,.65);rank.RenderTransform=scale;
                var pop=new DoubleAnimation(.65,1,TimeSpan.FromMilliseconds(650)){EasingFunction=new BackEase{Amplitude=.25,EasingMode=EasingMode.EaseOut}};
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,pop);scale.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
                var flash=new Border{Background=Ui.Brush(fullCombo?"#74E8C2":accent),IsHitTestVisible=false};Grid.SetRowSpan(flash,3);shell.Children.Add(flash);
                var fade=new DoubleAnimation(.16,0,TimeSpan.FromMilliseconds(850));fade.Completed+=(_,_)=>shell.Children.Remove(flash);flash.BeginAnimation(OpacityProperty,fade);
            }
            if(!replay)audio.MenuSound(true);
        }
    }
}
