using System.Text;
using ShelfKit;

static class ReviewChecks {
    [STAThread] public static void Main(){
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        var folder = Directory.CreateTempSubdirectory("ClipShelf-").FullName;
        ClipShelf.RunChecks(folder);
        Console.WriteLine("Synthetic test output: " + folder);
    }
}

sealed partial class ClipShelf {
    public static void RunChecks(string folder){
        Directory.CreateDirectory(folder);
        var report=new List<string>();
        void Check(bool ok,string what){if(!ok)throw new Exception(what);report.Add("PASS  "+what);}
        var gate=new CopyEvents(30);
        Check(!gate.Accept(30,"old")&&gate.Accept(31,"same")&&!gate.Accept(31,"same")&&gate.Accept(32,"same"),"Ignore pre-existing / duplicated event; preserve two real copies of same text");
        gate.Skip(33);Check(!gate.Accept(33,"same")&&gate.Accept(34,"same"),"Own write ignored by sequence, next external copy accepted");
        Check(!gate.Accept(35,"  ")&&!gate.Accept(36,null),"Blank and non-text input ignored");
        var s=new ExcerptShelf();
        s.Add("**One**\n\na");s.Add("β 🍃");s.Add("β 🍃");s.Choose(1);s.Add("four");s.Choose(0);
        Check(s.Selected==2&&s.Get()[0].Id==2&&s.Get()[1].Id==4,"Stable selection across insert and repeated text");
        Check(ExcerptShelf.Markdown(s.Get())=="β 🍃\r\n\r\n---\r\n\r\nfour\r\n","Grouped Markdown stays chronological");
        s.RemoveSelected();Check(s.Count==2&&s.Selected==0&&s[0].Id==3,"Remove only the selected copies");
        s.Remove(3);Check(s.Count==1&&s[0].Text.StartsWith("**"),"Remove one by id");
        var path=Path.Combine(folder,"Single.md");ExcerptShelf.WriteNew(path,s.Get(true));
        Check(File.ReadAllText(path)=="**One**\n\na\r\n","Single excerpt has no wrapper");
        bool refused=false;try{ExcerptShelf.WriteNew(path,s.Get(true));}catch(IOException){refused=true;}
        Check(refused,"Existing document refused");
        s.Clear();Check(s.Count==0,"Clear list");
        var input=Path.GetFullPath("src/Layout/Default.json");
        string raw=File.ReadAllText(input);
        bool invalid=false;
        try{RecipeWindow.Read(new MemoryStream(Encoding.UTF8.GetBytes(raw.Replace("\"id\": \"capture\"","\"id\": \"unsupported\""))),contract);}catch(InvalidDataException){invalid=true;}
        Check(invalid,"Reject a broken visual binding");
        using var app=new ClipShelf(true){Opacity=0,ShowInTaskbar=false};
        app.Show();Application.DoEvents();
        Check(app.feed==null,"No listener during UI checks");
        app.pin.Checked=true;
        Check(app.TopMost,"Pin sets the window on top");
        using(var other = new Form()){
            bool rejected=false;
            try{using var invalidPin=new WindowPin(other,app.pin);}catch(ArgumentException){rejected=true;}
            Check(rejected,"Cannot pin another window's control");
            using var t = new CheckBox();
            other.Controls.Add(t);
            using(var p=new WindowPin(other,t)){
                p.Pinned=true;
                Check(t.Checked && other.TopMost,"Programmatic pin reflects on toggle");
            }
            t.Checked=false;
            Check(other.TopMost,"Detached toggle leaves existing window state alone");
        }
        app.capture.Checked=true;app.Add("Field notes · Lighthouse trail");
        app.Add("Mint, dusk, and the first lights across the marsh.");app.Add("Take the coastal path before sunset.");
        app.Add("The red lantern marks the last bend.");app.Add("Map the dunes from the lookout.");
        app.shelf.Choose(3);app.shelf.Choose(0);app.UpdateSummary();
        Check(app.picked.Enabled&&app.all.Enabled,"Buttons active with selections");
        void Shot(string name){
            app.Refresh();Application.DoEvents();
            using var b=new Bitmap(app.Width,app.Height);app.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(Path.Combine(folder,name+".png"));
        }
        Shot("Preview");
        using var alt=File.OpenRead(Path.GetFullPath("src/Layout/Amber.json"));
        var originalPin=app.pin;
        app.Install(RecipeWindow.Read(alt,contract));
        Check(originalPin.IsDisposed && app.pin.Checked && app.TopMost,"Pin survives control replacement");
        app.pin.Checked=false;
        Check(!app.TopMost,"New toggle unpins");
        Check(app.shelf.Selected==2&&app.picked.Text=="Save marked"&&app.shelf.Count==5,"Layout variant changes native label without resetting held excerpts");
        app.shelf.Choose(2,true);Check(app.shelf.Selected==4,"Range selection");
        for(int i=0;i<44;i++)app.Add("Sample "+i);
        app.Height+=100;app.Width+=30;Application.DoEvents();
        Check(app.shelf.Selected==4&&app.shelf.Count==49,"Resizing and overflow");
        Shot("Amber");
        app.Close();File.WriteAllLines(Path.Combine(folder,"Checks.txt"),report);
        Console.WriteLine(string.Join(Environment.NewLine,report));
    }
}
