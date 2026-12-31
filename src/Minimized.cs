using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;

public partial class Effects {
 public bool LivePreview=true,NoMinAnimation;
 public string ExcludedApps="";
}
partial class Dock {
 [StructLayout(LayoutKind.Sequential)] struct Box { public int l,t,r,b; }
 [StructLayout(LayoutKind.Sequential)] struct Pixels { public int width,height; }
 [StructLayout(LayoutKind.Sequential)] struct Props {
  public uint flags; public Box dst,src; public byte opacity; public int visible,client;
 }
 [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr target,IntPtr source,out IntPtr thumb);
 [DllImport("dwmapi.dll")]static extern int DwmQueryThumbnailSourceSize(IntPtr thumb,out Pixels size);
 [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr thumb,ref Props props);
 [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr thumb);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
 delegate void EventFn(IntPtr hook,uint ev,IntPtr h,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr dll,EventFn cb,uint process,uint thread,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("user32.dll")]static extern bool RegisterShellHookWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool DeregisterShellHookWindow(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 int shellMessage;
 EventFn callback;
 IntPtr hook;
 bool dirtyWindows;
 readonly Dictionary<IntPtr,ModifierKeys> presses=new Dictionary<IntPtr,ModifierKeys>();
 readonly HashSet<IntPtr> skipped=new HashSet<IntPtr>();
 readonly HashSet<IntPtr> entering=new HashSet<IntPtr>();
 readonly List<IntPtr> order=new List<IntPtr>();
 readonly Dictionary<IntPtr,int> positions=new Dictionary<IntPtr,int>();
 class Preview {
  public AppWindow window; public Border tile; public IntPtr thumb;
  public Pixels size;public Box last;public int alpha=-1;
 }
 readonly List<Preview> mini=new List<Preview>();
 readonly DispatcherTimer draw=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};
 void SetupMini(){
  shellMessage=RegisterWindowMessage("SHELLHOOK");RegisterShellHookWindow(hwnd);
  callback=(hookId,ev,h,obj,child,thread,time)=>{
   if(!fx.Minimized||h==IntPtr.Zero)return;
   if(ev==0x16)presses[h]=Keyboard.Modifiers;
   if(ev==0x17){skipped.Remove(h);presses.Remove(h);}
   Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(UpdateWindows));
  };
  hook=SetWinEventHook(0x16,0x17,IntPtr.Zero,callback,0,0,2);
  draw.Tick+=(s,e)=>PaintMini();
  Closed+=(s,e)=>{if(hook!=IntPtr.Zero)UnhookWinEvent(hook);DeregisterShellHookWindow(hwnd);ClearMini();};
 }
 static string Identity(AppWindow w){return w.app!=""?w.app:w.path;}
 static bool Excluded(Effects f,string id){return f.ExcludedApps.Split('|').Contains(id,StringComparer.OrdinalIgnoreCase);}
 void ToggleExclusion(string id){
  if(string.IsNullOrEmpty(id))return;
  var list=new HashSet<string>(cfg.Fx.ExcludedApps.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries),StringComparer.OrdinalIgnoreCase);
  if(!list.Remove(id))list.Add(id);cfg.Fx.ExcludedApps=string.Join("|",list);
  if(preview!=null)preview.ExcludedApps=cfg.Fx.ExcludedApps;Save();
 }
 void TrackWindows(List<AppWindow> list){
  if(!fx.Minimized){windows=list;presses.Clear();skipped.Clear();order.Clear();positions.Clear();return;}
  var minimized=list.Where(w=>w.minimized).ToList();
  foreach(var w in minimized){
   ModifierKeys keys;
   if(!presses.TryGetValue(w.h,out keys))continue;
   presses.Remove(w.h);
   if((keys&(ModifierKeys.Control|ModifierKeys.Alt|ModifierKeys.Shift))==(ModifierKeys.Control|ModifierKeys.Alt|ModifierKeys.Shift))
    ToggleExclusion(Identity(w));
   else if((keys&ModifierKeys.Control)!=0)skipped.Add(w.h);
  }
  windows=list;
  skipped.RemoveWhere(h=>!minimized.Any(w=>w.h==h));
  foreach(var h in presses.Keys.Where(h=>!IsWindow(h)).ToArray())presses.Remove(h);
  var shown=minimized.Where(ShowMini).Select(w=>w.h).ToList();
  foreach(var h in order.Where(h=>!shown.Contains(h)).ToArray()){order.Remove(h);positions.Remove(h);entering.Remove(h);dirtyWindows=true;}
  foreach(var h in shown)if(!order.Contains(h)){order.Add(h);entering.Add(h);dirtyWindows=true;}
  if(mini.Any(m=>!shown.Contains(m.window.h))||mini.Count!=shown.Count)dirtyWindows=true;
  if(dirtyWindows&&!dragging&&menus==0){dirtyWindows=false;Refresh(false);}
 }
 bool ShowMini(AppWindow w){return w.minimized&&!skipped.Contains(w.h)&&!Excluded(fx,Identity(w));}
 void Flash(IntPtr source){
  var w=windows.FirstOrDefault(x=>x.h==source);if(w==null)return;
  foreach(var b in row.Children.OfType<Border>()){
   var item=b.Tag as Item;if(item!=null&&(item.Window==source||Match(w,item)))ClickFx(b);
  }
 }
 void ClearMini(){
  draw.Stop();foreach(var m in mini)if(m.thumb!=IntPtr.Zero)DwmUnregisterThumbnail(m.thumb);
  mini.Clear();
 }
 [DllImport("user32.dll",SetLastError=true,EntryPoint="PostMessageW")]
 static extern bool RequestWindowMessage(IntPtr target,uint message,IntPtr wParam,IntPtr lParam);
 static bool SameWindow(AppWindow window){
  int owner;
  return window.processId!=0&&GetWindowThreadProcessId(window.h,out owner)!=0&&owner==window.processId;
 }
 static void RequestClose(AppWindow window){
  const uint WM_CLOSE=0x0010;
  if(!SameWindow(window))return;
  if(RequestWindowMessage(window.h,WM_CLOSE,IntPtr.Zero,IntPtr.Zero))return;
  int error=Marshal.GetLastWin32Error();
  if(IsWindow(window.h))
   MessageBox.Show(new System.ComponentModel.Win32Exception(error).Message,"OrbitDock");
 }
 void MinTiles(double size){
  if(!fx.Minimized)return;
  foreach(var h in order){
   var w=windows.FirstOrDefault(x=>x.h==h&&ShowMini(x));if(w==null)continue;
   var item=new Item{Name=w.title,Target=w.path,Window=h};
   var b=new Border{Width=size+gap,Height=size+10,Background=Paint("#443D92BE"),CornerRadius=new CornerRadius(6),Tag=item,RenderTransform=new TranslateTransform()};
   var im=new Image{Width=size*.88,Height=size*.88,Source=IconFor(item),RenderTransform=new ScaleTransform(),RenderTransformOrigin=new Point(.5,reverse?1:0)};
   if(vertical)im.LayoutTransform=new RotateTransform(-90);
   b.Child=im;SetTitle(b,w.title);
   b.MouseEnter+=(s,e)=>Zoom(b);b.MouseLeave+=(s,e)=>{if(focusTile==b)Zoom(null);};
   b.MouseLeftButtonDown+=(s,e)=>{pressed=item;start=e.GetPosition(row);};
   b.MouseLeftButtonUp+=(s,e)=>{if(pressed==item&&SameWindow(w))ActivateWindow(h);pressed=null;};
   b.MouseMove+=(s,e)=>{
    if(pressed!=item||!CanMove||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(row)-start).Length<=6)return;
    pressed=null;dragging=true;movingWindow=h;
    try{DragDrop.DoDragDrop(b,new DataObject("OrbitDock.Window",h.ToInt64().ToString()),DragDropEffects.Move);}
    finally{movingWindow=IntPtr.Zero;dragging=false;}
   };
   b.MouseRightButtonUp+=(s,e)=>{
    e.Handled=true;var menu=new ContextMenu{PlacementTarget=b};menu.Opened+=(a,z)=>menus++;menu.Closed+=(a,z)=>menus--;
    menu.Items.Add(ActionItem(L.T("Восстановить"),()=>{if(SameWindow(w))ActivateWindow(h);}));
    menu.Items.Add(ActionItem(L.T("Закрыть окно"),()=>RequestClose(w)));
    menu.Items.Add(ActionItem(L.T("Не показывать это приложение"),()=>{ToggleExclusion(Identity(w));UpdateWindows();}));
    menu.Items.Add(ActionItem(L.T("Настройки панели…"),Options));menu.IsOpen=true;
   };
   AcceptDrop(b,item);
   int at;if(positions.TryGetValue(h,out at))row.Children.Insert(Math.Min(at,row.Children.Count),b);else row.Children.Add(b);
   var m=new Preview{window=w,tile=b};mini.Add(m);
   if(fx.LivePreview&&DwmRegisterThumbnail(hwnd,h,out m.thumb)==0){
    if(DwmQueryThumbnailSourceSize(m.thumb,out m.size)!=0||m.size.height<=0||m.size.width<=0){DwmUnregisterThumbnail(m.thumb);m.thumb=IntPtr.Zero;}
    else if(!suspended)draw.Start();
   }
   if(entering.Remove(h))AnimateMinimize(b,size);
  }
 }
 void AnimateMinimize(Border tile,double size){
  if(fx.NoMinAnimation)return;
  // The row rotates with the edge. Move along its local Y axis so that the
  // icon and the DWM destination approach the panel from the workspace.
  var duration=TimeSpan.FromMilliseconds(240);
  var slideIn=new DoubleAnimation((side==0||side==2?1:-1)*size*.65,0,duration){
   EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
  };
  tile.RenderTransform.BeginAnimation(TranslateTransform.YProperty,slideIn);
  tile.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,duration){FillBehavior=FillBehavior.Stop});
 }
 IntPtr movingWindow;
 void MoveMini(IntPtr h,Border target){
  var from=mini.FirstOrDefault(m=>m.window.h==h);if(from==null||target==from.tile)return;
  var layout=row.Children.OfType<Border>().ToList();int to=layout.IndexOf(target);if(to<0)return;
  layout.Remove(from.tile);layout.Insert(Math.Min(to,layout.Count),from.tile);
  order.Clear();positions.Clear();
  for(int j=0;j<layout.Count;j++){var item=layout[j].Tag as Item;if(item!=null&&item.Window!=IntPtr.Zero){order.Add(item.Window);positions[item.Window]=j;}}
  Refresh(false);
 }
 void PaintMini(){
  if(!IsVisible||!IsLoaded)return;
  var source=PresentationSource.FromVisual(this);if(source==null)return;
  var scale=source.CompositionTarget.TransformToDevice;
  foreach(var m in mini){
   if(m.thumb==IntPtr.Zero||!m.tile.IsLoaded)continue;
   var im=(Image)m.tile.Child;
   var rect=im.TransformToAncestor(this).TransformBounds(new Rect(im.RenderSize));
   double ratio=Math.Min(rect.Width/m.size.width,rect.Height/m.size.height);
   var w=m.size.width*ratio;var h=m.size.height*ratio;
   rect=new Rect(rect.X+(rect.Width-w)/2,rect.Y+(rect.Height-h)/2,w,h);
   bool show=!hidden&&rect.Left>=0&&rect.Top>=0&&rect.Right<=ActualWidth+1&&rect.Bottom<=ActualHeight+1;
   var a=scale.Transform(rect.TopLeft);var z=scale.Transform(rect.BottomRight);
   var box=new Box{l=(int)a.X,t=(int)a.Y,r=(int)z.X,b=(int)z.Y};
   int alpha=show?(int)(255*m.tile.Opacity*im.Opacity):0;
   if(m.alpha==alpha&&m.last.Equals(box))continue;
   var p=new Props{flags=13,dst=box,opacity=(byte)alpha,visible=show?1:0};
   if(DwmUpdateThumbnailProperties(m.thumb,ref p)==0){
    im.Visibility=show?Visibility.Hidden:Visibility.Visible;m.alpha=alpha;m.last=box;
   }else{DwmUnregisterThumbnail(m.thumb);m.thumb=IntPtr.Zero;im.Visibility=Visibility.Visible;}
  }
 }
}
