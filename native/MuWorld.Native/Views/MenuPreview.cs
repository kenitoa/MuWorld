using System.Windows.Controls;

namespace MuWorld.Native;
public partial class MainWindow
{
    int previewGeneration;
    string? previewSongId;
    bool previewPlaying,previewMuted,previewUnderTest;
    long previewFrom,previewTo;
    TextBlock? previewStatus;
    void StopMenuPreview()
    {
        previewGeneration++;
        if(previewSongId!=null)audio.Stop();
        previewSongId=null;previewPlaying=false;
    }
    void QueueMenuPreview()
    {
        if(previewMuted||(!previewUnderTest&&(args.Contains("--smoke")||args.Contains("--capture")))){
            if(previewStatus!=null)previewStatus.Text=previewMuted?"○  PREVIEW OFF":"●  SELECT YOUR TRACK";
            return;
        }
        if(previewSongId==selected.Id){if(previewStatus!=null)previewStatus.Text=previewPlaying?"●  NOW PREVIEWING":"●  PREVIEW LOADING";return;}
        StopMenuPreview();previewSongId=selected.Id;audio.MenuSound();
        _=PlayMenuPreview(previewGeneration,selected);
    }
    async Task PlayMenuPreview(int generation,Core.Song song)
    {
        try{
            // Debounce rapid navigation before requesting the synth worker.
            await Task.Delay(220);
            if(generation!=previewGeneration||closed||starting||currentPage!="music")return;
            audio.Volume=store.Settings.Volume;audio.EffectVolume=store.Settings.EffectVolume;
            var beatUs=60_000_000d/song.Bpm;
            previewFrom=(long)Math.Round(beatUs*16);previewTo=Math.Min((long)(song.DurationSec*1_000_000),previewFrom+(long)Math.Round(beatUs*24));
            await audio.StartAsync(song,1,previewFrom,previewTo,0,preview:true);
            if(generation!=previewGeneration||closed)return;
            previewPlaying=true;if(previewStatus!=null)previewStatus.Text="●  NOW PREVIEWING";
        }catch(Exception){
            if(generation!=previewGeneration||closed)return;
            previewPlaying=false;previewSongId=null;if(previewStatus!=null)previewStatus.Text="○  PREVIEW UNAVAILABLE";
        }
    }
    void UpdateMenuBeat()
    {
        if(!previewPlaying||currentPage!="music"||starting)return;
        var now=audio.SongTimeUs();backdrop.SetBeat(now*selected.Bpm/60_000_000d);
        if(now>=previewTo){previewPlaying=false;_=PlayMenuPreview(previewGeneration,selected);}
    }
}
