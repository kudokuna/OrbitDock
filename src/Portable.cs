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
  for(int i=0;i<Count(data,"OrbitDock/Items");i++)c.Items.Add(Parse<Item>(data,"Item."+i));
  for(int j=0;j<Count(data,"OrbitDock/Profiles");j++){
   string name="Profile."+j;var l=Parse<Layout>(data,name);
   for(int i=0;i<Count(data,name+"/Items");i++)l.Items.Add(Parse<Item>(data,name+"."+i));
   c.Layouts.Add(l);
  }
  return c;
 }
 static Settings Load(){
  if(Portable)return ReadIni(file);
  using(var f=File.OpenRead(file))return (Settings)xml.Deserialize(f);
 }
 static void Persist(Settings c){
  using(var f=File.Create(file+".tmp")){if(Portable)WriteIni(f,c);else xml.Serialize(f,c);}
  if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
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
