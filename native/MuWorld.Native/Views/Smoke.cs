using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MuWorld.Native.Core;

namespace MuWorld.Native;
public partial class MainWindow
{
    async Task RunSmokeAsync()
    {
        var dir=Path.Combine(Environment.CurrentDirectory,"artifacts","native");Directory.CreateDirectory(dir);var checks=new List<string>();
        try{
            await audio.InitializeAsync();checks.Add($"WASAPI {audio.Info.DeviceName} {audio.Info.SampleRate} Hz / {audio.Info.ClockSource}");
            foreach(var name in new[]{"home","music","practice","records","arcade","challenge","guide","settings"}){Navigate(name);await Capture(name);}
            foreach(var tab in new[]{"sound","display","controls"}){settingsTab=tab;Navigate("settings");await Capture("settings-"+tab);settingsDetails=true;Navigate("settings");await Capture("settings-"+tab+"-expert");if(page.Content is System.Windows.Controls.ScrollViewer scroll){scroll.ScrollToVerticalOffset(350);await Capture("settings-"+tab+"-expert-detail");}settingsDetails=false;}
            var precisionSettings=store.Settings.Clone();settingsTab="sound";settingsDetails=true;Navigate("settings");UpdateLayout();
            var offsetSliders=VisualDescendants(page).OfType<System.Windows.Controls.Slider>().Where(slider=>slider.Minimum==-500&&slider.Maximum==500).ToArray();
            if(offsetSliders.Length!=2)throw new Exception("Precision offset controls are missing");
            offsetSliders[0].Value=12.345;offsetSliders[1].Value=-1.234;FlushPreciseSettings();
            var preciseSaved=new LocalStore(store.DirectoryPath).Settings;if(preciseSaved.InputOffsetUs!=12345||preciseSaved.VisualOffsetUs!=-1234)throw new Exception("Precision UI did not persist exact microseconds");
            store.Settings=precisionSettings;SaveSettings();settingsDetails=false;
            checks.Add("Expert timing sliders persist 12.345 ms and -1.234 ms as exact integer microseconds");
            settingsTab="sound";Navigate("settings");await Capture("settings");
            Navigate("home");await Capture("home-motion-a");await Task.Delay(1100);await Capture("home-motion-b");
            if(backdrop.MotionPaused)throw new Exception("Menu motion did not start");
            if(File.ReadAllBytes(Path.Combine(dir,"home-motion-a.png")).SequenceEqual(File.ReadAllBytes(Path.Combine(dir,"home-motion-b.png"))))throw new Exception("3D menu scene did not animate");
            checks.Add("3D menu scene changes over time and custom vector logo renders");
            var originalSettings=store.Settings.Clone();
            foreach(var (name,tabs) in new[]{("music",MusicTabs),("arcade",ArcadeTabs),("practice",PracticeTabs),("challenge",ChallengeTabs),("guide",GuideTabs),("records",RecordTabs)}){
                Navigate(name);if(nav.Children.Count!=6||subnav.Children.Count!=6)throw new Exception(name+" must show six primary and six secondary menus");
                foreach(var tab in tabs){SelectSubMenu(tab.Id);UpdateLayout();if(page.Content==null)throw new Exception(name+"/"+tab.Id+" did not render");}
            }
            store.Settings=originalSettings;SaveSettings();musicFilter="all";arcadeFilter="all";practicePreset="custom";practiceRepeats=1;challengeTab="clear";guideTab="overview";recordFilter="all";
            checks.Add("All six primary menus and 36 contextual tabs rendered successfully");Navigate("music");await Capture("music");
            if(args.Contains("--capture")){File.WriteAllText(Path.Combine(dir,"capture-result.txt"),"PASS");return;}
            previewUnderTest=true;Navigate("music");
            for(int i=0;i<200&&!previewPlaying;i++)await Task.Delay(25);
            if(!previewPlaying)throw new Exception("Selection preview did not start");
            var previewClock=audio.SongTimeUs();await Task.Delay(150);if(audio.SongTimeUs()<=previewClock)throw new Exception("Preview clock did not advance");
            selected=content.Songs[1];Navigate("music");selected=content.Songs[2];Navigate("music");
            for(int i=0;i<200&&!previewPlaying;i++)await Task.Delay(25);
            if(!previewPlaying||previewSongId!=selected.Id)throw new Exception("Rapid selection left a stale preview");
            await Capture("music-preview");
            previewMuted=true;StopMenuPreview();Navigate("music");await Task.Delay(300);
            if(previewPlaying||audio.Info.State!="idle")throw new Exception("Preview mute left audio playing");
            previewMuted=false;Navigate("music");Navigate("settings");await Task.Delay(350);
            if(previewPlaying||previewSongId!=null||audio.Info.State!="idle")throw new Exception("Leaving selection did not cancel a pending preview");
            previewUnderTest=false;Navigate("music");
            checks.Add("Selection preview advances on the WASAPI clock, follows rapid selection, mutes, and cancels pending navigation");
            var normalWidth=Width;var normalHeight=Height;var normalDifficulty=difficulty;
            Width=1100;Height=720;difficulty="hard";Navigate("music");await Capture("music-compact-hard");
            var normalScale=store.Settings.UiScale;store.Settings.UiScale=125;Navigate("music");await Capture("music-compact-scaled");store.Settings.UiScale=normalScale;
            Width=normalWidth;Height=normalHeight;difficulty=normalDifficulty;Navigate("music");
            await StartGame(selected,content.GetChart(selected.Id,"easy"),"practice",.8m,0,4_000_000);if(engine==null)throw new Exception("Native game start failed");if(!backdrop.MotionPaused)throw new Exception("Menu motion continued during gameplay");await Task.Delay(3100);
            var renderTimes=surface!.RenderMilliseconds.Skip(5).OrderBy(t=>t).ToArray();var renderBytes=surface.RenderAllocatedBytes.Skip(5).ToArray();
            if(renderTimes.Length>0)checks.Add($"Native render CPU: {renderTimes.Length} samples, p95 {renderTimes[(int)Math.Floor((renderTimes.Length-1)*.95)]:0.###} ms, max {renderTimes[^1]:0.###} ms, mean allocation {renderBytes.Average():0} bytes/frame (excludes first 5 warmup frames)");
            await Capture("game");
            PauseGame();var liveSurface=surface!;var liveEngine=liveSurface.Engine;var liveTime=liveSurface.TimeUs;var liveJudgment=liveSurface.LastJudgment;
            var visualChart=content.GetChart(selected.Id,"normal");var visualEngine=new RhythmEngine(visualChart,runSettings);var visualNote=visualChart.Notes[0];
            var visualHits=visualEngine.Input(visualNote.Lane,true,visualNote.TimeUs+runSettings.InputOffsetUs);visualEngine.Advance(visualNote.TimeUs);
            liveSurface.Engine=visualEngine;liveSurface.TimeUs=visualNote.TimeUs+45_000;liveSurface.LastJudgment=visualHits.LastOrDefault();liveSurface.LastJudgmentAt=visualNote.TimeUs;liveSurface.Pressed[visualNote.Lane]=true;
            foreach(var hit in visualHits)liveSurface.AddImpact(hit,visualNote.TimeUs);pauseOverlay!.Visibility=Visibility.Collapsed;liveSurface.InvalidateVisual();await Capture("game-impact");
            liveSurface.Engine=liveEngine;liveSurface.TimeUs=liveTime;liveSurface.LastJudgment=liveJudgment;liveSurface.Pressed[visualNote.Lane]=false;pauseOverlay.Visibility=Visibility.Visible;await ResumeGame();
            var a=audio.SongTimeUs();await Task.Delay(100);var b=audio.SongTimeUs();if(b<=a)throw new Exception($"Audio clock did not advance: state={audio.Info.State}, paused={paused}");checks.Add($"Audio tempo clock advanced {b-a} us");
            PauseGame();var frozen=audio.SongTimeUs();await Task.Delay(150);if(audio.SongTimeUs()!=frozen)throw new Exception("Pause clock moved");await Capture("pause");await ResumeGame();checks.Add("Pause / resume / countdown passed");
            var restartRecords=store.Records.Count;var restartChart=runChart;var restartRate=runRate;var restartFrom=runFrom;var restartTo=runTo;
            RestartGame();for(int i=0;i<100&&starting;i++)await Task.Delay(20);
            if(engine==null||runChart!=restartChart||runRate!=restartRate||runFrom!=restartFrom||runTo!=restartTo||store.Records.Count!=restartRecords)throw new Exception("Restart did not preserve the active session");
            checks.Add("Restart preserves chart, speed and interval without saving the abandoned attempt");
            for(int i=0;i<100&&engine!=null;i++)await Task.Delay(100);if(engine!=null)throw new Exception("Native run did not finish");checks.Add("Natural completion / native record persistence passed");await Task.Delay(400);await Capture("result");
            var celebrationChart=new Chart{Id="smoke-celebration",Difficulty="hard",DurationUs=2_000_000,Notes=[new Note{Id="celebration-note",Lane=0,TimeUs=1_000_000}]};
            var celebrationEngine=new RhythmEngine(celebrationChart,store.Settings);celebrationEngine.Input(0,true,1_000_000+store.Settings.InputOffsetUs);
            var celebrationRecord=new PlayRecord{SongId=selected.Id,ChartId=celebrationChart.Id,Difficulty="hard",Settings=store.Settings.Clone(),Completed=true,Summary=celebrationEngine.Finish()};
            if(!MenuRules.FullCombo(celebrationRecord))throw new Exception("Full-combo result fixture did not earn every judgment");
            ShowResult(celebrationRecord);await Task.Delay(900);await Capture("result-fullcombo");
            Width=1100;Height=720;ShowResult(celebrationRecord);await Task.Delay(900);await Capture("result-compact");Width=normalWidth;Height=normalHeight;
            checks.Add("Compact and 125% selection layouts, full-combo/new-best celebration and compact result rendered");
            var record=store.Records.Last();ReplayChart(record,true);await Task.Delay(100);for(int i=0;i<100&&(starting||engine!=null);i++)await Task.Delay(100);if(engine!=null)throw new Exception("Replay did not finish");checks.Add("Replay transport completed");
            foreach(var kind in new[]{"echo","silence","workshop","guard","route"}){var session=ContentLibrary.CreateArcade(kind);await StartGame(selected,session.Chart,"arcade",1,0,session.Chart.DurationUs,session);if(engine==null)throw new Exception(kind+" failed to start");await Task.Delay(100);surface!.TimeUs=5_000_000;surface.InvalidateVisual();await Capture("arcade-"+kind);audio.Stop();engine=null;RemoveGameHost();checks.Add(kind+" native transport started");}
            await StartCalibration();if(!calibrating)throw new Exception("Calibration failed to start");await Capture("calibration");CancelCalibration();checks.Add("Calibration native cues started");
            var beforeRepeats=store.Records.Count;var repeatChart=content.GetChart(selected.Id,"easy");var begin=repeatChart.Notes.First().TimeUs;
            await StartGame(selected,repeatChart,"practice",1,begin,begin+600_000,repeats:2);
            for(int i=0;i<160&&(store.Records.Count<beforeRepeats+2||engine!=null);i++)await Task.Delay(100);
            if(store.Records.Count!=beforeRepeats+2||engine!=null)throw new Exception("Automatic practice repeat failed");checks.Add("Automatic practice repeat saved two independent runs");
            Navigate("music");await Capture("music");
            File.WriteAllLines(Path.Combine(dir,"smoke-result.txt"),checks.Append("PASS"));
        }catch(Exception ex){File.WriteAllText(Path.Combine(dir,"smoke-result.txt"),string.Join("\n",checks)+"\nFAIL\n"+ex);}
        finally{Close();}
        static IEnumerable<DependencyObject> VisualDescendants(DependencyObject parent){for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);yield return child;foreach(var descendant in VisualDescendants(child))yield return descendant;}}
        async Task Capture(string name){await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);await Task.Delay(120);UpdateLayout();var bitmap=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(this);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(Path.Combine(dir,name+".png"));encoder.Save(output);}
    }
}
