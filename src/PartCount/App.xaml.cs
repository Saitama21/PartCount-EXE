using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PartCount;
public partial class App : Application
{
    private Mutex? guard;
    private bool smoke;
    private string? smokeDirectory;
    private string LogPath => smoke
        ? Path.Combine(Path.GetTempPath(),"PartCount-smoke.log")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PartCount","startup.log");
    private void Log(string text)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath,$"{DateTimeOffset.Now:O} {text}{Environment.NewLine}");
        }
        catch { }
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        smoke=e.Args.Contains("--smoke-test",StringComparer.Ordinal);
        ShutdownMode=ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException+=(_,args)=>{args.Handled=true;Fail(args.Exception);};
        AppDomain.CurrentDomain.UnhandledException+=(_,args)=>Log(args.ExceptionObject.ToString()??"Unhandled error");
        try
        {
            base.OnStartup(e);
            if(!smoke)
            {
                var mutex=new Mutex(true,"Local\\PartCount.EXE",out bool first);
                if(!first){mutex.Dispose();MessageBox.Show("PartCount уже открыт.","PartCount EXE");Shutdown();return;}
                guard=mutex;
            }
            else
            {
                if(File.Exists(LogPath))File.Delete(LogPath);
                smokeDirectory=Path.Combine(Path.GetTempPath(),"PartCountSmoke-"+Guid.NewGuid().ToString("N"));
            }
            Log("Starting PartCount 0.1.1");
            ValidateImages();
            var window=new MainWindow(smoke?Path.Combine(smokeDirectory!,"state.json"):null);
            MainWindow=window;
            if(!smoke)ShutdownMode=ShutdownMode.OnMainWindowClose;
            window.Show();
            Log("Main window created.");
            if(smoke)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
                    try{window.RunSmokeTest();Log("SMOKE PASS");Shutdown(0);}
                    catch(Exception ex){Fail(ex);}
                }));
            }
        }
        catch(Exception ex){Fail(ex);}
    }
    private void ValidateImages()
    {
        string[] names=["01_header.png","02_plan_panel_clean.png","ECFB59CC-E401-4688-BA14-0F2E2F385BBA.png","04_led_field_clean.png","08_progress_bar.png","09_minus_button_idle.png","09_minus_button_pressed.png","09_minus_button_disabled.png","10_plus_button_idle.png","10_plus_button_pressed.png","11_reset_button.png","12_new_batch_tab.png","13_history_tab.png","14_settings_tab.png","production-center-icon-192.png"];
        foreach(string name in names)
        {
            try
            {
                var resource=GetResourceStream(new Uri("pack://application:,,,/Assets/"+name,UriKind.Absolute)) ?? throw new FileNotFoundException(name);
                using var stream=resource.Stream;
                var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
                int stride=checked((frame.PixelWidth*frame.Format.BitsPerPixel+7)/8);
                frame.CopyPixels(new byte[checked(stride*frame.PixelHeight)],stride,0);
            }
            catch(Exception ex){throw new InvalidDataException("Cannot decode embedded asset: "+name,ex);}
        }
    }
    private void Fail(Exception ex)
    {
        Log(ex.ToString());
        if(!smoke)MessageBox.Show("Не удалось запустить PartCount.\n"+ex.Message+"\nЖурнал: "+LogPath,"PartCount EXE",MessageBoxButton.OK,MessageBoxImage.Error);
        Shutdown(1);
    }
    protected override void OnExit(ExitEventArgs e)
    {
        guard?.ReleaseMutex();guard?.Dispose();
        if(smokeDirectory!=null)try{Directory.Delete(smokeDirectory,true);}catch{}
        base.OnExit(e);
    }
}
