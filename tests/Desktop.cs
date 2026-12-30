using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Dock {
 static int failures;
 static void Require(bool value,string name){
  Console.WriteLine((value?"PASS ":"FAIL ")+name);if(!value)failures++;
 }
 static void Sample(Window w,string name){
  w.UpdateLayout();
  var shot=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);
  shot.Render(w);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(shot));using(var f=File.Create(name+".png"))enc.Save(f);
 }
 async void Verify(){
  try{
   monitor.Stop();
   cfg.Fx.Language="en";L.Set("en");Refresh(false);
   var menu=Menu(null);
   Require((string)((MenuItem)menu.Items[0]).Header=="Add item","English context menu");
   Options();await Task.Delay(200);
   var root=(DockPanel)prefs.Content;var tabs=(TabControl)root.Children[2];
   foreach(TabItem t in tabs.Items){
    tabs.SelectedItem=t;await Task.Delay(45);Sample(prefs,t.Header.ToString());
   }
   Require(tabs.Items.Count==7&&((TabItem)tabs.Items[6]).Header.ToString()=="General","English settings");
   preview.Language="ru";
   ((Button)((StackPanel)root.Children[1]).Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Require(!L.English&&Load().Fx.Language=="ru","Russian saved");
   Options();preview.Language="en";prefs.Close();Require(!L.English,"Cancel language");
   foreach(string theme in modern.Concat(retro)){
    cfg.Fx.Theme=theme;Refresh(false);await Task.Delay(85);Sample(this,L.T(theme));
    Require(applied==theme&&classic==retro.Contains(theme),"Built-in "+theme);
   }
   cfg.Fx.Theme=modern[0];Refresh(false);
   string skinDir=System.IO.Path.Combine(userSkins,"Local sample");
   Directory.CreateDirectory(skinDir);
   File.Copy("Хром.png",System.IO.Path.Combine(skinDir,"panel.png"));
   File.WriteAllText(System.IO.Path.Combine(skinDir,"background.ini"),"[Background]\nImage=panel.png\nLeftMargin=10\nRightMargin=10\nTopMargin=6\nBottomMargin=6");
   Options();
   var settingsTabs=(TabControl)((DockPanel)prefs.Content).Children[2];
   settingsTabs.SelectedIndex=4;
   var stylePage=(StackPanel)((ScrollViewer)((TabItem)settingsTabs.SelectedItem).Content).Content;
   var buttons=(StackPanel)stylePage.Children[0];
   ((Button)buttons.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Require(settingsTabs.Items.Count==7&&settingsTabs.SelectedIndex==4,"Reload skins in place");
   stylePage=(StackPanel)((ScrollViewer)((TabItem)settingsTabs.SelectedItem).Content).Content;
   var choices=stylePage.Children.OfType<ComboBox>().First();
   choices.SelectedIndex=Array.IndexOf(themes,localPrefix+"Local sample");
   await Task.Delay(130);
   Require(panel.parts!=null&&divider==null&&applied==localPrefix+"Local sample","Load local skin without separator");
   prefs.Close();
   Require(!classic&&applied==modern[0],"Cancel local skin");
   var destination=new TextBox();
   if(Directory.Exists(System.IO.Path.Combine(old,"Icons"))){
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
   int attempts=0;
   timer.Tick+=(s,e)=>{
    var gallery=OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.Title==L.T("Библиотека значков"));
    if(gallery==null)return;
    var content=(DockPanel)gallery.Content;var icons=(ListBox)content.Children[4];
    if(icons.Items.Count<1&&++attempts<40)return;
    timer.Stop();Sample(gallery,"gallery");
    if(icons.Items.Count==0){gallery.Close();return;}
    ((Button)((DockPanel)content.Children[1]).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   };
   timer.Start();Gallery(this,destination);timer.Stop();
   if(Directory.Exists(System.IO.Path.Combine(old,"Icons")))Require(File.Exists(destination.Text),"Choose installed icon");
   }
   cfg.Fx.Minimized=true;cfg.Fx.LivePreview=false;
   var prior=cfg.Items.ToList();
   var dividerA=new Item{Sep=true,Name="A"};
   var dividerB=new Item{Sep=true,Name="B"};
   cfg.Items.Insert(1,dividerA);cfg.Items.Insert(2,dividerB);
   cfg.Locked=true;cfg.FreeDividers=false;
   var dividerMenu=Menu(dividerA);
   var allow=dividerMenu.Items.OfType<MenuItem>().First(t=>t.Header.ToString()==L.T("Разрешить перемещение разделителей"));
   allow.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   Require(Movable(dividerA)&&!Movable(prior.First())&&Load().FreeDividers,"Unlock only separators via menu");
   foreach(int edge in new[]{0,1,2,3}){
    cfg.Fx.Side=edge;Refresh(false);UpdateLayout();
    MovePinned(1,cfg.Items.Count);
    Require(cfg.Items.Last()==dividerA&&Load().Items.Last().Sep,"Move divider to end "+edge);
    MovePinned(cfg.Items.Count-1,0);
    Require(cfg.Items.First()==dividerA&&cfg.Items[2]==dividerB,"Move divider to start "+edge);
    MovePinned(0,2);
    Require(cfg.Items[1]==dividerA&&cfg.Items[2]==dividerB,"Adjacent dividers "+edge);
    Require(Load().Items.Where(x=>x.Sep).Select(x=>x.Name).SequenceEqual(new[]{"A","B"}),"Persist divider order "+edge);
    Require(cfg.Items.Where(x=>!x.Sep).SequenceEqual(prior),"Keep shortcut order "+edge);
   }
   MovePinned(1,4);Undo();
   Require(cfg.Items[1].Sep&&cfg.Items[1].Name=="A","Undo divider move");
   cfg.Locked=false;cfg.FreeDividers=false;cfg.Items=prior;cfg.Fx.Side=0;Refresh();
   var sample=new Window{Width=270,Height=150,Title="OrbitDock test window"};
   sample.Show();
   var fixture=new AppWindow{h=new System.Windows.Interop.WindowInteropHelper(sample).Handle,processId=-1};
   RequestClose(fixture);await Task.Delay(90);
   Require(sample.IsVisible,"Ignore stale window handle");
   fixture.processId=System.Diagnostics.Process.GetCurrentProcess().Id;
   RequestClose(fixture);await Task.Delay(150);
   Require(!sample.IsVisible&&IsLoaded,"Close only selected sample window");
   var a=new AppWindow{h=new IntPtr(501),path="First",title="A",app="",minimized=true};
   var b=new AppWindow{h=new IntPtr(502),path="Second",title="B",app="",minimized=true};
   var list=new List<AppWindow>{a,b};
   presses[a.h]=ModifierKeys.Control;TrackWindows(list);
   Require(mini.Count==1&&mini[0].window.h==b.h,"Ctrl skips one minimize");
   a.minimized=false;TrackWindows(list);a.minimized=true;TrackWindows(list);
   Require(mini.Count==2,"Next minimize restores eligibility");
   MoveMini(a.h,mini[0].tile);Require(mini[0].window.h==a.h,"Reorder window tiles");
   var chord=ModifierKeys.Control|ModifierKeys.Shift|ModifierKeys.Alt;
   presses[a.h]=chord;TrackWindows(list);
   Require(mini.Count==1&&Excluded(Load().Fx,a.path),"Exclusion persisted");
   presses[a.h]=chord;TrackWindows(list);
   Require(mini.Count==2&&!Excluded(Load().Fx,a.path),"Exclusion removed");
   TrackWindows(new List<AppWindow>());Require(mini.Count==0&&cfg.Items.Count==5,"No transient icons persisted");
  }catch(Exception ex){Console.WriteLine(ex);failures++;}
  finally{Close();}
 }
 public class DesktopCheck {
  [STAThread] public static int Main(){
   home=Environment.CurrentDirectory;file=Path.Combine(home,"dock.xml");clean=true;
   if(File.Exists(file))throw new IOException("Use a fresh test directory.");
   var app=new Application();var d=new Dock();
   d.Loaded+=(s,e)=>d.Verify();app.Run(d);return failures==0?0:1;
  }
 }
}
