using System.Threading;
using System.Windows;
namespace PartCount;
public partial class App : Application
{
    private Mutex? guard;
    protected override void OnStartup(StartupEventArgs e)
    {
        guard=new Mutex(true,"Local\\PartCount.EXE",out bool first);
        if(!first){MessageBox.Show("PartCount уже открыт.","PartCount EXE");guard.Dispose();guard=null;Shutdown();return;}
        base.OnStartup(e);
    }
    protected override void OnExit(ExitEventArgs e)
    {
        guard?.ReleaseMutex();guard?.Dispose();base.OnExit(e);
    }
}