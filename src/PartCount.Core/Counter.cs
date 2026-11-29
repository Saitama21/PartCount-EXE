using System.Text.Json;
namespace PartCount.Core;

public sealed record Batch(DateTimeOffset Time, int? Plan, int Done)
{
    public int Extra => Plan is int p ? Math.Max(0, Done-p) : 0;
}
public sealed class Counter
{
    public const int Max = 99_999_999;
    public int? Plan { get; set; }
    public int Done { get; set; }
    public List<Batch> History { get; set; } = new();
    public bool ConfirmReset { get; set; } = true;
    public int Left => Plan is int p ? Math.Max(0,p-Done) : 0;
    public int Extra => Plan is int p ? Math.Max(0,Done-p) : 0;
    public double Percent => Plan is > 0 ? Math.Min(100,100.0*Done/Plan.Value) : 0;
    public int Segments(int count) => (int)Math.Floor(Percent*count/100+.5);
    public void SetPlan(int? plan) => Plan = plan is > 0 and <= Max ? plan : null;
    public void Change(int delta) => Done = (int)Math.Clamp((long)Done+delta,0,Max);
    public void NewBatch(DateTimeOffset now)
    {
        if(Plan.HasValue || Done != 0) History.Insert(0,new Batch(now,Plan,Done));
        if(History.Count>100) History.RemoveRange(100,History.Count-100);
        Plan=null; Done=0;
    }
    public void Normalize()
    {
        SetPlan(Plan); Done=Math.Clamp(Done,0,Max);
        History=(History ?? new()).Where(b=>b is not null && b.Done>=0 && b.Done<=Max && (b.Plan is null or (>0 and <=Max))).Take(100).ToList();
    }
}
public sealed class Store(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented=true };
    public Counter Load()
    {
        if(!File.Exists(path)) return new();
        var state=JsonSerializer.Deserialize<Counter>(File.ReadAllText(path),Options) ?? throw new InvalidDataException("Пустой файл данных");
        state.Normalize(); return state;
    }
    public void Save(Counter state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var tmp=path+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(state,Options));
        File.Move(tmp,path,true);
    }
}
