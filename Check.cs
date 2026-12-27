using System;
using System.Linq;
using System.Collections.Generic;
class Check {
 static void Main(string[] args) {
 foreach(string dir in args) {
 var t=System.Diagnostics.Stopwatch.StartNew();
 var h=History.Load(dir,"",3000);
 var open=new HashSet<string>();
 var v=h.View(true,open);
 Console.WriteLine("{0}: {1}ms {2} rows {3} lanes {4} compact {5} branches",h.Root,t.ElapsedMilliseconds,h.Rows.Count,h.Width,v.Count,h.Branches.Length);
 var active=new Dictionary<int,string>();
 foreach(var c in h.Rows) {
 if(active.ContainsKey(c.Lane)&&active[c.Lane]!=c.Id)throw new Exception("lane");
 active.Remove(c.Lane);
 if(!active.Keys.OrderBy(x=>x).SequenceEqual(c.Rails))throw new Exception("rails");
 int j=0;
 foreach(string s in c.Parents.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)) {
 int i=c.Targets[j++];
 if(active.ContainsKey(i)&&active[i]!=s)throw new Exception("parent");
 active[i]=s;
 }
 if((c.Children>1||c.Targets.Length>1||c.Labels!="")&&!v.Contains(c))throw new Exception("hidden");
 }
 if(!h.More&&active.Count!=0) throw new Exception("incomplete");
 foreach(var c in v.Where(r=>r.Gap))open.Add(c.Id);
 if(!h.View(true,open).Where(r=>!r.Gap).SequenceEqual(h.Rows))throw new Exception("expand");
 Console.WriteLine("HEAD test: "+History.Load(dir,"HEAD",100).Rows.Count);
 }
 }
}
