// WinForms host for one fixed-frame Clip Shelf v1 layout. No code or paths executed.
using System.Text.Json;
namespace ShelfKit;
public sealed record DesignPart(string Id,string Kind,string Label,int X,int Y,int W,int H,string Tint,float Size);
public sealed class RecipeWindow {
    public Size Size;
    public Color Background;
    public Dictionary<string,DesignPart> Parts=new();
    public static RecipeWindow Read(Stream source,Dictionary<string,string> contract){
        if(source.Length>1000000)throw new InvalidDataException("Design too large.");
        using var doc=JsonDocument.Parse(source);
        var obj=doc.RootElement;
        if(obj.GetProperty("format").GetString()!="clipshelf/1"||obj.GetProperty("auto").GetBoolean()||
           obj.GetProperty("edges").GetArrayLength()!=0)
            throw new InvalidDataException("Use the fixed Clip Shelf layout without runtime wires.");
        int w=obj.GetProperty("w").GetInt32(),h=obj.GetProperty("h").GetInt32();
        if(w<355||h<320||w>1500||h>1400)throw new InvalidDataException("Check the window dimensions.");
        var r=new RecipeWindow{Size=new(w,h),Background=ColorTranslator.FromHtml(obj.GetProperty("bg").GetString())};
        int ox=obj.TryGetProperty("frameX",out var fx)?fx.GetInt32():0,oy=obj.TryGetProperty("frameY",out var fy)?fy.GetInt32():0;
        foreach(var n in obj.GetProperty("nodes").EnumerateArray()){
            string id=n.GetProperty("id").GetString(),kind=n.GetProperty("type").GetString();
            if(!contract.TryGetValue(id,out var k)||k!=kind||n.TryGetProperty("hidden",out var hide)&&hide.GetBoolean())
                throw new InvalidDataException("Unsupported or hidden component: "+id+". Keep the original named parts.");
            var a=new DesignPart(id,kind,n.GetProperty("text").GetString(),n.GetProperty("x").GetInt32()-ox,n.GetProperty("y").GetInt32()-oy,
                n.GetProperty("w").GetInt32(),n.GetProperty("h").GetInt32(),n.TryGetProperty("tint",out var tint)?tint.GetString():null,
                n.TryGetProperty("size",out var size)?size.GetSingle():14);
            if(a.W<15||a.H<12||a.W>w||a.H>h||a.X<0||a.Y<0||a.X>w-a.W||a.Y>h-a.H||a.Size<6||a.Size>90)
                throw new InvalidDataException("Check position and size: "+id);
            if(a.Tint!=null)ColorTranslator.FromHtml(a.Tint);
            r.Parts.Add(id,a);
        }
        foreach(string id in contract.Keys)if(!r.Parts.ContainsKey(id))throw new InvalidDataException("Missing part: "+id);
        return r;
    }
    public void Place(Control c,string id,AnchorStyles anchor){
        var n=Parts[id];c.Name=id;c.SetBounds(n.X,n.Y,n.W,n.H);c.Anchor=anchor;
        if(n.Tint!=null){
            Color col=ColorTranslator.FromHtml(n.Tint);
            if(c is Button){c.BackColor=col;c.ForeColor=col.GetBrightness()>.6?Color.FromArgb(16,38,40):Color.White;}
            else c.ForeColor=col;
        }
    }
}
