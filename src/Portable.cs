using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
partial class Dock {
 static string localHome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitDock");
 static string portableFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Settings.ini");
 bool requestedPortable;
 static bool Portable{get{return string.Equals(file,portableFile,StringComparison.OrdinalIgnoreCase);}}
 static void SelectProfile(){
  if(test){home=Environment.CurrentDirectory;file=Path.Combine(home,"dock.xml");return;}
  if(File.Exists(portableFile)){
   file=portableFile;home=Path.GetDirectoryName(file);
  }else{home=localHome;file=Path.Combine(home,"dock.xml");}
  Directory.CreateDirectory(home);
 }
 static bool Simple(Type t){return t==typeof(int)||t==typeof(string)||t==typeof(bool);}
 static void Section(StreamWriter writer,string section,object data){
  writer.WriteLine("["+section+"]");
  foreach(var f in data.GetType().GetFields()){
   if(!Simple(f.FieldType))continue;
   string value=Convert.ToString(f.GetValue(data),CultureInfo.InvariantCulture)??"";
   if(Portable&&f.FieldType==typeof(string)&&(f.Name=="Icon"||f.Name=="FullIcon"||f.Name=="Target"||f.Name=="Dir")&&value.StartsWith(home.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))
    value="@dock\\"+value.Substring(home.TrimEnd('\\').Length+1);
   writer.WriteLine(f.Name+"="+value.Replace("\r","").Replace("\n"," "));
  }
 }
 static void WriteIni(Stream output,Settings c){
  using(var w=new StreamWriter(output,new UTF8Encoding(true))){
   w.WriteLine("[OrbitDock]\nFormat=1\nItems="+c.Items.Count+"\nProfiles="+c.Layouts.Count);
   Section(w,"Panel",c);Section(w,"Effects",c.Fx);
   for(int i=0;i<c.Items.Count;i++)Section(w,"Item."+i,c.Items[i]);
   for(int j=0;j<c.Layouts.Count;j++){
    var l=c.Layouts[j];string name="Profile."+j;
    Section(w,name,l);w.WriteLine("Items="+l.Items.Count);
    for(int i=0;i<l.Items.Count;i++)Section(w,name+"."+i,l.Items[i]);
   }
  }
 }
 static T Parse<T>(Dictionary<string,string> d,string name) where T:new(){
  var obj=new T();
  foreach(var f in typeof(T).GetFields()){
   string value;if(!Simple(f.FieldType)||!d.TryGetValue(name+"/"+f.Name,out value))continue;
   if(value.StartsWith("@dock\\")&&(f.Name=="Icon"||f.Name=="FullIcon"||f.Name=="Target"||f.Name=="Dir"))value=Path.Combine(home,value.Substring(6));
   f.SetValue(obj,Convert.ChangeType(value,f.FieldType,CultureInfo.InvariantCulture));
  }
  return obj;
 }
 static int Count(Dictionary<string,string> d,string key){
  int n=int.Parse(d[key]);if(n<0||n>10000)throw new FormatException(key);return n;
 }
 static Settings ReadIni(string path){
  var data=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string section="";
  foreach(var line in File.ReadLines(path,Encoding.UTF8)){
   if(line.StartsWith("[")&&line.EndsWith("]"))section=line.Substring(1,line.Length-2);
   else if(line.IndexOf('=')>0&&!line.StartsWith(";")){
    int n=line.IndexOf('=');data[section+"/"+line.Substring(0,n).Trim()]=line.Substring(n+1);
   }
  }
  if(!data.ContainsKey("OrbitDock/Format")||data["OrbitDock/Format"]!="1")throw new InvalidDataException(L.T("Неизвестный формат Settings.ini. Исходный файл сохранён."));
  string preset;
  if(data.TryGetValue("OrbitDock/Preset",out preset)&&preset=="Starter"&&!data.ContainsKey("OrbitDock/Items"))return Starter();
  var c=Parse<Settings>(data,"Panel");c.Fx=Parse<Effects>(data,"Effects");
  for(int i=0;i<Count(data,"OrbitDock/Items");i++){
   string tag="Item."+i;
   if(!data.ContainsKey(tag+"/Name")&&!data.ContainsKey(tag+"/Sep"))throw new InvalidDataException(tag);
   c.Items.Add(Parse<Item>(data,tag));
  }
  for(int j=0;j<Count(data,"OrbitDock/Profiles");j++){
   string name="Profile."+j;var l=Parse<Layout>(data,name);
   for(int i=0;i<Count(data,name+"/Items");i++)l.Items.Add(Parse<Item>(data,name+"."+i));
   c.Layouts.Add(l);
  }
  return c;
 }
 static void CheckSettings(Settings settings){
  if(settings==null||settings.Fx==null||settings.Items==null||settings.Layouts==null)
   throw new InvalidDataException("Incomplete OrbitDock profile.");
  var f=settings.Fx;
  if(settings.Size<16||settings.Size>128||f.Side< -1||f.Side>3||f.Max<16||f.Max>256||
     f.Radius<0||f.Radius>100||f.WidthPct<1||f.WidthPct>100||f.Spacing<0||f.Spacing>256||
     f.Icons<0||f.Icons>100||f.Glass<0||f.Glass>100||f.StrokeAlpha<0||f.StrokeAlpha>100||
     f.ShadeAlpha<0||f.ShadeAlpha>100||f.ZoomMs<0||f.SlideMs<0||f.ClickMs<0||
     f.FontSize<=0||f.FontSize>512||f.Theme==null||f.Dark==null||string.IsNullOrWhiteSpace(f.Font))
   throw new InvalidDataException("Invalid display settings.");
  foreach(var color in new[]{f.Ink,f.Stroke,f.Shade}){
   if(string.IsNullOrWhiteSpace(color))throw new InvalidDataException("Missing label color.");
   System.Windows.Media.ColorConverter.ConvertFromString(color);
  }
  if(settings.Layouts.Any(x=>x==null||x.Items==null)||settings.Items.Concat(settings.Layouts.SelectMany(x=>x.Items)).Any(i=>i==null))
   throw new InvalidDataException("Invalid item list.");
 }
 static Settings LoadFrom(string path){
  Settings data;
  if(Portable)data=ReadIni(path);
  else using(var f=File.OpenRead(path))data=(Settings)xml.Deserialize(f);
  CheckSettings(data);
  return data;
 }
 static Settings Load(){return LoadFrom(file);}
 static Settings OpenProfile(Func<bool,bool,bool> confirm){
  bool original=File.Exists(file);
  if(!original&&!File.Exists(file+".bak"))return Initial(clean);
  if(original){
   try{return Load();}
   catch(Exception error){
    if(error is IOException||error is UnauthorizedAccessException)throw;
    System.Diagnostics.Debug.WriteLine(error.Message);
   }
  }
  Settings previous=null;
  if(File.Exists(file+".bak")){
   try{previous=LoadFrom(file+".bak");}
   catch(Exception error){System.Diagnostics.Debug.WriteLine(error.Message);}
  }
  if(!confirm(original,previous!=null))return null;
  Settings replacement=previous??Starter();
  string preserved=file+"."+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff",CultureInfo.InvariantCulture)+".damaged";
  // Atomically archive the broken file. The known-good .bak remains intact.
  Persist(replacement,preserved);
  return replacement;
 }
 static bool ConfirmRecovery(bool original,bool usable){
  if(test)return false;
  string reason=original?L.T("Не удалось прочесть профиль."):L.T("Основной файл профиля отсутствует.");
  string next=usable?L.T("Загрузить последнюю рабочую копию?"):L.T("Создать профиль с пятью стандартными значками?");
  string note=original?L.T("Исходный файл останется рядом с расширением .damaged."):"";
  return MessageBox.Show(reason+"\n"+file+"\n\n"+next+"\n"+note,"OrbitDock",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 static void Persist(Settings c,string backup=null){
  string stage=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var f=File.Open(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    if(Portable)WriteIni(f,c);else{xml.Serialize(f,c);f.Flush(true);}
   }
   if(File.Exists(file))File.Replace(stage,file,backup??file+".bak");
   else File.Move(stage,file);
  }finally{if(File.Exists(stage))File.Delete(stage);}
 }
 bool Save(){
  try{Persist(cfg);return true;}
  catch(Exception ex){MessageBox.Show(L.T("Не удалось сохранить настройки. ")+ex.Message,"OrbitDock");return false;}
 }
 bool SwitchProfile(){
  if(requestedPortable==Portable)return true;
  if(picking){MessageBox.Show(L.T("Сначала закройте окно выбора приложения."));return false;}
  string before=file,prevHome=home;
  try{
   if(requestedPortable&&File.Exists(portableFile))throw new IOException(L.T("Settings.ini уже существует рядом с программой."));
   home=requestedPortable?Path.GetDirectoryName(portableFile):localHome;
   Directory.CreateDirectory(home);file=requestedPortable?portableFile:Path.Combine(home,"dock.xml");
   Settings copy;
   using(var stream=new MemoryStream()){xml.Serialize(stream,cfg);stream.Position=0;copy=(Settings)xml.Deserialize(stream);}
   foreach(var i in copy.Items.Concat(copy.Layouts.SelectMany(l=>l.Items))){
    if(!Regex.IsMatch(i.AppId,@"^[\w.-]+![\w.-]+$")||!File.Exists(i.Icon))continue;
    var from=Path.Combine(prevHome,i.AppId,"icon.png");if(!string.Equals(i.Icon,from,StringComparison.OrdinalIgnoreCase))continue;
    var folder=Path.Combine(home,i.AppId);Directory.CreateDirectory(folder);
    i.Icon=Path.Combine(folder,"icon.png");File.Copy(from,i.Icon,true);
   }
   Persist(copy);
   if(!requestedPortable)File.Move(before,before+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff")+".disabled");
   cfg=copy;return true;
  }catch(Exception ex){home=prevHome;file=before;MessageBox.Show(ex.Message,"OrbitDock");return false;}
 }
}
