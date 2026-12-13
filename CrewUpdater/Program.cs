using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

namespace Crew;

internal sealed class Install(string root, string version, string? backupId=null)
{
    internal string Home => Path.Combine(root,"SkyCoopUpdater");
    internal string Ack => Path.Combine(Home,"ready-"+version);
    internal string Backup {get;} = Path.Combine(root,"SkyCoopUpdater","backups",backupId ?? Guid.NewGuid().ToString("N"));
    string Target(string n)=>Path.Combine(root,"Mods",n);
    static void Replace(string source,string target)
    {
        var temp=target+"."+Guid.NewGuid().ToString("N");
        File.Copy(source,temp);
        File.Move(temp,target,true);
    }
    internal void Restore()
    {
        foreach(string n in Release.Mods) Replace(Path.Combine(Backup,n),Target(n));
        File.WriteAllText(Path.Combine(Home,"rollback.txt"),version);
    }
    internal void Apply(string stage, string notes)
    {
        Directory.CreateDirectory(Backup);
        foreach(string n in Release.Mods) File.Copy(Target(n),Path.Combine(Backup,n));
        File.Delete(Ack);
        var dest=Path.Combine(Home,version);
        if(Directory.Exists(dest)) Directory.Move(dest,Path.Combine(Backup,"prior-helper"));
        Directory.Move(Path.Combine(stage,"SkyCoopUpdater",version),dest);
        File.WriteAllText(Path.Combine(dest,"notes.txt"),notes);
        try {
            foreach(string n in Release.Mods) Replace(Path.Combine(stage,"Mods",n),Target(n));
        } catch { Restore(); throw; }
    }
}

internal static class Program
{
    static bool Running()=>Process.GetProcessesByName("tld").Length!=0;
    static void Launch()=>Process.Start(new ProcessStartInfo("steam://rungameid/305620"){UseShellExecute=true});
    static string Game(string root)=>File.ReadAllText(Path.Combine(root,"tld_Data","StreamingAssets","version.txt")).Trim().Split(' ')[0];

    static async Task<int> Main(string[] args)
    {
        try {
            var here=new DirectoryInfo(AppContext.BaseDirectory);
            string root=here.Parent!.Parent!.FullName;
            if(args is ["restart",var target,var backupId]){
                if(here.Parent.Name!="SkyCoopUpdater" || !Guid.TryParseExact(backupId,"N",out _) ||
                   !Version.TryParse(target,out var v) || v.ToString(3)!=target) return 9;
                var transaction=new Install(root,target,backupId);
                if(!File.Exists(Path.Combine(transaction.Backup,"pending"))) return 10;
                using var monitor=new FileStream(Path.Combine(transaction.Backup,"monitor"),FileMode.CreateNew);
                await Task.Delay(3500);
                using var gate2=new FileStream(Path.Combine(transaction.Home,"install.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                foreach(var n in Release.Mods)
                    if(AssemblyName.GetAssemblyName(Path.Combine(root,"Mods",n)).Version?.ToString(3)!=target ||
                       AssemblyName.GetAssemblyName(Path.Combine(transaction.Backup,n)).Version?.ToString(3)!=here.Name) return 11;
                File.Delete(Path.Combine(transaction.Backup,"pending"));
                return await MonitorStartup(transaction);
            }
            var latest=await Release.Latest();
            if(args is ["check"]) { Console.WriteLine(JsonSerializer.Serialize(latest)); return 0; }
            if(args is not ["install",var requested,var processId] || requested!=latest.Version) return 2;
            if(here.Parent.Name!="SkyCoopUpdater" || !latest.Eligible(here.Name,Game(root))) return 3;
            using var parent=Process.GetProcessById(int.Parse(processId));
            if(!string.Equals(parent.MainModule?.FileName,Path.Combine(root,"tld.exe"),StringComparison.OrdinalIgnoreCase)) return 4;
            using var gate=new FileStream(Path.Combine(here.Parent.FullName,"install.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            var change=new Install(root,latest.Version);
            var stage=Path.Combine(change.Home,"staging-"+Guid.NewGuid().ToString("N"));
            latest.Extract(await latest.Download(),stage);
            foreach(var n in Release.Mods)
                if(AssemblyName.GetAssemblyName(Path.Combine(root,"Mods",n)).Version?.ToString(3)!=here.Name) return 5;

            Console.WriteLine("READY");
            if(await Console.In.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(90))!="APPLY" ||
                !parent.WaitForExit(90000) || Running() || !latest.Eligible(here.Name,Game(root))) return 6;
            try {
                change.Apply(stage,latest.Notes);
                // Steam waits for the entire game process tree to exit before allowing a relaunch.
                // Ask the desktop shell to open the restart monitor outside that tree.
                File.WriteAllText(Path.Combine(change.Backup,"pending"),latest.Version);
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true)!)!;
                // Shell.Application alone can run in-process. Use the actual desktop's shell view.
                object location=0, rootLocation=0;
                int hwnd=0;
                dynamic desktop=shell.Windows().FindWindowSW(ref location,ref rootLocation,8,out hwnd,1);
                desktop.Document.Application.ShellExecute(Environment.ProcessPath!, $"restart {latest.Version} {Path.GetFileName(change.Backup)}",here.FullName,"open",0);
                for(int i=0;i<100;i++){
                    if(File.Exists(Path.Combine(change.Backup,"monitor"))) return 0;
                    await Task.Delay(100);
                }
                throw new IOException("Steam restart monitor did not start.");
            } catch {
                if(!Running() && File.Exists(Path.Combine(change.Backup,Release.Mods[1]))) change.Restore();
                throw;
            }

        } catch(Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static async Task<int> MonitorStartup(Install change)
    {
            if(!Running()) Launch();
            // Never replace a running game's DLLs. Allow a slow first start and a long disclaimer screen.
            bool started=false;
            for(int i=0;i<1800;i++){
                await Task.Delay(1000);
                if(File.Exists(change.Ack)) return 0;
                if(Running()){started=true; continue;}
                if(!started && i==25) Launch();
                if(!started && i<120) continue;
                await Task.Delay(3000);
                if(File.Exists(change.Ack)) return 0;
                if(Running()) continue;
                change.Restore();
                if(started) Launch();
                return 7;
            }
            return 8;
    }
}
