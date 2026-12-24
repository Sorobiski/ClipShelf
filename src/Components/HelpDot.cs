// Many apps / Windows Forms / no external dependency.
// new HelpDot("Label", "Short explanation.") — hover, click or focus then press Space.
using System.Drawing.Drawing2D;
namespace ShelfKit;
public sealed class HelpDot : Button {
    readonly ToolTip tip = new(){InitialDelay=220,ReshowDelay=70,AutoPopDelay=19000,ShowAlways=true};
    public HelpDot(string title,string note){
        Size=new Size(24,24);Text="?";AccessibleName="Help: "+title;AccessibleDescription=note;
        BackColor=Color.FromArgb(45,64,78);ForeColor=Color.FromArgb(200,229,238);
        Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        var lines=new List<string>();string line="";
        foreach(var word in note.Split(' ')){
            if(line.Length+word.Length>46){lines.Add(line.Trim());line="";}
            line+=word+" ";
        }
        tip.SetToolTip(this,string.Join(Environment.NewLine,lines.Append(line.Trim())));
        Click+=(_,_)=>MessageBox.Show(FindForm(),note,title,MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    protected override void OnResize(EventArgs e){
        base.OnResize(e);if(Width<2||Height<2)return;
        using var path=new GraphicsPath();path.AddEllipse(ClientRectangle);
        var old=Region;Region=new Region(path);old?.Dispose();
    }
    protected override void Dispose(bool disposing){ if(disposing)tip.Dispose();base.Dispose(disposing); }
}
