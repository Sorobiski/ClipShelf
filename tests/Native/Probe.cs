// Self-test only. No clipboard operations unless this process is on a fresh, non-interactive station.
using System.Runtime.InteropServices;
using ShelfKit;
static class Probe {
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateWindowStation(string name,uint flags,uint access,IntPtr sa);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetProcessWindowStation(IntPtr station);
 [DllImport("user32.dll")] static extern IntPtr GetProcessWindowStation();
 [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)] static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,uint flags,uint access,IntPtr sa);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desk);
 [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr obj,int type,System.Text.StringBuilder result,int length,out int needed);
 static void Require(bool v,string s){if(!v)throw new Exception(s+" ("+Marshal.GetLastWin32Error()+")");}
 static int Main(){
   try{
    var original=GetProcessWindowStation();
    var station=CreateWindowStation(null,0,0x02000000,IntPtr.Zero);
    Require(station!=IntPtr.Zero&&station!=original&&Marshal.GetLastWin32Error()!=183,"Create private station");
    Require(SetProcessWindowStation(station),"Set private station");
    var desk=CreateDesktop("Default",IntPtr.Zero,IntPtr.Zero,0,0x02000000,IntPtr.Zero);
    Require(desk!=IntPtr.Zero,"Create private desktop");
    Exception error=null;
    var thread=new Thread(()=>{
        try{
            var desktopName=new System.Text.StringBuilder(256);
            var current=GetThreadDesktop(GetCurrentThreadId());
            Require(GetUserObjectInformation(current,2,desktopName,512,out _)&&desktopName.ToString()=="Default","Verify test desktop");
            var name=new System.Text.StringBuilder(256);
            Require(GetUserObjectInformation(GetProcessWindowStation(),2,name,512,out _)&&GetProcessWindowStation()==station&&name.ToString().StartsWith("Service-",StringComparison.OrdinalIgnoreCase),"Verify noninteractive station name");
            Test();
        }catch(Exception e){error=e;}
    });
    thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
    if(error!=null)throw error;
    return 0;
   }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
 }
 [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint threadId);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 static void Pump(){for(int i=0;i<15;i++){Application.DoEvents();Thread.Sleep(8);}}
 static void Test(){
   Console.WriteLine("PASS  Separate named Windows station confirmed");
   var captured=new List<string>();
   Clipboard.SetText("Before");
   using var f=new ClipboardFeed();
   f.Received+=captured.Add;f.Warning+=Console.WriteLine;
   f.Listen(true);Pump();Require(captured.Count==0,"skip initial");
   Clipboard.SetText("one 🍃");Pump();Clipboard.SetText("one 🍃");Pump();Clipboard.SetText("three\r\nlines");Pump();
   Require(captured.SequenceEqual(new[]{"one 🍃","one 🍃","three\r\nlines"}),"capture repeated / multiline; count "+captured.Count);
   Console.WriteLine("PASS  Initial contents ignored; repeated, Unicode and multiline copies delivered");
   f.Restore(captured[0]);Pump();Require(captured.Count==3&&Clipboard.GetText()==captured[0],"restore");
   Clipboard.SetText("one 🍃");Pump();Require(captured.Count==4,"same next");
   Console.WriteLine("PASS  Restore does not re-capture; next external duplicate retained");
   f.Listen(false);Clipboard.SetText("pause");Pump();f.Listen(true);Pump();Require(captured.Count==4,"paused");
   Clipboard.SetText("five");Pump();Require(captured.Count==5,"resume");
   Console.WriteLine("PASS  Pause, resume and re-register");
 }
}
