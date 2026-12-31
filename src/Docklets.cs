using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Runtime.InteropServices;
partial class Dock {
 static readonly string hostExe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Bridge.exe");
 static string plugins{get{return Path.Combine(old,"Docklets");}}
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,int w,int l);
 class Plugin:IDisposable{
  public WriteableBitmap frame=new WriteableBitmap(128,128,96,96,PixelFormats.Pbgra32,null);
  public Process child;
  MemoryMappedFile map;
  internal MemoryMappedViewAccessor view;
  public int seq;
  int pulse;
  byte[] buffer=new byte[65536],name=new byte[256];
  public string label="";
  public Border tile;
  public string error;
  public void Start(string relative,string config,int edge,string root){
   try{
    string key="OrbitDock-"+Guid.NewGuid().ToString("N");
    map=MemoryMappedFile.CreateNew(key,131384);view=map.CreateViewAccessor();
    string args=Process.GetCurrentProcess().Id+" "+key+" \""+relative+"\" \""+config+"\" \""+(relative.EndsWith(@"\RocketClock.dll",StringComparison.OrdinalIgnoreCase)?@"Icons\Clock.png":"")+"\" "+edge;
    child=Process.Start(new ProcessStartInfo(hostExe,args){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true});
   }catch(Exception e){error=e.Message;}
  }
  public bool Locked{get{return view!=null&&error==null&&view.ReadInt32(65804)!=0;}}
  public void Locate(Dock dock){
   if(view==null||tile==null||!tile.IsLoaded||error!=null)return;
   var element=tile.Child as FrameworkElement;
   if(element==null||element.ActualWidth<=0||element.ActualHeight<=0)return;
   var start=element.PointToScreen(new Point(0,0));
   var end=element.PointToScreen(new Point(element.ActualWidth,element.ActualHeight));
   int v=view.ReadInt32(65808);
   view.Write(65808,v+1);
   view.Write(65812,(int)Math.Min(start.X,end.X));view.Write(65816,(int)Math.Min(start.Y,end.Y));
   view.Write(65820,(int)Math.Max(start.X,end.X));view.Write(65824,(int)Math.Max(start.Y,end.Y));
   view.Write(65828,new[]{1,3,0,2}[dock.side]);
   view.Write(65832,dock.fx.Center<0?0:dock.fx.Center>0?2:1);
   view.Write(65836,dock.IsVisible&&!dock.hidden?1:0);
   System.Threading.Thread.MemoryBarrier();
   view.Write(65808,v+2);
  }
  public bool Supports(int flag){
   return view!=null&&error==null&&(view.ReadInt32(65840)&flag)!=0;
  }
  public bool AcceptFiles{
   get{return view!=null&&error==null&&Supports(1)&&view.ReadInt32(65844)==0;}
  }
  public bool Deliver(string[] paths){
   if(!AcceptFiles||paths.Length==0||paths.Any(p=>string.IsNullOrWhiteSpace(p)||p.Contains("\0")||!Path.IsPathRooted(p)))return false;
   var bytes=Encoding.Unicode.GetBytes(string.Join("\0",paths)+"\0\0");
   if(bytes.Length>65536)return false;
   view.WriteArray(65848,bytes,0,bytes.Length);
   System.Threading.Thread.MemoryBarrier();
   view.Write(65844,bytes.Length);
   if(Notify(0x802a,0))return true;
   view.Write(65844,0);return false;
  }
  bool Notify(int message,int command){
   if(view==null||child==null||child.HasExited)return false;
   int owner;var h=new IntPtr(view.ReadInt32(4));
   return h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out owner)!=0&&owner==child.Id&&PostMessage(h,message,command,0);
  }
  public void Send(int command){
   Notify(command<0?16:0x8029,Math.Max(0,command));
  }
  public void Read(Dock dock){
   if(error==null&&child!=null&&child.HasExited)error=L.T("Доклет остановлен. Перезапустите его через меню.");
   if(error!=null){if(tile!=null){tile.ToolTip=error;tile.Opacity=.45;}return;}
   if(view==null||tile==null)return;
   Locate(dock);
   var current=view.ReadInt32(65800);if(current!=pulse){pulse=current;dock.ClickFx(tile);}
   int v=view.ReadInt32(0);if(v==seq||(v&1)!=0)return;
   view.ReadArray(264,buffer,0,buffer.Length);view.ReadArray(8,name,0,name.Length);
   if(view.ReadInt32(0)!=v)return;
   frame.WritePixels(new Int32Rect(0,0,128,128),buffer,512,0);seq=v;
   var text=Encoding.Default.GetString(name).Split('\0')[0];
   if(label!=text&&text!=""){label=text;dock.SetTitle(tile,label);}
  }
  public void Dispose(){
   Send(-1);var p=child;
   if(p!=null)System.Threading.Tasks.Task.Run(()=>{try{if(!p.WaitForExit(3000)&&!p.HasExited)p.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}finally{p.Dispose();}});
   if(view!=null)view.Dispose();if(map!=null)map.Dispose();
  }
 }
 Dictionary<Item,Plugin> sessions=new Dictionary<Item,Plugin>();
 DispatcherTimer frames=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
 IEnumerable<string> LocalModules(){
  if(!Directory.Exists(plugins)||!File.Exists(hostExe))yield break;
  foreach(var dir in Directory.GetDirectories(plugins)){
   var name=Path.GetFileName(dir);
   if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
   foreach(var path in Directory.GetFiles(dir,"*.dll")){
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)continue;
    yield return Path.Combine("Docklets",name,Path.GetFileName(path));
   }
  }
 }
 void PluginMenu(MenuItem add,int at){
  var menu=new MenuItem{Header=L.T("Доклеты")};
  foreach(var dll in LocalModules()){
   string name=Path.GetFileNameWithoutExtension(dll);
   menu.Items.Add(ActionItem(name,()=>{
    if(!dll.Equals(@"Docklets\RocketClock\RocketClock.dll",StringComparison.OrdinalIgnoreCase)&&MessageBox.Show(L.T("Запустить ")+dll+L.T(" с правами текущего пользователя? Выбирайте только доверенные модули."),"OrbitDock",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    allowed.Add(dll);Add(new Item{Name=name,Special="plugin",Module=dll,Key=Guid.NewGuid().ToString("N")},at);
   }));
  }
  if(menu.Items.Count>0)add.Items.Add(menu);
 }
 HashSet<string> allowed=new HashSet<string>(StringComparer.OrdinalIgnoreCase){@"Docklets\RocketClock\RocketClock.dll"};
 void PluginActions(ContextMenu m,Item i){
  if(i==null||i.Special!="plugin")return;
  m.Items.Add(ActionItem(L.T("Меню доклета"),()=>SendToPlugin(i,3)));
  m.Items.Add(ActionItem(L.T("Настроить доклет…"),()=>SendToPlugin(i,1)));
  m.Items.Add(ActionItem(L.T("Перезапустить доклет"),()=>{
   if(!allowed.Contains(i.Module)&&MessageBox.Show(L.T("Запустить ")+i.Module+"?","OrbitDock",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   allowed.Add(i.Module);StopPlugin(i);Refresh(false);
  }));
 }
 bool PluginAccepts(Item i){
  Plugin plugin;
  return i!=null&&i.Special=="plugin"&&sessions.TryGetValue(i,out plugin)&&plugin.AcceptFiles;
 }
 void SendFiles(Item item,string[] files){
  Plugin plugin;
  if(!sessions.TryGetValue(item,out plugin)||!plugin.Deliver(files))
   MessageBox.Show(L.T("Доклет недоступен или список файлов слишком длинный."),"OrbitDock");
 }
 bool PluginLocked(Border tile){
  if(tile==null)return false;
  var item=tile.Tag as Item;Plugin plugin;
  return item!=null&&item.Special=="plugin"&&sessions.TryGetValue(item,out plugin)&&plugin.Locked;
 }
 void BindPluginPress(Border tile,Item item){
  var hold=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(550)};
  hold.Tick+=(s,e)=>{
   hold.Stop();
   if(pressed!=item||!tile.IsMouseOver||System.Windows.Input.Mouse.LeftButton!=System.Windows.Input.MouseButtonState.Pressed)return;
   pressed=null;
   SendToPlugin(item,4);
  };
  tile.MouseLeftButtonDown+=(s,e)=>{
   hold.Stop();
   Plugin active;
   if(!sessions.TryGetValue(item,out active))return;
   if(e.ClickCount==2&&active.Supports(4)){
    pressed=null;
    SendToPlugin(item,2);
    e.Handled=true;
   }else if(active.Supports(2))hold.Start();
  };
  tile.MouseLeftButtonUp+=(s,e)=>hold.Stop();
  tile.MouseLeave+=(s,e)=>hold.Stop();
  tile.Unloaded+=(s,e)=>hold.Stop();
 }
 void SendToPlugin(Item i,int cmd){Plugin p;if(sessions.TryGetValue(i,out p))p.Send(cmd);}
 void StopPlugin(Item i){Plugin p;if(sessions.TryGetValue(i,out p)){sessions.Remove(i);p.Dispose();}}
 ImageSource PluginImage(Item i,Border tile){
  Plugin p;
  if(!sessions.TryGetValue(i,out p)){
   if(!allowed.Contains(i.Module)||!LocalModules().Contains(i.Module,StringComparer.OrdinalIgnoreCase))return null;
   Guid guid;if(!Guid.TryParseExact(i.Key,"N",out guid))i.Key=Guid.NewGuid().ToString("N");
   sessions.Add(i,p=new Plugin());p.Start(i.Module,Path.Combine(home,i.Key+".ini"),new[]{1,3,0,2}[side],old);
  }
  if(!suspended&&!frames.IsEnabled)frames.Start();
  p.tile=tile;return p.frame;
 }
 void InitPlugins(){
  frames.Tick+=(s,e)=>{foreach(var p in sessions.Values)p.Read(this);};
  Closed+=(s,e)=>{frames.Stop();foreach(var i in sessions.Keys.ToArray())StopPlugin(i);};
 }
 void SyncPlugins(){
  foreach(var i in sessions.Keys.Where(i=>!cfg.Items.Contains(i)).ToArray())StopPlugin(i);
  if(sessions.Count==0)frames.Stop();
 }
}
