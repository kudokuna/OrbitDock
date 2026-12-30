using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Input;
using System.Diagnostics;

public partial class Effects {
 public string Font="Tahoma",Ink="#FFFFFF",Stroke="#000000",Shade="#000000";
 public int FontSize=13,StrokeAlpha=55,ShadeAlpha=25,RaiseDelay=350;
 public bool Bold=true,Italic,Raise;
}
partial class Dock {
 FrameworkElement Caption(string text){
  var face=new Typeface(new FontFamily(fx.Font),fx.Italic?FontStyles.Italic:FontStyles.Normal,fx.Bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
  var label=new FormattedText(string.IsNullOrEmpty(text)?"…":text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,face,fx.FontSize,Paint(fx.Ink),VisualTreeHelper.GetDpi(this).PixelsPerDip);
  label.MaxTextWidth=580;label.MaxLineCount=1;label.Trimming=TextTrimming.CharacterEllipsis;
  var shape=label.BuildGeometry(new Point(0,0));
  var pen=Paint(fx.Stroke).Clone();pen.Opacity=fx.StrokeAlpha/100.0;
  var path=new System.Windows.Shapes.Path{Data=shape,Fill=Paint(fx.Ink),Stroke=pen,StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round};
  var grid=new Grid{Margin=new Thickness(7),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  grid.Children.Add(path);grid.Children.Add(new System.Windows.Shapes.Path{Data=shape,Fill=Paint(fx.Ink)});
  grid.Effect=new DropShadowEffect{Color=(Color)ColorConverter.ConvertFromString(fx.Shade),ShadowDepth=2,BlurRadius=4,Opacity=fx.ShadeAlpha/100.0};
  return grid;
 }
 void SetTitle(FrameworkElement tile,string text){
  if(!fx.Labels)return;
  var t=new ToolTip{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),HasDropShadow=false,Content=Caption(text)};
  var template=new ControlTemplate(typeof(ToolTip)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};
  template.VisualTree.SetBinding(ContentPresenter.ContentProperty,new System.Windows.Data.Binding("Content"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
  t.Template=template;tile.ToolTip=t;
  ToolTipService.SetInitialShowDelay(tile,Math.Max(100,fx.ZoomMs));
  ToolTipService.SetShowDuration(tile,60000);
  ToolTipService.SetPlacement(tile,new[]{PlacementMode.Bottom,PlacementMode.Top,PlacementMode.Right,PlacementMode.Left}[side]);
  double extra=fx.Hover==0||tile.Tag is Item&&((Item)tile.Tag).Sep?0:Math.Max(0,fx.Max-unit)-3;
  ToolTipService.SetVerticalOffset(tile,vertical?0:side==0?extra:-extra);
  ToolTipService.SetHorizontalOffset(tile,!vertical?0:side==2?extra:-extra);
 }
 void Captions(TabControl tabs){
  var p=Page(tabs,L.T("Подписи"));
  var sample=new Border{Height=74,Background=Paint("#59677D"),CornerRadius=new CornerRadius(8),Child=Caption(L.T("Предпросмотр"))};
  p.Children.Add(sample);
  Action paint=()=>{sample.Child=Caption(L.T("Предпросмотр"));Refresh(false);};
  Toggle(p,L.T("Показывать названия значков"),fx.Labels,v=>fx.Labels=v);
  var font=Btn(fx.Font+" · "+fx.FontSize+L.T(" пкс"),()=>{});font.Margin=new Thickness(0,12,0,12);
  font.Click+=(s,e)=>{
   using(var d=new System.Windows.Forms.FontDialog()){
    d.MinSize=7;d.MaxSize=36;d.ShowColor=true;d.FontMustExist=true;d.ShowEffects=false;
    d.Font=new System.Drawing.Font(fx.Font,fx.FontSize*.75f,(fx.Bold?System.Drawing.FontStyle.Bold:0)|(fx.Italic?System.Drawing.FontStyle.Italic:0));
    d.Color=System.Drawing.ColorTranslator.FromHtml(fx.Ink);
    if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
    fx.Font=d.Font.Name;fx.FontSize=(int)Math.Round(d.Font.SizeInPoints/0.75);fx.Bold=d.Font.Bold;fx.Italic=d.Font.Italic;
    font.Content=fx.Font+" · "+fx.FontSize+L.T(" пкс");paint();
   }
  };p.Children.Add(font);
  var swatches=new UniformGrid{Columns=3};p.Children.Add(swatches);
  Action<string,Func<string>,Action<string>> color=(name,get,set)=>{
   var b=Btn(name,()=>{});b.BorderThickness=new Thickness(0,0,0,5);b.BorderBrush=Paint(get());
   b.Click+=(s,e)=>{using(var d=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(get())}){
    if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK){set("#"+(d.Color.ToArgb()&0xffffff).ToString("X6"));b.BorderBrush=Paint(get());paint();}
   }};swatches.Children.Add(b);
  };
  color(L.T("Текст"),()=>fx.Ink,v=>fx.Ink=v);color(L.T("Обводка"),()=>fx.Stroke,v=>fx.Stroke=v);color(L.T("Тень"),()=>fx.Shade,v=>fx.Shade=v);
  Range(p,L.T("Непрозрачность обводки"),0,100,1,fx.StrokeAlpha," %",v=>{fx.StrokeAlpha=v;paint();});
  Range(p,L.T("Непрозрачность тени"),0,100,1,fx.ShadeAlpha," %",v=>{fx.ShadeAlpha=v;paint();});
 }
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 readonly Stopwatch raiseTime=new Stopwatch();
 bool raised;
 void Layer(bool up){
  raised=up;raiseTime.Reset();
  Topmost=up||fx.Layer==0;
  if(!up&&fx.Layer==2&&hwnd!=IntPtr.Zero)SetWindowPos(hwnd,new IntPtr(1),0,0,0,0,0x13);
 }
 void CheckRaise(){
  if(!IsVisible||menus>0||dragging||picking||prefs!=null)return;
  if(!fx.Raise||fx.Layer==0)return;
  Point p=Mouse.GetPosition(panel);
  bool over=p.X>=0&&p.X<=panel.ActualWidth&&p.Y>=0&&p.Y<=panel.ActualHeight;
  if(!over){raiseTime.Reset();if(raised&&!IsMouseOver)Layer(false);return;}
  if(!raised){if(!raiseTime.IsRunning)raiseTime.Start();if(raiseTime.ElapsedMilliseconds>=fx.RaiseDelay)Layer(true);}
 }
}
