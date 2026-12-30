using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;

[ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Factory { void GetImage(Size size,int flags,out IntPtr result); }
class Store : Form {
 static string result;
 void Choose(){
  var e=Selected();if(e==null)return;
  string dir=Path.Combine(root,e.id);Directory.CreateDirectory(dir);
  if(e.logo!=null){using(var ms=new MemoryStream()){e.logo.Save(ms,ImageFormat.Png);File.WriteAllBytes(Path.Combine(dir,"icon.png"),ms.ToArray());}}
  File.WriteAllText(result,e.id+"\n"+e.name,System.Text.Encoding.UTF8);
  Close();
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Factory f);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitDock");
 const string prefix=@"shell:AppsFolder\";
 static string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
 static Bitmap Logo(string id){
  Factory f; Guid guid=typeof(Factory).GUID;
  SHCreateItemFromParsingName(prefix+id,IntPtr.Zero,ref guid,out f);
  IntPtr h; f.GetImage(new Size(96,96),4,out h);
  try{using(Bitmap src=Image.FromHbitmap(h)){
   var rect=new Rectangle(0,0,src.Width,src.Height);
   var data=src.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
   try{using(var raw=new Bitmap(src.Width,src.Height,data.Stride,PixelFormat.Format32bppPArgb,data.Scan0))return new Bitmap(raw);}
   finally{src.UnlockBits(data);}
  }}finally{DeleteObject(h);}
 }
 class Entry {public string name,id;public Bitmap logo;}
 List<Entry> apps=new List<Entry>();
 ListView list=new ListView();
 TextBox query=new TextBox();
 Label hint=new Label();
 void Filter(){
  list.BeginUpdate();list.Items.Clear();
  foreach(var e in apps)if((e.name+" "+e.id).IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
   list.Items.Add(new ListViewItem(e.name,e.id){Tag=e,ToolTipText=e.id});
  list.EndUpdate();if(list.Items.Count>0)list.Items[0].Selected=true;hint.Text=L.T("Найдено ")+list.Items.Count+L.T("   •   Двойной щелчок добавляет значок");
 }
 Entry Selected(){return list.SelectedItems.Count==0?null:(Entry)list.SelectedItems[0].Tag;}
 Store(){
  Text=L.T("Приложения Store  ·  OrbitDock"); Font=new Font("Segoe UI",10);
  BackColor=Color.FromArgb(24,27,34);ForeColor=Color.White;
  ClientSize=new Size(580,560);StartPosition=FormStartPosition.CenterScreen;MinimumSize=Size;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Controls.Add(new Label{Text=L.T("Выберите приложение для OrbitDock"),Font=new Font(Font.FontFamily,16,FontStyle.Bold),AutoSize=true,Left=16,Top=14});
  Controls.Add(new Label{Text=L.T("Поиск"),Left=20,Top=65,AutoSize=true});
  query.SetBounds(84,62,476,30);query.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
  Controls.Add(query);query.TextChanged+=(s,a)=>Filter();
  list.SetBounds(20,104,540,360);list.Anchor=(AnchorStyles)15;list.View=View.Details;
  list.HeaderStyle=ColumnHeaderStyle.None;list.Columns.Add("",510);list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;
  list.BackColor=Color.FromArgb(35,39,49);list.ForeColor=Color.White;list.BorderStyle=BorderStyle.None;list.ShowItemToolTips=true;
  list.SmallImageList=new ImageList{ImageSize=new Size(36,36),ColorDepth=ColorDepth.Depth32Bit};
  Controls.Add(list);

  list.DoubleClick+=(s,a)=>Choose();
  hint.SetBounds(20,473,545,24);hint.ForeColor=Color.LightSteelBlue;hint.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;Controls.Add(hint);
  var btn=new Button{Text=L.T("Добавить в OrbitDock"),BackColor=Color.FromArgb(139,211,251),ForeColor=Color.Black,FlatStyle=FlatStyle.Flat,Anchor=AnchorStyles.Left|AnchorStyles.Bottom};
  btn.SetBounds(20,505,235,38);btn.Click+=(s,a)=>Choose();AcceptButton=btn;Controls.Add(btn);
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
  foreach(dynamic item in sh.NameSpace("shell:AppsFolder").Items()){
   string id=item.Path;if(id==null||!Regex.IsMatch(id,@"^[\w.-]+![\w.-]+$"))continue;
   var e=new Entry{id=id,name=item.Name};
   try{e.logo=Logo(id);list.SmallImageList.Images.Add(id,e.logo);}catch(Exception){}
   apps.Add(e);
  }
  apps=apps.OrderBy(e=>e.name).ToList();Filter();ActiveControl=query;
 }
 [STAThread] static void Main(string[] args){
  if(args.Length<1||args.Length>2)return;if(args.Length==2)L.Set(args[1]);result=args[0];root=Path.GetDirectoryName(Path.GetFullPath(result));Application.EnableVisualStyles();
  Application.ThreadException+=(s,a)=>MessageBox.Show(a.Exception.Message);
  try{var form=new Store();
   if(Path.GetFileName(result)=="orbit-smoketest.txt"){form.Shown+=(s,e)=>{form.query.Text="Microsoft.WindowsCalculator_";form.BeginInvoke(new Action(form.Choose));};}
   Application.Run(form);
  }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
}
