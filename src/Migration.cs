using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

partial class Dock {
 // RocketDock 1.3 stores string values. Earlier releases used other field names.
 static string ClassicValue(Func<string,string> get,params string[] aliases){
  foreach(var key in aliases){
   var s=get(key);
   if(!string.IsNullOrEmpty(s))return s;
  }
  return "";
 }
 static string LegacyIcon(string folder,string value){
  string path=value.Split('?')[0].Trim('"');
  if(path.Length==0||Path.IsPathRooted(path))return path;
  return Path.Combine(folder,path);
 }
 static string PortableTarget(string folder,string value){
  value=value.Trim('"');
  if(value==""||value.StartsWith("::")||Path.IsPathRooted(value))return value;
  Uri link;
  if(Uri.TryCreate(value,UriKind.Absolute,out link))return value;
  if(value.StartsWith(@".\")||value.StartsWith(@"..\")||value.Contains("\\")||value.Contains("/"))
   return Path.GetFullPath(Path.Combine(folder,value));
  return value;
 }
 static int Number(string text,int limit){
  int n;return int.TryParse(text,out n)&&n>=0&&n<=limit?n:0;
 }
 static Item ConvertShortcut(Func<string,string> get,string folder){
  var item=new Item();
  item.Name=ClassicValue(get,"Title","Name");
  item.Target=PortableTarget(folder,ClassicValue(get,"Command","CommandLine"));
  item.Args=ClassicValue(get,"Arguments","Parameters");
  item.Dir=PortableTarget(folder,ClassicValue(get,"WorkingDirectory","WorkDirectory"));
  item.Icon=LegacyIcon(folder,get("FileName"));
  item.FullIcon=LegacyIcon(folder,get("FileName2"));
  item.Sep=ClassicValue(get,"IsSeparator","Separator")=="1";
  item.WindowMode=Number(ClassicValue(get,"ShowCmd","ShowCommand"),2);
  string activation=ClassicValue(get,"OpenRunning","OpenWindow");
  item.OpenExisting=activation=="1";item.ForceNew=activation=="2";
  if(item.Sep)return item;
  if(string.Equals(item.Target,recycle,StringComparison.OrdinalIgnoreCase))item.Special="bin";
  item.Actions=get("UseContext")=="1"||item.Special=="bin";
  if(item.Target==""){
   string module=ClassicValue(get,"DockletFile","Docklet");
   if(module=="")return null;
   // Keep the reference inert until the user explicitly approves a native DLL.
   item.Special="plugin";item.Module=module;item.Key=Guid.NewGuid().ToString("N");
   if(item.Name=="")item.Name=Path.GetFileNameWithoutExtension(module);
   return item;
  }
  string pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)+@"\";
  if(item.Target.StartsWith(pf,StringComparison.OrdinalIgnoreCase)&&!File.Exists(item.Target)){
   var other=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),item.Target.Substring(pf.Length));
   if(File.Exists(other)){
    if(string.Equals(item.Icon,item.Target,StringComparison.OrdinalIgnoreCase))item.Icon=other;
    if(!Directory.Exists(item.Dir))item.Dir=Path.GetDirectoryName(other);
    item.Target=other;
   }
  }
  return item;
 }
 static Settings ClassicItems(Func<string,string> read,string folder){
  var config=new Settings();
  int total=Number( read("count"),10000);
  for(int idx=0;idx<total;idx++){
   try{
    var item=ConvertShortcut(key=>read(idx+"-"+key),folder);
    if(item!=null)config.Items.Add(item);
   }catch(Exception ex){
    if(!(ex is ArgumentException||ex is NotSupportedException||ex is PathTooLongException))throw;
    System.Diagnostics.Debug.WriteLine("Skipped invalid RocketDock path at index "+idx);
   }
  }
  return config;
 }
 static Settings Import(){
  using(var key=Registry.CurrentUser.OpenSubKey(@"Software\RocketDock\Icons")){
   if(key==null)return new Settings();
   return ClassicItems(field=>Convert.ToString(key.GetValue(field,"")),old);
  }
 }
 static Settings LegacyIni(string path){
  if(new FileInfo(path).Length>16*1024*1024)throw new InvalidDataException(L.T("Слишком большой файл профиля."));
  byte[] bytes=File.ReadAllBytes(path);
  Encoding enc;
  if(bytes.Length>=2&&bytes[0]==255&&bytes[1]==254)enc=Encoding.Unicode;
  else if(bytes.Length>=2&&bytes[0]==254&&bytes[1]==255)enc=Encoding.BigEndianUnicode;
  else{
   try{enc=new UTF8Encoding(false,true);enc.GetCharCount(bytes);}
   catch(DecoderFallbackException){enc=Encoding.Default;}
  }
  var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  bool icons=false;
  using(var reader=new StreamReader(new MemoryStream(bytes),enc,true)){
   string line;
   while((line=reader.ReadLine())!=null){
    line=line.Trim();
    if(line.StartsWith("[")&&line.EndsWith("]")){icons=string.Equals(line,"[Icons]",StringComparison.OrdinalIgnoreCase);continue;}
    if(!icons||line.StartsWith(";"))continue;
    int index=line.IndexOf('=');
    if(index>0)fields[line.Substring(0,index).Trim()]=line.Substring(index+1).Trim();
   }
  }
  return ClassicItems(k=>{string val;return fields.TryGetValue(k,out val)?val:"";},Path.GetDirectoryName(Path.GetFullPath(path)));
 }
 void ImportShortcuts(bool fromFile){
  try{
   Settings incoming;
   if(fromFile){
    var dialog=new OpenFileDialog{Filter="RocketDock (*.ini)|*.ini",CheckFileExists=true};
    if(dialog.ShowDialog(this)!=true)return;
    incoming=LegacyIni(dialog.FileName);
   }else incoming=Import();
   if(!incoming.Items.Any(t=>!t.Sep)){MessageBox.Show(L.T("В этом профиле отсутствуют ярлыки RocketDock."),"OrbitDock");return;}
   int n=incoming.Items.Count(i=>!i.Sep),gaps=incoming.Items.Count-n;
   if(MessageBox.Show(string.Format(L.T("Создать отдельный профиль RocketDock? Ярлыков {0}, разделителей {1}. Проверяйте пути перед запуском."),n,gaps),"OrbitDock",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   string title="RocketDock "+DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss");
   var incomingLayout=new Layout{Name=title,Items=incoming.Items};
   cfg.Layouts.Add(incomingLayout);
   if(!Save()){cfg.Layouts.Remove(incomingLayout);return;}
   MessageBox.Show(L.T("Профиль сохранён. Выберите его в меню профилей ярлыков.")+"\n"+title,"OrbitDock");
  }catch(Exception ex){MessageBox.Show(ex.Message,"OrbitDock");}
 }
}
