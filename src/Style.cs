using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;

class SkinPanel:Border {
 public BitmapSource[] parts;
 public bool flipBackground;
 public int L,R,T,B,ol,oright,ot,ob;
 public double alpha=1;
 public int vintage;
 static LinearGradientBrush Gradient(params string[] colors){
  var brush=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
  for(int j=0;j<colors.Length;j++){
   brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(colors[j]),j/(double)(colors.Length-1)));
  }
  brush.Freeze();
  return brush;
 }
 static readonly Brush silver=Gradient("#FBFDFF","#BCC8D4","#828E9E","#C4CFDC","#8293A6");
 static readonly Brush midnight=Gradient("#C857829B","#DE243A52","#EF091625","#DD101E2B");
 static readonly Brush timber=Gradient("#F1CC88","#B97939","#764123","#BE7C37","#62331D");
 static readonly Brush shine=Gradient("#AFFFFFFF","#12FFFFFF");
 static readonly Pen rim=new Pen(new SolidColorBrush(Color.FromArgb(150,255,255,255)),1);
 static readonly Pen stripeStrong=new Pen(new SolidColorBrush(Color.FromArgb(26,255,255,255)),1);
 static readonly Pen stripe=new Pen(new SolidColorBrush(Color.FromArgb(13,255,255,255)),1);
 static readonly Pen groove=new Pen(new SolidColorBrush(Color.FromArgb(80,19,27,36)),1);
 void DrawClassic(DrawingContext dc){
  double w=ActualWidth,h=ActualHeight;if(w<4||h<4)return;
  double radius=vintage==1?7:vintage==2?12:4;
  var box=new Rect(1,1,w-2,h-2);
  dc.DrawRoundedRectangle(vintage==1?silver:vintage==2?midnight:timber,rim,box,radius,radius);
  dc.PushClip(new RectangleGeometry(box,radius,radius));
  if(vintage==1){
   for(int j=2;j<h;j+=2)dc.DrawLine(j%6==0?stripeStrong:stripe,new Point(0,j+.5),new Point(w,j+.5));
  }
  if(vintage==3){
   for(int j=0;j<12;j++){
    double y=h*(j+.5)/12;
    var line=new StreamGeometry();
    using(var path=line.Open()){
     path.BeginFigure(new Point(0,y),false,false);
     for(int k=0;k<w;k+=140)path.BezierTo(new Point(k+45,y+3),new Point(k+95,y-3),new Point(k+140,y),true,true);
    }
    dc.DrawGeometry(null,groove,line);
   }
  }
  dc.DrawRoundedRectangle(shine,null,new Rect(1,1,w-2,h*.46),radius,radius);
  dc.DrawRoundedRectangle(null,groove,new Rect(2,2,w-4,h-4),radius,radius);
  dc.Pop();
 }
 public void Load(string dir){
  parts=null;InvalidateVisual();
  if(dir==null)return;
  var ini=Ini(dir,"background");
  var bitmap=Read(dir,ini);
  int w=bitmap.PixelWidth,h=bitmap.PixelHeight;
  L=MarginOf(ini,"Left",w);R=MarginOf(ini,"Right",w);T=MarginOf(ini,"Top",h);B=MarginOf(ini,"Bottom",h);
  ol=MarginOf(ini,"Outside-Left",w);oright=MarginOf(ini,"Outside-Right",w);ot=MarginOf(ini,"Outside-Top",h);ob=MarginOf(ini,"Outside-Bottom",h);
  L=Math.Min((w-1)/2,L+ol);R=Math.Min((w-1)/2,R+oright);T=Math.Min((h-1)/2,T+ot);B=Math.Min((h-1)/2,B+ob);
  int[] x={0,L,w-R,w},y={0,T,h-B,h};
  var cells=new BitmapSource[9];
  for(int i=0;i<9;i++){
   int a=i%3,b=i/3,dx=x[a+1]-x[a],dy=y[b+1]-y[b];
   if(dx>0&&dy>0)cells[i]=new CroppedBitmap(bitmap,new Int32Rect(x[a],y[b],dx,dy));
  }
  parts=cells;
 }
 static int MarginOf(Dictionary<string,string> ini,string key,int limit){
  int n;string v;return ini.TryGetValue(key+"Margin",out v)&&int.TryParse(v,out n)?Math.Min((limit-1)/2,Math.Max(0,n)):0;
 }
 public static Dictionary<string,string> Ini(string dir,string name){
  var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in File.ReadAllLines(Path.Combine(dir,name+".ini"),System.Text.Encoding.Default)){
   int i=line.IndexOf('=');if(i>0)map[line.Substring(0,i).Trim()]=line.Substring(i+1).Trim();
  }
  return map;
 }
 public static BitmapSource Read(string dir,Dictionary<string,string> ini){
  using(var stream=File.OpenRead(Path.Combine(dir,Path.GetFileName(ini["Image"])))){
   var img=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);img.Freeze();return img;
  }
 }
 protected override void OnRender(DrawingContext dc){
  dc.PushOpacity(alpha);
  if(vintage>0)DrawClassic(dc);
  else if(parts==null)base.OnRender(dc);
  else{
   double w=ActualWidth,h=ActualHeight;
   if(flipBackground)dc.PushTransform(new MatrixTransform(1,0,0,-1,0,h));
   double[] x={-ol,Math.Min(w/2,L-ol),Math.Max(w/2,w-R+oright),w+oright},y={-ot,Math.Min(h/2,T-ot),Math.Max(h/2,h-B+ob),h+ob};
   for(int i=0;i<9;i++){
    int a=i%3,b=i/3;if(parts[i]!=null)dc.DrawImage(parts[i],new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]));
   }
   if(flipBackground)dc.Pop();
  }
  dc.Pop();
 }
}
partial class Dock {
 static string[] modern={"Графит","Лёд","Северное сияние","Лаванда","Уголь"};
 static string[] retro={"Хром","Полуночное стекло","Орех"};
 static string skins{get{return Path.Combine(old,"Skins");}}
 const string rocketPrefix="RocketDock · ";
 const string localPrefix="OrbitDock · ";
 static string userSkins{get{return Path.Combine(home,"Skins");}}
 static IEnumerable<string> InstalledThemes(string folder,string prefix){
  try{
   return Directory.GetDirectories(folder).Where(x=>File.Exists(Path.Combine(x,"background.ini")))
    .Select(x=>prefix+Path.GetFileName(x)).OrderBy(x=>x).ToArray();
  }catch(IOException){return new string[0];}catch(UnauthorizedAccessException){return new string[0];}
 }
 static string[] AllThemes(){
  return modern.Concat(retro).Concat(InstalledThemes(userSkins,localPrefix)).Concat(InstalledThemes(skins,rocketPrefix)).ToArray();
 }
 string[] themes=AllThemes();
 ImageSource runningMark;
 BitmapSource[] removeFrames;
 static BitmapSource[] SplitEffect(BitmapSource image){
  int side=Math.Min(image.PixelWidth,image.PixelHeight);
  int longer=Math.Max(image.PixelWidth,image.PixelHeight);
  if(side<=0||longer%side!=0||longer/side>120)return null;
  return Enumerable.Range(0,longer/side).Select(i=>(BitmapSource)new CroppedBitmap(image,new Int32Rect(image.PixelWidth>side?side*i:0,image.PixelHeight>side?side*i:0,side,side))).ToArray();
 }
 void ClassicArtwork(string folder){
  string[] folders={folder,Path.Combine(old,"Defaults","DefaultIndicator"),Path.Combine(old,"Defaults","DefaultPoof")};
  foreach(string dir in folders){
   if(string.IsNullOrWhiteSpace(dir))continue;
   try{
    if(runningMark==null&&File.Exists(Path.Combine(dir,"Indicator.png")))runningMark=ReadPicture(Path.Combine(dir,"Indicator.png"));
    if(removeFrames==null&&File.Exists(Path.Combine(dir,"Poof.png")))removeFrames=SplitEffect(SkinPanel.Read(dir,new Dictionary<string,string>{{"Image","Poof.png"}}));
   }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
  }
 }
 string applied;
 BitmapSource divider;
 DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};
 string ThemeAt(int hour){
  return fx.Schedule&&(fx.Day<fx.Night?hour<fx.Day||hour>=fx.Night:hour>=fx.Night&&hour<fx.Day)?fx.Dark:fx.Theme;
 }
 void Skin(){
  // The panel rotates clockwise on vertical edges. Local +Y then points left.
  panel.flipBackground=side==0||side==2;
  panel.alpha=fx.Glass/100.0;panel.InvalidateVisual();
  string name=ThemeAt(DateTime.Now.Hour);
  if(name==applied)return;
  applied=name;runningMark=null;removeFrames=null;panel.vintage=0;divider=null;panel.Load(null);
  bool local=name.StartsWith(localPrefix,StringComparison.Ordinal);
  if((local||name.StartsWith(rocketPrefix,StringComparison.Ordinal))&&themes.Contains(name)){
   var dir=Path.Combine(local?userSkins:skins,name.Substring((local?localPrefix:rocketPrefix).Length));
   try{
    panel.Load(dir);ClassicArtwork(dir);
    if(File.Exists(Path.Combine(dir,"separator.ini"))){
     try{divider=SkinPanel.Read(dir,SkinPanel.Ini(dir,"separator"));}catch(Exception error){System.Diagnostics.Debug.WriteLine(error.Message);}
    }
    return;
   }
   catch(Exception){panel.Load(null);}
  }
  panel.vintage=Array.IndexOf(retro,name)+1;
  if(panel.vintage>0){ClassicArtwork("");return;}
  int n=Math.Max(0,Array.IndexOf(modern,name));
  string[] top={"#2A3141","#FAFDFF","#114B57","#503F72","#202020"},bottom={"#12161F","#BBCFE3","#17223B","#241F42","#070707"};
  panel.Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top[n]),(Color)ColorConverter.ConvertFromString(bottom[n]),90);
  panel.BorderBrush=Paint(n==2?"#8A6BEAD4":"#667B96BD");
  panel.CornerRadius=new CornerRadius(n==4?6:n==1?32:17);
 }
 UIElement Divider(double size){
  if(divider==null)return new Border{Width=1,Height=size*.64,Background=Paint("#809BAABE")};
  return new Image{Source=divider,Width=Math.Min(12,divider.PixelWidth),Height=size,Stretch=Stretch.Fill};
 }
 void SkinControls(TabControl tabs){
  themes=AllThemes();
  var p=Page(tabs,L.T("Стиль"));
  var buttons=new StackPanel{Orientation=Orientation.Horizontal};
  buttons.Children.Add(Btn(L.T("Папка тем"),()=>{
   try{Directory.CreateDirectory(userSkins);System.Diagnostics.Process.Start(explorer,"\""+userSkins+"\"");}
   catch(Exception ex){MessageBox.Show(ex.Message,"OrbitDock");}
  }));
  buttons.Children.Add(Btn(L.T("Обновить темы"),()=>{
   applied=null;int selected=tabs.SelectedIndex;tabs.Items.RemoveAt(selected);
   int at=tabs.Items.Count;SkinControls(tabs);
   var page=(TabItem)tabs.Items[at];tabs.Items.RemoveAt(at);tabs.Items.Insert(selected,page);
   tabs.SelectedItem=page;Refresh(false);
  }));
  p.Children.Add(buttons);
  Choice(p,L.T("Тема панели"),themes.Select(L.T).ToArray(),Math.Max(0,Array.IndexOf(themes,fx.Theme)),v=>fx.Theme=themes[v]);
  Range(p,L.T("Непрозрачность фона"),0,100,1,fx.Glass," %",v=>{fx.Glass=v;Skin();});
  Range(p,L.T("Непрозрачность значков"),10,100,1,fx.Icons," %",v=>{fx.Icons=v;Refresh(false);});
  Toggle(p,L.T("Увеличенные значки непрозрачны"),fx.Opaque,v=>fx.Opaque=v);

  Toggle(p,L.T("Автоматически менять тему вечером"),fx.Schedule,v=>fx.Schedule=v);
  Choice(p,L.T("Ночная тема"),themes.Select(L.T).ToArray(),Math.Max(0,Array.IndexOf(themes,fx.Dark)),v=>fx.Dark=themes[v]);
  Range(p,L.T("Начало дня"),0,23,1,fx.Day,":00",v=>{fx.Day=v;Refresh(false);});
  Range(p,L.T("Начало ночи"),0,23,1,fx.Night,":00",v=>{fx.Night=v;Refresh(false);});
 }
 void Toggle(StackPanel p,string label,bool initial,Action<bool> set){
  var c=new CheckBox{Content=label,IsChecked=initial,Foreground=Brushes.White,Margin=new Thickness(0,12,0,3)};
  c.Click+=(s,e)=>{set(c.IsChecked==true);Refresh(false);};p.Children.Add(c);
 }
}
public class Layout {
 public string Name;
 public List<Item> Items=new List<Item>();
}
partial class Dock {
 class UndoEntry{
  public List<Item> items;
  public bool dividerOnly;
 }
 Stack<UndoEntry> history=new Stack<UndoEntry>();
 bool CanUndo{
  get{return history.Count>0&&(CanMove||cfg.FreeDividers&&history.Peek().dividerOnly);}
 }
 void Remember(bool dividerOnly=false){
  history.Push(new UndoEntry{items=cfg.Items.Select(x=>x.Copy()).ToList(),dividerOnly=dividerOnly});
 }
 void Undo(){
  if(!CanUndo)return;
  cfg.Items=history.Pop().items;
  Refresh();
 }
 void Profile(string name){
  if(string.IsNullOrWhiteSpace(name))return;
  cfg.Layouts.Add(new Layout{Name=name.Trim(),Items=cfg.Items.Select(x=>x.Copy()).ToList()});Save();
 }
 void Restore(Layout p){Remember();cfg.Items=p.Items.Select(x=>x.Copy()).ToList();Refresh();}
 void Tools(ContextMenu menu){
  menu.Items.Add(ActionItem(L.T("Найти на панели…"),Search));
  var undo=ActionItem(L.T("Отменить изменение"),Undo);undo.IsEnabled=CanUndo;menu.Items.Add(undo);
  var layouts=new MenuItem{Header=L.T("Профили ярлыков")};
  layouts.Items.Add(ActionItem(L.T("Импорт из RocketDock…"),()=>ImportShortcuts(false)));
  layouts.Items.Add(ActionItem(L.T("Импорт из Settings.ini RocketDock…"),()=>ImportShortcuts(true)));
  layouts.Items.Add(new Separator());
  layouts.Items.Add(ActionItem(L.T("Сохранить текущий набор…"),()=>{
   var d=new Window{Title=L.T("Новый профиль"),Width=380,Height=170,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true};
   var p=new StackPanel{Margin=new Thickness(18)};d.Content=p;
   var t=new TextBox{Text=L.T("Профиль ")+(cfg.Layouts.Count+1),FontSize=16,Padding=new Thickness(4),Margin=new Thickness(0,0,0,12)};p.Children.Add(t);
   var ok=Btn(L.T("Сохранить"),()=>{if(string.IsNullOrWhiteSpace(t.Text))return;Profile(t.Text);d.Close();});ok.IsDefault=true;p.Children.Add(ok);d.Loaded+=(s,e)=>{t.Focus();t.SelectAll();};d.ShowDialog();
  }));
  var reset=ActionItem(L.T("Стандартные 5 значков"),()=>Restore(new Layout{Items=Starter().Items}));reset.IsEnabled=!cfg.Locked;layouts.Items.Add(reset);
  foreach(var l in cfg.Layouts){
   var entry=new MenuItem{Header=l.Name+"  ·  "+l.Items.Count};
   var use=ActionItem(L.T("Загрузить"),()=>Restore(l));use.IsEnabled=!cfg.Locked;entry.Items.Add(use);
   entry.Items.Add(ActionItem(L.T("Удалить профиль"),()=>{if(MessageBox.Show(L.T("Удалить профиль «")+l.Name+"»?","OrbitDock",MessageBoxButton.YesNo)==MessageBoxResult.Yes){cfg.Layouts.Remove(l);Save();}}));
   layouts.Items.Add(entry);
  }
  menu.Items.Add(layouts);
  var locked=ActionItem(L.T("Закрепить значки"),()=>{cfg.Locked=!cfg.Locked;Refresh();});locked.IsChecked=cfg.Locked;menu.Items.Add(locked);
 }
 void Search(){
  var w=new Window{Owner=this,Title=L.T("Поиск по панели"),WindowStartupLocation=WindowStartupLocation.CenterScreen,Width=490,Height=440,Topmost=true,Background=Paint("#182130")};
  var p=new DockPanel{Margin=new Thickness(18)};w.Content=p;
  var input=new TextBox{FontSize=18,Padding=new Thickness(8),Margin=new Thickness(0,0,0,12)};
  DockPanel.SetDock(input,System.Windows.Controls.Dock.Top);p.Children.Add(input);
  var list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),FontSize=15};p.Children.Add(list);
  Action filter=()=>{
   list.Items.Clear();foreach(var i in cfg.Items.Where(x=>!x.Sep&&(x.Name+" "+x.Target+" "+x.AppId).IndexOf(input.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)){
    var line=new StackPanel{Orientation=Orientation.Horizontal};
    line.Children.Add(new Image{Source=IconFor(i),Height=26,Width=26,Margin=new Thickness(6)});
    line.Children.Add(new TextBlock{Text=i.Name,VerticalAlignment=VerticalAlignment.Center});
    list.Items.Add(new ListBoxItem{Content=line,Tag=i,Foreground=Brushes.White});
   }
   if(list.Items.Count>0)list.SelectedIndex=0;
  };
  Action go=()=>{var b=list.SelectedItem as ListBoxItem;if(b!=null){w.Close();Run((Item)b.Tag);}};
  input.TextChanged+=(s,e)=>filter();list.MouseDoubleClick+=(s,e)=>go();
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();if(e.Key==Key.Enter)go();
   if((e.Key==Key.Down||e.Key==Key.Up)&&list.Items.Count>0){e.Handled=true;list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.Key==Key.Down?1:-1)));list.ScrollIntoView(list.SelectedItem);}};
  w.Loaded+=(s,e)=>input.Focus();filter();w.ShowDialog();
 }
}
partial class Dock {
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 struct NativeIcon{
  public IntPtr handle;public int index;public uint attributes;
  [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=260)]public string name;
  [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=80)]public string type;
 }
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern IntPtr SHGetFileInfo(string path,uint attr,out NativeIcon icon,uint size,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static BitmapSource SystemIcon(string path){
  NativeIcon ic;SHGetFileInfo(path,0,out ic,(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeIcon)),256);
  if(ic.handle==IntPtr.Zero)throw new IOException();
  try{return System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ic.handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());}finally{DestroyIcon(ic.handle);}
 }
 string Symbol(Item i){
  switch(i.Special){case "empty":return "□";case "settings":return "⚙";case "quit":return "⏻";case "search":return "⌕";case "bin":return "♻";}
  return (i.Name+"?").Substring(0,1);
 }
 void MoreItems(MenuItem add,int at){
  add.Items.Add(ActionItem(L.T("Папка…"),()=>{using(var d=new System.Windows.Forms.FolderBrowserDialog()){if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK)AddFile(d.SelectedPath,at);}}));
  add.Items.Add(ActionItem(L.T("Новый ярлык…"),()=>Edit(null,at)));
  add.Items.Add(ActionItem(L.T("Пустой значок"),()=>Add(new Item{Special="empty",Name=L.T("Пустой значок")},at)));
  add.Items.Add(ActionItem(L.T("Корзина"),()=>Add(new Item{Name=L.T("Корзина"),Special="bin",Target="::{645FF040-5081-101B-9F08-00AA002F954E}",Icon=Path.Combine(old,"Icons","Recycle Bin.png")},at)));
  add.Items.Add(ActionItem(L.T("Настройки панели"),()=>Add(new Item{Name=L.T("Настройки"),Special="settings"},at)));
  add.Items.Add(ActionItem(L.T("Поиск по панели"),()=>Add(new Item{Name=L.T("Поиск"),Special="search"},at)));
  add.Items.Add(ActionItem(L.T("Выход"),()=>Add(new Item{Name=L.T("Закрыть OrbitDock"),Special="quit"},at)));
 }
 TextBox Field(StackPanel p,string label,string value,string kind){
  Note(p,label);var line=new DockPanel{Margin=new Thickness(0,5,0,0)};p.Children.Add(line);
  var text=new TextBox{Text=value,Padding=new Thickness(5),VerticalContentAlignment=VerticalAlignment.Center};
  if(kind=="image"){
   var gallery=Btn(L.T("Библиотека…"),()=>Gallery(Window.GetWindow(text),text));
   DockPanel.SetDock(gallery,System.Windows.Controls.Dock.Right);line.Children.Add(gallery);
  }
  if(kind!=""){
   var b=Btn("…",()=>{
    if(kind=="dir"){using(var d=new System.Windows.Forms.FolderBrowserDialog()){if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK)text.Text=d.SelectedPath;}}
    else{var d=new Microsoft.Win32.OpenFileDialog();if(kind=="image")d.Filter=L.T("Значки|*.png;*.ico;*.exe;*.lnk;*.jpg;*.bmp;*.jpeg;*.gif;*.tiff");if(d.ShowDialog()==true)text.Text=d.FileName;}
   });DockPanel.SetDock(b,System.Windows.Controls.Dock.Right);line.Children.Add(b);
  }
  line.Children.Add(text);return text;
 }
 static string DefaultName(string target){
  if(string.IsNullOrWhiteSpace(target))return L.T("Пустой значок");
  Uri address;
  if(Uri.TryCreate(target,UriKind.Absolute,out address)&&(address.Scheme=="https"||address.Scheme=="http"))return address.Host;
  try{
   string leaf=Path.GetFileNameWithoutExtension(target);
   return string.IsNullOrWhiteSpace(leaf)?target:leaf;
  }catch(ArgumentException){return target;}
 }
 void IconPreview(StackPanel panel,Item item,TextBox field,TextBox target,bool filled){
  var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,6,0,0)};
  var preview=new Image{Width=48,Height=48};
  var symbol=new TextBlock{Width=48,FontSize=32,Foreground=Brushes.White,TextAlignment=TextAlignment.Center};
  Action update=()=>{
   var draft=item.Copy();
   draft.Icon=field.Text.Trim();
   if(target!=null)draft.Target=target.Text.Trim().Trim('"');
   if(filled){
    draft.FullIcon=draft.Icon;
    preview.Source=BinImage(draft,true);
   }else preview.Source=IconFor(draft);
   symbol.Text=Symbol(draft);
   symbol.Visibility=preview.Source==null?Visibility.Visible:Visibility.Collapsed;
   preview.Visibility=preview.Source==null?Visibility.Collapsed:Visibility.Visible;
  };
  row.Children.Add(preview);
  row.Children.Add(symbol);
  row.Children.Add(Btn(L.T("Стандартный значок"),()=>{
   field.Text=item.AppId==""?"":Path.Combine(home,item.AppId,"icon.png");
   update();
  }));
  panel.Children.Insert(panel.Children.IndexOf(field.Parent as DockPanel)+1,row);
  field.TextChanged+=(s,e)=>update();
  if(target!=null)target.LostFocus+=(s,e)=>update();
  update();
 }
 void Edit(Item original,int at){
  draftFolders=cfg.IconFolders;
  var x=original==null?new Item():original.Copy();
  var w=new Window{Title=L.T("Свойства значка"),Owner=this,Width=510,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height-20,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,Background=Paint("#182130"),FontSize=14};
  var p=new StackPanel{Margin=new Thickness(20)};w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  var name=Field(p,L.T("Название"),x.Name,"");
  var icon=Field(p,x.Special=="bin"?L.T("Пустая корзина"):L.T("Значок"),x.Icon,"image");
  var alt=x.Special=="bin"?Field(p,L.T("Полная корзина"),x.FullIcon,"image"):null;
  var acts=new CheckBox{Content=L.T("Дополнительные действия в меню"),IsChecked=x.Actions,Foreground=Brushes.White,Margin=new Thickness(0,12,0,0)};p.Children.Add(acts);
  bool blank=x.Special=="empty";
  bool normal=x.AppId==""&&(x.Special==""||blank);
  var target=Field(p,L.T("Объект"),normal?x.Target:x.AppId!=""?x.AppId:x.Special,normal?"file":"");target.IsReadOnly=!normal;
  var dir=Field(p,L.T("Рабочая папка"),x.Dir,"dir");var args=Field(p,L.T("Аргументы"),x.Args,"");
  IconPreview(p,x,icon,normal?target:null,false);
  if(alt!=null)IconPreview(p,x,alt,null,true);
  dir.IsEnabled=args.IsEnabled=normal;
  var mode=new ComboBox{ItemsSource=new[]{L.T("Обычное окно"),L.T("Свернуть"),L.T("Развернуть")},SelectedIndex=x.WindowMode,Margin=new Thickness(0,12,0,12),Padding=new Thickness(5),IsEnabled=normal};
  p.Children.Add(mode);
  var existing=new ComboBox{ItemsSource=new[]{L.T("Открытие окна по общим настройкам"),L.T("Всегда активировать запущенное окно"),L.T("Всегда запускать новый экземпляр")},SelectedIndex=x.OpenExisting?1:x.ForceNew?2:0,Padding=new Thickness(5),Margin=new Thickness(0,0,0,12)};p.Children.Add(existing);
  var ok=Btn(L.T("Сохранить"),()=>{
   x.Actions=acts.IsChecked==true;if(alt!=null)x.FullIcon=alt.Text.Trim();x.OpenExisting=existing.SelectedIndex==1;x.ForceNew=existing.SelectedIndex==2;
   if(normal&&!blank&&string.IsNullOrWhiteSpace(target.Text)){target.Focus();return;}
   if(blank&&!string.IsNullOrWhiteSpace(target.Text))x.Special="";
   if(normal){x.Target=target.Text.Trim().Trim('"');x.Dir=dir.Text.Trim();x.Args=args.Text;x.WindowMode=mode.SelectedIndex;}
   var label=name.Text.Trim();
   if(label==""||blank&&x.Special==""&&label==original.Name)label=DefaultName(x.Target);
   x.Name=label;x.Icon=icon.Text.Trim();
   cfg.IconFolders=draftFolders;
   if(original==null)Add(x,at);else{Remember();cfg.Items[cfg.Items.IndexOf(original)]=x;cache.Clear();Refresh();}
   w.Close();
  });ok.IsDefault=true;p.Children.Add(ok);w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};w.ShowDialog();
 }
}
partial class Dock {
 void SizePage(TabControl tabs){
  var p=Page(tabs,L.T("Положение"));Choice(p,L.T("Положение на экране"),sides.Select(L.T).ToArray(),side,v=>fx.Side=v);
  Toggle(p,L.T("Задать ширину панели вручную"),fx.FixedWidth,v=>fx.FixedWidth=v);
  Range(p,L.T("Ширина панели"),10,100,1,fx.WidthPct," %",v=>{fx.WidthPct=v;Refresh(false);});
  Toggle(p,L.T("Задать расстояние между значками"),fx.ManualSpacing,v=>fx.ManualSpacing=v);
  Range(p,L.T("Расстояние"),0,36,1,fx.Spacing,L.T(" пкс"),v=>fx.Spacing=v);
  Range(p,L.T("Смещение по границе экрана"),-100,100,1,fx.Center," %",v=>{fx.Center=v;Refresh(false);});
  Toggle(p,L.T("Задать отступ от края"),fx.CustomInset,v=>fx.CustomInset=v);
  Range(p,L.T("Отступ от края"),-15,128,1,fx.Inset,L.T(" пкс"),v=>fx.Inset=v);
  Choice(p,L.T("Расположение"),new[]{L.T("Поверх окон"),L.T("Обычное окно"),L.T("На рабочем столе")},fx.Layer,v=>fx.Layer=v);
  Note(p,L.T("По умолчанию ширина зависит от количества и размера значков. Если они не помещаются, прокручивайте панель колёсиком мыши."));
 }
}
