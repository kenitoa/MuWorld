using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MuWorld.Native.Core;

namespace MuWorld.Native;
public partial class MainWindow
{
    string settingsTab="sound",settingsReturnPage="home";
    bool settingsDetails,settingsProfiles,settingsData;
    FrameworkElement SettingsPage()
    {
        var s=store.Settings;
        var back=Ui.Button("‹  돌아가기",()=>Navigate(settingsReturnPage));back.HorizontalAlignment=HorizontalAlignment.Left;back.Background=System.Windows.Media.Brushes.Transparent;back.BorderThickness=new Thickness(0);back.Padding=new Thickness(0,8,16,8);
        var title=Ui.Columns([-1,-1],Ui.Text("setting",32,Ui.TextColor,true),Ui.Text("변경 사항은 자동으로 저장돼요",12,Ui.Dim));((TextBlock)title.Children[1]).HorizontalAlignment=HorizontalAlignment.Right;
        var tabs=Ui.Columns([-1,-1,-1]);int column=0;
        foreach(var (id,label) in new[]{("sound","소리"),("display","화면"),("controls","조작")}){
            var button=Ui.Button(label,()=>{settingsTab=id;bindingLane=-1;Notify("");settingsDetails=false;Navigate("settings");},settingsTab==id);button.Margin=new Thickness(0,0,8,0);button.Padding=new Thickness(20,12,20,12);Grid.SetColumn(button,column++);tabs.Children.Add(button);
        }
        var body=new StackPanel();
        if(settingsTab=="sound"){
            body.Children.Add(PreciseSetting("음악",s.Volume*100,0,100,.1,1,"%",v=>s.Volume=v/100));
            body.Children.Add(PreciseSetting("타격 효과음",s.EffectVolume*100,0,100,.1,1,"%",v=>s.EffectVolume=v/100));
            body.Children.Add(Ui.Rule());body.Children.Add(Ui.Text("소리와 입력이 어긋나나요?",17,Ui.TextColor,true));body.Children.Add(Ui.Gap(8));body.Children.Add(Ui.Text("박자에 맞춰 두드리면 내 타이밍을 찾을 수 있어요.",13,Ui.Muted));body.Children.Add(Ui.Gap(16));body.Children.Add(Ui.Button("타이밍 맞추기",()=>_=StartCalibration()));
            var timing=ExpertTimingSettings();
            body.Children.Add(Ui.Gap(18));body.Children.Add(SettingsExpander("보정값 직접 조절",timing,settingsDetails,v=>settingsDetails=v));
        }else if(settingsTab=="display"){
            body.Children.Add(Choice("화면 스타일",new[]{("comfort","편안하게"),("focus","집중하기"),("contrast","선명하게")},s.Preset,v=>{s.Preset=v;s.Effects=v=="comfort"?15:v=="focus"?0:25;s.NoteBrightness=v=="contrast"?100:90;s.HighContrast=v=="contrast";SaveSettings();Navigate("settings");}));body.Children.Add(Ui.Gap(20));
            body.Children.Add(PreciseSetting("노트 밝기",s.NoteBrightness,10,150,.1,1,"%",v=>s.NoteBrightness=v));
            body.Children.Add(Check("콤보 표시",s.ShowCombo,v=>{s.ShowCombo=v;SaveSettings();}));body.Children.Add(Check("색과 모양으로 레인 구분",s.HighContrast,v=>{s.HighContrast=v;SaveSettings();}));
            var details=ExpertDisplaySettings();
            body.Children.Add(Ui.Gap(18));body.Children.Add(SettingsExpander("화면 세부 조절",details,settingsDetails,v=>settingsDetails=v));
        }else{
            body.Children.Add(Ui.Text("누를 키를 선택해 바꿔보세요",17,Ui.TextColor,true));body.Children.Add(Ui.Gap(8));body.Children.Add(Ui.Text("왼쪽 레인부터 순서대로 표시돼요.",13,Ui.Muted));body.Children.Add(Ui.Gap(20));
            var keys=Ui.Columns([-1,-1,-1,-1]);for(int i=0;i<4;i++){var lane=i;var button=Ui.Button(bindingLane==lane?"새 키 입력…":KeyName(lane),()=>{bindingLane=lane;Navigate("settings");Notify("새 키를 누르세요. ESC로 취소합니다.");},bindingLane==lane);button.FontSize=24;button.Padding=new Thickness(10,20,10,20);button.Margin=new Thickness(0,0,8,0);var key=Ui.Stack(button,Ui.Gap(8),Ui.Text($"{lane+1}번 레인",11,Ui.Dim));Grid.SetColumn(key,lane);keys.Children.Add(key);}body.Children.Add(keys);body.Children.Add(Ui.Rule());body.Children.Add(Ui.Text("ESC  일시정지     ·     F11  전체 화면",13,Ui.Muted));
            body.Children.Add(Ui.Gap(24));body.Children.Add(SettingsExpander("\uC5F0\uC2B5 \uC815\uBC00 \uC124\uC815",ExpertPracticeSettings(),settingsDetails,v=>settingsDetails=v));body.Children.Add(Ui.Gap(14));body.Children.Add(SettingsExpander("장치별 전체 설정 저장",ProfileSettings(),settingsProfiles,v=>settingsProfiles=v));
        }
        var data=Ui.Stack(Ui.Gap(16),Ui.Text("기록과 설정을 파일로 보관하거나 다른 기기로 옮겨요.",13,Ui.Muted),Ui.Gap(16),Ui.Row(Ui.Button("백업 저장",ExportBackup),Ui.Margin(Ui.Button("백업 불러오기",ImportBackup),10)));
        var restart=Ui.Button("RESTART APP",RestartApplication);restart.ToolTip="현재 설정을 저장하고 앱 전체를 다시 실행합니다.";restart.Padding=new Thickness(14,10,14,10);
        var p=Ui.Stack(Ui.Columns([-1,160],back,restart),Ui.Gap(12),title,Ui.Gap(24),tabs,Ui.Gap(20),Ui.Card(body,padding:28),Ui.Gap(18),SettingsExpander("기록·백업 관리",data,settingsData,v=>settingsData=v));p.Width=Math.Min(760,Math.Max(400,(ActualWidth-90)/(store.Settings.UiScale/100)));p.HorizontalAlignment=HorizontalAlignment.Center;return p;
    }
    Expander SettingsExpander(string title,UIElement content,bool expanded,Action<bool> changed)
    {
        var expander=new Expander{Header=title,Content=content,IsExpanded=expanded,Foreground=Ui.Brush(Ui.Muted),FontSize=13,Padding=new Thickness(2,8,2,8),HorizontalContentAlignment=HorizontalAlignment.Stretch};expander.Expanded+=(_,_)=>changed(true);expander.Collapsed+=(_,_)=>changed(false);return expander;
    }
    FrameworkElement ProfileSettings()
    {
        var s=store.Settings;var name=new TextBox{MaxLength=80,Text="나의 장치",Width=220};
        var save=Ui.Button("현재 설정 저장",()=>{store.Profiles.Add(new CalibrationProfile{Configuration=s.Clone(),Name=string.IsNullOrWhiteSpace(name.Text)?"나의 장치":name.Text.Trim(),InputOffsetUs=s.InputOffsetUs,VisualOffsetUs=s.VisualOffsetUs,Keys=s.Keys.ToArray(),DeviceId=audio.Info.DeviceId,DeviceName=audio.Info.DeviceName,UpdatedAt=DateTimeOffset.UtcNow});store.Save();Navigate("settings");});save.IsEnabled=store.Profiles.Count<30;
        var profiles=Ui.Stack(Ui.Gap(18),Ui.Text("소리·화면·키·연습 조건을 하나의 프로필로 보관해요. 이전에 저장한 프로필은 키와 보정값을 불러와요.",13,Ui.Muted),Ui.Gap(12),Ui.Row(name,Ui.Margin(save,10)),Ui.Gap(12));
        foreach(var profile in store.Profiles){var row=Ui.Columns([-1,80,80],Ui.Stack(Ui.Text(profile.Name,15,Ui.TextColor,true),Ui.Gap(5),Ui.Text(profile.DeviceName,11,Ui.Dim)),Ui.Margin(Ui.Button("적용",()=>{if(profile.Configuration is { } saved)store.Settings=saved.Clone();else{s.InputOffsetUs=profile.InputOffsetUs;s.VisualOffsetUs=profile.VisualOffsetUs;s.Keys=profile.Keys.ToArray();}SaveSettings();Navigate("settings");Notify(profile.Name+" 프로필을 적용했습니다.");}),0,0,8),Ui.Button("삭제",()=>{store.Profiles.Remove(profile);store.Save();Navigate("settings");}));profiles.Children.Add(Ui.Margin(row,0,8,0,8));}return profiles;
    }
    void ExportBackup(){var d=new SaveFileDialog{FileName=$"MuWorld-backup-{DateTime.Now:yyyyMMdd}.json",Filter="MuWorld 백업|*.json"};if(d.ShowDialog(this)==true){store.ExportBackup(d.FileName);Notify("백업을 저장했습니다.");}}
    void ImportBackup(){var d=new OpenFileDialog{Filter="MuWorld 백업|*.json"};if(d.ShowDialog(this)==true){try{store.ImportBackup(d.FileName);Navigate("settings");Notify("백업을 검증하고 가져왔습니다.");}catch(Exception e){Notify("백업을 가져오지 못했습니다. "+e.Message);}}}
}
