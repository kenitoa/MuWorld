using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace MuWorld.Native;
public partial class MainWindow
{
    bool restartingApplication;
    void RestartApplication()
    {
        if(restartingApplication)return;
        restartingApplication=true;
        try{
            // Commit pending number edits before persisting and launching a fresh process.
            System.Windows.Input.Keyboard.ClearFocus();FlushPreciseSettings();store.Save();
            var executable=Environment.ProcessPath??throw new InvalidOperationException("앱 실행 파일을 찾지 못했습니다.");
            if(!File.Exists(executable))throw new FileNotFoundException("앱 실행 파일을 찾지 못했습니다.",executable);
            var start=new ProcessStartInfo(executable){UseShellExecute=false,WorkingDirectory=Environment.CurrentDirectory};
            start.ArgumentList.Add("--restart-from");start.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            using var replacement=Process.Start(start)??throw new InvalidOperationException("앱을 다시 실행하지 못했습니다.");
            Close();
        }catch(Exception exception){restartingApplication=false;Notify("앱을 다시 시작하지 못했습니다. "+exception.Message);}
    }
}
