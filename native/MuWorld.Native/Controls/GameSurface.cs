using System.Globalization;
using System.Windows;
using System.Windows.Media;
using MuWorld.Native.Core;

namespace MuWorld.Native.Controls;
public sealed class GameSurface : FrameworkElement
{
    public RhythmEngine? Engine {get;set;}
    internal bool TrackPerformance {get;set;}
    internal List<double> RenderMilliseconds {get;}=new();
    internal List<long> RenderAllocatedBytes {get;}=new();
    public Settings Settings {get;set;}=new();
    public decimal Rate {get;set;}=1;
    public long TimeUs {get;set;}
    public long FromUs {get;set;}
    public long ToUs {get;set;}
    public ArcadeSession? Arcade {get;set;}
    public Judgment? LastJudgment {get;set;}
    public long LastJudgmentAt {get;set;}
    public bool[] Pressed {get;}=new bool[4];
    public string Accent {get;set;}=Ui.Lime;
    public int Bpm {get;set;}=120;
    readonly long[] impactAt=[long.MinValue,long.MinValue,long.MinValue,long.MinValue];
    readonly string[] impactGrade=new string[4];
    static readonly string[] colors=["#9EAFFF","#79E5E0","#79E5E0","#9EAFFF"];
    readonly LinearGradientBrush[] inputBeams=Enumerable.Range(0,4).Select(lane=>{var c=(Color)ColorConverter.ConvertFromString(colors[lane]);var b=new LinearGradientBrush(Colors.Transparent,c,90);b.Freeze();return b;}).ToArray();
    public void AddImpact(Judgment judgment,long time){if(judgment.Grade=="MISS"||judgment.Lane is <0 or >3)return;impactAt[judgment.Lane]=time;impactGrade[judgment.Lane]=judgment.Grade;}
    static readonly Typeface font=new(new FontFamily("pack://application:,,,/MuWorld;component/Assets/Fonts/#Pretendard, Segoe UI, Malgun Gothic"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
    readonly Dictionary<(string Text,double Size,string Color,double Dpi),(DrawingGroup Drawing,double Width)> textCache=new();
    readonly Dictionary<(string Color,double Width),Pen> penCache=new();
    readonly SolidColorBrush[] noteBrushes=new SolidColorBrush[4],holdBrushes=new SolidColorBrush[4];
    (bool Contrast,double Brightness)? palette;
    RhythmEngine? snapshotEngine;int snapshotRevision=-1;RunSummary? arcadeSummary;
    Pen Stroke(string color,double width){var key=(color,width);if(!penCache.TryGetValue(key,out var pen)){pen=new Pen(Ui.Brush(color),width);pen.Freeze();penCache[key]=pen;}return pen;}
    void EnsurePalette(){var key=(Settings.HighContrast,Settings.NoteBrightness);if(palette==key)return;palette=key;var level=Math.Clamp(Settings.NoteBrightness/100,0,1.5);for(int lane=0;lane<4;lane++){var color=(Color)ColorConverter.ConvertFromString(Settings.HighContrast?(lane%2==0?"#D4CCFF":"#E3FFB1"):colors[lane]);color=Color.FromRgb((byte)Math.Clamp(Math.Round(color.R*level),0,255),(byte)Math.Clamp(Math.Round(color.G*level),0,255),(byte)Math.Clamp(Math.Round(color.B*level),0,255));noteBrushes[lane]=new SolidColorBrush(color);noteBrushes[lane].Freeze();holdBrushes[lane]=new SolidColorBrush(Color.FromArgb(75,color.R,color.G,color.B));holdBrushes[lane].Freeze();}}
    void Txt(DrawingContext dc,string text,double x,double y,double size,string color,bool center=false){
        var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;var key=(text,size,color,dpi);
        if(!textCache.TryGetValue(key,out var entry)){
            if(textCache.Count>=1024)textCache.Clear();
            var f=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,font,size,Ui.Brush(color),dpi);
            var drawing=new DrawingGroup();using(var writer=drawing.Open())writer.DrawText(f,new Point(0,0));drawing.Freeze();entry=(drawing,f.Width);textCache[key]=entry;
        }
        dc.PushTransform(new TranslateTransform(center?x-entry.Width/2:x,y));dc.DrawDrawing(entry.Drawing);dc.Pop();
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);var w=ActualWidth;var h=ActualHeight;if(w<=0||h<180||Engine==null)return;
        var renderStart=TrackPerformance?System.Diagnostics.Stopwatch.GetTimestamp():0;var allocatedStart=TrackPerformance?GC.GetAllocatedBytesForCurrentThread():0;
        var railMaximum=Math.Max(160,w-(Arcade==null?400:520));var trackW=Math.Clamp(Math.Min(w*.48,460)*Settings.LaneWidth/100,Math.Min(240,railMaximum),railMaximum);var left=(w-trackW)/2;var laneW=trackW/4;var line=h*Settings.JudgmentLinePercent/100;var top=25.0;var approach=Math.Max(1,Settings.ApproachMs*1000*(double)Rate);var visualNow=TimeUs+Settings.VisualOffsetUs*(double)Rate;var brightness=Math.Clamp(Settings.BackgroundBrightness/100,0,1.5);
        EnsurePalette();
        var bg=Color.FromRgb((byte)(18*brightness),(byte)(23*brightness),(byte)(31*brightness));dc.DrawRectangle(new SolidColorBrush(bg),null,new Rect(0,0,w,h));
        var phase=Arcade?.PhaseAt(TimeUs)??"play";var hide=Arcade?.Kind=="silence"&&phase=="silent";
        var summary=Engine.GetHud();
        dc.DrawRoundedRectangle(Ui.Brush("#0C1220"),Stroke("#303A49",1),new Rect(left,top,trackW,h-top-25),5,5);
        dc.PushOpacity(.1);dc.DrawLine(Stroke(Accent,1),new Point(0,h*.88),new Point(left,top));dc.DrawLine(Stroke(Accent,1),new Point(w,h*.88),new Point(left+trackW,top));dc.Pop();
        dc.PushOpacity(.35);dc.DrawLine(Stroke(Accent,3),new Point(left-4,top),new Point(left-4,h-25));dc.DrawLine(Stroke(Accent,3),new Point(left+trackW+4,top),new Point(left+trackW+4,h-25));dc.Pop();
        for(int lane=0;lane<4;lane++){
            if(lane%2==1)dc.DrawRectangle(Ui.Brush("#111A2B"),null,new Rect(left+lane*laneW,top,laneW,h-top-25));
            if(lane>0)dc.DrawLine(Stroke("#2C3543",1),new Point(left+laneW*lane,top),new Point(left+laneW*lane,h-25));
            if(Pressed[lane]&&Settings.Effects>0){dc.PushOpacity(.15+Math.Clamp(Settings.Effects/100,0,1)*.3);dc.DrawRectangle(inputBeams[lane],null,new Rect(left+lane*laneW+1,Math.Max(top,line-230),laneW-2,Math.Min(230,line-top)));dc.Pop();}
            dc.DrawRoundedRectangle(Ui.Brush(Pressed[lane]?colors[lane]:"#243149"),null,new Rect(left+lane*laneW+9,line+20,laneW-18,4),2,2);
            var active=Arcade==null||Arcade.ActiveLanes.Contains(lane);Txt(dc,active?System.Windows.Input.KeyInterop.KeyFromVirtualKey(Settings.Keys[lane]).ToString():"·",left+laneW*(lane+.5),line+37,20,active&&Pressed[lane]?Ui.Lime:active?"#A7B1C0":"#525E6C",true);
            if(Settings.HighContrast)Txt(dc,new[]{"○","◇","△","□"}[lane],left+laneW*(lane+.5),line+69,15,Ui.Muted,true);
        }
        if(!hide&&Settings.ShowCombo&&Arcade==null&&summary.Combo>0){dc.PushOpacity(.24);Txt(dc,summary.Combo.ToString("D3"),w/2,line*.37,64,Ui.TextColor,true);Txt(dc,"COMBO",w/2,line*.37+73,11,Accent,true);dc.Pop();}
        if(!hide&&Arcade?.Kind is not ("echo" or "route")){
            dc.PushClip(new RectangleGeometry(new Rect(left,top,trackW,Math.Max(1,line-top+15))));
            foreach(var n in Engine.Notes){
                if(n.TimeUs>visualNow+approach)break;
                if(n.State=="miss"||n.HoldState is "complete" or "broken")continue;
                var y=line-(n.TimeUs-visualNow)/approach*(line-top);var x=left+n.Lane*laneW+8;var width=laneW-16;
                if(!n.EndUs.HasValue&&(n.State=="hit"||y<top||y>line+40))continue;
                var brush=noteBrushes[n.Lane];
                if(n.EndUs.HasValue){var tailY=line-(n.EndUs.Value-visualNow)/approach*(line-top);if(y<top-20||tailY>line+15)continue;var head=Math.Clamp(n.State=="hit"?line:y,top,line+12);var tail=Math.Clamp(tailY,top,line+12);if(head>tail){var holdBrush=holdBrushes[n.Lane];dc.DrawRoundedRectangle(holdBrush,null,new Rect(x+width*.18,tail,width*.64,head-tail),3,3);}if(tailY>=top&&tailY<=line+12)dc.DrawRoundedRectangle(brush,null,new Rect(x+width*.18,tailY-2,width*.64,5),2,2);}
                if(n.State=="hit")continue;if(y<top||y>line+40)continue;
                if(Arcade?.Kind=="guard"){var shape=new StreamGeometry();using(var path=shape.Open()){path.BeginFigure(new Point(x,y-6),true,true);path.LineTo(new Point(x+width,y-6),true,false);path.LineTo(new Point(x+width*.85,y+7),true,false);path.LineTo(new Point(x+width*.15,y+7),true,false);}dc.DrawGeometry(brush,null,shape);}else dc.DrawRoundedRectangle(brush,null,new Rect(x,y-Settings.NoteHeight/2,width,Settings.NoteHeight),3,3);dc.DrawLine(Stroke("#EBF3DF",1),new Point(x+4,y-Settings.NoteHeight/2+1),new Point(x+width-4,y-Settings.NoteHeight/2+1));
                if(Settings.HighContrast)dc.DrawEllipse(Ui.Brush("#18201D"),null,new Point(x+width/2,y),2+n.Lane*.4,2+n.Lane*.4);
            }
            dc.Pop();
        }else if(hide)Txt(dc,"내 안의 박자를 따라가요",w/2,line-110,16,Ui.Muted,true);
        if(Settings.Effects>0){dc.PushOpacity(.12);dc.DrawRectangle(Ui.Brush(Accent),null,new Rect(left,line-4,trackW,11));dc.Pop();}
        dc.DrawLine(Stroke(Accent,2),new Point(left+1,line),new Point(left+trackW-1,line));
        if(!hide&&Settings.Effects>0)DrawImpacts(dc,left,laneW,line,top);
        dc.DrawRectangle(Ui.Brush("#111720"),null,new Rect(left+1,0,trackW-2,24));
        var hudX=Arcade==null?left-155:left+trackW+35;var hudY=Arcade==null?line-150:185;
        if(!hide&&Settings.ShowAccuracy){Txt(dc,"ACCURACY",hudX,hudY,10,Ui.Dim);Txt(dc,summary.JudgedUnits>0?$"{summary.Accuracy:0.00}%":"—",hudX,hudY+22,27,Ui.Lime);}
        if(!hide&&Settings.ShowCombo){var comboY=Arcade==null?line-150:285;Txt(dc,"COMBO",left+trackW+35,comboY,10,Ui.Dim);Txt(dc,summary.Combo.ToString("D3"),left+trackW+35,comboY+22,42,Ui.TextColor);}
        if(!hide&&LastJudgment!=null&&TimeUs>=LastJudgmentAt&&TimeUs-LastJudgmentAt<(long)(650_000*(double)Rate)){
            if(Settings.ShowJudgment)Txt(dc,LastJudgment.Grade,w/2,line-83,27,LastJudgment.Grade=="MISS"?"#FF8AAE":LastJudgment.Grade=="PERFECT"?"#74E8C2":Ui.Lime,true);
            if(Settings.ShowTiming&&LastJudgment.DeltaUs.HasValue)Txt(dc,$"{LastJudgment.DeltaUs/1000:+0.0;-0.0;0.0} ms",w/2,line-42,12,Ui.Muted,true);
        }
        if(Arcade!=null){if(snapshotEngine!=Engine||snapshotRevision!=Engine.JudgmentRevision){snapshotEngine=Engine;snapshotRevision=Engine.JudgmentRevision;arcadeSummary=Engine.Snapshot();}DrawArcade(dc,left,trackW,h,arcadeSummary!,phase);}
        if(TimeUs<FromUs){var countdownY=Arcade==null?h*.35:line-70;Txt(dc,Math.Max(1,(int)Math.Ceiling((FromUs-TimeUs)/1_000_000.0/(double)Rate)).ToString(),w/2,countdownY,Arcade==null?76:38,Accent,true);Txt(dc,"READY TO DROP",w/2,countdownY+(Arcade==null?92:48),12,Ui.Muted,true);}
        var progressTime=hide?((TimeUs/Arcade!.BeatUs<24?16:32)*Arcade.BeatUs):TimeUs;var progress=Math.Clamp((progressTime-FromUs)/(double)Math.Max(1,ToUs-FromUs),0,1);dc.DrawRectangle(Ui.Brush("#26303B"),null,new Rect(0,h-3,w,3));dc.DrawRectangle(Ui.Brush(Ui.Lime),null,new Rect(0,h-3,w*progress,3));
        if(TrackPerformance){var allocated=GC.GetAllocatedBytesForCurrentThread()-allocatedStart;RenderMilliseconds.Add(System.Diagnostics.Stopwatch.GetElapsedTime(renderStart).TotalMilliseconds);RenderAllocatedBytes.Add(allocated);}
    }
    void DrawImpacts(DrawingContext dc,double left,double laneW,double line,double top)
    {
        var strength=.4+.6*Math.Clamp(Settings.Effects/100,0,1);
        for(int lane=0;lane<4;lane++){
            if(impactAt[lane]==long.MinValue||TimeUs<impactAt[lane])continue;
            var age=(TimeUs-impactAt[lane])/(340_000d*(double)Rate);if(age>=1)continue;
            var fade=(1-age)*(1-age)*strength;var x=left+(lane+.5)*laneW;
            var color=impactGrade[lane]=="PERFECT"?"#D6FFF0":colors[lane];
            dc.PushOpacity(fade*.65);dc.DrawRectangle(inputBeams[lane],null,new Rect(left+lane*laneW+1,Math.Max(top,line-160),laneW-2,Math.Min(160,line-top)));dc.Pop();
            dc.PushOpacity(fade);dc.DrawLine(Stroke(color,3),new Point(x-laneW*.42,line),new Point(x+laneW*.42,line));
            dc.DrawEllipse(null,Stroke(color,1.5),new Point(x,line),8+age*laneW*.46,3+age*18);
            for(int p=0;p<7;p++){
                var spread=(p-3)/3d;var px=x+spread*age*laneW*.48;var py=line-8-age*(28+(p%3)*24);
                dc.DrawLine(Stroke(color,p%2==0?2:1),new Point(px,py),new Point(px,py-4-age*9));
            }dc.Pop();
        }
    }
    void DrawArcade(DrawingContext dc,double left,double width,double h,RunSummary summary,string phase)
    {
        if(Arcade!.Kind is "echo" or "route"){DrawMemoryArcade(dc,left,width,h,summary,phase);return;}
        var a=Arcade!;var x=35.0;var y=56.0;Txt(dc,a.Title,x,y,22,Ui.Lavender);Txt(dc,$"ROUND {Math.Min(a.RoundCount,a.RoundAt(TimeUs)+1):00} / {a.RoundCount:00}",x,y+38,11,Ui.Dim);
        var label=phase switch{"listen"=>"먼저, 귀 기울여 들어요","respond"=>"이제 같은 리듬으로 답해요","silent"=>"소리 없이 박자를 이어가요","plan"=>"이번에 갈 길을 살펴봐요","execute"=>"리듬에 맞춰 한 칸씩","prepare"=>"준비","complete"=>"완료",_=>"박자에 맞춰 플레이해요"};Txt(dc,label,x,y+69,13,Ui.Muted);
        if(a.Kind=="echo"){var cue=a.CallCues.LastOrDefault(c=>c.TimeUs<=TimeUs&&TimeUs-c.TimeUs<200_000);for(int i=0;i<4;i++){dc.DrawEllipse(Ui.Brush(cue?.Lane==i?colors[i]:"#303847"),null,new Point(x+18+i*43,y+130),12,12);Txt(dc,(i+1).ToString(),x+18+i*43,y+153,11,Ui.Dim,true);}}
        if(a.Kind=="guard"){var misses=summary.Counts.GetValueOrDefault("MISS");Txt(dc,$"방어 성공  {summary.Judgments.Count(j=>j.Kind=="head"&&j.Grade!="MISS")}",x,y+122,18,Ui.Lime);Txt(dc,$"놓친 신호  {misses}",x,y+153,12,Ui.Muted);}
        if(a.Kind=="workshop"){Txt(dc,$"정확한 판정  {summary.Judgments.Count(j=>j.Grade!="MISS")}",x,y+122,18,Ui.Lime);Txt(dc,"짧게 두드리고, 길게 이어 주세요",x,y+154,12,Ui.Muted);}
        if(a.Kind=="route"&&a.Routes.Count>0){var round=Math.Clamp(a.RoundAt(TimeUs),0,a.Routes.Count-1);var route=a.Routes[round];var pos=new[]{2,2};var begin=round*a.RoundBeats*a.BeatUs;foreach(var j in summary.Judgments.Where(j=>j.Kind=="head"&&j.Grade!="MISS"&&j.TargetUs>=begin&&j.TargetUs<begin+a.RoundBeats*a.BeatUs)){if(j.Lane==0)pos[0]--;if(j.Lane==3)pos[0]++;if(j.Lane==1)pos[1]++;if(j.Lane==2)pos[1]--;pos[0]=Math.Clamp(pos[0],0,4);pos[1]=Math.Clamp(pos[1],0,4);}for(int row=0;row<5;row++)for(int col=0;col<5;col++){var r=new Rect(x+col*31,y+120+row*31,26,26);dc.DrawRoundedRectangle(Ui.Brush(col==route.Goal[0]&&row==route.Goal[1]?"#414D37":"#27303C"),null,r,4,4);if(col==pos[0]&&row==pos[1])dc.DrawEllipse(Ui.Brush(Ui.Lime),null,new Point(r.X+13,r.Y+13),7,7);}Txt(dc,string.Join("  ",route.Commands.Select(n=>new[]{"←","↓","↑","→"}[n])),x,y+300,22,Ui.Lavender);}
    }
    void DrawMemoryArcade(DrawingContext dc,double left,double width,double h,RunSummary summary,string phase)
    {
        var a=Arcade!;var line=h*Settings.JudgmentLinePercent/100;var center=left+width/2;
        Txt(dc,a.Title,35,56,22,Ui.Lavender);
        Txt(dc,$"ROUND {a.RoundAt(TimeUs)+1:00} / {a.RoundCount:00}",35,94,11,Ui.Dim);
        Txt(dc,phase switch{"listen"=>"먼저 듣고 순서를 기억하세요","respond"=>"같은 순서와 간격으로 답해요","plan"=>"네 방향을 왼쪽부터 기억하세요","execute"=>"한 박에 한 명령씩 실행해요","prepare"=>"준비","complete"=>"완료",_=>"리듬에 맞춰 플레이해요"},35,125,13,Ui.Muted);
        Txt(dc,"사용 키  "+string.Join(" · ",a.ActiveLanes.Select(l=>System.Windows.Input.KeyInterop.KeyFromVirtualKey(Settings.Keys[l]).ToString())),35,154,11,Ui.Dim);
        if(a.Kind=="echo")
        {
            var padW=Math.Min(145,(width-38)/2);var padLeft=center-padW-9;var padY=Math.Max(100,line-220);
            var visual=TimeUs+Settings.VisualOffsetUs*(double)Rate;
            var cue=a.CallCues.LastOrDefault(c=>c.TimeUs<=visual&&visual-c.TimeUs<150_000);
            for(var index=0;index<2;index++)
            {
                var lane=index==0?0:2;var lit=cue?.Lane==lane;var r=new Rect(padLeft+index*(padW+18),padY,padW,105);
                dc.DrawRoundedRectangle(Ui.Brush(lit?"#3B4554":Pressed[lane]?"#33412E":"#252E3C"),Stroke(lit?Ui.Lavender:"#465366",1),r,11,11);
                Txt(dc,System.Windows.Input.KeyInterop.KeyFromVirtualKey(Settings.Keys[lane]).ToString(),r.X+padW/2,r.Y+25,29,lit?Ui.Lavender:Ui.TextColor,true);
                Txt(dc,index==0?"LEFT":"RIGHT",r.X+padW/2,r.Y+72,10,Ui.Muted,true);
            }
            Txt(dc,phase=="listen"?"LISTEN · 4 BEATS":phase=="respond"?"YOUR TURN · 4 BEATS":"LISTEN & REPEAT",center,padY-40,13,Ui.Muted,true);
            DrawBeatDots(dc,center,padY+130);
            return;
        }
        if(a.Routes.Count==0)return;
        var round=Math.Clamp(a.RoundAt(TimeUs),0,a.Routes.Count-1);var route=a.Routes[round];var begin=round*a.RoundBeats*a.BeatUs;
        var heads=summary.Judgments.Where(j=>j.Kind=="head"&&j.TargetUs>=begin&&j.TargetUs<begin+a.RoundBeats*a.BeatUs)
            .GroupBy(j=>j.NoteId).Select(group=>group.Last()).OrderBy(j=>j.TargetUs).Take(route.Commands.Length).ToList();
        int[][] moves=[[-1,0],[0,1],[0,-1],[1,0]];string[] arrows=["←","↓","↑","→"];var pos=new[]{2,2};
        // Rebuild from distinct actual judgments. Re-rendering never advances a route.
        foreach(var j in heads.Where(j=>j.Grade!="MISS")){pos[0]=Math.Clamp(pos[0]+moves[j.Lane][0],0,4);pos[1]=Math.Clamp(pos[1]+moves[j.Lane][1],0,4);}
        var arrived=heads.Count==route.Commands.Length&&heads.All(j=>j.Grade!="MISS")&&pos.SequenceEqual(route.Goal);
        var gridX=center-75;var gridY=Math.Max(80,line-345);
        for(int row=0;row<5;row++)for(int column=0;column<5;column++)
        {
            var goal=column==route.Goal[0]&&row==route.Goal[1];var r=new Rect(gridX+column*31,gridY+row*31,26,26);
            dc.DrawRoundedRectangle(Ui.Brush(goal?"#414D37":"#27303C"),goal?Stroke(arrived?Ui.Lime:"#A5AE82",1):null,r,4,4);
            if(goal)Txt(dc,"◇",r.X+13,r.Y+2,16,"#C4C99D",true);
            if(column==pos[0]&&row==pos[1])dc.DrawEllipse(Ui.Brush(Ui.Lime),null,new Point(r.X+13,r.Y+13),7,7);
        }
        var commandY=gridY+175;var commandX=center-94;
        for(int index=0;index<route.Commands.Length;index++)
        {
            var judgment=heads.FirstOrDefault(j=>j.TargetUs==begin+(4+index)*a.BeatUs);
            var reveal=phase is "plan" or "prepare" or "complete"||judgment!=null;
            var color=judgment?.Grade=="MISS"?"#DBA29E":judgment!=null?Ui.Lime:Ui.Lavender;
            var r=new Rect(commandX+index*50,commandY,38,37);
            dc.DrawRoundedRectangle(Ui.Brush(judgment==null?"#28313E":judgment.Grade=="MISS"?"#3B2D32":"#303C2A"),Stroke(judgment==null?"#455165":color,1),r,6,6);
            Txt(dc,reveal?arrows[route.Commands[index]]:"·",r.X+19,r.Y+4,22,color,true);
        }
        DrawBeatDots(dc,center,commandY+57);
        Txt(dc,arrived?"목적지 도착":phase=="plan"?"네 방향을 기억하세요":"한 박에 한 방향",35,225,16,arrived?Ui.Lime:Ui.Muted);
    }
    void DrawBeatDots(DrawingContext dc,double center,double y)
    {
        var beat=TimeUs<0?-1:(int)(TimeUs/Arcade!.BeatUs)%4;
        for(int index=0;index<4;index++)dc.DrawEllipse(Ui.Brush(index==beat?Ui.Lime:"#3A4552"),null,new Point(center-30+index*20,y),3,3);
    }
}
