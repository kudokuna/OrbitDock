using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

partial class Dock {
 static readonly string[] pictureTypes={".bmp",".png",".ico",".jpg",".jpeg",".gif",".tiff"};
 static bool PictureFile(string path){
  return pictureTypes.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);
 }
 static BitmapSource ReadPicture(string path){
  using(var f=File.OpenRead(path)){
   var decoder=BitmapDecoder.Create(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   BitmapSource result=decoder.Frames.OrderByDescending(x=>x.PixelWidth).First();
   if(result.PixelWidth>256||result.PixelHeight>256){
    double factor=256.0/Math.Max(result.PixelWidth,result.PixelHeight);
    result=new TransformedBitmap(result,new ScaleTransform(factor,factor));
   }
   result.Freeze();
   return result;
  }
 }
 static IEnumerable<string> GalleryFiles(string folder,string filter){
  return Directory.EnumerateFiles(folder)
    .Where(path=>PictureFile(path)&&Path.GetFileName(path).IndexOf(filter,StringComparison.CurrentCultureIgnoreCase)>=0)
    .OrderBy(path=>Path.GetFileName(path),StringComparer.CurrentCultureIgnoreCase);
 }
 class GalleryEntry{
  public string path;
  public BitmapSource image;
 }
 string draftFolders="";
 void Gallery(Window owner,TextBox destination){
  var w=new Window{Title=L.T("Библиотека значков"),Owner=owner,Topmost=true,Width=740,Height=530,
   MinWidth=500,MinHeight=370,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Paint("#162030"),Foreground=Brushes.White,FontSize=14};
  var root=new DockPanel{Margin=new Thickness(18)};
  w.Content=root;
  var dirs=new ComboBox{MinWidth=160,Padding=new Thickness(5)};
  var line=new DockPanel();DockPanel.SetDock(line,System.Windows.Controls.Dock.Top);root.Children.Add(line);
  var bottom=new DockPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(bottom,System.Windows.Controls.Dock.Bottom);root.Children.Add(bottom);
  var status=new TextBlock{VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Paint("#A4C6DF")};
  var search=new TextBox{Padding=new Thickness(6),Margin=new Thickness(0,12,0,12),ToolTip=L.T("Поиск")};
  DockPanel.SetDock(search,System.Windows.Controls.Dock.Top);root.Children.Add(search);
  var previewArea=new StackPanel{Width=162,Margin=new Thickness(14,0,0,0)};
  DockPanel.SetDock(previewArea,System.Windows.Controls.Dock.Right);root.Children.Add(previewArea);
  var sample=new Image{Width=136,Height=136,Stretch=Stretch.Uniform};
  previewArea.Children.Add(new Border{Child=sample,Background=Paint("#31465F"),CornerRadius=new CornerRadius(14),Padding=new Thickness(10)});
  var label=new TextBlock{TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,12,0,0)};
  previewArea.Children.Add(label);
  var grid=new ListBox{Background=Paint("#202D40"),BorderThickness=new Thickness(0),ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)))};
  ScrollViewer.SetHorizontalScrollBarVisibility(grid,ScrollBarVisibility.Disabled);
  root.Children.Add(grid);
  var navigation=new DockPanel{Margin=new Thickness(0,8,0,0)};
  DockPanel.SetDock(navigation,System.Windows.Controls.Dock.Top);
  root.Children.Insert(2,navigation);
  var children=new ComboBox{Padding=new Thickness(5)};
  var folders=draftFolders.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries).ToList();
  var stock=Path.Combine(old,"Icons");
  string current=Directory.Exists(stock)?stock:folders.FirstOrDefault()??"";
  if(!string.IsNullOrWhiteSpace(destination.Text)&&Path.IsPathRooted(destination.Text)){
   try{var dir=Path.GetDirectoryName(destination.Text);if(Directory.Exists(dir))current=dir;}catch(ArgumentException){}
  }
  var remove=new Button{Content="−",Width=36,Margin=new Thickness(6,0,0,0)};
  Action<string> populate=where=>{
   var paths=new[]{stock,where}.Concat(folders).Where(x=>!string.IsNullOrEmpty(x)&&(x!=stock||Directory.Exists(stock))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   dirs.ItemsSource=paths;dirs.SelectedItem=where; if(dirs.SelectedIndex<0&&paths.Length>0)dirs.SelectedIndex=0;
  };
  var up=Btn("↑",()=>{
   var directory=dirs.SelectedItem as string;
   if(directory==null)return;
   var parent=Directory.GetParent(directory);
   if(parent!=null)populate(parent.FullName);
  });
  up.ToolTip=L.T("На уровень выше");
  DockPanel.SetDock(up,System.Windows.Controls.Dock.Right);
  navigation.Children.Add(up);
  navigation.Children.Add(children);
  children.SelectionChanged+=(s,e)=>{
   var folder=dirs.SelectedItem as string;
   if(folder!=null&&children.SelectedIndex>0)populate(Path.Combine(folder,(string)children.SelectedItem));
  };
  int folderVersion=0;
  dirs.SelectionChanged+=async (s,e)=>{
   int ticket=++folderVersion;
   string folder=dirs.SelectedItem as string;
   navigation.Visibility=Visibility.Collapsed;
   children.ItemsSource=null;
   if(folder==null)return;
   up.IsEnabled=Path.GetPathRoot(folder)!=folder;
   string[] names;
   try{
    names=await Task.Run(()=>Directory.EnumerateDirectories(folder)
     .Select(path=>Path.GetFileName(path)).OrderBy(name=>name,StringComparer.CurrentCultureIgnoreCase).ToArray());
   }catch(IOException){names=new string[0];}
   catch(UnauthorizedAccessException){names=new string[0];}
   catch(System.Security.SecurityException){names=new string[0];}
   if(ticket!=folderVersion)return;
   children.ItemsSource=new[]{L.T("Вложенные папки")}.Concat(names).ToArray();
   children.SelectedIndex=0;
   children.IsEnabled=names.Length>0;
   navigation.Visibility=names.Length>0||up.IsEnabled?Visibility.Visible:Visibility.Collapsed;
  };
  var plus=Btn("+",()=>{
   using(var f=new System.Windows.Forms.FolderBrowserDialog{ShowNewFolderButton=false}){
    if(f.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
    if(!folders.Contains(f.SelectedPath,StringComparer.OrdinalIgnoreCase)&&f.SelectedPath!=stock)folders.Add(f.SelectedPath);
    populate(f.SelectedPath);
   }
  });
  plus.ToolTip=L.T("Добавить папку");remove.ToolTip=L.T("Убрать папку из списка");
  remove.Click+=(s,e)=>{folders.Remove(dirs.SelectedItem as string);populate(Directory.Exists(stock)?stock:folders.FirstOrDefault()??"");};
  foreach(var b in new[]{remove,plus}){DockPanel.SetDock(b,System.Windows.Controls.Dock.Right);line.Children.Add(b);}
  line.Children.Add(dirs);
  Action commit=()=>{
   var selected=grid.SelectedItem as ListBoxItem;
   if(selected==null)return;
   draftFolders=string.Join("|",folders);destination.Text=((GalleryEntry)selected.Tag).path;w.Close();
  };
  var choose=Btn(L.T("Выбрать"),commit);choose.IsEnabled=false;choose.IsDefault=true;
  foreach(var b in new[]{choose,Btn(L.T("Отмена"),w.Close)}){DockPanel.SetDock(b,System.Windows.Controls.Dock.Right);bottom.Children.Add(b);}
  bottom.Children.Add(status);
  grid.SelectionChanged+=(s,e)=>{
   var selected=grid.SelectedItem as ListBoxItem;
   var entry=selected==null?null:selected.Tag as GalleryEntry;
   choose.IsEnabled=entry!=null;
   sample.Source=entry==null?null:entry.image;
   label.Text=entry==null?"":Path.GetFileName(entry.path)+"\n"+entry.image.PixelWidth+" × "+entry.image.PixelHeight;
  };
  grid.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(grid,e.OriginalSource as DependencyObject)!=null)commit();};
  int version=0;
  Action reload=async ()=>{
   int ticket=++version;
   string folder=dirs.SelectedItem as string,query=search.Text.Trim();
   grid.Items.Clear();status.Text=L.T("Поиск")+"…";remove.IsEnabled=folders.Contains(folder);
   if(folder==null){status.Text=L.T("Добавить папку");return;}
   try{
    await Task.Delay(130);if(ticket!=version)return;
    var files=await Task.Run(()=>GalleryFiles(folder,query).Take(501).ToList());
    if(ticket!=version)return;
    if(files.Count>500)files.RemoveAt(500);
    foreach(var path in files){
     if(ticket!=version)return;
     BitmapSource image;
     try{image=await Task.Run(()=>ReadPicture(path));}catch(Exception){continue;}
     if(ticket!=version)return;
     var cell=new ListBoxItem{Tag=new GalleryEntry{path=path,image=image},ToolTip=Path.GetFileName(path),Padding=new Thickness(6),Margin=new Thickness(2),Content=new Image{Source=image,Width=54,Height=54}};
     grid.Items.Add(cell);
     if(grid.SelectedIndex<0||destination.Text==path)grid.SelectedItem=cell;
     status.Text=L.T("Найдено ")+grid.Items.Count+(grid.Items.Count==500?"+":"");
    }
    if(ticket==version&&grid.Items.Count==0)status.Text=L.T("Найдено ")+"0";
   }catch(Exception err){if(ticket==version)status.Text=err.Message;}
  };
  w.Closed+=(s,e)=>{version++;folderVersion++;};
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
  dirs.SelectionChanged+=(s,e)=>reload();search.TextChanged+=(s,e)=>reload();
  w.Loaded+=(s,e)=>{populate(current);search.Focus();};
  w.ShowDialog();
 }
}
