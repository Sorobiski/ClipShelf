using ShelfKit;
using System.Reflection;

sealed partial class ClipShelf : Form {
    static readonly Dictionary<string,string> contract=new(){
        ["title"]="title",["capture"]="toggle",["pin"]="toggle",["hint"]="text",["items"]="collection",["summary"]="text",["help"]="help",["export"]="button",["all"]="button",["privacy"]="text"
    };
    readonly ExcerptShelf shelf=new();
    ClipList list;
    Label summary,privacy;
    Button picked,all;
    CheckBox capture,pin;
    readonly System.Windows.Forms.Timer timeout=new(){Interval=3300};
    ClipboardFeed feed;
    RecipeWindow layout;
    readonly bool demo;
    int Px(int n)=>(int)Math.Round(n*DeviceDpi/96d);
    public ClipShelf(bool test=false){
        demo=test;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
        Font=new("Segoe UI",10);ForeColor=Color.White;KeyPreview=true;
        Text="Clip Shelf";
        timeout.Tick+=(_,_)=>{timeout.Stop();UpdateSummary();};
        Install(DefaultLayout());
        KeyDown+=(_,e)=>{
            if(e.Control&&e.KeyCode==Keys.S){Write(shelf.Get(e.Shift));e.SuppressKeyPress=true;}
            if(e.Control&&e.KeyCode==Keys.A){shelf.SelectAll();UpdateSummary();list.Invalidate();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Escape){shelf.Unselect();UpdateSummary();list.Invalidate();e.SuppressKeyPress=true;}
        };
    }
    static RecipeWindow DefaultLayout(){
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("DefaultLayout");
        return RecipeWindow.Read(stream,contract);
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);
        if(demo)return;
        try{
            feed=new ClipboardFeed();
            feed.Received+=Add;
            feed.Warning+=Notice;
            capture.Checked=true;
        }catch(Exception ex){capture.Enabled=false;MessageBox.Show(this,ex.Message,"Clipboard unavailable");}
    }
    void Install(RecipeWindow design){
        var active=feed?.Active??false;
        SuspendLayout();
        layout=design;string Caption(string id)=>design.Parts[id].Label;
        while(Controls.Count>0)Controls[0].Dispose();
        MinimumSize=Size.Empty;MaximumSize=Size.Empty;
        ClientSize=new Size(Px(design.Size.Width),Px(design.Size.Height));
        BackColor=design.Background;Text="Clip Shelf";
        const AnchorStyles top=AnchorStyles.Top|AnchorStyles.Left,
            bottom=AnchorStyles.Bottom|AnchorStyles.Left,
            right=AnchorStyles.Right|AnchorStyles.Bottom;
        void Place(Control c,string id,AnchorStyles a){
            Controls.Add(c);
            design.Place(c,id,a);
            var n=design.Parts[id];c.SetBounds(Px(n.X),Px(n.Y),Px(n.W),Px(n.H));
        }
        Label Word(string id,AnchorStyles a=top){
            Label l=new(){Text=Caption(id),AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,
                Font=new("Segoe UI",design.Parts[id].Size*.75f,id=="title"?FontStyle.Bold:FontStyle.Regular)};
            Place(l,id,a);return l;
        }
        Button Action(string id,AnchorStyles a){
            var b=new Button{Text=Caption(id),UseMnemonic=false,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=new("Segoe UI",10,FontStyle.Bold)};
            b.FlatAppearance.BorderSize=0;Place(b,id,a);return b;
        }
        CheckBox Option(string id,bool on){
            var c=new CheckBox{Text=Caption(id),Cursor=Cursors.Hand,Checked=on,UseMnemonic=false,FlatStyle=FlatStyle.Standard,Font=new("Segoe UI",10,FontStyle.Bold)};
            Place(c,id,AnchorStyles.Top|AnchorStyles.Right);return c;
        }
        Word("title");Word("hint",top|AnchorStyles.Right);
        capture=Option("capture",active);
        pin=Option("pin",TopMost);_ = new WindowPin(this,pin);
        capture.CheckedChanged+=(_,_)=>{
            try{
                feed?.Listen(capture.Checked);
                capture.ForeColor=capture.Checked?Color.FromArgb(140,229,195):Color.FromArgb(255,193,113);
                Text=capture.Checked?"Clip Shelf  ·  Listening":"Clip Shelf  ·  Paused";
                UpdateSummary();
            }catch(Exception ex){capture.Checked=false;MessageBox.Show(this,ex.Message,"Capture could not start");}
        };
        capture.ForeColor=active?Color.FromArgb(140,229,195):Color.FromArgb(255,193,113);
        Text=active?"Clip Shelf  ·  Listening":"Clip Shelf  ·  Paused";
        list=new ClipList(shelf);Place(list,"items",top|right);
        list.Choose+=(i,range)=>{if(i>=0)shelf.Choose(i,range);UpdateSummary();list.Invalidate();};
        list.Send+=Send;
        list.Menu+=Popup;
        list.DeleteGroup+=()=>{if(shelf.Selected>0)Remove(null,false);else if(list.Current>=0)Remove(shelf[list.Current].Id,false);};
        summary=Word("summary",bottom|AnchorStyles.Right);
        Place(new HelpDot("Clip Shelf",Caption("help")),"help",right);
        picked=Action("export",bottom|AnchorStyles.Right);
        all=Action("all",right);
        picked.Click+=(_,_)=>Write(shelf.Get());all.Click+=(_,_)=>Write(shelf.Get(true));
        privacy=Word("privacy",bottom|AnchorStyles.Right);
        MinimumSize=Size;ResumeLayout(true);list.RefreshRows(true);UpdateSummary();
    }
    void UpdateSummary(){
        timeout.Stop();
        picked.Enabled=shelf.Selected>0;all.Enabled=shelf.Count>0;
        summary.Text=(capture.Checked?"":"Paused    /    ")+(shelf.Count==0?layout.Parts["summary"].Label:
            $"{shelf.Count} {(shelf.Count==1?"excerpt":"excerpts")}    /    {shelf.Selected} selected");
        privacy.Text=capture.Checked?layout.Parts["privacy"].Label:"Capture paused   /   Copies will be ignored";
    }
    void Notice(string text){timeout.Stop();summary.Text=text;timeout.Start();}
    void Add(string text){
        int before=shelf.Count;shelf.Add(text);
        if(shelf.Count==before)return;
        list.Added();UpdateSummary();
    }
    void Send(int i){
        if(demo||i<0||i>=shelf.Count)return;
        try{if(feed==null){Notice("Clipboard unavailable.");return;}feed.Restore(shelf[i].Text);Notice($"Copied #{shelf[i].Id:00} back  ·  Ready to paste");}
        catch(Exception){Notice("Clipboard busy. Click again.");}
    }
    void Write(Excerpt[] items){
        if(items.Length==0){Notice("Tick one or more excerpts first.");return;}
        using SaveFileDialog pick=new(){Title="Export Markdown in copy order",DefaultExt="md",AddExtension=true,
            Filter="Markdown document (*.md)|*.md",FileName=$"Excerpts {DateTime.Now:yyyy-MM-dd HH-mm-ss}.md",OverwritePrompt=false,RestoreDirectory=true};
        if(pick.ShowDialog(this)!=DialogResult.OK)return;
        try{ExcerptShelf.WriteNew(pick.FileName,items);Notice($"Saved {items.Length} to {Path.GetFileName(pick.FileName)}");}
        catch(Exception e){MessageBox.Show(this,File.Exists(pick.FileName)?"File exists or write was interrupted. Your excerpts are still here. Pick a new name.":e.Message,"Choose a new Markdown file");}
    }
    void Popup(int index,Point where){
        Excerpt item=index>=0?shelf[index]:null;
        var m=new ContextMenuStrip{Font=new("Segoe UI",10)};
        void Row(string text,Action op,bool enabled=true){
            m.Items.Add(text,null,(_,_)=>op()).Enabled=enabled;
        }
        if(item!=null){
            Row("View full excerpt…",()=>View(item));
            Row("Export this excerpt…",()=>Write([item]));
            Row("Clear this excerpt",()=>Remove(item.Id,false));m.Items.Add(new ToolStripSeparator());
        }
        Row("Select all",()=>{shelf.SelectAll();list.Invalidate();UpdateSummary();},shelf.Count>0);
        Row("Deselect all",()=>{shelf.Unselect();list.Invalidate();UpdateSummary();},shelf.Selected>0);
        Row($"Clear selected ({shelf.Selected})",()=>Remove(null,false),shelf.Selected>0);
        Row("Clear list…",()=>Remove(null,true),shelf.Count>0);
        m.Items.Add(new ToolStripSeparator());
        Row("Load layout…",ChooseDesign);
        Row("Reset layout",()=>Install(DefaultLayout()));
        m.Closed+=(_,_)=>BeginInvoke(()=>m.Dispose());
        m.Show(list,where);
    }
    void Remove(long? item,bool everything){
        if((everything||(!item.HasValue&&shelf.Selected>1))&&
          MessageBox.Show(this,$"Clear {(everything?shelf.Count:shelf.Selected)} temporary excerpts? This does not clear the Windows clipboard or saved files.",
          "Clear excerpts",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        if(everything)shelf.Clear();else if(item.HasValue)shelf.Remove(item.Value);else shelf.RemoveSelected();
        list.RefreshRows(true);UpdateSummary();
    }
    void View(Excerpt item){
        using var w=new Form{Text=$"Excerpt {item.Id}   /   {item.Text.Length:N0} characters",StartPosition=FormStartPosition.CenterParent,
            Size=new(620,470),MinimizeBox=false};
        var t=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
            Text=item.Text.ReplaceLineEndings(),Font=new("Segoe UI",11),BackColor=BackColor,ForeColor=ForeColor};
        w.Controls.Add(t);w.ShowDialog(this);
    }
    void ChooseDesign(){
        using OpenFileDialog f=new(){Title="Load a Clip Shelf layout · this session only",Filter="Clip Shelf JSON|*.json",RestoreDirectory=true};
        if(f.ShowDialog(this)!=DialogResult.OK)return;
        try{using var s=File.OpenRead(f.FileName);var d=RecipeWindow.Read(s,contract);Install(d);Notice("Layout loaded for this session");}
        catch(Exception e){MessageBox.Show(this,e.Message,"Cannot apply that layout");}
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(shelf.Count>0&&!demo&&e.CloseReason==CloseReason.UserClosing&&MessageBox.Show(this,
            $"Close and discard {shelf.Count} temporary excerpts? Choose No to return and export.",
            "Clip Shelf",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){e.Cancel=true;return;}
        base.OnFormClosing(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        feed?.Dispose();timeout.Dispose();shelf.Clear();base.OnFormClosed(e);
    }
    [STAThread] static int Main(string[] args){
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        try{

            if(args.Length!=0)return 2;
            using var mutex=new Mutex(true,"Local\\ClipShelf.Desktop.v1",out bool first);
            if(!first){MessageBox.Show("Clip Shelf is already open. Check the taskbar.","Clip Shelf");return 0;}
            Application.Run(new ClipShelf());return 0;
        }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,"Clip Shelf");else Console.Error.WriteLine(e);return 1;}
    }
}
