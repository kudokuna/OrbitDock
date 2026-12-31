using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Xml.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;
using Screen=System.Windows.Forms.Screen;
using Path=System.IO.Path;

public class Item {
 internal IntPtr Window;
 internal string LinkSource,LinkPath;
 internal DateTime LinkTime;
 internal long LinkSize;
 public string Name="",Target="",Args="",Dir="",Icon="",AppId="";
 public Item Copy(){return (Item)MemberwiseClone();}
 public string Special="",Module="",Key="";
 public int WindowMode;
 public bool OpenExisting,ForceNew; public string FullIcon="";public bool Actions=true;
 public bool Sep;
}
public class Settings {
 public string IconFolders="";
 public List<Item> Items=new List<Item>();
 public Effects Fx=new Effects();
 public List<Layout> Layouts=new List<Layout>();public bool Locked,FreeDividers;
 public int Size=36;
 public bool Bottom=false;
 public string ScreenName="";
}
partial class Dock:Window {
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitDock");
 static string file;
 static bool test,cancel,clean;
 static XmlSerializer xml=new XmlSerializer(typeof(Settings));
 Settings cfg;
 StackPanel row=new StackPanel{Orientation=Orientation.Horizontal};
 SkinPanel panel; ScrollViewer view;
 readonly Canvas overflowRow=new Canvas();
 readonly TranslateTransform scrollAnchor=new TranslateTransform();
 Dictionary<string,ImageSource> cache=new Dictionary<string,ImageSource>();
 bool picking;
 int beats;
 static string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
 static string old=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"RocketDock");
 static Brush Paint(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
 ImageSource IconFor(Item i){
  string key=i.Icon+"|"+i.Target;
  ImageSource img;
  if(cache.TryGetValue(key,out img))return img;
  foreach(string p in new[]{i.Icon,i.Target}){
   if(!File.Exists(p)&&!Directory.Exists(p))continue;
   try{
    if(PictureFile(p)){
     img=ReadPicture(p);
    }else{
     img=SystemIcon(p);
    }
    if(!img.IsFrozen)img.Freeze();cache[key]=img;return img;
   }catch{}
  }
  if(i.Target==computer)return StockIcon(94);
  if(i.Target==recycle)return StockIcon(31);
  if(i.Target=="ms-settings:"){
   try{img=SystemIcon(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"ImmersiveControlPanel","SystemSettings.exe"));if(!img.IsFrozen)img.Freeze();cache[key]=img;return img;}catch{return StockIcon(106);}
  }
  return null;
 }
 void Run(Item i){
  try{
   if(i.Special=="plugin"){SendToPlugin(i,0);return;}
   if(i.Special=="empty"){if(CanMove&&cfg.Items.Contains(i))Edit(i,cfg.Items.IndexOf(i));return;}
   if(i.Special=="settings"){Options();return;}if(i.Special=="quit"){Close();return;}
   if(i.Special=="search"){Search();return;}
   if(!i.ForceNew&&(fx.Activate||i.OpenExisting)&&Existing(i))return;
   var p=new ProcessStartInfo{UseShellExecute=true,FileName=i.Target,Arguments=i.Args};
   if(i.AppId!=""){p.FileName=explorer;p.Arguments=@"shell:AppsFolder\"+i.AppId;}
   else if(i.Target.StartsWith("::")){p.FileName=explorer;p.Arguments="shell:"+i.Target;}
   p.WindowStyle=i.WindowMode==1?ProcessWindowStyle.Minimized:i.WindowMode==2?ProcessWindowStyle.Maximized:ProcessWindowStyle.Normal;
   if(Directory.Exists(i.Dir))p.WorkingDirectory=i.Dir;
   Process.Start(p);
  }catch(Exception ex){MessageBox.Show(ex.Message+"\n"+i.Target,"OrbitDock");}
 }
 static MenuItem ActionItem(string name,Action action){
  var m=new MenuItem{Header=name};m.Click+=(s,e)=>action();return m;
 }
 void Add(Item i,int at){if(cfg.Locked)return;Remember();cfg.Items.Insert(Math.Min(at,cfg.Items.Count),i);Refresh();}
 void AddFile(string path,int at){Add(new Item{Name=Path.GetFileNameWithoutExtension(path),Target=path,Dir=Path.GetDirectoryName(path)},at);}
 async void Pick(int at){
  if(picking)return;
  picking=true;
  string result=Path.Combine(Path.GetDirectoryName(file),test&&!cancel?"orbit-smoketest.txt":Guid.NewGuid().ToString("N")+".txt");
  try{
   if(File.Exists(result))File.Delete(result);
   string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Picker.exe");
   using(var proc=Process.Start(new ProcessStartInfo(exe,"\""+result+"\" "+L.Language){UseShellExecute=false})){
    while(!proc.HasExited)await System.Threading.Tasks.Task.Delay(150);
   }
   if(!File.Exists(result))return;
   var lines=File.ReadAllLines(result);
   if(lines.Length<2||!System.Text.RegularExpressions.Regex.IsMatch(lines[0],@"^[\w.-]+![\w.-]+$"))return;
   var id=lines[0];
   if(!cfg.Items.Any(x=>x.AppId==id))Add(new Item{AppId=id,Name=lines[1],Icon=Path.Combine(home,id,"icon.png")},at);
  }catch(Exception ex){if(test)File.WriteAllText(file+".error",ex.ToString());else MessageBox.Show(ex.Message,"OrbitDock");}
  finally{picking=false;if(File.Exists(result))File.Delete(result);}
 }
 ContextMenu Menu(Item i){
  var m=new ContextMenu{FontSize=14};m.Opened+=(s,e)=>menus++;m.Closed+=(s,e)=>menus--;
  int at=i==null?cfg.Items.Count:cfg.Items.IndexOf(i)+1;
  var add=new MenuItem{Header=L.T("Добавить элемент")};
  add.Items.Add(ActionItem(L.T("Приложение из Store"),()=>Pick(at)));
  add.Items.Add(ActionItem(L.T("Программа или файл…"),()=>{var d=new OpenFileDialog();if(d.ShowDialog()==true)AddFile(d.FileName,at);}));
  MoreItems(add,at);PluginMenu(add,at);
  add.Items.Add(ActionItem(L.T("Разделитель"),()=>Add(new Item{Sep=true},at)));
  add.IsEnabled=!cfg.Locked;m.Items.Add(add);SpecialMenu(m,i);PluginActions(m,i);
  if(i!=null&&i.Sep){
   var free=ActionItem(L.T("Разрешить перемещение разделителей"),()=>{cfg.FreeDividers=!cfg.FreeDividers;Refresh();});
   free.IsChecked=cfg.FreeDividers;m.Items.Add(free);
  }
  if(i!=null&&!i.Sep&&!cfg.Locked)m.Items.Add(ActionItem(L.T("Свойства значка…"),()=>Edit(i,at)));
  if(i!=null&&!cfg.Locked)m.Items.Add(ActionItem(L.T("Убрать с панели"),()=>Unpin(i)));
  m.Items.Add(new Separator());
  m.Items.Add(ActionItem(L.T("Настройки панели…"),Options));
  Tools(m);var size=new MenuItem{Header=L.T("Размер значков")};
  foreach(int n in new[]{26,30,36,42,48,56}){
   var item=ActionItem(n+L.T(" пикс."),()=>{cfg.Size=n;Refresh();});item.IsChecked=cfg.Size==n;size.Items.Add(item);
  }
  m.Items.Add(size);
  var edges=new MenuItem{Header=L.T("Положение на экране")};
  for(int j=0;j<4;j++){int edge=j;var action=ActionItem(L.T(sides[j]),()=>{cfg.Fx.Side=edge;cfg.Bottom=edge==1;Refresh();});action.IsChecked=edge==side;edges.Items.Add(action);}m.Items.Add(edges);
  var screens=new MenuItem{Header=L.T("Монитор")};
  foreach(var screen in Screen.AllScreens){
   var item=ActionItem((screen.Primary?L.T("Основной  "):"")+screen.DeviceName,()=>{cfg.ScreenName=screen.DeviceName;Refresh();});
   item.IsChecked=cfg.ScreenName!="*"&&screen.DeviceName==Current().DeviceName;screens.Items.Add(item);
  }
  var spanScreens=ActionItem(L.T("Все мониторы"),()=>{cfg.ScreenName="*";Refresh();});
  spanScreens.IsChecked=cfg.ScreenName=="*";screens.Items.Add(spanScreens);
  m.Items.Add(screens);
  var hide=ActionItem(L.T("Автоматически скрывать панель"),()=>{cfg.Fx.AutoHide=!cfg.Fx.AutoHide;Refresh();});
  hide.IsChecked=cfg.Fx.AutoHide;m.Items.Add(hide);
  m.Items.Add(ActionItem(L.T("Сохранить снимок панели…"),SaveDockImage));
  m.Items.Add(new Separator());m.Items.Add(ActionItem(L.T("Закрыть OrbitDock"),Close));return m;
 }
 RenderTargetBitmap CaptureDock(){
  UpdateLayout();
  var device=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
  int width=Math.Max(1,(int)Math.Ceiling(ActualWidth*device.M11));
  int height=Math.Max(1,(int)Math.Ceiling(ActualHeight*device.M22));
  var shot=new RenderTargetBitmap(width,height,96*device.M11,96*device.M22,PixelFormats.Pbgra32);
  // DWM thumbnails are composited outside WPF. Use the application icon in
  // the exported panel and restore live previews even if rendering fails.
  var previews=mini.Select(t=>t.tile.Child).OfType<Image>().Where(x=>x.Visibility==Visibility.Hidden).ToArray();
  try{
   foreach(var image in previews)image.Visibility=Visibility.Visible;
   UpdateLayout();shot.Render(this);shot.Freeze();
   return shot;
  }finally{
   foreach(var image in previews)image.Visibility=Visibility.Hidden;
  }
 }
 void SaveDockImage(){
  var dialog=new Microsoft.Win32.SaveFileDialog{Title=L.T("Сохранить снимок панели…"),FileName="OrbitDock-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png",DefaultExt=".png",Filter="PNG|*.png"};
  if(dialog.ShowDialog(this)!=true)return;
  try{
   var png=new PngBitmapEncoder();
   png.Frames.Add(BitmapFrame.Create(CaptureDock()));
   using(var stream=new MemoryStream()){
    png.Save(stream);File.WriteAllBytes(dialog.FileName,stream.ToArray());
   }
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"OrbitDock");}
 }
 Screen Current(){return Screen.AllScreens.FirstOrDefault(x=>x.DeviceName==cfg.ScreenName)??Screen.PrimaryScreen;}
 // Use a continuous strip through the primary display. Restrict the cross
 // axis to the common workspace so a short screen cannot hide part of the dock.
 static System.Drawing.Rectangle StripArea(System.Drawing.Rectangle bounds,System.Drawing.Rectangle work,bool verticalStrip){
  return verticalStrip?new System.Drawing.Rectangle(work.Left,bounds.Top,work.Width,bounds.Height)
   :new System.Drawing.Rectangle(bounds.Left,work.Top,bounds.Width,work.Height);
 }
 static System.Drawing.Rectangle MonitorSpan(System.Drawing.Rectangle anchor,IEnumerable<System.Drawing.Rectangle> areas,bool verticalStrip){
  var remaining=areas.Where(rect=>rect!=anchor&&rect.Width>0&&rect.Height>0).ToList();
  var span=anchor;
  while(remaining.Count>0){
   int index=remaining.FindIndex(rect=>verticalStrip
    ?(rect.Top==span.Bottom||rect.Bottom==span.Top)&&Math.Min(span.Right,rect.Right)-Math.Max(span.Left,rect.Left)>=200
    :(rect.Left==span.Right||rect.Right==span.Left)&&Math.Min(span.Bottom,rect.Bottom)-Math.Max(span.Top,rect.Top)>=200);
   if(index<0)break;
   var next=remaining[index];
   remaining.RemoveAt(index);
   var union=System.Drawing.Rectangle.Union(span,next);
   var common=System.Drawing.Rectangle.Intersect(span,next);
   span=verticalStrip
    ?new System.Drawing.Rectangle(common.Left,union.Top,common.Width,union.Height)
    :new System.Drawing.Rectangle(union.Left,common.Top,union.Width,common.Height);
  }
  return span;
 }
 Point start;
 Item pressed;
 void Tile(Item i,double size){
  bool sep=i!=null&&i.Sep;
  var b=new BadgeTile{mark=runningMark,reverse=reverse,alpha=fx.Icons/100.0,Width=sep?(classic?size*.5:12):size+gap,Height=size+10,Background=Brushes.Transparent,CornerRadius=new CornerRadius(9),Tag=i};
  if(sep){
   b.Child=Divider(size);
   if(cfg.Locked&&!cfg.FreeDividers)b.ToolTip=L.T("Удерживайте Ctrl и перетащите разделитель");
   b.MouseEnter+=(s,e)=>{
    Zoom(null);
    if(Movable(i)){
     b.Cursor=vertical?Cursors.SizeNS:Cursors.SizeWE;
     b.Background=Paint("#3865BFFF");
    }
   };
   b.MouseLeave+=(s,e)=>{b.Background=Brushes.Transparent;b.Cursor=null;};
  }
  else{
   var src=i==null?null:i.Special=="plugin"?PluginImage(i,b):ItemImage(i);
   FrameworkElement visual;
   if(src!=null)visual=new Image{Source=src,Width=size,Height=size};
   else visual=new TextBlock{Text=i==null?"+":Symbol(i),Foreground=Paint("#BEEBFF"),FontSize=size*.74,Width=size,Height=size,TextAlignment=TextAlignment.Center,LineHeight=size,LineStackingStrategy=LineStackingStrategy.BlockLineHeight,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   RenderOptions.SetBitmapScalingMode(visual,fx.Quality==0?BitmapScalingMode.NearestNeighbor:fx.Quality==1?BitmapScalingMode.LowQuality:BitmapScalingMode.HighQuality);
   if(vertical)visual.LayoutTransform=new RotateTransform(-90);
   visual.Opacity=fx.Icons/100.0;visual.RenderTransformOrigin=new Point(.5,reverse?1:0);
   var scale=new ScaleTransform();visual.RenderTransform=scale;b.Child=visual;
   b.RenderTransform=new TranslateTransform();
   b.MouseEnter+=(s,e)=>Zoom(b);b.MouseLeave+=(s,e)=>{if(focusTile==b)Zoom(null);};
   if(i!=null&&i.Special=="plugin")BindPluginPress(b,i);
   SetTitle(b,i==null?L.T("Добавить элемент"):i.Name);
  }
  b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;var m=Menu(i);m.PlacementTarget=b;m.IsOpen=true;};
  b.MouseLeftButtonDown+=(s,e)=>{
   start=e.GetPosition(row);pressed=i;
   if(sep&&Movable(i)){b.CaptureMouse();e.Handled=true;}
  };
  b.LostMouseCapture+=(s,e)=>{if(sep&&pressed==i)pressed=null;};
  b.MouseMove+=(s,e)=>{
   if(i!=null&&Movable(i)&&pressed==i&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(row)-start).Length>6){
    if(b.IsMouseCaptured)b.ReleaseMouseCapture();
    DragItem(b,i);
   }
  };
  b.MouseLeftButtonUp+=(s,e)=>{
   if(b.IsMouseCaptured)b.ReleaseMouseCapture();
   if(i==null){var m=Menu(null);m.PlacementTarget=b;m.IsOpen=true;}
   else if(pressed==i&&!sep){ClickFx(b);Run(i);}
   pressed=null;
  };
  AcceptDrop(b,i);
  row.Children.Add(b);
 }
 void Refresh(bool save=true){
  ClearMini();SyncPlugins();focusTile=null;hidden=false;pending.Reset();slide.BeginAnimation(TranslateTransform.YProperty,null);slide.Y=0;
  if(!suspended&&(fx.AutoHide||fx.Raise))watch.Start();else watch.Stop();
  var area=Current().WorkingArea;
  if(cfg.ScreenName=="*"){
   // Ignore taskbar insets at internal seams while retaining them on the
   // edge carrying the panel. A Windows taskbar can split stacked work areas.
   area=MonitorSpan(StripArea(Current().Bounds,area,vertical),
    Screen.AllScreens.Select(screen=>StripArea(screen.Bounds,screen.WorkingArea,vertical)),vertical);
  }
  var transform=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
  var origin=transform.Transform(new Point(area.Left,area.Top));
  double width=vertical?area.Height*transform.M22:area.Width*transform.M11;
  ((Grid)Content).LayoutTransform=vertical?new RotateTransform(90):Transform.Identity;
  Skin();int gaps=cfg.Items.Count(x=>x.Sep),count=cfg.Items.Count-gaps+(classic&&cfg.Items.Count>0?0:1);count=Math.Max(1,count);
  double size=sizeNow;
  double limit=fx.FixedWidth?width*fx.WidthPct/100.0:width-20;
  limit=Math.Max(100,Math.Min(width,limit));
  row.HorizontalAlignment=HorizontalAlignment.Center;
  panel.MinWidth=fx.FixedWidth?limit:0;
  Skin();panel.Padding=new Thickness(10,classic?0:6,10,classic?0:6);unit=size;row.Children.Clear();foreach(var i in cfg.Items)Tile(i,size);if(!classic||cfg.Items.Count==0)Tile(null,size);MinTiles(size);Mark();
  row.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
  wide=row.DesiredSize.Width+26>limit;
  scrollAnchor.BeginAnimation(TranslateTransform.XProperty,null);
  scrollAnchor.X=0;
  if(!wide&&panel.Child==view){
   overflowRow.Children.Remove(row);panel.Child=row;
  }
  if(wide){
   if(panel.Child==row){panel.Child=view;overflowRow.Children.Add(row);}
   overflowRow.Width=row.DesiredSize.Width;
   overflowRow.Height=size+10+Math.Max(0,fx.Max-size);
   Canvas.SetTop(row,reverse?overflowRow.Height-size-10:0);
   view.Margin=new Thickness(0,reverse?size+10-overflowRow.Height:0,0,reverse?0:size+10-overflowRow.Height);
  }
  room=Math.Max(0,width-20-row.DesiredSize.Width-26);
  double extra=Math.Max(16,fx.Max-size+4);
  double space=wide?0:Math.Min(room,Math.Max(0,fx.Max-unit)*(fx.Hover==4?count:fx.Radius*2+1));
  panel.HorizontalAlignment=wide?HorizontalAlignment.Stretch:HorizontalAlignment.Center;
  panel.Margin=new Thickness(0,reverse?extra:0,0,reverse?0:extra);
  double span=wide?limit:Math.Max(panel.MinWidth,Math.Min(width-20,row.DesiredSize.Width+26+space));double thickness=size+bar+extra;
  Width=vertical?thickness:span;Height=vertical?span:thickness;
  double along=(width-span)*(1+fx.Center/100.0)/2;
  Left=origin.X+(vertical?(fx.Side==3?area.Width*transform.M11-thickness-inset:inset):along);
  Top=origin.Y+(vertical?along:(reverse?area.Height*transform.M22-thickness-inset:inset));Layer(false);
  if(save)Save();
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongW")]
 static extern int ReadWindowStyle(IntPtr handle,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowLongW")]
 static extern int WriteWindowStyle(IntPtr handle,int index,int style);
 protected override void OnSourceInitialized(EventArgs e){
  base.OnSourceInitialized(e);
  const int extended=-20,toolWindow=0x80,appWindow=0x40000;
  var handle=new WindowInteropHelper(this).Handle;
  int style=ReadWindowStyle(handle,extended);
  WriteWindowStyle(handle,extended,(style|toolWindow)&~appWindow);
 }
 Dock(Settings profile=null){
  Title="OrbitDock";WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;
  ResizeMode=ResizeMode.NoResize;ShowActivated=false;Width=1;Height=1;UseLayoutRounding=true;
  row.RenderTransform=scrollAnchor;
  overflowRow.Children.Add(row);
  view=new ScrollViewer{Content=overflowRow,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden};
  view.ScrollChanged+=(s,e)=>{if(wide&&e.HorizontalChange!=0)Zoom(null);};
  view.PreviewMouseWheel+=(s,e)=>{view.ScrollToHorizontalOffset(view.HorizontalOffset-e.Delta);e.Handled=true;};
  panel=new SkinPanel{Child=view,Padding=new Thickness(10,6,10,6),Background=new LinearGradientBrush(Color.FromArgb(240,42,49,65),Color.FromArgb(245,18,22,31),90),BorderBrush=Paint("#606B88A8"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(17)};
  var surface=new Grid{ClipToBounds=true};surface.Children.Add(panel);Content=surface;panel.MouseRightButtonUp+=(s,e)=>{if(!e.Handled){var m=Menu(null);m.PlacementTarget=panel;m.IsOpen=true;}};InitEffects();InitPlugins();clock.Tick+=(s,e)=>{if(fx.Schedule&&applied!=ThemeAt(DateTime.Now.Hour))Refresh(false);};clock.Start();Closed+=(s,e)=>clock.Stop();
  cfg=profile??(File.Exists(file)?Load():Initial(clean));L.Set(cfg.Fx.Language);
  Loaded+=(s,e)=>{SetupWindows();SetupMini();Refresh(!File.Exists(file));if(test)Test();};
  Closed+=(s,e)=>{SystemEvents.DisplaySettingsChanged-=Display;};
  SystemEvents.DisplaySettingsChanged+=Display;
 }
 void Display(object s,EventArgs e){Dispatcher.BeginInvoke(new Action(()=>Refresh()));}
 async void Test(){
  var t=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
  t.Tick+=(s,e)=>beats++;t.Start();
  int n=cfg.Items.Count;
  var m=Menu(null);var a=(MenuItem)m.Items[0];var x=(MenuItem)a.Items[0];x.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  for(int j=0;j<180&&picking;j++)await System.Threading.Tasks.Task.Delay(100);
  t.Stop();
  var saved=Load();
  File.WriteAllText(file+".report",string.Format("64bit={0}, imported={1}, separators={2}, cached={3}, UI ticks={4}, saved={5}, app={6}, icon={7}, width={8}",Environment.Is64BitProcess,n,cfg.Items.Count(y=>y.Sep),cache.Count,beats,saved.Items.Count,saved.Items.Count==0?"":saved.Items.Last().AppId,saved.Items.Count>0&&File.Exists(saved.Items.Last().Icon),Width));
  Close();
 }
 [STAThread] static void Main(string[] args){
  clean=args.Contains("/clean");test=args.Contains("/test");cancel=args.Contains("/cancel");
  SelectProfile();
  bool first;
  using(var mutex=new System.Threading.Mutex(true,"Local\\OrbitDock.Panel"+(test?".Test":""),out first)){
   if(!first)return;
   try{
    var selected=OpenProfile(ConfirmRecovery);if(selected==null)return;
    var app=new Application();app.Run(new Dock(selected));
   }
   catch(Exception ex){File.WriteAllText(file+".error",ex.ToString());if(!test)MessageBox.Show(ex.Message,"OrbitDock");}
  }
 }
}
