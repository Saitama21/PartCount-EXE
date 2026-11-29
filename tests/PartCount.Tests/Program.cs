using PartCount.Core;
static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);}
var c=new Counter();
c.Change(-1);Check(c.Done==0,"no negative");
c.SetPlan(8);c.Change(3);Check(c.Left==5&&c.Extra==0&&c.Percent==37.5&&c.Segments(32)==12&&c.Segments(20)==8,"partial progress");
c.Change(5);Check(c.Percent==100&&c.Left==0&&c.Extra==0,"complete");
c.Change(3);Check(c.Percent==100&&c.Extra==3&&c.Segments(32)==32,"overproduction");
c.Change(-1);Check(c.Done==10&&c.Extra==2,"decrement");
c.NewBatch(DateTimeOffset.UtcNow);Check(c.Plan==null&&c.Done==0&&c.History.Count==1&&c.History[0].Done==10,"archive");
c.NewBatch(DateTimeOffset.UtcNow);Check(c.History.Count==1,"no empty history");
c.SetPlan(-1);Check(c.Plan==null,"invalid plan");
c.Change(int.MaxValue);Check(c.Done==Counter.Max,"maximum");
for(int i=0;i<110;i++){c.SetPlan(1);c.NewBatch(DateTimeOffset.UtcNow);}
Check(c.History.Count==100,"history cap");
var dir=Path.Combine(Path.GetTempPath(),"PartCountTests-"+Guid.NewGuid());try{
var store=new Store(Path.Combine(dir,"state.json"));Check(store.Load().Done==0,"first launch");
c.SetPlan(7);c.Change(9);store.Save(c);
var d=store.Load();Check(d.Plan==7&&d.Done==9&&d.Extra==2&&d.History.Count==100,"save and restore");
d.Change(-2);store.Save(d);Check(store.Load().Done==7,"replace state");
File.WriteAllText(Path.Combine(dir,"state.json"),"invalid");
bool caught=false;try{store.Load();}catch(System.Text.Json.JsonException){caught=true;}
Check(caught,"corrupt state reported");
}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
