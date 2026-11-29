using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using PartCount.Core;
using WpfPath=System.Windows.Shapes.Path;

namespace PartCount;
public partial class MainWindow : Window
{
    private readonly Store store;
    private Counter state=new();
    private readonly List<WpfPath> ring=new();
    private readonly List<Polygon> bar=new();
    private readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(3)};
    private bool ready, syncing, storageBlocked;
    private static readonly Brush On=BrushOf("#55FF89"), Off=BrushOf("#34413B"), Edge=BrushOf("#6C7970"), BrightEdge=BrushOf("#C3FFCC");
    private static Brush BrushOf(string value) => (Brush)new BrushConverter().ConvertFromString(value)!;
    public MainWindow(string? statePath = null)
    {
        store=new Store(statePath ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PartCount","state.json"));
        InitializeComponent();
        timer.Tick+=(_,_)=>{timer.Stop();StatusPanel.Visibility=Visibility.Collapsed;};
        DataObject.AddPastingHandler(PlanBox,Plan_Paste);
        try{state=store.Load();}
        catch(Exception ex){storageBlocked=true;MessageBox.Show(this,"Не удалось открыть данные. Исходный файл сохранён. Программа работает без сохранения до перезапуска.\n"+ex.Message,"PartCount EXE",MessageBoxButton.OK,MessageBoxImage.Warning);}
        BuildIndicators(); ready=true; Render();
        MaxHeight=SystemParameters.WorkArea.Height;
        Height=Math.Min(Height,SystemParameters.WorkArea.Height);
    }
    internal void RunSmokeTest()
    {
        if (Ring.Children.Count != 32 || Bar.Children.Count != 20 || state.Done != 0)
            throw new InvalidOperationException("Initial UI state is incorrect.");
        PlanBox.Text = "2";
        for (int i=0; i<3; i++) PlusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (DoneText.Text != "3" || PercentText.Text != "100%" || ExtraText.Text != "+1 шт.")
            throw new InvalidOperationException("Counter UI regression.");
        MinusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (DoneText.Text != "2" || store.Load().Done != 2)
            throw new InvalidOperationException("Decrement or persistence regression.");
        UpdateLayout();
        int w=(int)Math.Ceiling(ActualWidth), h=(int)Math.Ceiling(ActualHeight);
        if (w<=0 || h<=0) throw new InvalidOperationException("Window has no layout.");
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(this);
    }
    private static Point At(double radius,double deg)
    {
        var t=deg*Math.PI/180;return new Point(80+radius*Math.Cos(t),76+radius*Math.Sin(t));
    }
    private void BuildIndicators()
    {
        for(int i=0;i<32;i++)
        {
            double a=-90+i*360.0/32+.8,b=-90+(i+1)*360.0/32-.8;
            var fig=new PathFigure{StartPoint=At(71,a),IsClosed=true};
            fig.Segments.Add(new ArcSegment(At(71,b),new Size(71,71),0,false,SweepDirection.Clockwise,true));
            fig.Segments.Add(new LineSegment(At(60,b),true));
            fig.Segments.Add(new ArcSegment(At(60,a),new Size(60,60),0,false,SweepDirection.Counterclockwise,true));
            var geometry=new PathGeometry();geometry.Figures.Add(fig);
            var path=new WpfPath{Data=geometry,StrokeThickness=.65};ring.Add(path);Ring.Children.Add(path);
        }
        for(int i=0;i<20;i++)
        {
            double x=i*18.4;var p=new Polygon{Points=new PointCollection{new(x+5,0),new(x+18,0),new(x+13,13),new(x,13)}};
            bar.Add(p);Bar.Children.Add(p);
        }
    }
    private void Render(bool updateInput=true)
    {
        if(updateInput){syncing=true;PlanBox.Text=state.Plan?.ToString()??"";syncing=false;}
        DoneText.Text=state.Done.ToString();LeftText.Text=state.Left+" шт.";ExtraText.Text="+"+state.Extra+" шт.";
        PercentText.Text=(int)Math.Floor(state.Percent+.5)+"%";
        int nr=state.Segments(32),nb=state.Segments(20);
        for(int i=0;i<ring.Count;i++){ring[i].Fill=i<nr?On:Off;ring[i].Stroke=i<nr?BrightEdge:Edge;}
        for(int i=0;i<bar.Count;i++)bar[i].Fill=i<nb?On:Off;
        MinusButton.IsEnabled=state.Done>0;PlusButton.IsEnabled=state.Done<Counter.Max;
    }
    private void Save()
    {
        if(storageBlocked){Notice("Данные не сохраняются: ошибка чтения файла.");return;}
        try{store.Save(state);}catch(Exception ex){Notice("Ошибка сохранения: "+ex.Message);}
    }
    private void Notice(string message){StatusText.Text=message;StatusPanel.Visibility=Visibility.Visible;timer.Stop();timer.Start();}
    private void Plan_Input(object sender,TextCompositionEventArgs e)=>e.Handled=e.Text.Any(c=>c<'0'||c>'9');
    private void Plan_Paste(object sender,DataObjectPastingEventArgs e)
    {
        if(!e.DataObject.GetDataPresent(DataFormats.UnicodeText) || e.DataObject.GetData(DataFormats.UnicodeText) is not string s || s.Any(c=>c<'0'||c>'9'))e.CancelCommand();
    }
    private void Plan_Changed(object sender,TextChangedEventArgs e)
    {
        if(!ready||syncing)return;
        state.SetPlan(int.TryParse(PlanBox.Text,out int p)?p:null);Save();Render(false);
    }
    private void PlanUp_Click(object sender,RoutedEventArgs e){state.SetPlan(Math.Min(Counter.Max,(state.Plan??0)+1));Save();Render();}
    private void PlanDown_Click(object sender,RoutedEventArgs e){state.SetPlan(Math.Max(1,(state.Plan??1)-1));Save();Render();}
    private void Plus_Click(object sender,RoutedEventArgs e){state.Change(1);Save();Render();}
    private void Minus_Click(object sender,RoutedEventArgs e){state.Change(-1);Save();Render();}
    private bool Confirm(string text)=>MessageBox.Show(this,text,"PartCount EXE",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    private void Reset_Click(object sender,RoutedEventArgs e)
    {
        if(state.ConfirmReset&&!Confirm("Сбросить готовые детали? План останется прежним."))return;
        state.Done=0;Save();Render();if(!storageBlocked)Notice("Счётчик обнулён");
    }
    private void NewBatch_Click(object sender,RoutedEventArgs e)
    {
        if(!Confirm("Начать новую партию? Текущая будет сохранена в истории."))return;
        state.NewBatch(DateTimeOffset.Now);Save();Render();if(!storageBlocked)Notice("Новая партия");
    }
    private void Window_KeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.N && Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;NewBatch_Click(sender,e);}
    }
    private Window Dialog(string title,UIElement content,double width=440,double height=380)
    {
        var root=new DockPanel{Margin=new Thickness(16)};
        var close=new Button{Content="Закрыть",Padding=new Thickness(18,7,18,7),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(close,Dock.Bottom);root.Children.Add(close);root.Children.Add(content);
        var w=new Window{Title=title,Width=width,Height=height,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=BrushOf("#17231E"),Foreground=BrushOf("#D9E4DF"),Content=root,ShowInTaskbar=false};
        close.Click+=(_,_)=>w.Close();return w;
    }
    private void History_Click(object sender,RoutedEventArgs e)
    {
        var stack=new StackPanel();
        if(state.History.Count==0)stack.Children.Add(new TextBlock{Text="Завершённых партий пока нет"});
        foreach(var batch in state.History)
        {
            stack.Children.Add(new Border{Margin=new Thickness(0,0,0,7),Padding=new Thickness(10),Background=BrushOf("#293B31"),CornerRadius=new CornerRadius(6),Child=new TextBlock{Text=$"{batch.Time.ToLocalTime():dd.MM.yyyy HH:mm}\nПлан: {batch.Plan?.ToString()??"—"}   Готово: {batch.Done}   Запас: +{batch.Extra}",TextWrapping=TextWrapping.Wrap}});
        }
        Dialog("История партий",new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}).ShowDialog();
    }
    private void Settings_Click(object sender,RoutedEventArgs e)
    {
        var stack=new StackPanel();var box=new CheckBox{Content="Подтверждать сброс",IsChecked=state.ConfirmReset,Foreground=BrushOf("#D9E4DF"),Margin=new Thickness(0,0,0,12)};
        box.Checked+=(_,_)=>{state.ConfirmReset=true;Save();};box.Unchecked+=(_,_)=>{state.ConfirmReset=false;Save();};
        stack.Children.Add(box);stack.Children.Add(new TextBlock{Text="PartCount EXE 0.1.1\nОфлайн • данные хранятся на этом компьютере\n%LOCALAPPDATA%\\PartCount\\state.json",TextWrapping=TextWrapping.Wrap});
        Dialog("Настройки",stack,430,240).ShowDialog();
    }
}