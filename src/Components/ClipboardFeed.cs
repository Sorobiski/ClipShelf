// visible Windows apps only. Attaches to one session, never samples at startup.
using System.ComponentModel;
using System.Runtime.InteropServices;
namespace ShelfKit;
public sealed class CopyEvents {
    uint handled;
    public CopyEvents(uint start){handled=start;}
    public bool IsNew(uint v)=>v!=handled;
    public void Skip(uint v)=>handled=v;
    public bool Accept(uint v,string text){
        if(!IsNew(v))return false;
        handled=v;return !string.IsNullOrWhiteSpace(text);
    }
}
public sealed class ClipboardFeed : NativeWindow, IDisposable {
    const int Changed=0x031D;
    const uint UnicodeText=13;
    [DllImport("user32.dll",SetLastError=true)]static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")]static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")]static extern bool CloseClipboard();
    [DllImport("user32.dll")]static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")]static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterClipboardFormat(string format);
    [DllImport("kernel32.dll")]static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")]static extern bool GlobalUnlock(IntPtr h);
    [DllImport("kernel32.dll")]static extern nuint GlobalSize(IntPtr h);
    readonly uint exclude=RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    readonly uint history=RegisterClipboardFormat("CanIncludeInClipboardHistory");
    readonly uint concealed=RegisterClipboardFormat("Clipboard Viewer Ignore");
    readonly System.Windows.Forms.Timer retry=new(){Interval=45};
    readonly CopyEvents events=new(GetClipboardSequenceNumber());
    public event Action<string> Received,Warning;
    bool active,writing;
    int attempts;
    public ClipboardFeed(){
        CreateHandle(new CreateParams{Parent=new IntPtr(-3),Caption="Local clipboard events"});
        retry.Tick+=(_,_)=>{retry.Stop();Read();};
    }
    public bool Active=>active;
    public void Listen(bool on){
        if(active==on)return;
        if(on){
            events.Skip(GetClipboardSequenceNumber());
            if(!AddClipboardFormatListener(Handle))throw new Win32Exception(Marshal.GetLastWin32Error());
            active=true;
        }else{
            active=false;retry.Stop();RemoveClipboardFormatListener(Handle);
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==Changed&&active&&!writing){attempts=0;Read();}
        base.WndProc(ref m);
    }
    void Again(){
        if(++attempts<=12)retry.Start();
        else Warning?.Invoke("Clipboard busy. Copy again.");
    }
    static bool Allowed(uint flag){
        if(!IsClipboardFormatAvailable(flag))return true;
        var h=GetClipboardData(flag);
        if(h==IntPtr.Zero||GlobalSize(h)<4)return false;
        var p=GlobalLock(h);if(p==IntPtr.Zero)return false;
        try{return Marshal.ReadInt32(p)!=0;}finally{GlobalUnlock(h);}
    }
    void Read(){
        if(!active||writing||!events.IsNew(GetClipboardSequenceNumber()))return;
        if(!OpenClipboard(Handle)){Again();return;}
        string value=null,notice=null;
        uint seq;
        try{
            if(IsClipboardFormatAvailable(exclude)||IsClipboardFormatAvailable(concealed)||!Allowed(history)){
                notice="Private clipboard item skipped.";
            }else if(IsClipboardFormatAvailable(UnicodeText)){
                var h=GetClipboardData(UnicodeText);
                if(h==IntPtr.Zero){Again();return;}
                nuint bytes=GlobalSize(h);
                if(bytes>32*1024*1024)notice="Text over 32 MiB skipped.";
                else if(bytes>=2){
                    var ptr=GlobalLock(h);if(ptr==IntPtr.Zero){Again();return;}
                    try{value=Marshal.PtrToStringUni(ptr,(int)(bytes/2));int zero=value.IndexOf('\0');if(zero>=0)value=value[..zero];}
                    finally{GlobalUnlock(h);}
                }
            }
            seq=GetClipboardSequenceNumber();
        }catch(Exception){Again();return;}
        finally{CloseClipboard();}
        retry.Stop();
        if(events.Accept(seq,value))Received?.Invoke(value);
        if(notice!=null)Warning?.Invoke(notice);
    }
    public void Restore(string text){
        writing=true;retry.Stop();
        try{
            Clipboard.SetText(text,TextDataFormat.UnicodeText);
            events.Skip(GetClipboardSequenceNumber());
        }finally{writing=false;}
    }
    public void Dispose(){Listen(false);retry.Dispose();DestroyHandle();}
}
