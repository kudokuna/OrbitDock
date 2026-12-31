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
 static void RecoveryChecks(bool portable){
  string previous=file,before=portableFile;
  string ext=portable?"Settings.ini":"dock.xml";
  string label=portable?"INI":"XML";
  string directory=Directory.CreateDirectory(Path.Combine(home,label)).FullName;
  try{
   file=Path.Combine(directory,ext);
   if(portable)portableFile=file;
   var baseline=Starter();baseline.Size=48;baseline.Items[0].Name="Saved layout";
   baseline.Layouts.Add(new Layout{Name="Home",Items=baseline.Items.Select(x=>x.Copy()).ToList()});
   Persist(baseline);baseline.Size=50;Persist(baseline);
   string priorVersion=File.ReadAllText(file+".bak");
   string broken=portable?"[OrbitDock]\nFormat=1\nItems=1\nProfiles=0\n":"<Settings><Items>";
   File.WriteAllText(file,broken);
   Require(OpenProfile((exists,valid)=>false)==null&&File.ReadAllText(file)==broken&&Directory.GetFiles(directory,"*.damaged").Length==0,label+" cancel preserves the original");
   var result=OpenProfile((exists,valid)=>exists&&valid);
   Require(result!=null&&result.Size==48&&Load().Items[0].Name=="Saved layout"&&Load().Layouts.Single().Items.Count==5,label+" restore saved layout and profiles");
   Require(File.ReadAllText(file+".bak")==priorVersion&&File.ReadAllText(Directory.GetFiles(directory,"*.damaged").Single())==broken,label+" preserve backup and damaged file separately");
   File.Delete(file);
   Require(OpenProfile((exists,valid)=>!exists&&valid).Size==48&&File.Exists(file),label+" recover a missing file");
   baseline.Fx.Side=99;Persist(baseline);
   Require(OpenProfile((exists,valid)=>exists&&valid).Fx.Side!=99,label+" reject invalid screen side");
   File.WriteAllText(file,broken);File.WriteAllText(file+".bak",broken);
   Require(OpenProfile((exists,valid)=>exists&&!valid).Items.Count==5&&File.ReadAllText(file+".bak")==broken,label+" explicit starter when both profiles are broken");
   Require(!Directory.GetFiles(directory,"*.tmp").Any(),label+" leave no staged files");
  }finally{file=previous;portableFile=before;}
 }
 void VerifySwitcher(string stage){
  var dockHandle=new System.Windows.Interop.WindowInteropHelper(this).Handle;
  int extendedStyle=ReadWindowStyle(dockHandle,-20);
  Require(IsVisible&&dockHandle!=IntPtr.Zero&&!ShowInTaskbar&&(extendedStyle&0x40080)==0x80,
   "Alt+Tab exclusion on visible dock "+stage);
 }
 async void Verify(){
  try{
   monitor.Stop();
   var mainArea=new System.Drawing.Rectangle(0,0,1920,1040);
   var leftArea=new System.Drawing.Rectangle(-1280,60,1280,960);
   var rightArea=new System.Drawing.Rectangle(1920,-80,1440,1100);
   var lowerArea=new System.Drawing.Rectangle(100,1040,1440,900);
   Require(MonitorSpan(mainArea,new[]{rightArea,mainArea,leftArea},false)==new System.Drawing.Rectangle(-1280,60,4640,960),"Span three screens with negative offsets and unequal heights");
   Require(MonitorSpan(mainArea,new[]{lowerArea,leftArea},true)==new System.Drawing.Rectangle(100,0,1440,1940),"Span stacked screens without crossing horizontal gaps");
   Require(MonitorSpan(mainArea,new[]{mainArea,new System.Drawing.Rectangle(2500,0,1280,800)},false)==mainArea,"Keep disconnected workspace gaps outside the dock");
   var firstBounds=new System.Drawing.Rectangle(0,0,1920,1080);
   var stackedBounds=new System.Drawing.Rectangle(0,1080,1920,1080);
   var stackedWork=new System.Drawing.Rectangle(0,1080,1920,1040);
   Require(MonitorSpan(StripArea(firstBounds,mainArea,true),new[]{StripArea(stackedBounds,stackedWork,true)},true).Height==2160,"Span stacked monitors across a taskbar seam");
   Require(StripArea(firstBounds,mainArea,false).Bottom==1040,"Retain taskbar clearance on horizontal dock");
   VerifySwitcher("after startup");
   bool consumed=false;
   HotProc(hwnd,0x312,new IntPtr(700),IntPtr.Zero,ref consumed);
   Require(consumed&&suspended&&!IsVisible&&!watch.IsEnabled&&!monitor.IsEnabled&&!draw.IsEnabled&&!frames.IsEnabled&&!clock.IsEnabled,"Ctrl+Alt+R suspends rendering and window polling");
   Refresh(false);
   Require(!IsVisible&&!watch.IsEnabled&&!monitor.IsEnabled&&!draw.IsEnabled&&!frames.IsEnabled,"Hidden refresh keeps rendering suspended");
   HotProc(hwnd,0x312,new IntPtr(700),IntPtr.Zero,ref consumed);
   Require(!suspended&&IsVisible&&monitor.IsEnabled&&clock.IsEnabled,"Ctrl+Alt+R resumes dock timers");
   monitor.Stop();
   await Task.Delay(80);
   VerifySwitcher("after hiding and showing");
   RecoveryChecks(false);RecoveryChecks(true);
   L.Set("uk");
   Require(L.Language=="uk"&&L.T("Добавить элемент")=="Додати елемент"&&L.T("Разделитель")=="Роздільник","Ukrainian dock menus");
   Require(L.T("Выберите приложение для OrbitDock")=="Виберіть програму для OrbitDock"&&L.T("Основной  ").EndsWith("  "),"Ukrainian app selector and spacing");
   var packPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"docs","languages","zz.lang");
   File.WriteAllText(packPath,"Add item=Test menu\nQuit OrbitDock={9}\n");
   L.Set("zz");
   Require(L.T("Добавить элемент")=="Test menu"&&L.T("Закрыть OrbitDock")=="Quit OrbitDock"&&L.T("Монитор")=="Monitor","Load custom pack with safe English fallback");
   File.Delete(packPath);
   L.Set("../zz");
   Require(L.Language=="en","Reject invalid language identifiers");
   cfg.Fx.Language="en";L.Set("en");Refresh(false);
   var picture=CaptureDock();
   var pixels=new byte[picture.PixelWidth*picture.PixelHeight*4];
   picture.CopyPixels(pixels,picture.PixelWidth*4,0);
   Require(picture.IsFrozen&&pixels.Where((value,idx)=>idx%4==3).Any(value=>value>0)&&pixels[3]==0,"Capture visible panel with transparent corners");
   var menu=Menu(null);
   Require((string)((MenuItem)menu.Items[0]).Header=="Add item","English context menu");
   var combined=menu.Items.OfType<MenuItem>().Single(mi=>mi.Header.ToString()=="Monitor").Items.OfType<MenuItem>().Single(mi=>mi.Header.ToString()=="All monitors");
   var originalScreen=cfg.ScreenName;
   combined.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   Require(Load().ScreenName=="*"&&IsVisible,"Persist all monitors using the context menu");
   cfg.ScreenName=originalScreen;Refresh();
   Options();await Task.Delay(200);
   VerifySwitcher("with settings open");
   var root=(DockPanel)prefs.Content;var tabs=(TabControl)root.Children[2];
   foreach(TabItem t in tabs.Items){
    tabs.SelectedItem=t;await Task.Delay(45);Sample(prefs,t.Header.ToString());
   }
   Require(tabs.Items.Count==7&&((TabItem)tabs.Items[6]).Header.ToString()=="General","English settings");
   preview.Language="ru";
   ((Button)((StackPanel)root.Children[1]).Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Require(!L.English&&Load().Fx.Language=="ru","Russian saved");
   Options();preview.Language="en";prefs.Close();Require(!L.English,"Cancel language");
   var originalLayout=cfg.Items.ToList();
   var baseFx=cfg.Fx.Copy();
   cfg.Fx.AutoHide=false;cfg.Fx.Raise=false;
   cfg.Fx.SlideMs=80;cfg.Fx.ZoomMs=60;cfg.Fx.Max=88;cfg.Fx.Radius=1;
   foreach(int position in new[]{0,1,2,3}){
    cfg.Fx.Side=position;Refresh(false);await Task.Delay(80);
    Slide(true);await Task.Delay(165);
    double expectedHide=(position==1||position==2?1:-1)*(unit+bar-3);
    Require(hidden&&Math.Abs(slide.Y-expectedHide)<.5,"Hide to a three-pixel strip on side "+position);
    Slide(false);await Task.Delay(165);
    Require(!hidden&&Math.Abs(slide.Y)<.5,"Reveal from side "+position);
   }
   cfg.Fx.Side=0;
   for(int effect=0;effect<5;effect++){
    cfg.Fx.Hover=effect;Refresh(false);await Task.Delay(110);
    var targetTile=(Border)row.Children[2];
    Zoom(targetTile);await Task.Delay(145);
    double fullSize=fx.Max+gap,restSize=unit+gap;
    double near=((Border)row.Children[1]).ActualWidth;
    double far=((Border)row.Children[0]).ActualWidth;
    Require(Math.Abs(targetTile.ActualWidth-(effect==0?restSize:fullSize))<1,"Magnification target mode "+effect);
    Require(effect==2?near>restSize&&near<fullSize:Math.Abs(near-(effect>=3?fullSize:restSize))<1,"Magnification neighbor mode "+effect);
    Require(Math.Abs(far-(effect==4?fullSize:restSize))<1,"Magnification radius mode "+effect);
    Zoom(null);await Task.Delay(135);
    Require(Math.Abs(targetTile.ActualWidth-restSize)<1,"Reset magnification mode "+effect);
   }
   cfg.Fx=baseFx.Copy();
   cfg.Fx.FixedWidth=true;cfg.Fx.WidthPct=18;cfg.Fx.Hover=2;cfg.Fx.ZoomMs=85;
   for(int copy=0;copy<3;copy++)cfg.Items.AddRange(originalLayout.Select(it=>it.Copy()));
   foreach(var edge in new[]{0,1,2,3}){
    cfg.Fx.Side=edge;Refresh(false);await Task.Delay(100);
    Require(wide&&view.ScrollableWidth>0,"Scrollable dock "+edge);
    VerifySwitcher("after moving to edge "+edge);
    view.ScrollToLeftEnd();await Task.Delay(55);
    Sample(this,"compact"+edge);
    foreach(var j in new[]{0,9,row.Children.Count-2,row.Children.Count-1}){
     if(j==9)view.ScrollToHorizontalOffset(9.5*(unit+gap)-view.ViewportWidth/2);
     if(j>=row.Children.Count-2)view.ScrollToRightEnd();
     await Task.Delay(75);
     var tile=(Border)row.Children[j];
     double offset=view.HorizontalOffset;
     Zoom(tile);await Task.Delay(175);UpdateLayout();
     var child=(FrameworkElement)tile.Child;
     var box=child.TransformToAncestor(this).TransformBounds(new Rect(child.RenderSize));
     bool fits=box.Left>=-1&&box.Right<=ActualWidth+1&&box.Top>=-1&&box.Bottom<=ActualHeight+1;
     Require(fits&&Math.Abs(box.Width-fx.Max)<2&&Math.Abs(view.HorizontalOffset-offset)<1,"Full zoom without scrolling edge "+edge+" tile "+j+" "+box);
     Sample(this,"compact"+edge+"-"+j);
     Zoom(null);await Task.Delay(120);
     Require(Math.Abs(view.HorizontalOffset-offset)<1&&Math.Abs(tile.ActualWidth-unit-gap)<1,"Restore width and offset "+edge+"/"+j);
    }
   }
   cfg.Fx.Side=0;cfg.Fx.Hover=0;Refresh(false);await Task.Delay(100);
   view.ScrollToLeftEnd();await Task.Delay(60);
   var leftmost=(Border)row.Children[0];
   Zoom(leftmost);await Task.Delay(140);
   Require(Math.Abs(leftmost.ActualWidth-unit-gap)<1,"Disable compact magnification");
   cfg.Fx.Hover=2;cfg.Fx.Radius=2;cfg.Fx.Max=94;cfg.Size=30;
   cfg.Fx.Theme="RocketDock · CrystalXP.net";cfg.Fx.Glass=100;Refresh(false);await Task.Delay(140);
   view.ScrollToLeftEnd();await Task.Delay(65);
   Require(panel.flipBackground,"Top edge reflects imported background");
   Sample(this,"top-skin");
   for(int edgeIndex=1;edgeIndex<4;edgeIndex++){
    cfg.Fx.Side=edgeIndex;Refresh(false);await Task.Delay(110);
    Require(panel.flipBackground==(edgeIndex==2),"Keep skin facing the desktop on edge "+edgeIndex);
   }
   cfg.Fx.Side=0;Refresh(false);await Task.Delay(130);
   var selectedIcon=(Border)row.Children[4];
   Zoom(selectedIcon);await Task.Delay(280);Sample(this,"classic-overflow");
   Require(Math.Abs(selectedIcon.ActualWidth-gap-94)<1,"Classic zoom with scroll");
   cfg.Fx=baseFx;cfg.Items=originalLayout;cfg.Size=36;Refresh(false);await Task.Delay(110);
   Require(!wide&&panel.Child==row,"Switch back to normal width");
   foreach(string theme in modern.Concat(retro)){
    cfg.Fx.Theme=theme;Refresh(false);await Task.Delay(85);Sample(this,L.T(theme));
    Require(applied==theme&&classic==retro.Contains(theme),"Built-in "+theme);
   }
   cfg.Fx.Theme=modern[0];Refresh(false);
   var legacyNames=themes.Where(t=>t.StartsWith(rocketPrefix,StringComparison.Ordinal)).ToArray();
   foreach(var name in legacyNames){
    cfg.Fx.Theme=name;Refresh(false);UpdateLayout();
    bool decoded=panel.parts!=null&&panel.parts.Any(cell=>cell!=null&&cell.PixelWidth>0&&cell.PixelHeight>0);
    Require(applied==name&&decoded,"Decode installed skin "+name);
    if(!decoded)continue;
    var rendered=CaptureDock();
    Require(rendered.PixelWidth>0&&rendered.PixelHeight>0,"Render installed skin "+name);
   }
   Console.WriteLine("Installed skins exercised "+legacyNames.Length);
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
   var nestedFolder=Directory.CreateDirectory(Path.Combine(skinDir,"Symbols")).FullName;
   var nestedIcon=Path.Combine(nestedFolder,"selected.png");
   File.Copy("Хром.png",nestedIcon);
   var nestedField=new TextBox{Text=Path.Combine(skinDir,"panel.png")};
   var navTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
   int navTicks=0,navStep=0;
   navTimer.Tick+=(s,e)=>{
    var dialog=OwnedWindows.Cast<Window>().FirstOrDefault(win=>win.Title==L.T("Библиотека значков"));
    if(dialog==null)return;
    if(++navTicks>45){navTimer.Stop();dialog.Close();return;}
    var body=(DockPanel)dialog.Content;
    var nav=(DockPanel)body.Children[2];
    var sub=nav.Children.OfType<ComboBox>().Single();
    if(navStep==0&&sub.Items.Contains("Symbols")){
     navStep=1;sub.SelectedItem="Symbols";return;
    }
    if(navStep==1&&body.Children.OfType<ListBox>().Single().Items.Count>0){
     navStep=2;nav.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return;
    }
    if(navStep==2&&sub.Items.Contains("Symbols")){
     navStep=3;sub.SelectedItem="Symbols";return;
    }
    if(navStep==3&&body.Children.OfType<ListBox>().Single().Items.Count>0){
     navTimer.Stop();Sample(dialog,"subfolders");
     ((DockPanel)body.Children[1]).Children.OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
   };
   navTimer.Start();Gallery(this,nestedField);navTimer.Stop();
   Require(nestedField.Text==nestedIcon&&draftFolders=="","Browse into subfolder, back and select without adding a folder");
   var destination=new TextBox();
   if(Directory.Exists(System.IO.Path.Combine(old,"Icons"))){
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
   int attempts=0;
   timer.Tick+=(s,e)=>{
    var gallery=OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.Title==L.T("Библиотека значков"));
    if(gallery==null)return;
    var content=(DockPanel)gallery.Content;var icons=content.Children.OfType<ListBox>().Single();
    if(icons.Items.Count<1&&++attempts<40)return;
    timer.Stop();Sample(gallery,"gallery");
    if(icons.Items.Count==0){gallery.Close();return;}
    ((Button)((DockPanel)content.Children[1]).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   };
   timer.Start();Gallery(this,destination);timer.Stop();
   if(Directory.Exists(System.IO.Path.Combine(old,"Icons")))Require(File.Exists(destination.Text),"Choose installed icon");
   }
   cfg.Fx.Minimized=true;cfg.Fx.LivePreview=false;
   var quickHide=Menu(null).Items.OfType<MenuItem>().First(a1=>(string)a1.Header==L.T("Автоматически скрывать панель"));
   quickHide.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   Require(Load().Fx.AutoHide&&watch.IsEnabled,"Quick auto-hide on");
   quickHide.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   Require(!Load().Fx.AutoHide,"Quick auto-hide off");
   var addMenu=(MenuItem)Menu(null).Items[0];
   var blankOption=addMenu.Items.OfType<MenuItem>().Single(q=>q.Header.ToString()==L.T("Пустой значок"));
   blankOption.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   var blankItem=cfg.Items.Last();
   Require(Load().Items.Last().Special=="empty"&&blankItem.Target=="","Save blank tile from Add item");
   var editorTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(135)};
   editorTimer.Tick+=(sender,ev)=>{
    var modal=OwnedWindows.OfType<Window>().FirstOrDefault(win=>win.Title==L.T("Свойства значка"));
    if(modal==null)return;
    editorTimer.Stop();Sample(modal,"blank-editor");
    var content=(StackPanel)((ScrollViewer)modal.Content).Content;
    var inputs=content.Children.OfType<DockPanel>().SelectMany(line=>line.Children.OfType<TextBox>()).ToArray();
    var previewRow=content.Children.OfType<StackPanel>().Single();
    var shown=previewRow.Children.OfType<Image>().Single();
    inputs[1].Text=Path.GetFullPath("Хром.png");
    Require(shown.Source!=null,"Preview custom artwork before saving");
    previewRow.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Require(inputs[1].Text==""&&shown.Source==null,"Restore blank tile symbol");
    var address=inputs[2];
    Require(!address.IsReadOnly&&address.Text=="","Blank icon accepts custom targets");
    address.Text="https://example.org/test?dock=1";
    content.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   };
   editorTimer.Start();Run(blankItem);
   Require(Load().Items.Last().Name=="example.org"&&cfg.Items.Last().Special==""&&cfg.Items.Last().Target=="https://example.org/test?dock=1","Bind a website and derive its caption without launching it");
   Undo();
   Require(cfg.Items.Last().Special=="empty","Undo target assignment");
   Undo();
   Require(cfg.Items.Count==5,"Undo blank icon creation");
   var binSample=new Item{Special="bin",Target=recycle,Icon=Path.GetFullPath("Хром.png"),FullIcon=Path.GetFullPath("Хром.png")};
   var binTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
   binTimer.Tick+=(sender,ev)=>{
    var modal=OwnedWindows.OfType<Window>().FirstOrDefault(win=>win.Title==L.T("Свойства значка"));
    if(modal==null)return;
    binTimer.Stop();
    var content=(StackPanel)((ScrollViewer)modal.Content).Content;
    var rows=content.Children.OfType<StackPanel>().ToArray();
    var fields=content.Children.OfType<DockPanel>().SelectMany(line=>line.Children.OfType<TextBox>()).ToArray();
    Require(rows.Length==2&&rows.All(binRow=>binRow.Children.OfType<Image>().Single().Source!=null),"Preview both bin states");
    rows[1].Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Require(fields[1].Text==binSample.Icon&&fields[2].Text=="","Reset only full bin artwork");
    rows[0].Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Require(fields[1].Text==""&&binSample.Icon!="","Reset empty bin without changing original");
    Sample(modal,"bin-editor");
    modal.Close();
   };
   binTimer.Start();
   Edit(binSample,0);
   string legacyPath=Path.Combine(home,"Legacy.ini");
   string data="[RocketDock]\nVersion=1.3.5\n[Icons]\ncount=4\n0-Title=Тест\n0-Command=.\\Apps\\example.exe\n0-Arguments=/value=a=b\n0-FileName=Icons\\legacy.png\n0-ShowCmd=2\n0-OpenRunning=1\n1-IsSeparator=1\n2-DockletFile=Docklets\\Probe\\Probe.dll\n3-Command="+recycle+"\n3-FileName2=Icons\\full.png";
   foreach(var charset in new[]{System.Text.Encoding.Unicode,System.Text.Encoding.UTF8,System.Text.Encoding.BigEndianUnicode}){
    File.WriteAllText(legacyPath,data,charset);var imported=LegacyIni(legacyPath).Items;
    Require(imported.Count==4&&imported[0].Name=="Тест"&&imported[0].Args=="/value=a=b"&&imported[0].WindowMode==2&&imported[0].OpenExisting&&imported[0].Target==Path.Combine(home,"Apps","example.exe"),"Import "+charset.WebName);
    Require(imported[1].Sep&&imported[2].Special=="plugin"&&imported[3].Special=="bin"&&Path.IsPathRooted(imported[3].FullIcon),"Import states "+charset.WebName);
   }
   Require(!sessions.Any()&&cfg.Items.Count==5,"Read-only import preview");
   File.WriteAllText(legacyPath,"[OrbitDock]\nItems=40\nFormat=1");
   Require(LegacyIni(legacyPath).Items.Count==0,"Reject an OrbitDock INI as a RocketDock profile");
   File.WriteAllText(legacyPath,"[Icons]\ncount=999999999\n0-Command=bad");
   Require(LegacyIni(legacyPath).Items.Count==0,"Bound malformed profile counts");
   var initialFx=cfg.Fx.Copy();
   cfg.Fx.Theme=modern[0];cfg.Fx.Dark=retro[2];cfg.Fx.Schedule=true;cfg.Fx.Day=7;cfg.Fx.Night=21;
   Require(ThemeAt(6)==retro[2]&&ThemeAt(7)==modern[0]&&ThemeAt(20)==modern[0]&&ThemeAt(21)==retro[2],"Day and night theme boundaries");
   cfg.Fx.Day=22;cfg.Fx.Night=6;
   Require(ThemeAt(2)==modern[0]&&ThemeAt(6)==retro[2]&&ThemeAt(22)==modern[0],"Overnight day interval");
   cfg.Fx=initialFx;
   var originalStyle=cfg.Fx.Theme;
   cfg.Fx.Theme=retro[0];Refresh(false);await Task.Delay(100);
   string artwork=Path.Combine(old,"Defaults","DefaultPoof","Poof.png");
   if(File.Exists(artwork)){
    Require(removeFrames!=null&&removeFrames.Length==6,"Classic six-frame removal strip");
    Require(runningMark!=null,"Classic running marker");
   }
   foreach(string flavor in new[]{modern[0],retro[0]}){
    cfg.Fx.Theme=flavor;
    var tileToRemove=cfg.Items[1];Refresh(false);await Task.Delay(80);
    Unpin(tileToRemove);await Task.Delay(430);
    Require(cfg.Items.Count==4&&Load().Items.Count==4,"Unpin "+flavor);
    Undo();Require(Load().Items.Count==5&&cfg.Items[1].Target==tileToRemove.Target,"Restore removed shortcut "+flavor);
   }
   cfg.Fx.Theme=originalStyle;Refresh(false);
   var linkPath=Path.Combine(home,"Orbit test shortcut.lnk");
   object com=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   try{
    dynamic shell=com;dynamic link=shell.CreateShortcut(linkPath);
    string path=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
    link.TargetPath=path;link.Arguments="--original";link.WorkingDirectory=home;link.Save();
    var pinned=new Item{Target=linkPath,Name="Sample shortcut"};
    var live=new AppWindow{path=path,app=""};
    Require(Match(live,pinned)&&AppTarget(pinned)&&pinned.Target==linkPath,"Resolve a real .lnk without rewriting the launch path");
    var tile=new BadgeTile{Tag=pinned};
    row.Children.Add(tile);cfg.Fx.Running=true;windows.Add(live);Mark();
    Require(tile.active,"Running badge through a shortcut");
    windows.Remove(live);Mark();Require(!tile.active,"Clear shortcut badge after exit");
    row.Children.Remove(tile);cfg.Fx.Running=false;
    link.TargetPath=home;link.Save();File.SetLastWriteTimeUtc(linkPath,DateTime.UtcNow.AddSeconds(3));
    Require(!Match(live,pinned)&&!AppTarget(pinned)&&Directory.Exists(LaunchPath(pinned)),"Follow a retargeted folder link");
    File.Delete(linkPath);
    Require(!AppTarget(pinned)&&!Match(live,pinned),"Forget target when a link disappears");
    File.WriteAllText(linkPath,"not a shell link");
    Require(!Match(live,pinned),"Ignore malformed links");
    Require(!Match(live,new Item{Target=@"\\invalid\share\Untrusted.lnk"}),"Skip remote link resolution while marking windows");
   }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(com);}
   var prior=cfg.Items.ToList();
   Profile("Shortcuts");
   var profile=Load().Layouts.Single(x=>x.Name=="Shortcuts");
   var storeTile=new Item{Name="Test package",AppId="Sample_123!Demo"};
   Add(storeTile,1);
   var findTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
   int attemptsToFind=0;
   findTimer.Tick+=(s,e)=>{
    var dialog=OwnedWindows.OfType<Window>().FirstOrDefault(x=>x.Title==L.T("Поиск по панели"));
    if(dialog==null){
     if(++attemptsToFind>12){findTimer.Stop();Require(false,"Search window");foreach(Window w in OwnedWindows.Cast<Window>().ToArray())w.Close();}
     return;
    }
    findTimer.Stop();
    var pane=(DockPanel)dialog.Content;
    var query=(TextBox)pane.Children[0];var results=(ListBox)pane.Children[1];
    query.Text="sample_123!";
    Require(results.Items.Count==1&&((ListBoxItem)results.SelectedItem).Tag==storeTile,"Search packaged app ID");
    query.Text="test PACK";
    Require(results.Items.Count==1,"Search mixed-case label");
    query.Text="ms-settings:";
    Require(results.Items.Count==1,"Search launch target");
    query.Text="this query has no results";
    Require(results.Items.Count==0,"Clear stale search selection");
    dialog.Close();
   };
   findTimer.Start();Search();
   Restore(profile);
   Require(Load().Items.Count==5&&cfg.Items.All(x=>x!=storeTile),"Restore saved shortcuts");
   Undo();Require(Load().Items[1].AppId==storeTile.AppId,"Undo profile switch");
   Undo();Require(Load().Items.Count==5,"Undo pinned app");
   prior=cfg.Items.ToList();Refresh(false);
   var dividerA=new Item{Sep=true,Name="A"};
   var dividerB=new Item{Sep=true,Name="B"};
   cfg.Items.Insert(1,dividerA);cfg.Items.Insert(2,dividerB);
   cfg.Locked=true;cfg.FreeDividers=false;
   Require(!CanRemoveByDrag(false)&&CanRemoveByDrag(true),"Require Ctrl to drag locked items off the dock");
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
   MovePinned(1,4);
   Require(CanUndo,"Undo a separator without unlocking icons");
   Undo();
   Require(cfg.Items[1].Sep&&cfg.Items[1].Name=="A","Undo divider move");
   Require(!CanRemoveByDrag(false),"Free separators stay protected from accidental removal");
   cfg.Locked=false;cfg.FreeDividers=false;cfg.Items=prior;cfg.Fx.Side=0;Refresh();
   var sample=new Window{Width=270,Height=150,Title="OrbitDock test window"};
   sample.Show();
   var fixture=new AppWindow{h=new System.Windows.Interop.WindowInteropHelper(sample).Handle,processId=-1};
   RequestClose(fixture);await Task.Delay(90);
   Require(sample.IsVisible,"Ignore stale window handle");
   var myProc=System.Diagnostics.Process.GetCurrentProcess();
   fixture.processId=myProc.Id;fixture.path=myProc.MainModule.FileName;fixture.title="Test_document";fixture.app="";
   var shortcut=Path.Combine(home,"test-window.lnk");
   dynamic creator=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic testLink=creator.CreateShortcut(shortcut);testLink.TargetPath=fixture.path;testLink.Save();
   System.Runtime.InteropServices.Marshal.FinalReleaseComObject(testLink);
   System.Runtime.InteropServices.Marshal.FinalReleaseComObject(creator);
   var runningItem=new Item{Target=shortcut,Name="Window sample",OpenExisting=true};
   windows.Add(fixture);
   var actions=Menu(runningItem).Items.OfType<MenuItem>().ToList();
   Require(actions.Any(t=>(string)t.Header==L.T("Свойства в Windows…"))&&actions.Any(t=>(string)t.Header==L.T("Расположение исходного файла")),"Shortcut Windows actions");
   var openMenu=actions.First(t=>t.Header.ToString().StartsWith(L.T("Открытые окна")+" ("));
   var submenu=(MenuItem)openMenu.Items[0];
   Require(((TextBlock)submenu.Header).Text==fixture.title,"Show the selected window title");
   cfg.Fx.Minimized=true;cfg.Fx.LivePreview=true;cfg.Fx.NoMinAnimation=false;
   sample.WindowState=WindowState.Minimized;await Task.Delay(200);
   fixture.minimized=true;TrackWindows(new List<AppWindow>{fixture});
   UpdateLayout();PaintMini();
   var liveTile=mini.Single().tile;
   Require(liveTile.HasAnimatedProperties&&liveTile.RenderTransform.HasAnimatedProperties,"Start minimize motion on real window");
   await Task.Delay(340);PaintMini();
   Require(liveTile.Opacity==1&&((TranslateTransform)liveTile.RenderTransform).Y==0,"Finish minimize motion at tile center");
   Require(mini[0].thumb!=IntPtr.Zero&&mini[0].alpha>0,"Render real minimized window through DWM");
   Run(runningItem);await Task.Delay(300);
   Require(sample.WindowState==WindowState.Normal&&sample.IsVisible,"Activate minimized .lnk without spawning a second instance");
   runningItem.Actions=false;
   Require(!Menu(runningItem).Items.OfType<MenuItem>().Any(m1=>m1.Header.ToString().StartsWith(L.T("Открытые окна")+" (")),"Respect shortcut menu override");
   ((MenuItem)submenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));await Task.Delay(180);
   TrackWindows(new List<AppWindow>());
   cfg.Fx.LivePreview=false;cfg.Fx.NoMinAnimation=true;
   windows.Remove(fixture);
   Require(!sample.IsVisible&&IsLoaded,"Close only selected sample window");
   var a=new AppWindow{h=new IntPtr(501),path="First",title="A",app="",minimized=true};
   var b=new AppWindow{h=new IntPtr(502),path="Second",title="B",app="",minimized=true};
   var list=new List<AppWindow>{a,b};
   presses[a.h]=ModifierKeys.Control;TrackWindows(list);
   Require(mini.Count==1&&mini[0].window.h==b.h,"Ctrl skips one minimize");
   a.minimized=false;TrackWindows(list);a.minimized=true;TrackWindows(list);
   Require(mini.Count==2,"Next minimize restores eligibility");
   Require(mini.All(t=>!t.tile.HasAnimatedProperties&&!t.tile.RenderTransform.HasAnimatedProperties),"Disable minimize opacity and movement");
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
