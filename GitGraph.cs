using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class GraphWindow:Form {
    static Color bg=Color.FromArgb(13,20,34), panel=Color.FromArgb(36,47,65), ink=Color.FromArgb(239,242,249), muted=Color.FromArgb(173,184,202);
    static Color[] colors={Color.SkyBlue,Color.MediumAquamarine,Color.SandyBrown,Color.Plum,Color.LightCoral,Color.Khaki,Color.CornflowerBlue};
    static string memory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GitGraphBart","folders.txt");
    ComboBox folders=new ComboBox(), branches=new ComboBox();
    Button open=new Button(), refresh=new Button(), more=new Button(), next=new Button();
    TextBox search=new TextBox(), detail=new TextBox();
    CheckBox compact=new CheckBox();
    Label status=new Label();
    Grid list=new Grid();
    FlowLayoutPanel bar=new FlowLayoutPanel();
    History log;
    HashSet<string> expanded=new HashSet<string>();
    List<Commit> rows=new List<Commit>();
    string current="";
    bool busy;
    Font strong,small;
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new GraphWindow(args.Length>0?args[0]:""));
    }
    void Add(Control c,string label,int width,Action action=null) {
        c.Text=label; c.Width=width; c.Height=32; c.BackColor=panel; c.ForeColor=ink;
        c.Margin=new Padding(4,5,4,4);
        var b=c as Button;
        if(b!=null) {b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Click+=(s,e)=>action();}
        bar.Controls.Add(c);
    }
    public GraphWindow(string initial) {
        Text="Git Graph"; Size=new Size(1370,820); MinimumSize=new Size(730,480);
        StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Segoe UI",9); strong=new Font(Font,FontStyle.Bold); small=new Font("Segoe UI",9);
        BackColor=bg; ForeColor=ink; AllowDrop=true; KeyPreview=true;
        bar.Dock=DockStyle.Top;bar.AutoSize=true;bar.Padding=new Padding(8,6,8,6);
        folders.DropDownStyle=ComboBoxStyle.DropDownList; folders.DropDownWidth=580;
        folders.FormattingEnabled=true;
        folders.Format+=(s,e)=>{string path=(string)e.ListItem;e.Value=Path.GetFileName(path)+"     ·     "+path;};
        folders.FlatStyle=branches.FlatStyle=FlatStyle.Flat;
        branches.DropDownWidth=620;branches.AutoCompleteSource=AutoCompleteSource.ListItems;
        branches.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
        Add(open,"Otwórz…",92,Choose);Add(folders,"",255);Add(branches,"",290);
        Add(refresh,"Odśwież",88,()=>Reload(false));
        Add(compact,"Skrót",80); compact.Checked=false;compact.BackColor=bg;
        Add(search,"",145);Add(next,"Znajdź ↓",90,FindNext);
        Add(more,"Wczytaj więcej",145,()=>Reload(true));
        SetupTable();
        compact.CheckedChanged+=(s,e)=>Rebuild(SelectedId());
        open.AllowDrop=false;
        folders.SelectionChangeCommitted+=(s,e)=>Read((string)folders.SelectedItem,"",3000);
        branches.SelectionChangeCommitted+=(s,e)=>BeginInvoke(new Action(()=>Reload(false)));
        branches.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Reload(false);}};
        search.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;FindNext();}};
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F5)Reload(false);if(e.Control&&e.KeyCode==Keys.F){search.Focus();search.SelectAll();}if(e.Control&&e.KeyCode==Keys.O)Choose();};
        DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
        DragDrop+=(s,e)=>{string path=((string[])e.Data.GetData(DataFormats.FileDrop))[0];Read(Directory.Exists(path)?path:Path.GetDirectoryName(path),"",3000);};
        Shown+=(s,e)=>{
            string start=Path.Combine(Application.StartupPath,"folders.txt");
            try {if(File.Exists(memory)||File.Exists(start))folders.Items.AddRange(File.ReadAllLines(File.Exists(memory)?memory:start).Where(Directory.Exists).ToArray());}catch(IOException){}catch(UnauthorizedAccessException){}
            if(initial!="")Read(initial,"",3000);
            else if(folders.Items.Count>0)Read((string)folders.Items[0],"",3000);
            else Choose();
        };
    }
    void Choose() {
        if(busy)return;
        using(var d=new FolderBrowserDialog{Description="Wybierz folder repozytorium Git",ShowNewFolderButton=false}) {
            if(d.ShowDialog(this)==DialogResult.OK)Read(d.SelectedPath,"",3000);
        }
    }
    string Display(string b) {
        return b==""?"Wszystkie gałęzie":b=="HEAD"?"HEAD · bieżąca":b.StartsWith("refs/heads/")?"lokalna / "+b.Substring(11):"zdalna / "+b.Substring(13);
    }
    void Reload(bool extend) {
        if(log==null || busy)return;
        var b=new[]{"","HEAD"}.Concat(log.Branches).FirstOrDefault(x=>Display(x)==branches.Text);
        if(b==null)b=log.Branches.FirstOrDefault(x=>x=="refs/heads/"+branches.Text || x=="refs/remotes/"+branches.Text);
        if(b==null){status.Text="  Wybierz gałąź z listy.";return;}
        Read(log.Root,b,extend&&b==current?log.Rows.Count+5000:3000);
    }
    async void Read(string path,string branch,int count) {
        if(busy)return;
        busy=true;bar.Enabled=false;status.Text="  Wczytywanie historii…";
        try {
            bool dateOrder=order.SelectedIndex==1;
            var h=await Task.Run(()=>History.Load(path,branch,count,dateOrder));
            if(IsDisposed)return;
            bool same=log!=null && log.Root==h.Root && branch==current;
            string keep=same?SelectedId():null;
            if(!same) expanded.Clear();
            log=h;current=branch;
            Text="Git Graph   /   "+Path.GetFileName(h.Root)+"     ·     "+h.Root;
            folders.Items.Remove(h.Root);folders.Items.Insert(0,h.Root);folders.SelectedIndex=0;
            while(folders.Items.Count>12)folders.Items.RemoveAt(12);
            branches.BeginUpdate();branches.Items.Clear();
            branches.Items.AddRange(new[]{"","HEAD"}.Concat(h.Branches).Select(Display).ToArray());
            branches.SelectedItem=Display(branch);branches.EndUpdate();
            more.Visible=h.More;
            Rebuild(keep);
            try {Directory.CreateDirectory(Path.GetDirectoryName(memory));File.WriteAllLines(memory,folders.Items.Cast<string>());}catch(IOException){}catch(UnauthorizedAccessException){}
        } catch(Exception ex) {
            if(IsDisposed)return;
            if(log!=null){folders.SelectedItem=log.Root;branches.SelectedItem=Display(current);}
            status.Text="  Nie udało się otworzyć historii.";
            MessageBox.Show(this,ex.Message,"Git Graph",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        } finally {busy=false;if(!IsDisposed)bar.Enabled=true;}
    }
    string SelectedId(){int i=Index;return i>=0&&i<rows.Count?rows[i].Id:null;}
    void Toggle(int i) {
        if(i<0||i>=rows.Count||!rows[i].Gap)return;
        string id=rows[i].Id;
        if(!expanded.Remove(id))expanded.Add(id);
        Rebuild(id);
    }
    void FindNext() {
        if(log==null||search.Text.Trim()=="")return;
        if(compact.Checked)compact.Checked=false;
        for(int j=1;j<=rows.Count;j++) {
            int k=(Index+j)%rows.Count;
            var c=rows[k];
            if((c.Details+" "+c.Labels).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0) {
                SelectRow(k);status.Text="  Wynik w wierszu "+(k+1)+" / "+rows.Count+"     ·     Enter  następny";return;
            }
        }
        status.Text="  Brak wyników we wczytanej historii.";
    }
}
