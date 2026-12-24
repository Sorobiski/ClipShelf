// any .NET application. No clipboard or application-specific dependencies.
using System.Text;
namespace ShelfKit;
public sealed record Excerpt(long Id, string Text);
public sealed class ExcerptShelf {
    long sequence;
    readonly List<Excerpt> rows=new();
    readonly HashSet<long> picked=new();
    long? anchor;
    public int Count=>rows.Count;
    public int Selected=>picked.Count;
    public Excerpt this[int i]=>rows[rows.Count-1-i];
    public bool Checked(int i)=>picked.Contains(this[i].Id);
    public void Add(string text){
        if(!string.IsNullOrWhiteSpace(text))rows.Add(new(++sequence,text));
    }
    public void Choose(int i,bool range=false){
        var id=this[i].Id;
        if(range && anchor.HasValue){
            foreach(var x in rows)if(x.Id>=Math.Min(anchor.Value,id)&&x.Id<=Math.Max(anchor.Value,id))picked.Add(x.Id);
        }else{
            if(!picked.Add(id))picked.Remove(id);
            anchor=id;
        }
    }
    public void SelectAll(){foreach(var x in rows)picked.Add(x.Id);}
    public void Unselect(){picked.Clear();anchor=null;}
    public void Clear(){Unselect();rows.Clear();}
    public void Remove(long id){
        rows.RemoveAll(r=>r.Id==id);picked.Remove(id);if(anchor==id)anchor=null;
    }
    public void RemoveSelected(){rows.RemoveAll(r=>picked.Contains(r.Id));Unselect();}
    public Excerpt[] Get(bool all=false,long? single=null)=>rows.Where(r=>single!=null?r.Id==single:all||picked.Contains(r.Id)).ToArray();
    public static string Markdown(IEnumerable<Excerpt> input){
        var rows=input.ToArray();
        if(rows.Length==0)throw new InvalidOperationException("Select an excerpt first.");
        // Do not trim, reflow or escape the copied passages. A single passage is plain Markdown.
        string body=string.Join("\r\n\r\n---\r\n\r\n",rows.Select(x=>x.Text));
        return body.EndsWith('\n')?body:body+"\r\n";
    }
    public static void WriteNew(string path, IEnumerable<Excerpt> input){
        string body=Markdown(input);
        if(!string.Equals(Path.GetExtension(path),".md",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a .md file.");
        using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var writer=new StreamWriter(file,new UTF8Encoding(false,true));
        writer.Write(body);
    }
}
