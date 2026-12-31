using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;
using System.Threading.Tasks;
partial class Dock{
 [StructLayout(LayoutKind.Sequential,Pack=1)] struct BinInfo{public int cb;public long bytes,count;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHQueryRecycleBin(string drive,ref BinInfo info);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHEmptyRecycleBin(IntPtr owner,string drive,uint flags);
 bool full,reading;
 async void ReadBin(){
  if(reading||!cfg.Items.Any(i=>i.Special=="bin"))return;
  reading=true;
  try{
   var count=await Task.Run(()=>{var data=new BinInfo{cb=Marshal.SizeOf(typeof(BinInfo))};return SHQueryRecycleBin(null,ref data)==0?data.count:-1;});
   if(count>=0&&full!=(count>0)&&!dragging&&menus==0&&IsLoaded){full=count>0;Refresh(false);}
  }finally{reading=false;}
 }
 ImageSource ItemImage(Item i){return BinImage(i,full);}
 ImageSource BinImage(Item i,bool full){
  if(i.Special!="bin"||!full)return IconFor(i);
  var tmp=i.Copy();tmp.Icon=i.FullIcon!=""?i.FullIcon:Path.Combine(old,"Icons","Recycle Bin (full).png");
  return File.Exists(tmp.Icon)?IconFor(tmp):StockIcon(32)??IconFor(i);
 }
 void SpecialMenu(ContextMenu m,Item i){
  if(i==null||i.Sep||!i.Actions)return;
  AddRunningMenu(m,i);
  if(i.Special=="bin"){
   m.Items.Add(ActionItem(L.T("Открыть Корзину"),()=>Run(i)));
   m.Items.Add(ActionItem(L.T("Очистить Корзину…"),()=>{SHEmptyRecycleBin(hwnd,null,0);ReadBin();}));
  }else if(i.Target!=""&&!i.Target.StartsWith("::")&&i.Target!="ms-settings:"){
   m.Items.Add(ActionItem(L.T("Показать в проводнике"),()=>RevealFile(i.Target)));
   FileActions(m,i);
   if(AppTarget(i))
    m.Items.Add(ActionItem(L.T("Открыть новый экземпляр"),()=>{var copy=i.Copy();copy.ForceNew=true;Run(copy);}));
  }
 }
 bool CanMove{get{return !cfg.Locked||(Keyboard.Modifiers&ModifierKeys.Control)!=0;}}
 bool Movable(Item item){return CanMove||(item.Sep&&cfg.FreeDividers);}
 void Unpin(Item item){
  int index=cfg.Items.IndexOf(item);
  if(index<0)return;
  var tile=row.Children.OfType<Border>().FirstOrDefault(b=>b.Tag==item);
  if(tile!=null&&fx.AnimateRemoval&&IsLoaded&&SystemParameters.ClientAreaAnimation)RemoveEffect(tile);
  Remember();cfg.Items.RemoveAt(index);Refresh();
 }
 async void RemoveEffect(Border tile){
  var sprite=removeFrames;
  double length=Math.Max(42,Math.Min(108,unit*1.6));
  var visual=new Grid{Width=length,Height=length,IsHitTestVisible=false};
  var icon=new Image{Width=unit,Height=unit};
  if(sprite!=null)visual.Children.Add(icon);
  else{
   for(int k=0;k<10;k++){
    double angle=k*Math.PI/5;
    var dot=new System.Windows.Shapes.Ellipse{Width=5,Height=5,Fill=k%2==0?Brushes.LightSkyBlue:Brushes.White,RenderTransform=new TranslateTransform()};
    visual.Children.Add(dot);
    var offset=(TranslateTransform)dot.RenderTransform;
    offset.BeginAnimation(TranslateTransform.XProperty,Anim(length*.44*Math.Cos(angle),300));
    offset.BeginAnimation(TranslateTransform.YProperty,Anim(length*.44*Math.Sin(angle),300));
    dot.BeginAnimation(OpacityProperty,Anim(0,300));
   }
  }
  var at=tile.TranslatePoint(new Point(tile.ActualWidth*.5,tile.ActualHeight*.5),this);
  var pop=new System.Windows.Controls.Primitives.Popup{PlacementTarget=this,Placement=System.Windows.Controls.Primitives.PlacementMode.Relative,HorizontalOffset=at.X-length/2,VerticalOffset=at.Y-length/2,Child=visual,IsHitTestVisible=false,AllowsTransparency=true,StaysOpen=true};
  try{
   pop.IsOpen=true;
   if(sprite!=null){
    foreach(var image in sprite){
     if(!IsVisible)break;icon.Source=image;await Task.Delay(Math.Max(15,300/sprite.Length));
    }
   }else await Task.Delay(320);
  }catch(InvalidOperationException ex){Debug.WriteLine(ex.Message);}
  finally{pop.IsOpen=false;}
 }
 bool escapeDrag;
 bool CanRemoveByDrag(bool control){
  return !cfg.Locked||control;
 }
 void DragItem(Border tile,Item i){
  bool overrideLock=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
  pressed=null;dragging=true;escapeDrag=false;
  try{
   var result=DragDrop.DoDragDrop(tile,new DataObject("OrbitDock.Move",cfg.Items.IndexOf(i).ToString()),DragDropEffects.Move);
   if(CanRemoveByDrag(overrideLock)&&result==DragDropEffects.None&&!escapeDrag&&Mouse.LeftButton==MouseButtonState.Released&&cfg.Items.Contains(i)){
    var p=Mouse.GetPosition(panel);
    if(p.X< -28||p.Y< -28||p.X>panel.ActualWidth+28||p.Y>panel.ActualHeight+28){
     Unpin(i);
    }
   }
  }finally{dragging=false;}
 }
 static bool AppTarget(Item i){return i!=null&&LaunchPath(i).EndsWith(".exe",StringComparison.OrdinalIgnoreCase);}
 bool Handles(Item i){return i!=null&&i.Window==IntPtr.Zero&&!i.Sep&&(i.Special=="bin"||PluginAccepts(i)||AppTarget(i)||Directory.Exists(LaunchPath(i)));}
 void PinPaths(string[] paths,int index){
  if(!CanMove||paths.Length==0)return;
  Remember();
  foreach(var path in paths){
   var name=Directory.Exists(path)?Path.GetFileName(path):Path.GetFileNameWithoutExtension(path);
   cfg.Items.Insert(Math.Min(index++,cfg.Items.Count),new Item{Name=string.IsNullOrEmpty(name)?path:name,Target=path,Dir=Path.GetDirectoryName(path)??""});
  }
  Refresh();
 }
 static string Quoted(string path){
  var clean=path.TrimEnd('\\');return "\""+clean+new string('\\',2*(path.Length-clean.Length))+"\"";
 }
 void DropPaths(Item i,string[] paths){
  try{
   if(i.Special=="bin"){
    if(MessageBox.Show(L.T("Переместить в Корзину? Выбрано объектов: ")+paths.Length+"\n"+string.Join("\n",paths.Take(4)),"OrbitDock",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    foreach(var p in paths){
     if(p.StartsWith(@"\\")||Path.GetPathRoot(p)==p||new DriveInfo(Path.GetPathRoot(p)).DriveType!=DriveType.Fixed)throw new IOException(L.T("Для этого диска перемещение в Корзину недоступно."));
     if(Directory.Exists(p))FileSystem.DeleteDirectory(p,UIOption.AllDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException);
     else FileSystem.DeleteFile(p,UIOption.AllDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException);
    }
    ReadBin();
   }else if(Directory.Exists(LaunchPath(i))){
    string destination=LaunchPath(i);
    foreach(var p in paths){
     string dst=Path.Combine(destination,Path.GetFileName(p));
     if(Directory.Exists(p))FileSystem.CopyDirectory(p,dst,UIOption.AllDialogs,UICancelOption.ThrowException);
     else FileSystem.CopyFile(p,dst,UIOption.AllDialogs,UICancelOption.ThrowException);
    }
   }else if(AppTarget(i)){
    var copy=i.Copy();copy.ForceNew=true;copy.Args=(i.Args+" "+string.Join(" ",paths.Select(Quoted))).Trim();Run(copy);
   }
  }catch(OperationCanceledException){}catch(Exception ex){MessageBox.Show(ex.Message,"OrbitDock");}
 }
 static bool AfterTile(Border tile,DragEventArgs e){
  return tile.Tag!=null&&e.GetPosition(tile).X>=tile.ActualWidth/2;
 }
 void MovePinned(int from,int slot){
  if(from<0||from>=cfg.Items.Count)return;
  if(from<slot)slot--;
  slot=Math.Max(0,Math.Min(slot,cfg.Items.Count-1));
  if(from==slot)return;
  Remember(cfg.Items[from].Sep);
  var x=cfg.Items[from];cfg.Items.RemoveAt(from);cfg.Items.Insert(slot,x);
  Refresh();
 }
 void AcceptDrop(Border b,Item i){
  b.AllowDrop=true;
  b.QueryContinueDrag+=(s,e)=>{if(e.EscapePressed)escapeDrag=true;};
  b.DragOver+=(s,e)=>{
   bool files=e.Data.GetDataPresent(DataFormats.FileDrop);
   bool action=files&&Handles(i)&&Math.Abs(e.GetPosition(b).X-b.ActualWidth/2)<Math.Max(6,b.ActualWidth*.27)&&!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
   e.Effects=files?(action||CanMove?DragDropEffects.Copy:DragDropEffects.None):dragging?DragDropEffects.Move:DragDropEffects.None;
   bool after=AfterTile(b,e);
   b.BorderBrush=action?Brushes.Turquoise:Brushes.DeepSkyBlue;
   b.BorderThickness=action?new Thickness(2):after?new Thickness(0,0,2,0):new Thickness(2,0,0,0);
   if(wide){
    var position=e.GetPosition(overflowRow).X-view.HorizontalOffset;
    if(position<14)view.ScrollToHorizontalOffset(view.HorizontalOffset-10);
    if(position>view.ViewportWidth-14)view.ScrollToHorizontalOffset(view.HorizontalOffset+10);
   }
   e.Handled=true;
  };
  b.DragLeave+=(s,e)=>b.BorderThickness=new Thickness(0);
  b.Drop+=(s,e)=>{
   if(dragging&&movingWindow!=IntPtr.Zero){b.BorderThickness=new Thickness(0);e.Handled=true;MoveMini(movingWindow,b);return;}
   int idx=i==null?cfg.Items.Count:cfg.Items.IndexOf(i);
   if(idx<0)idx=row.Children.OfType<Border>().TakeWhile(t=>t!=b).Count(t=>t.Tag is Item&&cfg.Items.Contains((Item)t.Tag));
   if(AfterTile(b,e)&&i!=null&&cfg.Items.Contains(i))idx++;
   bool center=Math.Abs(e.GetPosition(b).X-b.ActualWidth/2)<Math.Max(6,b.ActualWidth*.27);
   b.BorderThickness=new Thickness(0);e.Handled=true;
   if(e.Data.GetDataPresent(DataFormats.FileDrop)){
    var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files==null)return;
    if(center&&!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&Handles(i)){
     var m=new ContextMenu();
     if(i.Special=="plugin")m.Items.Add(ActionItem(L.T("Передать файлы доклету «")+i.Name+"»",()=>SendFiles(i,files)));
     else m.Items.Add(ActionItem(i.Special=="bin"?L.T("В Корзину…"):AppTarget(i)?L.T("Открыть в «")+i.Name+"»":L.T("Скопировать в «")+i.Name+"»",()=>DropPaths(i,files)));
     if(CanMove)m.Items.Add(ActionItem(L.T("Добавить ярлыки"),()=>PinPaths(files,idx)));
     m.Opened+=(a,z)=>menus++;m.Closed+=(a,z)=>menus--;m.PlacementTarget=b;m.IsOpen=true;
    }else PinPaths(files,idx);
   }else if(dragging){
    int from;if(!int.TryParse(e.Data.GetData("OrbitDock.Move") as string,out from)||from<0||from>=cfg.Items.Count)return;
    MovePinned(from,idx);
   }
  };
 }
}
