using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;

public partial class Effects {
 public string Language="auto";
 public int Side=-1;public bool Activate,Running,Minimized,Hotkey;
 public int WidthPct=75,Spacing=6,Center=0,Inset=0,Quality=2,Layer=0;
 public bool FixedWidth=false,ManualSpacing=false,CustomInset=false;
 public int Hover=2,Max=64,Radius=2,ZoomMs=160,Click=1,ClickMs=360;
 public string Theme="Графит",Dark="Уголь";
 public bool Labels=true,Schedule=false,Opaque=true;
 public int Icons=100,Glass=94,Day=8,Night=20;
 public bool AnimateRemoval=true;
 public bool AutoHide=false;
 public int HideMs=600,ShowMs=100,SlideMs=220;
 public Effects Copy(){return (Effects)MemberwiseClone();}
}
partial class Dock {
 bool classic{get{return panel.parts!=null||panel.vintage>0;}}
 int gap{get{return fx.ManualSpacing?fx.Spacing:(classic?0:6);}}
 int editSize; int sizeNow{get{return preview==null?cfg.Size:editSize;}}
 int inset{get{return fx.CustomInset?fx.Inset:classic?0:5;}}
 int bar{get{return classic?12:24;}}
 static string[] sides={"Сверху","Снизу","Слева","Справа"};
 int side{get{return fx.Side<0?(cfg.Bottom?1:0):fx.Side;}}
 bool vertical{get{return side>=2;}}
 bool reverse{get{return side==1||side==2;}}
 Window prefs;
 Effects preview;
 Effects fx {get{return preview??cfg.Fx;}}
 double unit,room;
 bool wide,hidden,dragging;
 int menus;
 Border focusTile;
 readonly TranslateTransform slide=new TranslateTransform();
 readonly DispatcherTimer watch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
 readonly Stopwatch pending=new Stopwatch();
 void InitEffects(){
  panel.RenderTransform=slide;
  watch.Tick+=(s,e)=>{CheckRaise();CheckEdge();};
  Closed+=(s,e)=>watch.Stop();
 }
 void CheckEdge(){
  if(!fx.AutoHide||menus>0||picking||dragging||prefs!=null){
   pending.Reset();if(hidden)Slide(false);return;
  }
  Point p=Mouse.GetPosition((Grid)Content);
  double y=reverse?(vertical?Width:Height)-p.Y:p.Y;
  bool over=p.X>=0&&p.X<(vertical?Height:Width)&&y>=-Math.Max(6,inset+1)&&y<=(hidden?Math.Max(5,5-inset):unit+bar+1);
  if(!hidden&&IsMouseOver)over=true;
  if(over!=hidden){pending.Reset();return;}
  if(!pending.IsRunning)pending.Start();
  if(pending.ElapsedMilliseconds>=(hidden?fx.ShowMs:fx.HideMs))Slide(!hidden);
 }
 void Slide(bool hide){
  pending.Reset();hidden=hide;
  if(hide)Zoom(null);
  double target=hide?(reverse?1:-1)*(unit+bar-3):0;
  slide.BeginAnimation(TranslateTransform.YProperty,Anim(target,fx.SlideMs));
 }
 static DoubleAnimation Anim(double v,int ms){
  return new DoubleAnimation(v,TimeSpan.FromMilliseconds(ms)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
 }
 double ZoomAmount(Border target,int index,int j,int radius,double delta){
  int distance=Math.Abs(index-j);
  if(target==null||distance>radius)return 0;
  var tile=(Border)row.Children[j];
  if(tile.Tag is Item&&((Item)tile.Tag).Sep)return 0;
  return fx.Hover>=3?delta:delta*(1+Math.Cos(Math.PI*distance/(radius+1)))/2;
 }
 void Zoom(Border target){
  if(focusTile==target||PluginLocked(target))return;
  focusTile=target;
  int index=target==null?-100:row.Children.IndexOf(target);
  double delta=Math.Max(0,fx.Max-unit);
  int radius=fx.Hover==4?row.Children.Count:fx.Hover>=2?fx.Radius:0;
  if(fx.Hover==0)delta=0;
  if(wide){
   // Keep the same scroll extent while animated tiles change their layout widths.
   double viewport=view.ViewportWidth;
   delta=Math.Min(delta,Math.Max(0,viewport-unit-gap));
   double before=0,total=0,center=0;
   for(int j=0;j<row.Children.Count;j++){
    var tile=(Border)row.Children[j];
    var item=tile.Tag as Item;
    double baseWidth=item!=null&&item.Sep?tile.Width:unit+gap;
    double growth=ZoomAmount(target,index,j,radius,delta);
    if(j<index)before+=growth;
    if(j==index){before+=growth*.5;center=total+baseWidth*.5-view.HorizontalOffset;}
    total+=baseWidth;
   }
   double travel=target==null?0:Math.Max(0,(unit+gap+delta)*.5-Math.Min(center,viewport-center));
   double correction=target==null?0:center<viewport*.5?travel:-travel;
   scrollAnchor.BeginAnimation(TranslateTransform.XProperty,Anim(correction-before,fx.ZoomMs));
  }else delta=Math.Min(delta,room/(fx.Hover==4?row.Children.Count:fx.Hover==3?radius*2+1:radius+1));
  for(int j=0;j<row.Children.Count;j++){
   var b=(Border)row.Children[j];
   if(b.Tag is Item&&((Item)b.Tag).Sep)continue;
   double add=ZoomAmount(target,index,j,radius,delta);
   var child=(FrameworkElement)b.Child;
   child.Opacity=fx.Opaque&&add>0?1:fx.Icons/100.0;
   var scale=(ScaleTransform)child.RenderTransform;
   scale.BeginAnimation(ScaleTransform.ScaleXProperty,Anim(1+add/unit,fx.ZoomMs));
   scale.BeginAnimation(ScaleTransform.ScaleYProperty,Anim(1+add/unit,fx.ZoomMs));
   b.BeginAnimation(FrameworkElement.WidthProperty,Anim(unit+gap+add,fx.ZoomMs));
   b.Background=b==target?Paint("#22B2D5FF"):Brushes.Transparent;
  }
 }
 void ClickFx(Border b){
  if(fx.Click==0)return;
  var a=new DoubleAnimationUsingKeyFrames();
  double[] values=fx.Click==1?new double[]{0,13,0,6,0}:new double[]{1,.3,1};
  for(int k=0;k<values.Length;k++){
   double v=values[k]*(fx.Click==1&&reverse?-1:1);
   a.KeyFrames.Add(new EasingDoubleKeyFrame(v,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(fx.ClickMs*k/(values.Length-1))),new SineEase{EasingMode=EasingMode.EaseInOut}));
  }
  if(fx.Click==1)b.RenderTransform.BeginAnimation(TranslateTransform.YProperty,a);
  else b.BeginAnimation(OpacityProperty,a);
 }
 void Options(){
  if(prefs!=null){prefs.Activate();return;}
  startupAfter=startupBefore=Microsoft.Win32.Registry.GetValue("HKEY_CURRENT_USER\\"+runKey,"OrbitDock",null)!=null;
  requestedPortable=Portable;preview=cfg.Fx.Copy();editSize=cfg.Size;
  var w=prefs=new Window{Title=L.T("Настройки OrbitDock"),Owner=this,Width=696,Height=633,MinWidth=460,MinHeight=430,
   WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Paint("#171C26"),Foreground=Brushes.White,
   FontFamily=new FontFamily("Segoe UI"),FontSize=14,Topmost=true};
  w.MaxHeight=SystemParameters.WorkArea.Height-16;
  var root=new DockPanel{Margin=new Thickness(22,18,22,18)};w.Content=root;
  var head=new TextBlock{Text=L.T("Настройки панели"),FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,12)};
  DockPanel.SetDock(head,System.Windows.Controls.Dock.Top);root.Children.Add(head);
  var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
  DockPanel.SetDock(foot,System.Windows.Controls.Dock.Bottom);root.Children.Add(foot);
  var tabs=new TabControl{TabStripPlacement=System.Windows.Controls.Dock.Left,Background=Paint("#222B39"),BorderThickness=new Thickness(0),Padding=new Thickness(14)};
  root.Children.Add(tabs);
  Action rebuild=()=>{
   int selected=tabs.SelectedIndex;tabs.Items.Clear();
   var icons=Page(tabs,L.T("Значки"));var motion=Page(tabs,L.T("Анимация"));var auto=Page(tabs,L.T("Автоскрытие"));
   Range(icons,L.T("Первоначальный размер значка"),16,128,1,editSize,L.T(" пкс"),v=>editSize=v);
   Choice(icons,L.T("Качество отображения"),new[]{L.T("Низкое"),L.T("Среднее"),L.T("Высокое")},fx.Quality,v=>fx.Quality=v);
   Choice(icons,L.T("При наведении"),new[]{L.T("Без увеличения"),L.T("Один значок"),L.T("Пузырь"),L.T("Площадка"),L.T("Все сразу")},fx.Hover,v=>fx.Hover=v);
   Range(icons,L.T("Размер при увеличении"),16,256,1,fx.Max,L.T(" пкс"),v=>fx.Max=v);
   Range(icons,L.T("Соседей с каждой стороны"),1,5,1,fx.Radius,"",v=>fx.Radius=v);
   Range(icons,L.T("Длительность увеличения"),0,600,10,fx.ZoomMs,L.T(" мс"),v=>fx.ZoomMs=v);
   Note(icons,L.T("Наведите курсор на панель для проверки. Если места мало, увеличение ограничивается шириной экрана."));
   Choice(motion,L.T("При запуске приложения"),new[]{L.T("Без эффекта"),L.T("Подпрыгивание"),L.T("Мигание")},fx.Click,v=>fx.Click=v);
   Range(motion,L.T("Длительность эффекта"),100,1100,20,fx.ClickMs,L.T(" мс"),v=>fx.ClickMs=v);
   Toggle(motion,L.T("Анимация при удалении ярлыка"),fx.AnimateRemoval,v=>fx.AnimateRemoval=v);
   var demo=new Border{Width=48,Height=48,Margin=new Thickness(0,24,0,12),CornerRadius=new CornerRadius(13),Background=Paint("#395A78"),RenderTransform=new TranslateTransform(),Child=new TextBlock{Text="✦",FontSize=30,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White}};
   motion.Children.Add(demo);motion.Children.Add(Btn(L.T("Проверить эффект"),()=>ClickFx(demo)));
   var check=new CheckBox{Content=L.T("Автоматически скрывать панель"),Foreground=Brushes.White,IsChecked=fx.AutoHide,Margin=new Thickness(0,10,0,6)};
   check.Click+=(s,e)=>fx.AutoHide=check.IsChecked==true;auto.Children.Add(check);
   Range(auto,L.T("Задержка скрытия"),0,3000,50,fx.HideMs,L.T(" мс"),v=>fx.HideMs=v);
   Range(auto,L.T("Задержка появления"),0,1500,50,fx.ShowMs,L.T(" мс"),v=>fx.ShowMs=v);
   Range(auto,L.T("Длительность движения"),0,800,10,fx.SlideMs,L.T(" мс"),v=>fx.SlideMs=v);
   Toggle(auto,L.T("Выводить поверх окон при наведении"),fx.Raise,v=>fx.Raise=v);
   Range(auto,L.T("Задержка вывода"),0,1000,10,fx.RaiseDelay,L.T(" мс"),v=>fx.RaiseDelay=v);
   Note(auto,L.T("После закрытия настроек подведите курсор к краю рабочей области напротив панели. Внизу это граница над панелью задач Windows."));
   SizePage(tabs);SkinControls(tabs);Captions(tabs);General(tabs);tabs.SelectedIndex=Math.Max(0,selected);
  };
  rebuild();
  foot.Children.Add(Btn(L.T("По умолчанию"),()=>{startupAfter=startupBefore;requestedPortable=Portable;preview=new Effects();editSize=36;rebuild();Refresh(false);}));
  foot.Children.Add(Btn(L.T("Отмена"),w.Close));
  var ok=Btn(L.T("Сохранить"),()=>{if(!CommitGeneral())return;cfg.Fx=preview;L.Set(cfg.Fx.Language);cfg.Bottom=side==1;cfg.Size=editSize;if(Save())w.Close();});ok.Background=Paint("#90D9FF");ok.IsDefault=true;foot.Children.Add(ok);
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
  w.Closed+=(s,e)=>{prefs=null;preview=null;if(IsVisible)Refresh(false);};
  w.Show();w.Activate();
 }
 static Button Btn(string label,Action fn){
  var b=new Button{Content=label,Padding=new Thickness(14,6,14,6),Margin=new Thickness(6,0,0,0),BorderThickness=new Thickness(0),Background=Paint("#D8E2EE"),Foreground=Paint("#101B2B")};
  b.Click+=(s,e)=>fn();return b;
 }
 static StackPanel Page(TabControl tabs,string label){
  var p=new StackPanel();
  tabs.Items.Add(new TabItem{Header=label,Padding=new Thickness(13,7,13,7),Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  return p;
 }
 static void Note(StackPanel p,string t){p.Children.Add(new TextBlock{Text=t,TextWrapping=TextWrapping.Wrap,Foreground=Paint("#B3C8DF"),Margin=new Thickness(0,14,0,0)});}
 void Choice(StackPanel p,string name,string[] labels,int index,Action<int> set){
  Note(p,name);
  var c=new ComboBox{ItemsSource=labels,SelectedIndex=index,Margin=new Thickness(0,6,0,0),Padding=new Thickness(6)};
  c.SelectionChanged+=(s,e)=>{if(c.SelectedIndex>=0){set(c.SelectedIndex);Refresh(false);}};p.Children.Add(c);
 }
 void Range(StackPanel p,string label,int min,int max,int step,int value,string suffix,Action<int> set){
  var line=new DockPanel{Margin=new Thickness(0,15,0,6)};
  var text=new TextBlock{Foreground=Paint("#91D9FF"),Text=Math.Max(min,value)+suffix};
  DockPanel.SetDock(text,System.Windows.Controls.Dock.Right);line.Children.Add(text);
  line.Children.Add(new TextBlock{Text=label,Foreground=Brushes.White});p.Children.Add(line);
  var r=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=step,IsSnapToTickEnabled=true,SmallChange=step,LargeChange=step*4};
  r.ValueChanged+=(s,e)=>{set((int)r.Value);text.Text=(int)r.Value+suffix;if(suffix==L.T(" пкс"))Refresh(false);};
  p.Children.Add(r);
 }
}
