using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;

class BadgeTile:Border {
 public bool active,reverse;
 public ImageSource mark;
 public double alpha=1;
 protected override void OnRender(DrawingContext dc){
  base.OnRender(dc);
  if(!active)return;
  dc.PushOpacity(alpha);
  if(mark==null)dc.DrawRoundedRectangle(Brushes.DeepSkyBlue,null,new Rect(ActualWidth/2-5,reverse?0:ActualHeight-3,10,3),1.5,1.5);
  else{
   double width=Math.Min(ActualWidth,Math.Max(6,Math.Min(20,mark.Width)));
   double height=Math.Min(8,width*mark.Height/Math.Max(1,mark.Width));
   if(reverse)dc.PushTransform(new ScaleTransform(1,-1,0,ActualHeight*.5));
   dc.DrawImage(mark,new Rect((ActualWidth-width)/2,ActualHeight-height,width,height));
   if(reverse)dc.Pop();
  }
  dc.Pop();
 }
}
partial class Dock {
 delegate bool WindowVisitor(IntPtr h,IntPtr data);
 [DllImport("user32.dll")]static extern bool EnumWindows(WindowVisitor f,IntPtr data);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int n);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr p,int f,StringBuilder b,ref int size);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern int GetApplicationUserModelId(IntPtr p,ref int size,StringBuilder name);
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 class AppWindow{public int processId;public IntPtr h;public string path,title,app;public bool minimized;}
 List<AppWindow> windows=new List<AppWindow>();
 readonly DispatcherTimer monitor=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1000)};
 bool hot,scanning;
 IntPtr hwnd;
 static List<AppWindow> Scan(){
  var result=new List<AppWindow>();int self=System.Diagnostics.Process.GetCurrentProcess().Id;
  EnumWindows((h,l)=>{
   if(!IsWindowVisible(h))return true;
   int cloak;if(DwmGetWindowAttribute(h,14,out cloak,4)==0&&cloak!=0)return true;
   int id;GetWindowThreadProcessId(h,out id);if(id==self)return true;
   var title=new StringBuilder(512);if(GetWindowText(h,title,512)==0)return true;
   var proc=OpenProcess(4096,false,id);if(proc==IntPtr.Zero)return true;
   try{
    int n=1024;var path=new StringBuilder(n);if(!QueryFullProcessImageName(proc,0,path,ref n))return true;
    n=512;var app=new StringBuilder(n);string a=GetApplicationUserModelId(proc,ref n,app)==0?app.ToString():"";
    result.Add(new AppWindow{h=h,processId=id,path=path.ToString(),title=title.ToString(),app=a,minimized=IsIconic(h)});
   }finally{CloseHandle(proc);}
   return true;
  },IntPtr.Zero);
  return result;
 }
 static bool Match(AppWindow w,Item i){
  return i!=null&&((i.AppId!=""&&string.Equals(i.AppId,w.app,StringComparison.OrdinalIgnoreCase))||(i.Target!=""&&!string.IsNullOrEmpty(w.path)&&string.Equals(LaunchPath(i),w.path,StringComparison.OrdinalIgnoreCase)));
 }
 static void ActivateWindow(IntPtr h){
  if(IsIconic(h))ShowWindowAsync(h,9);SetForegroundWindow(h);
 }
 bool Existing(Item i){
  var w=windows.FirstOrDefault(x=>Match(x,i)&&SameWindow(x));
  if(w==null)return false;ActivateWindow(w.h);return true;
 }
 async void UpdateWindows(){
  if(scanning||!IsLoaded||suspended)return;
  if(!fx.Running&&!fx.Activate&&!fx.Minimized&&!cfg.Items.Any(x=>x.OpenExisting))return;
  scanning=true;
  try{
   var list=await System.Threading.Tasks.Task.Run(()=>Scan());
   if(!IsLoaded||suspended)return;
   TrackWindows(list);
   Mark();
  }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}finally{scanning=false;}
 }
 void Mark(){
  foreach(var b in row.Children.OfType<BadgeTile>()){
   var i=b.Tag as Item;bool on=fx.Running&&i!=null&&windows.Any(x=>Match(x,i));
   if(b.active!=on){b.active=on;b.InvalidateVisual();}
  }
 }
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool startupBefore,startupAfter;
 void General(TabControl tabs){
  var p=Page(tabs,L.T("Общие"));
  var langs=new[]{"auto","ru","en"};
  Choice(p,L.T("Язык интерфейса после сохранения"),new[]{"Auto","Русский","English"},Math.Max(0,Array.IndexOf(langs,fx.Language)),v=>fx.Language=langs[v]);
  Toggle(p,L.T("Запускать OrbitDock при входе в Windows"),startupAfter,v=>startupAfter=v);
  Toggle(p,L.T("Сохранять профиль в Settings.ini рядом с программой"),requestedPortable,v=>requestedPortable=v);
  Toggle(p,L.T("Показывать свёрнутые окна на панели"),fx.Minimized,v=>{fx.Minimized=v;UpdateWindows();});
  Toggle(p,L.T("Показывать миниатюры окон"),fx.LivePreview,v=>fx.LivePreview=v);
  Toggle(p,L.T("Отключить анимацию сворачивания"),fx.NoMinAnimation,v=>fx.NoMinAnimation=v);
  Note(p,L.T("Удерживайте Ctrl при сворачивании, чтобы пропустить окно один раз. Ctrl+Alt+Shift переключает исключение для приложения."));
  var reset=Btn(L.T("Очистить исключения"),()=>{fx.ExcludedApps="";UpdateWindows();});p.Children.Add(reset);
  Toggle(p,L.T("Отмечать запущенные программы"),fx.Running,v=>{fx.Running=v;UpdateWindows();});
  Toggle(p,L.T("Переключаться на открытое окно вместо запуска"),fx.Activate,v=>{fx.Activate=v;UpdateWindows();});
  Toggle(p,L.T("Показывать и скрывать панель по Ctrl + Alt + R"),fx.Hotkey,v=>fx.Hotkey=v);
  Note(p,L.T("Метки обновляются раз в секунду. Щёлкните по свёрнутому окну, чтобы восстановить его."));
 }
 bool CommitGeneral(){
  if(!SwitchProfile())return false;
  if(!test&&startupAfter!=startupBefore){
   try{using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
    if(startupAfter)key.SetValue("OrbitDock","\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\"");
    else key.DeleteValue("OrbitDock",false);
   }startupBefore=startupAfter;}catch(Exception ex){MessageBox.Show(ex.Message);return false;}
  }
  if(!test&&fx.Hotkey!=hot){
   if(hot){UnregisterHotKey(hwnd,700);hot=false;}
   else if(!(hot=RegisterHotKey(hwnd,700,0x4003,82))){MessageBox.Show(L.T("Ctrl + Alt + R уже занято другой программой."));fx.Hotkey=false;}
  }
  return true;
 }
 bool suspended;
 void ToggleDock(){
  if(prefs!=null){prefs.Activate();return;}
  if(!suspended){
   suspended=true;
   monitor.Stop();
   watch.Stop();
   clock.Stop();
   draw.Stop();
   frames.Stop();
   Hide();
   foreach(var plugin in sessions.Values)plugin.Locate(this);
   return;
  }
  suspended=false;
  Show();
  Refresh(false);
  Slide(false);
  clock.Start();
  monitor.Start();
  UpdateWindows();
  ReadBin();
 }
 IntPtr HotProc(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool done){
  if(shellMessage!=0&&msg==shellMessage&&w.ToInt32()==0x8006)Flash(l);
  if(msg==0x312&&w.ToInt32()==700){
   ToggleDock();done=true;
  }
  return IntPtr.Zero;
 }
 void SetupWindows(){
  hwnd=new WindowInteropHelper(this).Handle;
  HwndSource.FromHwnd(hwnd).AddHook(HotProc);
  if(!test&&fx.Hotkey)hot=RegisterHotKey(hwnd,700,0x4003,82);
  monitor.Tick+=(s,e)=>{UpdateWindows();ReadBin();};monitor.Start();UpdateWindows();
  Closed+=(s,e)=>{monitor.Stop();if(hot)UnregisterHotKey(hwnd,700);};
 }
}
