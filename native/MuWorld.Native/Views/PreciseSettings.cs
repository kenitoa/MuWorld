using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace MuWorld.Native;
public partial class MainWindow
{
    DispatcherTimer? preciseSaveTimer;
    void QueuePreciseSettings()
    {
        audio.Volume=store.Settings.Volume;audio.EffectVolume=store.Settings.EffectVolume;
        preciseSaveTimer??=CreateSaveTimer();preciseSaveTimer.Stop();preciseSaveTimer.Start();
    }
    DispatcherTimer CreateSaveTimer(){var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(250)};timer.Tick+=(_,_)=>FlushPreciseSettings();return timer;}
    void FlushPreciseSettings(){if(preciseSaveTimer?.IsEnabled!=true)return;preciseSaveTimer.Stop();SaveSettings();}
    FrameworkElement PreciseSetting(string title,double value,double min,double max,double step,int decimals,string unit,Action<double> change)
    {
        var format=decimals==0?"0":"0."+new string('0',decimals);
        var slider=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=step,SmallChange=step,LargeChange=step*10,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center};
        var box=new TextBox{Text=value.ToString(format,CultureInfo.InvariantCulture),TextAlignment=TextAlignment.Right,VerticalContentAlignment=VerticalAlignment.Center,ToolTip=$"{min}–{max} {unit} · {step} {unit} 단위"};
        void ShowValue(){box.Text=slider.Value.ToString(format,CultureInfo.InvariantCulture);box.BorderBrush=Ui.Brush("#454752");}
        void Commit(){
            if(!double.TryParse(box.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out var number)||!double.IsFinite(number)||number<min||number>max){box.BorderBrush=Ui.Brush("#E6AB9F");Notify($"{title}: {min}–{max} {unit} 범위로 입력하세요.");return;}
            slider.Value=Math.Clamp(Math.Round(number,decimals,MidpointRounding.AwayFromZero),min,max);ShowValue();
        }
        void Adjust(int direction){slider.Value=Math.Clamp(Math.Round(slider.Value+direction*step,decimals,MidpointRounding.AwayFromZero),min,max);ShowValue();}
        slider.ValueChanged+=(_,_)=>{slider.Value=Math.Round(slider.Value,decimals,MidpointRounding.AwayFromZero);ShowValue();change(slider.Value);QueuePreciseSettings();};
        box.LostKeyboardFocus+=(_,_)=>Commit();box.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Commit();e.Handled=true;}else if(e.Key is Key.Up or Key.Down){Commit();Adjust(e.Key==Key.Up?1:-1);e.Handled=true;}};
        var minus=Ui.Button("−",()=>Adjust(-1));var plus=Ui.Button("+",()=>Adjust(1));foreach(var button in new[]{minus,plus}){button.Padding=new Thickness(4,6,4,6);button.FontSize=18;}
        var field=Ui.Columns([-1,12,34,6,96,6,34,48],slider,new Border(),minus,new Border(),box,new Border(),plus,Ui.Margin(Ui.Text(unit,11,Ui.Dim),8));
        return Ui.Stack(Ui.Text(title,13,Ui.Muted),Ui.Gap(8),field,Ui.Gap(18));
    }
    FrameworkElement ExpertTimingSettings()
    {
        var s=store.Settings;
        return Ui.Stack(Ui.Gap(18),Ui.Text("입력 시각과 표시 시각을 따로 조절해요",15,Ui.TextColor,true),Ui.Gap(16),
            PreciseSetting("입력 보정",s.InputOffsetUs/1000.0,-500,500,.001,3,"ms",v=>s.InputOffsetUs=(long)Math.Round(v*1000,MidpointRounding.AwayFromZero)),
            PreciseSetting("화면 보정",s.VisualOffsetUs/1000.0,-500,500,.001,3,"ms",v=>s.VisualOffsetUs=(long)Math.Round(v*1000,MidpointRounding.AwayFromZero)),
            Ui.Text("입력 +5.000 ms는 측정 편차에서 5 ms를 뺍니다. 화면 보정은 판정에 영향을 주지 않아요. 숫자 직접 입력과 ↑↓, −/+ 버튼으로 미세 조절할 수 있어요.",12,Ui.Muted),Ui.Rule(),
            Ui.Text("현재 출력 장치",13,Ui.Dim),Ui.Gap(6),Ui.Text($"{audio.Info.DeviceName}\n{audio.Info.SampleRate:N0} Hz · {audio.Info.ClockSource}",12,Ui.Muted));
    }
    FrameworkElement ExpertDisplaySettings()
    {
        var s=store.Settings;
        return Ui.Stack(Ui.Gap(18),
            PreciseSetting("노트 접근 시간 · 짧을수록 빠르게 내려와요",s.ApproachMs,300,3000,1,0,"ms",v=>s.ApproachMs=(int)v),
            PreciseSetting("레인 너비",s.LaneWidth,60,180,.1,1,"%",v=>s.LaneWidth=v),
            PreciseSetting("노트 두께",s.NoteHeight,4,32,.5,1,"px",v=>s.NoteHeight=v),
            PreciseSetting("판정선 위치 · 화면 위에서부터",s.JudgmentLinePercent,55,85,.1,1,"%",v=>s.JudgmentLinePercent=v),
            PreciseSetting("플레이 배경 밝기",s.BackgroundBrightness,0,150,.1,1,"%",v=>s.BackgroundBrightness=v),
            PreciseSetting("타격 이펙트",s.Effects,0,100,.1,1,"%",v=>s.Effects=v),
            PreciseSetting("메뉴 크기 · 다음 화면부터 적용",s.UiScale,75,150,1,0,"%",v=>s.UiScale=v),
            Ui.Rule(),Ui.Text("플레이 정보 표시",15,Ui.TextColor,true),Ui.Gap(10),
            Check("정확도 표시",s.ShowAccuracy,v=>{s.ShowAccuracy=v;SaveSettings();}),
            Check("판정 등급 표시",s.ShowJudgment,v=>{s.ShowJudgment=v;SaveSettings();}),
            Check("빠름·늦음 편차를 ms로 표시",s.ShowTiming,v=>{s.ShowTiming=v;SaveSettings();}),
            Check("메뉴 3D 모션",s.MenuMotion,v=>{s.MenuMotion=v;backdrop.MotionEnabled=v;SaveSettings();}));
    }
    FrameworkElement ExpertPracticeSettings()
    {
        var s=store.Settings;var window=Ui.Text($"PERFECT ±{20*s.WindowScale:0.00} ms · 일반 플레이는 ±20 ms로 고정",12,Ui.Muted);
        return Ui.Stack(Ui.Gap(18),Ui.Text("연습에만 적용되는 조건이에요",15,Ui.TextColor,true),Ui.Gap(16),
            PreciseSetting("재생 속도 · 음높이 유지",(double)s.PracticeRate*100,50,150,.1,1,"%",v=>s.PracticeRate=(decimal)v/100),
            PreciseSetting("판정 폭 배율",(double)s.WindowScale,.25,2,.01,2,"×",v=>{s.WindowScale=(decimal)v;window.Text=$"PERFECT ±{20*s.WindowScale:0.00} ms · 일반 플레이는 ±20 ms로 고정";}),window,Ui.Gap(12),
            Check("박자 가이드 함께 듣기",s.Metronome,v=>{s.Metronome=v;SaveSettings();}),
            Check("정확도 95%를 3회 연속 달성하면 속도 +5%",s.AutoStep,v=>{s.AutoStep=v;SaveSettings();}),
            Ui.Gap(12),Ui.Button("곡과 연습 구간 설정하기 →",()=>Navigate("practice")));
    }
}
