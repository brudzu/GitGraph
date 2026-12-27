using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class GraphWindow {
    class Grid:DataGridView {
        public Grid(){DoubleBuffered=true;}
    }
    SplitContainer split=new SplitContainer();
    ComboBox order=new ComboBox();
    Button details=new Button();
    int Index { get {return list.CurrentCell==null?-1:list.CurrentCell.RowIndex;} }
    int revision;
    bool rebuilding, sizing, manualGraph, manualDescription;
    void FitColumns() {
        if(sizing||list.Columns.Count!=5)return;
        sizing=true;
        try {
            if(!manualGraph&&log!=null)list.Columns[0].Width=Math.Max(65,Math.Min(380,log.Width*11+12));
            if(!manualDescription)list.Columns[1].Width=Math.Max(230,list.ClientSize.Width-3-
                list.Columns.Cast<DataGridViewColumn>().Where(c=>c.Index!=1).Sum(c=>c.Width));
        } finally {sizing=false;}
    }
    static string layout=Path.ChangeExtension(memory,"layout");
    void SetupTable() {
        colors=new[]{0x439de2,0xff5476,0x83c740,0xffba24,0xbe85f2,0x52d2c8,0xff824c,0x94acd8}
            .Select(v=>Color.FromArgb(v>>16,(v>>8)&255,v&255)).ToArray();
        order.DropDownStyle=ComboBoxStyle.DropDownList;order.FlatStyle=FlatStyle.Flat;
        order.Items.AddRange(new[]{"Topologicznie","Według daty"});
        Add(order,"",125);order.SelectedIndex=0;
        order.SelectionChangeCommitted+=(s,e)=>BeginInvoke(new Action(()=>Reload(false)));
        Add(details,"Szczegóły ›",105,()=>{
            split.Panel2Collapsed=!split.Panel2Collapsed;
            details.Text=split.Panel2Collapsed?"‹ Szczegóły":"Szczegóły ›";
            Describe();
        });
        foreach(Control item in bar.Controls)if(item is Button)item.Height=25;
        open.Width=77;folders.Width=195;branches.Width=233;refresh.Width=75;search.Width=120;
        compact.Width=65;more.Width=115;next.Width=76;
        split.Size=ClientSize;split.Dock=DockStyle.Fill;split.FixedPanel=FixedPanel.Panel2;
        split.Panel1MinSize=280;split.Panel2MinSize=170;split.SplitterWidth=5;
        split.SplitterDistance=ClientSize.Width-285;split.BackColor=panel;
        split.Panel2.Padding=new Padding(12);split.Panel2.BackColor=Color.FromArgb(21,31,47);
        detail.BackColor=split.Panel2.BackColor;detail.ForeColor=ink;detail.Multiline=true;
        detail.ReadOnly=true;detail.ScrollBars=ScrollBars.Vertical;detail.BorderStyle=BorderStyle.None;
        detail.Dock=DockStyle.Fill;detail.Font=Font;
        split.Panel2.Controls.Add(detail);
        list.Dock=DockStyle.Fill;list.BackgroundColor=bg;list.BorderStyle=BorderStyle.None;
        list.VirtualMode=true;list.ReadOnly=true;list.MultiSelect=false;
        list.AllowUserToAddRows=list.AllowUserToDeleteRows=list.AllowUserToResizeRows=false;
        list.AllowUserToOrderColumns=true;list.RowHeadersVisible=false;
        list.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        list.CellBorderStyle=DataGridViewCellBorderStyle.None;
        list.EnableHeadersVisualStyles=false;list.GridColor=bg;
        list.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.Single;
        list.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=panel,ForeColor=muted,
            SelectionBackColor=panel,SelectionForeColor=ink,Alignment=DataGridViewContentAlignment.MiddleCenter};
        list.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        list.ColumnHeadersHeight=Font.Height+10;
        list.DefaultCellStyle=new DataGridViewCellStyle{BackColor=bg,ForeColor=ink,Font=Font,
            SelectionBackColor=Color.FromArgb(29,124,206),SelectionForeColor=Color.White,
            WrapMode=DataGridViewTriState.False};
        list.RowTemplate.Height=Font.Height+4;
        string[] labels={"Graf","Opis","Data","Autor","Commit"};
        int[] widths={90,Math.Max(310,split.Panel1.Width-475),153,125,82};
        for(int i=0;i<labels.Length;i++) {
            list.Columns.Add(new DataGridViewTextBoxColumn{Name=labels[i],HeaderText=labels[i],
                MinimumWidth=45,Width=widths[i],SortMode=DataGridViewColumnSortMode.NotSortable});
        }
        RestoreColumns();
        list.SizeChanged+=(s,e)=>FitColumns();
        list.ColumnWidthChanged+=(s,e)=>{
            if(sizing)return;
            if(e.Column.Index==0)manualGraph=true;
            if(e.Column.Index==1)manualDescription=true;
            FitColumns();
        };
        list.ColumnDividerDoubleClick+=(s,e)=>{
            if(e.ColumnIndex>1)return;
            e.Handled=true;
            if(e.ColumnIndex==0)manualGraph=false;
            else manualDescription=false;
            FitColumns();
        };
        FormClosing+=(s,e)=>SaveColumns();
        list.CellValueNeeded+=(s,e)=>{
            if(e.RowIndex<0||e.RowIndex>=rows.Count)return;
            var c=rows[e.RowIndex];
            if(e.ColumnIndex==1)e.Value=c.Subject;
            if(c.Gap)return;
            if(e.ColumnIndex==2)e.Value=c.Date.Substring(0,16);
            if(e.ColumnIndex==3)e.Value=c.Author;
            if(e.ColumnIndex==4)e.Value=c.Id.Substring(0,9);
        };
        list.CellToolTipTextNeeded+=(s,e)=>{
            if(e.RowIndex<0||e.RowIndex>=rows.Count)return;
            var c=rows[e.RowIndex];
            e.ToolTipText=c.Gap?c.Subject:c.Labels+Environment.NewLine+c.Details;
        };
        list.CellPainting+=PaintCell;
        list.CurrentCellChanged+=(s,e)=>{if(!rebuilding)Describe();};
        list.CellClick+=(s,e)=>{if(e.RowIndex>=0)Toggle(e.RowIndex);};
        list.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Toggle(Index);}};
        status.Dock=DockStyle.Bottom;status.Height=Font.Height+10;status.ForeColor=muted;
        split.Panel1.Controls.Add(list);
        Controls.Add(split);Controls.Add(status);Controls.Add(bar);
    }
    void SaveColumns() {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(layout));
            File.WriteAllLines(layout,list.Columns.Cast<DataGridViewColumn>().OrderBy(c=>c.DisplayIndex)
                .Select(c=>c.Index+" "+c.Width).Concat(new[]{split.Panel2.Width+" "+split.Panel2Collapsed+" "+manualGraph+" "+manualDescription}));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void RestoreColumns() {
        try {
            if(!File.Exists(layout))return;
            var lines=File.ReadAllLines(layout);
            if(lines.Length!=6)return;
            for(int i=0;i<5;i++){
                var a=lines[i].Split(' ');int k,w;
                if(a.Length!=2||!int.TryParse(a[0],out k)||k<0||k>=5||!int.TryParse(a[1],out w)||w<45||w>8192)return;
                list.Columns[k].DisplayIndex=i;list.Columns[k].Width=w;
            }
            int width;
            if(int.TryParse(lines[5].Split(' ')[0],out width)&&width>=170&&width<split.Width-300)
                split.SplitterDistance=split.Width-width-split.SplitterWidth;
            string[] options=lines[5].Split(' ');
            if(options.Length==4){
                manualGraph=options[2]=="True";manualDescription=options[3]=="True";
                if(options[1]=="True"){split.Panel2Collapsed=true;details.Text="‹ Szczegóły";}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void SelectRow(int i) {
        if(i>=0&&i<rows.Count)list.CurrentCell=list[1,i];
    }
    void Rebuild(string id) {
        if(log==null)return;
        rebuilding=true;
        int offset=Math.Max(0,Index-list.FirstDisplayedScrollingRowIndex);
        list.RowCount=0;
        rows=log.View(compact.Checked,expanded);
        list.RowCount=rows.Count;
        FitColumns();
        int idx=Math.Max(0,rows.FindIndex(c=>c.Id==id));
        if(rows.Count>0){
            SelectRow(idx);
            list.FirstDisplayedScrollingRowIndex=Math.Max(0,idx-offset);
            list.HorizontalScrollingOffset=0;
        }
        rebuilding=false;
        Describe();
        status.Text="  "+log.Rows.Count+" commitów"+(log.More?"  ·  historia częściowa":"  ·  pełna historia wyboru")+"     /     "+Display(current)+"     ·     Ctrl+F  szukaj     ·     F5  odśwież";
    }
    async void Describe() {
        int token=++revision,i=Index;
        if(i<0||i>=rows.Count||split.Panel2Collapsed){detail.Clear();return;}
        var c=rows[i];
        if(c.Gap){detail.Text=c.Subject;return;}
        string root=log.Root;
        string rest="\r\n\r\nAUTOR\r\n"+c.Author+"\r\n"+c.Date+
            (c.Labels==""?"":"\r\n\r\nGAŁĘZIE I TAGI\r\n"+c.Labels.Replace(", ","\r\n"))+
            "\r\n\r\nCOMMIT\r\n"+c.Id+"\r\n\r\nRODZICE\r\n"+c.Parents.Replace(" ","\r\n");
        detail.Text=c.Subject+rest;
        await Task.Delay(150);
        if(token!=revision||IsDisposed)return;
        try {
            var msg=await Task.Run(()=>History.Message(root,c.Id));
            if(token==revision&&!IsDisposed&&msg!=c.Subject)detail.Text=msg.Replace("\r\n","\n").Replace("\n","\r\n")+rest;
        }catch(Exception ex){if(token==revision&&!IsDisposed)detail.Text+=Environment.NewLine+ex.Message;}
    }
    void PaintCell(object sender,DataGridViewCellPaintingEventArgs e) {
        if(e.RowIndex<0||e.RowIndex>=rows.Count||e.ColumnIndex>1)return;
        var c=rows[e.RowIndex];var g=e.Graphics;var b=e.CellBounds;
        var state=g.Save();
        g.SetClip(Rectangle.Intersect(e.ClipBounds,b),CombineMode.Intersect);
        e.PaintBackground(b,true);
        int y=b.Top+b.Height/2;
        Color col=colors[c.Lane%colors.Length];
        if(e.ColumnIndex==0){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float step=Math.Min(11f,(b.Width-16f)/Math.Max(1,log.Width-1));
            Func<int,float> X=k=>b.Left+8+k*step;
            float x=X(c.Lane);
            foreach(int r in c.Rails)using(var pen=new Pen(colors[r%colors.Length],1.7f))
                g.DrawLine(pen,X(r),b.Top,X(r),b.Bottom);
            using(var p=new Pen(col,1.7f)){
                if(c.Gap||c.Children>0)g.DrawLine(p,x,b.Top,x,y);
                foreach(int t in c.Targets)g.DrawBezier(p,x,y,x,y+5,X(t),b.Bottom-5,X(t),b.Bottom);
            }
            if(!c.Gap){
                using(var brush=new SolidBrush(col))g.FillEllipse(brush,x-4,y-4,8,8);
                using(var p=new Pen(bg))g.DrawEllipse(p,x-4,y-4,8,8);
                if(c.Labels.Contains("HEAD ->"))g.FillEllipse(Brushes.White,x-2,y-2,4,4);
            }
        }else{
            int x=b.Left+4;
            var flags=TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|
                TextFormatFlags.VerticalCenter|TextFormatFlags.PreserveGraphicsClipping|TextFormatFlags.NoPadding;
            if(!String.IsNullOrEmpty(c.Labels)){
                var refs=c.Labels.Replace("HEAD -> ","HEAD → ").Split(new[]{", "},StringSplitOptions.None);
                var names=refs.Select(n=>n.Replace("HEAD → ","")).ToArray();
                var visible=refs.Where(n=>!n.StartsWith("origin/")||!names.Contains(n.Substring(7)))
                    .OrderBy(n=>n=="origin/HEAD"?1:0).ToArray();
                foreach(string name in visible){
                    int w=Math.Min(TextRenderer.MeasureText(name,small).Width+15,b.Left+b.Width*3/5-x);
                    if(w<32)break;
                    using(var brush=new SolidBrush(Color.FromArgb(48,61,79)))g.FillRectangle(brush,x,b.Top+2,w,b.Height-4);
                    using(var brush=new SolidBrush(col))g.FillRectangle(brush,x,b.Top+2,4,b.Height-4);
                    TextRenderer.DrawText(g,name,small,new Rectangle(x+8,b.Top,w-11,b.Height),ink,flags);
                    x+=w+5;
                }
            }
            bool selected=(e.State&DataGridViewElementStates.Selected)!=0;
            if(b.Right>x+4)TextRenderer.DrawText(g,c.Subject,selected?strong:Font,new Rectangle(x,b.Top,b.Right-x-4,b.Height),
                selected?Color.White:c.Gap?col:ink,flags);
        }
        g.Restore(state);e.Handled=true;
    }
}
