using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;

class Cats {
    delegate bool Visitor(IntPtr h, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor cb, IntPtr arg);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int key);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static readonly HashSet<string> skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "Codex","ChatGPT","Discord","DiscordPTB","DiscordCanary","explorer","ShellExperienceHost",
        "StartMenuExperienceHost","SearchHost","SearchApp","TextInputHost","SystemSettings",
        "ApplicationFrameHost","Taskmgr","LockApp","LogonUI","CredentialUIBroker","SecurityHealthSystray",
        "SecHealthUI","consent","msiexec","SystemSettingsAdminFlows","WindowsTerminal","conhost"
    };
    static readonly int self = Process.GetCurrentProcess().Id;
    static readonly HashSet<IntPtr> protectedWindows = new HashSet<IntPtr>();
    static Window win;
    static T Find<T>(string id) where T:class { return (T)win.FindName(id); }
    static bool CanClose(bool enabled, bool existing) { return enabled && !existing; }
    static bool Act(IntPtr h, bool close) {
        if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || GetWindow(h,4)!=IntPtr.Zero) return false;
        if((GetWindowLong(h,-20)&0x80)!=0 || (GetWindowLong(h,-16)&0x20000)==0) return false;
        var cls=new StringBuilder(256);
        if(GetClassName(h,cls,256)==0 || cls.ToString()=="#32770") return false;
        int pid;
        if(GetWindowThreadProcessId(h,out pid)==0 || pid==self) return false;
        try {
            using(var p=Process.GetProcessById(pid)) if(skip.Contains(p.ProcessName)) return false;
        } catch(ArgumentException){return false;} catch(InvalidOperationException){return false;}
          catch(System.ComponentModel.Win32Exception){return false;}
        int current;
        if(GetForegroundWindow()!=h || GetWindowThreadProcessId(h,out current)==0 || current!=pid) return false;
        if(CanClose(close,protectedWindows.Contains(h))) {
            protectedWindows.Add(h);
            return PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);
        }
        return ShowWindowAsync(h,6);
    }
    [STAThread] static int Main(string[] args) {
        bool check=args.Length>0 && args[0]=="--check";
        try {
            var app=new Application();
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Cats.xaml"))
                win=(Window)XamlReader.Load(stream);
            using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("Cats.png")) {
                var picture=new BitmapImage();
                picture.BeginInit();
                picture.CacheOption=BitmapCacheOption.OnLoad;
                picture.DecodePixelWidth=846;
                picture.StreamSource=data;
                picture.EndInit();
                picture.Freeze();
                Find<Image>("Pair").Source=picture;
            }
            var setup=Find<StackPanel>("Setup");
            var active=Find<StackPanel>("Active");
            var heading=Find<TextBlock>("Heading");
            var status=Find<TextBlock>("Status");
            var option=Find<CheckBox>("Closing");
            var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(125) };
            DateTime until=DateTime.MinValue;
            bool close=false;
            Func<IntPtr,bool,bool> act=Act;
            Action<IntPtr> inspect=delegate(IntPtr foreground) {
                // A window can be restored between ticks with the same handle.
                if(act(foreground,close)) {
                    until=DateTime.UtcNow.AddSeconds(4);
                    heading.Text="Diva, no distractions!";
                    status.Text="Back to studyin'  <3";
                }
                if(DateTime.UtcNow>until) {
                    heading.Text="Study time";
                    status.Text=close ? "New windows get a close request" : "Other windows get minimized";
                }
            };
            timer.Tick+=delegate { inspect(GetForegroundWindow()); };
            Find<Button>("Start").Click+=delegate {
                protectedWindows.Clear();
                close=option.IsChecked==true;
                if(close && !EnumWindows(delegate(IntPtr h,IntPtr arg) { protectedWindows.Add(h); return true; },IntPtr.Zero)) close=false;
                setup.Visibility=Visibility.Collapsed;
                active.Visibility=Visibility.Visible;
                heading.Text="Study time";
                status.Text="You've got this, diva!";
                until=DateTime.UtcNow.AddSeconds(2);
                timer.Start();
            };
            Find<Button>("Stop").Click+=delegate {
                timer.Stop();
                active.Visibility=Visibility.Collapsed;
                setup.Visibility=Visibility.Visible;
                heading.Text="Study Cats";
            };
            Find<Button>("Quit").Click+=delegate { win.Close(); };
            win.MouseLeftButtonDown+=delegate { win.DragMove(); };
            win.ContentRendered+=delegate {
                var area=SystemParameters.WorkArea;
                win.Left=area.Right-win.ActualWidth-12;
                win.Top=area.Bottom-win.ActualHeight-12;
            };
            if(check) {
                var panel=(FrameworkElement)win.Content; panel.Measure(new Size(348,800));
                panel.Arrange(new Rect(panel.DesiredSize)); 
                if(args.Length>1 && args[1]=="--preview") {
                    panel.UpdateLayout();
                    var frame=new RenderTargetBitmap(348,(int)Math.Ceiling(panel.ActualHeight)+14,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    frame.Render(panel);
                    var encoder=new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(frame));
                    using(var output=System.IO.File.Create("Preview.png")) encoder.Save(output);
                }
                Find<Button>("Start").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!timer.IsEnabled || active.Visibility!=Visibility.Visible) return 3;
                // Simulate repeated restores without touching any desktop windows.
                bool minimized=false;
                int attempts=0;
                act=delegate(IntPtr h,bool closing) {
                    if(minimized || closing || h!=new IntPtr(42)) return false;
                    minimized=true;
                    attempts++;
                    return true;
                };
                for(int i=0;i<20;i++) {
                    minimized=false;
                    inspect(new IntPtr(42));
                    if(!minimized) return 5;
                }
                if(attempts!=20) return 6;
                Find<Button>("Stop").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (timer.IsEnabled || setup.Visibility!=Visibility.Visible) return 4;
                return skip.Contains("CODEX") && skip.Contains("discord") && skip.Contains("chatgpt") && !skip.Contains("chrome")
                    && CanClose(true,false) && !CanClose(true,true) && !CanClose(false,false)
                    && option.IsChecked==false && panel.ActualHeight>200 ? 0 : 2;
            }
            return app.Run(win);
        } catch(Exception e) {
            if(check) Console.Error.WriteLine(e);
            else MessageBox.Show(e.Message,"Study Cats");
            return 1;
        }
    }
}



