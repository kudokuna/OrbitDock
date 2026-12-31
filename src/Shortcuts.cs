using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Controls;
using System.Linq;

partial class Dock {
 [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IShellLinkW {
  [PreserveSig] int GetPath([Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder destination,int count,IntPtr data,uint flags);
 }
 static string ReadLink(string path){
  // Ask the shell for the saved target only. Resolving a stale shortcut can prompt for a missing drive.
  var type=Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"));
  var obj=Activator.CreateInstance(type);
  try{
   ((IPersistFile)obj).Load(path,0);
   var buffer=new StringBuilder(32768);
   const uint rawPath=4;
   int result=((IShellLinkW)obj).GetPath(buffer,buffer.Capacity,IntPtr.Zero,rawPath);
   return result==0?Environment.ExpandEnvironmentVariables(buffer.ToString()):"";
  }finally{Marshal.FinalReleaseComObject(obj);}
 }
 static string LaunchPath(Item item){
  if(item==null||string.IsNullOrWhiteSpace(item.Target))return "";
  var path=Environment.ExpandEnvironmentVariables(item.Target);
  if(!path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return path;
  if(path.StartsWith(@"\\",StringComparison.Ordinal))return "";
  try{
   var info=new FileInfo(path);
   if(!info.Exists)return "";
   if(item.LinkSource!=path||item.LinkTime!=info.LastWriteTimeUtc||item.LinkSize!=info.Length){
    item.LinkPath=ReadLink(path);
    item.LinkTime=info.LastWriteTimeUtc;
    item.LinkSize=info.Length;
    item.LinkSource=path;
   }
   return item.LinkPath??"";
  }catch(Exception error){
   System.Diagnostics.Debug.WriteLine(error.Message);
   return "";
  }
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ShellAction {
  public int cb;
  public uint mask;
  public IntPtr owner;
  public string verb,path,arguments,workingDir;
  public int show;
  public IntPtr instance,pidl;
  public string type;
  public IntPtr key;
  public uint hotkey;
  public IntPtr icon,process;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool ShellExecuteEx(ref ShellAction info);
 void TargetProperties(string path){
  const uint menuInvocation=0x0000000c;
  var command=new ShellAction{cb=Marshal.SizeOf(typeof(ShellAction)),owner=hwnd,mask=menuInvocation,verb="properties",path=path,show=1};
  if(!ShellExecuteEx(ref command)){
   int error=Marshal.GetLastWin32Error();
   if(error!=1223)System.Windows.MessageBox.Show(new System.ComponentModel.Win32Exception(error).Message,"OrbitDock");
  }
 }
 void FileActions(ContextMenu menu,Item item){
  string path=Environment.ExpandEnvironmentVariables(item.Target);
  if(!Path.IsPathRooted(path))return;
  menu.Items.Add(ActionItem(L.T("Свойства в Windows…"),()=>TargetProperties(path)));
  if(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)){
   var actual=LaunchPath(item);
   if(File.Exists(actual)||Directory.Exists(actual))
    menu.Items.Add(ActionItem(L.T("Расположение исходного файла"),()=>RevealFile(actual)));
  }
 }
 void RevealFile(string path){
  try{System.Diagnostics.Process.Start(explorer,"/select,\""+path+"\"");}
  catch(Exception err){System.Windows.MessageBox.Show(err.Message,"OrbitDock");}
 }
 void AddRunningMenu(ContextMenu menu,Item item){
  if(item==null||item.Sep||!item.Actions||item.Window!=IntPtr.Zero)return;
  var found=windows.Where(w=>Match(w,item)&&SameWindow(w)).ToArray();
  if(found.Length==0)return;
  var group=new MenuItem{Header=L.T("Открытые окна")+" ("+found.Length+")"};
  foreach(var app in found){
   var current=app;
   var entry=new MenuItem{Header=new TextBlock{Text=current.title,MaxWidth=400,TextTrimming=System.Windows.TextTrimming.CharacterEllipsis},ToolTip=current.title};
   entry.Items.Add(ActionItem(L.T("Восстановить"),()=>{if(SameWindow(current))ActivateWindow(current.h);}));
   entry.Items.Add(ActionItem(L.T("Закрыть окно"),()=>RequestClose(current)));
   group.Items.Add(entry);
  }
  menu.Items.Add(group);
 }
}
