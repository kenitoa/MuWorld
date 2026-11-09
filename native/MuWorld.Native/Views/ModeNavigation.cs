using System.Windows;
using System.Windows.Controls;
using MuWorld.Native.Core;

namespace MuWorld.Native;
public partial class MainWindow
{
    readonly System.Windows.Controls.Primitives.UniformGrid subnav=new(){Columns=6};
    string musicFilter="all",arcadeFilter="all",practicePreset="custom",recordFilter="all",guideTab="overview",challengeTab="clear";
    string? pendingChallenge,runChallenge;
    static readonly (string Id,string Label)[] MusicTabs=[("all","전체"),("favorites","즐겨찾기"),("recent","최근 플레이"),("unplayed","미플레이"),("combo","풀콤보 도전"),("random","랜덤 ↻")];
    static readonly (string Id,string Label)[] ArcadeTabs=[("all","전체"),("echo","에코 메모리"),("silence","사일런트 스텝"),("workshop","리듬 공방"),("guard","펄스 가드"),("route","비트 루트")];
    static readonly (string Id,string Label)[] PracticeTabs=[("custom","직접 설정"),("slow","느리게 익히기"),("repeat","구간 반복"),("precision","정밀 판정"),("step","속도 올리기"),("patterns","패턴 연습")];
    static readonly (string Id,string Label)[] ChallengeTabs=[("clear","첫 완주"),("accuracy90","정확도 90%"),("accuracy95","정확도 95%"),("combo50","50 콤보"),("fullcombo","풀콤보"),("hard","HARD 완주")];
    static readonly (string Id,string Label)[] GuideTabs=[("overview","처음 시작"),("tap","한 키 탭"),("alternate","좌우 교대"),("chord","동시치기"),("hold","길게 누르기"),("calibration","타이밍 보정")];
    static readonly (string Id,string Label)[] RecordTabs=[("all","전체 기록"),("standard","일반 플레이"),("practice","연습"),("arcade","아케이드"),("challenge","도전 기록"),("fullcombo","풀콤보")];
    void RenderSubNavigation()
    {
        subnav.Children.Clear();var (tabs,value)=currentPage switch {
            "music"=>(MusicTabs,musicFilter),"arcade"=>(ArcadeTabs,arcadeFilter),"practice"=>(PracticeTabs,practicePreset),
            "challenge"=>(ChallengeTabs,challengeTab),"guide"=>(GuideTabs,guideTab),"records"=>(RecordTabs,recordFilter),_ => (Array.Empty<(string Id,string Label)>(),"")
        };
        subnav.Visibility=tabs.Length==0?Visibility.Collapsed:Visibility.Visible;
        foreach(var (id,label) in tabs){var b=Ui.Button(label,()=>SelectSubMenu(id));b.FontSize=12;b.Padding=new Thickness(8,9,8,9);b.Margin=new Thickness(3,0,3,0);b.Background=id==value?Ui.Brush("#25344D"):System.Windows.Media.Brushes.Transparent;b.Foreground=Ui.Brush(id==value?Ui.Lime:Ui.Muted);b.BorderThickness=new Thickness(0);subnav.Children.Add(b);}
    }
    void SelectSubMenu(string id)
    {
        switch(currentPage){
            case "music":musicFilter=id;if(id=="random"){var songs=MenuRules.Songs(content.Songs,store.Records,store.Favorites,"all",difficulty,search);if(songs.Count>1)songs=songs.Where(s=>s.Id!=selected.Id).ToList();if(songs.Count>0)selected=songs[Random.Shared.Next(songs.Count)];}break;
            case "arcade":arcadeFilter=id;break;
            case "practice":ApplyPracticePreset(id);break;
            case "challenge":challengeTab=id;break;
            case "guide":guideTab=id;break;
            case "records":recordFilter=id;break;
        }Navigate(currentPage);
    }
    void ApplyPracticePreset(string id)
    {
        practicePreset=id;if(id is "custom" or "patterns")return;
        var s=store.Settings;s.WindowScale=id=="precision"?.25m:1m;s.AutoStep=id=="step";s.Metronome=true;practiceRepeats=id is "repeat" or "step"?3:1;
        s.PracticeRate=id=="slow"?.6m:id=="precision"?1m:.8m;s.PracticeFromSec=0;s.PracticeToSec=Math.Min(selected.DurationSec,id=="repeat"?15:selected.DurationSec);SaveSettings();
    }
    IEnumerable<PlayRecord> FilteredRecords() => store.Records.Where(r=>recordFilter switch {
        "standard"=>r.Mode=="standard"&&!r.Environment.ContainsKey("challenge"),"practice"=>r.Mode=="practice","arcade"=>r.Mode=="arcade",
        "challenge"=>r.Environment.ContainsKey("challenge"),"fullcombo"=>MenuRules.FullCombo(r),_=>true
    });
    FrameworkElement ChallengePage()
    {
        var title=ChallengeTabs.First(t=>t.Id==challengeTab).Label;
        var description=challengeTab switch {"clear"=>"선택한 곡을 끝까지 플레이하세요.", "accuracy90"=>"정확도 90% 이상으로 완주하세요.","accuracy95"=>"정확도 95% 이상으로 완주하세요.","combo50"=>"최대 콤보 50 이상으로 완주하세요.","fullcombo"=>"모든 판정 단위를 놓치지 않고 콤보로 이어 완주하세요.",_=>"HARD 난이도로 곡을 끝까지 플레이하세요."};
        var p=Ui.Stack(Heading("CHALLENGE",title,description+" 일시정지 없이 완료하면 도전 성공입니다."));
        var songs=Ui.Row();foreach(var song in content.Songs){var b=Ui.Button(song.Title,()=>{selected=song;Navigate("challenge");},song.Id==selected.Id);b.Margin=new Thickness(0,0,8,0);songs.Children.Add(b);}p.Children.Add(songs);p.Children.Add(Ui.Gap(24));
        if(challengeTab!="hard")p.Children.Add(Choice("난이도",new[]{("easy","EASY"),("normal","NORMAL"),("hard","HARD")},difficulty,id=>{difficulty=id;Navigate("challenge");}));
        p.Children.Add(Ui.Gap(24));var actualDifficulty=challengeTab=="hard"?"hard":difficulty;
        var past=store.Records.Where(r=>r.Environment.GetValueOrDefault("challenge")==challengeTab&&r.SongId==selected.Id&&r.Difficulty==actualDifficulty).ToList();
        p.Children.Add(Ui.Card(Ui.Stack(Ui.Text(selected.Title,32,Ui.TextColor,true),Ui.Gap(12),Ui.Text($"{actualDifficulty.ToUpper()} · {selected.Bpm} BPM · {Ui.Time(selected.DurationSec)}",15,Ui.Muted),Ui.Gap(20),Ui.Text(past.Any(r=>MenuRules.ChallengePassed(challengeTab,r))?"✓ 도전 성공 기록이 있어요":"새로운 목표에 도전해 보세요",14,Ui.Lime),Ui.Gap(28),Ui.Button("도전 시작  →",()=>{pendingChallenge=challengeTab;_=StartGame(selected,content.GetChart(selected.Id,actualDifficulty));},true)),padding:28));return p;
    }
    FrameworkElement GuidePage()
    {
        if(guideTab=="calibration")return Ui.Stack(Heading("GUIDE","내 타이밍에 맞추기","소리에 맞춰 탭해서 입력 타이밍을 보정하세요."),Ui.Card(Ui.Stack(Ui.Text("같은 장치와 편안한 자세로 32박을 입력합니다.",18),Ui.Gap(24),Ui.Button("타이밍 보정 시작",()=>_=StartCalibration(),true))));
        var p=Ui.Stack(Heading("GUIDE","처음부터, 한 박자씩.","노트가 판정선에 닿을 때 눌러주세요. ESC로 일시정지할 수 있어요."));
        string[] ids=["tap","alternate","chord","hold"];
        for(int i=0;i<4;i++){var step=i;if(guideTab!="overview"&&guideTab!=ids[i])continue;var session=ContentLibrary.CreateTutorial(step);p.Children.Add(Ui.Card(Ui.Stack(Ui.Label($"LESSON {step+1:00}"),Ui.Gap(12),Ui.Text(session.Title,26,Ui.TextColor,true),Ui.Gap(12),Ui.Text(session.Description,16,Ui.Muted),Ui.Gap(16),Ui.Text(string.Join("     ",Enumerable.Range(0,4).Select(KeyName)),24,Ui.Lime,true),Ui.Gap(18),Ui.Button("직접 해보기 →",()=>StartTutorial(step),true))));p.Children.Add(Ui.Gap(16));}return p;
    }
}
