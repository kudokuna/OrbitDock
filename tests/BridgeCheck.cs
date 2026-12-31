using System;
using System.Threading;
using System.IO;

partial class Dock {
 public class BridgeCheck {
  static void Check(bool condition,string name){
   if(!condition)throw new Exception(name);
   Console.WriteLine("PASS "+name);
  }
  static void VerifyClock(string root,string dir){
   const string relative=@"Docklets\RocketClock\RocketClock.dll";
   Check(File.Exists(Path.Combine(root,relative)),"Installed RocketClock DLL");
   using(var clock=new Plugin()){
    clock.Start(relative,Path.Combine(dir,"clock-test.ini"),1,root);
    Check(clock.error==null&&clock.view!=null,"Start local clock helper");
    var pixels=new byte[65536];
    Func<bool> nextFrame=()=>{
     var version=clock.view.ReadInt32(0);
     if(version==0||(version&1)!=0)return false;
     clock.view.ReadArray(264,pixels,0,pixels.Length);
     return version==clock.view.ReadInt32(0)&&Array.Exists(pixels,b=>b!=0);
    };
    Check(SpinWait.SpinUntil(()=>nextFrame(),5000),"Non-empty clock frame");
    var first=(byte[])pixels.Clone();
    Check(SpinWait.SpinUntil(()=>nextFrame()&&!System.Linq.Enumerable.SequenceEqual(first,pixels),4500),"Clock advances in shared memory");
    clock.Send(-1);
    Check(clock.child.WaitForExit(4000)&&clock.child.ExitCode==0,"Clock saves and exits");
   }
  }
  [STAThread]public static int Main(string[] args){
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   using(var p=new Plugin()){
    p.Start(@"Docklets\Probe\Probe.dll",Path.Combine(dir,"test.ini"),1,dir);
    Check(p.error==null&&SpinWait.SpinUntil(()=>p.AcceptFiles,5000),"OnAcceptDropFiles");
    var v=p.view;
    v.Write(65808,1);
    v.Write(65812,314);v.Write(65816,246);v.Write(65820,380);v.Write(65824,312);
    v.Write(65828,3);v.Write(65832,1);v.Write(65836,1);
    v.Write(65808,2);
    Check(!p.Deliver(new[]{"relative.txt"}),"Reject relative paths");
    Check(!p.Deliver(new[]{"C:\\"+new string('a',33000)}),"Reject oversized drop");
    Check(p.Deliver(new[]{@"C:\Sample\one picture.png",@"C:\Sample\Два.txt"}),"Queue Unicode drop");
    Check(SpinWait.SpinUntil(()=>p.Locked&&v.ReadInt32(65800)>0,3000),"HDROP names, positioning, attention and lock");
    p.Send(3);
    Check(SpinWait.SpinUntil(()=>!p.Locked&&v.ReadByte(8)==77,3000),"Right-click callback with tile geometry");
    Check(p.Supports(2)&&p.Supports(4)&&p.AcceptFiles,"Independent hold, double-click and file capabilities");
    p.Send(4);
    Check(SpinWait.SpinUntil(()=>v.ReadByte(8)==72,3000),"Held callback with tile geometry");
    p.Send(2);
    Check(SpinWait.SpinUntil(()=>v.ReadByte(8)==68,3000),"Double-click callback");
    p.Send(-1);
    Check(p.child.WaitForExit(3000)&&p.child.ExitCode==0,"Helper shutdown");
   }
   if(args.Length==1)VerifyClock(args[0],dir);
   return 0;
  }
 }
}
