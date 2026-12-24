using ShelfKit;
using System.Drawing.Drawing2D;
sealed class ClipList:Control {
    readonly VScrollBar scroll=new(){Dock=DockStyle.Right,Visible=false};
    readonly ExcerptShelf shelf;
    readonly Font strong=new("Segoe UI",10,FontStyle.Regular),small=new("Segoe UI",8,FontStyle.Bold);
    public event Action<int,bool> Choose;
    public event Action<int> Send;
    public event Action<int,Point> Menu;
    public event Action DeleteGroup;
    public int Current=-1;
    int hover=-1;
    public ClipList(ExcerptShelf data){
        shelf=data;DoubleBuffered=true;SetStyle(ControlStyles.Selectable,true);TabStop=true;
        Controls.Add(scroll);BackColor=Color.FromArgb(23,37,49);
        scroll.ValueChanged+=(_,_)=>{hover=-1;Invalidate();};
        Resize+=(_,_)=>RefreshRows(false);
        AccessibleName="Temporary excerpts, newest first. Space marks an entry, Enter copies.";
    }
    int H=>Math.Max(1,(int)(62*DeviceDpi/96.0));
    int X(int x)=>(int)(x*DeviceDpi/96.0);
    int Rows=>Math.Max(1,ClientSize.Height/H);
    int Last=>Math.Max(0,shelf.Count-Rows);
    int Inside(Point p){
        int i=scroll.Value+p.Y/H;
        return p.Y>=0&&p.X<Width-(scroll.Visible?scroll.Width:0)&&i<shelf.Count?i:-1;
    }
    public void RefreshRows(bool reset){
        scroll.LargeChange=Rows;
        scroll.Maximum=Math.Max(0,shelf.Count-1);
        scroll.Visible=Last>0;
        scroll.Value=reset?0:Math.Min(Last,scroll.Value);
        if(reset){Current=-1;hover=-1;}
        Invalidate();
    }
    public void Added(){
        int previous=scroll.Value;
        if(Current>=0)Current++;
        RefreshRows(false);
        if(previous>0)scroll.Value=Math.Min(Last,previous+1);
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        scroll.Value=Math.Clamp(scroll.Value-Math.Sign(e.Delta)*2,0,Last);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        int i=Inside(e.Location);
        if(i!=hover){hover=i;Cursor=i>=0?Cursors.Hand:Cursors.Default;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
        Focus();int i=Inside(e.Location);
        if(e.Button==MouseButtons.Right){Menu?.Invoke(i,e.Location);return;}
        if(e.Button!=MouseButtons.Left||i<0)return;
        Current=i;
        if(e.X<X(43)||(ModifierKeys&(Keys.Control|Keys.Shift))!=0)Choose?.Invoke(i,ModifierKeys.HasFlag(Keys.Shift));
        else Send?.Invoke(i);
        Invalidate();
    }
    protected override bool IsInputKey(Keys k)=>(k&Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.Enter || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e){
        if(shelf.Count==0)return;
        int i=Current<0?0:Current;
        switch(e.KeyCode){
            case Keys.Up:i=Math.Max(0,i-1);break;
            case Keys.Down:i=Current<0?0:Math.Min(shelf.Count-1,i+1);break;
            case Keys.Home:i=0;break;
            case Keys.End:i=shelf.Count-1;break;
            case Keys.A when e.Control:shelf.SelectAll();Choose?.Invoke(-1,false);break;
            case Keys.Escape:shelf.Unselect();Choose?.Invoke(-1,false);break;
            case Keys.Delete:DeleteGroup?.Invoke();e.Handled=true;return;
            case Keys.Space:Choose?.Invoke(i,e.Shift);break;
            case Keys.Enter:case Keys.C when e.Control:Send?.Invoke(i);break;
            default:return;
        }
        Current=i;
        if(i<scroll.Value)scroll.Value=i;else if(i>=scroll.Value+Rows)scroll.Value=Math.Min(Last,i-Rows+1);
        Invalidate();e.SuppressKeyPress=true;
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        int w=ClientSize.Width-(scroll.Visible?scroll.Width:0);
        const TextFormatFlags style=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        var pale=Color.FromArgb(230,239,247);var green=Color.FromArgb(140,229,195);var dim=Color.FromArgb(154,180,200);
        if(shelf.Count==0){
            int mid=Height/2;
            using var line=new Pen(green,2);
            g.DrawRectangle(line,w/2-X(7),mid-X(46),X(23),X(28));g.DrawLines(line,new[]{new Point(w/2-X(13),mid-X(40)),new Point(w/2-X(13),mid-X(12)),new Point(w/2+X(10),mid-X(12))});
            TextRenderer.DrawText(g,"Copy text anywhere",strong,new Rectangle(0,mid,w,X(23)),pale,style|TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g,"Each new copy appears here.",Font,new Rectangle(0,mid+X(23),w,X(22)),dim,style|TextFormatFlags.HorizontalCenter);
            return;
        }
        for(int i=scroll.Value;i<shelf.Count;i++){
            int y=(i-scroll.Value)*H;if(y>=Height)break;
            var item=shelf[i];bool marked=shelf.Checked(i);
            if(marked||hover==i||Current==i){
                using var bg=new SolidBrush(marked?Color.FromArgb(29,66,66):Color.FromArgb(38,56,72));
                g.FillRectangle(bg,0,y,w,H);
            }
            using var border=new Pen(Color.FromArgb(51,71,87));
            g.DrawLine(border,0,y+H-1,w,y+H-1);
            Rectangle box=new(X(13),y+X(21),X(17),X(17));
            using var outline=new Pen(marked?green:dim,1.5f);
            g.DrawRectangle(outline,box);
            if(marked){g.SmoothingMode=SmoothingMode.AntiAlias;g.DrawLines(outline,new Point[]{new(X(16),y+X(30)),new(X(20),y+X(34)),new(X(27),y+X(25))});}
            var s=item.Text[..Math.Min(350,item.Text.Length)].Replace('\n',' ').Replace('\r',' ').Replace('\t',' ').Trim();
            TextRenderer.DrawText(g,s,strong,new Rectangle(X(44),y+X(7),Math.Max(8,w-X(57)),X(25)),pale,style);
            string act=hover==i?"Click to copy":marked?"Selected":"";
            TextRenderer.DrawText(g,$"{item.Id:00}    /    {item.Text.Length:N0} chars      {act}",small,new Rectangle(X(44),y+X(32),w-X(50),X(21)),marked||hover==i?green:dim,style);
        }
    }
    protected override void Dispose(bool disposing){if(disposing){strong.Dispose();small.Dispose();}base.Dispose(disposing);}
}
