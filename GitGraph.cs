using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;

class GraphWindow:Form {
    static Color bg=Color.FromArgb(22,25,32), panel=Color.FromArgb(33,38,48), ink=Color.FromArgb(239,242,249), muted=Color.FromArgb(173,184,202);
    static Color[] colors={Color.SkyBlue,Color.MediumAquamarine,Color.SandyBrown,Color.Plum,Color.LightCoral,Color.Khaki,Color.CornflowerBlue};
    static string memory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GitGraphBart","folders.txt");
    ComboBox folders=new ComboBox(), branches=new ComboBox();
    Button open=new Button(), refresh=new Button(), more=new Button(), next=new Button();
    TextBox search=new TextBox(), detail=new TextBox();
    CheckBox compact=new CheckBox();
    Label status=new Label();
    ListBox list=new ListBox();
    FlowLayoutPanel bar=new FlowLayoutPanel();
    History log;
    HashSet<string> expanded=new HashSet<string>();
    List<Commit> rows=new List<Commit>();
    string current="";
    bool busy;
    Font strong,small;
    int pitch,origin;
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
        Text="Git Graph"; Size=new Size(1240,820); MinimumSize=new Size(730,480);
        StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Segoe UI",10); strong=new Font(Font,FontStyle.Bold); small=new Font("Segoe UI",9);
        BackColor=bg; ForeColor=ink; AllowDrop=true; KeyPreview=true;
        pitch=Math.Max(12,Font.Height*3/4); origin=Font.Height;
        bar.Dock=DockStyle.Top;bar.AutoSize=true;bar.Padding=new Padding(8,6,8,6);
        folders.DropDownStyle=ComboBoxStyle.DropDownList; folders.DropDownWidth=580;
        folders.FormattingEnabled=true;
        folders.Format+=(s,e)=>{string path=(string)e.ListItem;e.Value=Path.GetFileName(path)+"     ·     "+path;};
        folders.FlatStyle=branches.FlatStyle=FlatStyle.Flat;
        branches.DropDownWidth=620;branches.AutoCompleteSource=AutoCompleteSource.ListItems;
        branches.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
        Add(open,"Otwórz…",92,Choose);Add(folders,"",255);Add(branches,"",290);
        Add(refresh,"Odśwież",88,()=>Reload(false));
        Add(compact,"Skrót",80); compact.Checked=true;compact.BackColor=bg;
        Add(search,"",145);Add(next,"Znajdź ↓",90,FindNext);
        Add(more,"Wczytaj więcej",145,()=>Reload(true));
        list.Dock=DockStyle.Fill;list.BackColor=bg;list.ForeColor=ink;list.BorderStyle=BorderStyle.None;
        list.IntegralHeight=false; list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=Font.Height*3+9;
        list.HorizontalScrollbar=true;list.DrawItem+=PaintRow;
        detail.Dock=DockStyle.Bottom;detail.Multiline=true;detail.ReadOnly=true;detail.Height=Font.Height*4;
        detail.BackColor=panel;detail.ForeColor=ink;detail.BorderStyle=BorderStyle.None;detail.ScrollBars=ScrollBars.Vertical;
        status.Dock=DockStyle.Bottom;status.Height=Font.Height+12;status.ForeColor=muted;status.TextAlign=ContentAlignment.MiddleLeft;
        Controls.Add(list);Controls.Add(detail);Controls.Add(status);Controls.Add(bar);
        list.SelectedIndexChanged+=(s,e)=>Describe();
        list.MouseClick+=(s,e)=>{int i=list.IndexFromPoint(e.Location);if(i>=0)Toggle(i);};
        list.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter)Toggle(list.SelectedIndex);};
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
            var h=await Task.Run(()=>History.Load(path,branch,count));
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
    string SelectedId(){int i=list.SelectedIndex;return i>=0&&i<rows.Count?rows[i].Id:null;}
    void Rebuild(string id) {
        if(log==null)return;
        list.BeginUpdate();
        int offset=Math.Max(0,list.SelectedIndex-list.TopIndex);
        list.Items.Clear();
        rows=log.View(compact.Checked,expanded);
        list.Items.AddRange(rows.Cast<object>().ToArray());
        list.HorizontalExtent=origin+log.Width*pitch+760;
        int idx=Math.Max(0,rows.FindIndex(c=>c.Id==id));
        if(rows.Count>0){list.SelectedIndex=idx;list.TopIndex=Math.Max(0,idx-offset);}
        list.EndUpdate();Describe();
        status.Text="  "+log.Rows.Count+" commitów"+(log.More?"  ·  historia częściowa":"  ·  pełna historia wyboru")+"     /     "+Display(current)+"     ·     Ctrl+F  szukaj     ·     F5  odśwież";
    }
    void Describe() {
        int i=list.SelectedIndex;
        if(i<0||i>=rows.Count){detail.Clear();return;}
        var c=rows[i];
        detail.Text=c.Gap?"  "+c.Subject:"  "+c.Subject+Environment.NewLine+"  "+c.Author+"   ·   "+c.Date+"   ·   "+c.Id+Environment.NewLine+"  "+c.Labels+Environment.NewLine+"  Rodzice   "+c.Parents;
    }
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
            int k=(list.SelectedIndex+j)%rows.Count;
            var c=rows[k];
            if((c.Details+" "+c.Labels).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0) {
                list.SelectedIndex=k;status.Text="  Wynik w wierszu "+(k+1)+" / "+rows.Count+"     ·     Enter  następny";return;
            }
        }
        status.Text="  Brak wyników we wczytanej historii.";
    }
    static void Write(Graphics g,string value,Font f,Color color,int x,int y,int width) {
        if(width>0)TextRenderer.DrawText(g,value,f,new Rectangle(x,y,width,f.Height+4),color,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
    }
    void PaintRow(object sender,DrawItemEventArgs e) {
        if(e.Index<0||e.Index>=rows.Count)return;
        var c=rows[e.Index]; var g=e.Graphics;var b=e.Bounds;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        using(var fill=new SolidBrush(selected?Color.FromArgb(43,60,79):bg))g.FillRectangle(fill,b);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int y=b.Top+b.Height/2,x=b.Left+origin+c.Lane*pitch;
        foreach(int r in c.Rails) {
            int u=b.Left+origin+r*pitch;
            using(var pen=new Pen(colors[r%colors.Length],2))g.DrawLine(pen,u,b.Top,u,b.Bottom);
        }
        Color col=colors[c.Lane%colors.Length];
        using(var p=new Pen(col,2)) {
            if(c.Gap||c.Children>0)g.DrawLine(p,x,b.Top,x,y);
            foreach(int t in c.Targets) {
                int u=b.Left+origin+t*pitch;
                g.DrawBezier(p,x,y,x,y+14,u,b.Bottom-14,u,b.Bottom);
            }
        }
        if(!c.Gap)using(var brush=new SolidBrush(col))g.FillEllipse(brush,x-5,y-5,10,10);
        int start=b.Left+origin+log.Width*pitch+7,w=b.Right-start-10;
        if(c.Gap){Write(g,c.Subject,Font,col,start,y-Font.Height/2,w);return;}
        int top=c.Labels==""?y-Font.Height:b.Top+2;
        if(c.Labels!=""){
            var names=c.Labels.Replace("HEAD -> ","HEAD → ").Split(new[]{", "},StringSplitOptions.None);
            var local=names.Select(n=>n.Replace("HEAD → ","")).ToArray();
            string labels=String.Join("   ·   ",names.Where(n=>!n.StartsWith("origin/")||!local.Contains(n.Substring(7))).Select(n=>n+(local.Contains("origin/"+n.Replace("HEAD → ",""))?" (+ origin)":"")));
            Write(g,labels,strong,col,start,top,w);top+=Font.Height+1;
        }
        Write(g,c.Subject,Font,ink,start,top,w);
        Write(g,c.Author+"   ·   "+c.Date+"   ·   "+c.Id.Substring(0,9),small,muted,start,top+Font.Height+1,w);
    }
}
