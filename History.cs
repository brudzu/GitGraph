using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;

class Commit {
    public string Id, Parents, Labels, Subject, Author, Date;
    public int Lane, Children;
    public int[] Rails, Targets;
    public bool Gap;
    public string Details {
        get { return Subject + "   •   " + Author + "   •   " + Date + "   •   " + Id; }
    }
}
class History {
    public string Root;
    public string[] Branches;
    public List<Commit> Rows = new List<Commit>();
    public int Width;
    public bool More;
    static string Git(string dir, string args) {
        var opt = new ProcessStartInfo("git.exe", "--no-optional-locks -c log.showSignature=false "+args) {
            WorkingDirectory=dir, UseShellExecute=false, CreateNoWindow=true,
            StandardOutputEncoding=Encoding.UTF8, StandardErrorEncoding=Encoding.UTF8,
            RedirectStandardOutput=true, RedirectStandardError=true
        };
        opt.EnvironmentVariables["GIT_NO_LAZY_FETCH"]="1";
        using(var p=Process.Start(opt)) {
            var err=p.StandardError.ReadToEndAsync();
            string output=p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if(p.ExitCode!=0) throw new Exception(err.Result.Trim());
            return output.TrimEnd('\r','\n');
        }
    }
    static string[] Lines(string s) {
        return s.Split(new char[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    public static string Message(string root,string id) {
        return Git(root,"show -s --no-notes --no-color --encoding=UTF-8 --format=%B "+id+" --");
    }
    public static History Load(string dir,string branch,int limit,bool dateOrder=false) {
        var h=new History();
        h.Root=Git(dir,"rev-parse --show-toplevel");
        h.Branches=Lines(Git(dir,"for-each-ref --sort=-committerdate --format=%(refname) refs/heads refs/remotes"));
        if(h.Branches.Length==0 && Git(dir,"rev-list --all --count")=="0") return h;
        if(branch!="" && branch!="HEAD" && !h.Branches.Contains(branch)) throw new Exception("Brak gałęzi "+branch);
        string refs=branch==""?"HEAD --branches --remotes":"\""+branch+"\"";
        string order=dateOrder?"--date-order":"--topo-order";
        var lines=Lines(Git(dir,"log --no-color --no-notes --encoding=UTF-8 "+order+" --decorate=short --format=%H%x00%P%x00%D%x00%s%x00%an%x00%ai -n "+(limit+1)+" "+refs+" --"));
        h.More=lines.Length>limit;
        var active=new List<string>();
        var children=new Dictionary<string,int>();
        foreach(string line in lines.Take(limit)) {
            string[] a=line.Split('\0');
            if(a.Length!=6) throw new Exception("Niepełne dane z git log.");
            var c=new Commit{Id=a[0],Parents=a[1],Labels=a[2],Subject=a[3],Author=a[4],Date=a[5]};
            children.TryGetValue(c.Id,out c.Children);
            children.Remove(c.Id);
            int k=active.IndexOf(c.Id);
            if(k<0) k=Slot(active,c.Id);
            c.Lane=k;
            c.Rails=Enumerable.Range(0,active.Count).Where(j=>j!=k && active[j]!=null).ToArray();
            active[k]=null;
            var targets=new List<int>();
            foreach(string parent in c.Parents.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)) {
                int n;
                children.TryGetValue(parent,out n);
                children[parent]=n+1;
                int t=active.IndexOf(parent);
                if(t<0) {
                    if(targets.Count==0) { t=k; active[t]=parent; }
                    else t=Slot(active,parent);
                }
                targets.Add(t);
            }
            c.Targets=targets.ToArray();
            h.Width=Math.Max(h.Width,active.Count);
            h.Rows.Add(c);
        }
        return h;
    }
    static int Slot(List<string> lanes,string id) {
        int k=lanes.IndexOf(null);
        if(k<0) { lanes.Add(id); return lanes.Count-1; }
        lanes[k]=id;
        return k;
    }
    public List<Commit> View(bool compact, HashSet<string> expanded) {
        if(!compact) return Rows;
        var view=new List<Commit>();
        for(int i=0;i<Rows.Count;) {
            var c=Rows[i];
            int j=i;
            while(j+1<Rows.Count) {
                var r=Rows[j];
                if(r.Labels!="" || r.Children!=1 || r.Targets.Length!=1 || r.Targets[0]!=r.Lane ||
                   r.Parents!=Rows[j+1].Id || r.Lane!=c.Lane) break;
                j++;
            }
            if(j-i<2) {view.Add(c); i++; continue;}
            bool open=expanded.Contains(c.Id);
            view.Add(new Commit{Gap=true,Id=c.Id,Lane=c.Lane,Rails=c.Rails,Targets=c.Targets,
                Subject=(open?"−  Zwiń":"+  Rozwiń")+"   ·   "+(j-i)+" "+(j-i==2?"commity":"commitów")});
            if(open) view.AddRange(Rows.GetRange(i,j-i));
            i=j;
        }
        return view;
    }
}
