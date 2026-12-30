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
   cfg.Fx.Minimized=true;cfg.Fx.LivePreview=false;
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
