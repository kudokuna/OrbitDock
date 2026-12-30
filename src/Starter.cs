using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;

partial class Dock {
 const string computer="::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
 const string recycle="::{645FF040-5081-101B-9F08-00AA002F954E}";
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
 static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr token,out IntPtr path);
 static string Downloads(){
  Guid id=new Guid("374DE290-123F-4565-9164-39C4925E467B");
  IntPtr value;
  if(SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out value)==0){
   try{return Marshal.PtrToStringUni(value);}finally{Marshal.FreeCoTaskMem(value);}
  }
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
 }
 static Settings Starter(){
  var s=new Settings();
  var docs=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
  if(string.IsNullOrEmpty(docs))docs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Documents");
  s.Items.Add(new Item{Name=L.T("Этот компьютер"),Target=computer});
  s.Items.Add(new Item{Name=L.T("Документы"),Target=docs});
  s.Items.Add(new Item{Name=L.T("Загрузки"),Target=Downloads()});
  s.Items.Add(new Item{Name=L.T("Параметры Windows"),Target="ms-settings:"});
  s.Items.Add(new Item{Name=L.T("Корзина"),Special="bin",Target=recycle});
  return s;
 }
 static Settings Initial(bool clean){
  if(clean)return Starter();
  var s=Import();return s.Items.Any(i=>!i.Sep)?s:Starter();
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct StockInfo{
  public uint cb;public IntPtr icon;public int index,resource;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string source;
 }
 [DllImport("shell32.dll")]static extern int SHGetStockIconInfo(int id,uint flags,ref StockInfo info);
 ImageSource StockIcon(int id){
  string key="stock:"+id;ImageSource img;
  if(cache.TryGetValue(key,out img))return img;
  var info=new StockInfo{cb=(uint)Marshal.SizeOf(typeof(StockInfo))};
  if(SHGetStockIconInfo(id,256,ref info)!=0||info.icon==IntPtr.Zero)return null;
  try{img=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());img.Freeze();cache[key]=img;return img;}
  finally{DestroyIcon(info.icon);}
 }
}
