using System.Diagnostics;
using System.Text.Json;
using Il2Cpp;
using UnityEngine;
using Process = System.Diagnostics.Process;

namespace SkyCoop;

internal static class CrewUpdates
{
    internal const string Notes = "Removed the red Sky Co-op version text from the top of the screen during multiplayer. You can still check your version in the Multiplayer menu.";
    const string Current = BuildInfo.ModVersion;
    static readonly string Root = Path.GetDirectoryName(Environment.ProcessPath)!;
    static readonly string Home = Path.Combine(Root,"SkyCoopUpdater");
    static readonly string Folder = Path.Combine(Home,Current);
    static string Game = "unknown";
    static bool supported, started, manual, disabled;
    static long next;
    static Task<Result>? job;
    static Process? pending;
    sealed record Result(string Version,string[] Games,int Protocol,string Hash,long Bytes,string Notes);

    static bool Idle => !ModMain.IsGameplayScene() && ModMain.Client?.m_IsReady!=true &&
        ModMain.Client?.Joining!=true && ModMain.Server?.m_IsReady!=true;
    internal static bool AllowPlay()
    {
        if (supported && pending==null) return true;
        MenuHook.DoOKMessage("Sky Co-op Crew",pending!=null ? "An update is being prepared." :
            $"Game {Game} has not been verified for Crew {Current}. Check for updates in Multiplayer.");
        return false;
    }

    static Process Run(string args)
    {
        var info = new ProcessStartInfo(Path.Combine(Folder,"SkyCoopUpdater.exe"),args) {
            WorkingDirectory=Folder, UseShellExecute=false, CreateNoWindow=true,
            RedirectStandardInput=true, RedirectStandardOutput=true
        };
        return Process.Start(info) ?? throw new IOException("Cannot start updater");
    }

    static async Task<Result> Check()
    {
        using var p=Run("check");
        var json=await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        if(p.ExitCode!=0) throw new IOException("Could not verify release");
        return JsonSerializer.Deserialize<Result>(json) ?? throw new IOException();
    }

    internal static void Request()
    {
        if(!Idle || pending!=null) { MenuHook.DoOKMessage("Crew updates","Disconnect and stop hosting before updating."); return; }
        manual=true;
        job??=Task.Run(Check);
        next=0;
    }

    static void Begin(Result r)
    {
        if(!Idle || pending!=null) return;
        try {
            pending=Run($"install {r.Version} {Environment.ProcessId}");
            prepared=pending.StandardOutput.ReadLineAsync();
            MenuHook.DoPleaseWait("Sky Co-op Crew","Downloading and verifying the update...");
        } catch { Failed(); }
    }
    static Task<string?>? prepared;
    static void Failed()
    {
        pending?.Dispose();
        pending=null;
        prepared=null;
        MenuHook.RemovePleaseWait();
        MenuHook.DoOKMessage("Update stopped","Could not prepare the update. Keep playing or try again later.");
    }

    static void ShowNotes()
    {
        var rollback=Path.Combine(Home,"rollback.txt");
        var seen=Path.Combine(Folder,"seen");
        if(File.Exists(rollback)){
            MenuHook.DoOKMessage("Update rolled back",$"Crew {File.ReadAllText(rollback)} did not finish starting. Restored {Current}.");
            File.Delete(rollback);
        } else if(!File.Exists(seen)){
            var file=Path.Combine(Folder,"notes.txt");
            MenuHook.DoOKMessage($"What's new in Crew {Current}",File.Exists(file)?File.ReadAllText(file):Notes);
            Directory.CreateDirectory(Folder);
            File.WriteAllText(seen,Current);
        }
    }

    internal static void Tick()
    {
        if(disabled || !ModMain.s_MenuEverLoaded) return;
        try {
            if(pending!=null){
                if(prepared?.IsCompleted!=true) return;
                if(!Idle || !prepared.IsCompletedSuccessfully || prepared.Result!="READY" || pending.HasExited){Failed();return;}
                pending.StandardInput.WriteLine("APPLY");
                pending.StandardInput.Flush();
                disabled=true;
                Application.Quit();
                return;
            }
            if(Environment.TickCount64<next || !Idle) return;
            next=Environment.TickCount64+400;
            var main=InterfaceManager.GetPanel<Panel_MainMenu>();
            var sandbox=InterfaceManager.GetPanel<Panel_Sandbox>();
            if(!(main && main.IsEnabled()) && !(sandbox && sandbox.IsEnabled() &&
                MenuHook.s_CurrenetMenuOverride==MenuHook.SandboxMenuOverride.Multiplayer)) return;
            var panel=InterfaceManager.GetPanel<Panel_Confirmation>();
            if(!panel || panel.IsEnabled() || panel.m_ConfirmationRequests.Count!=0) return;
            if(!started){
                started=true;
                Game=File.ReadAllText(Path.Combine(Root,"tld_Data","StreamingAssets","version.txt")).Trim().Split(' ')[0];
                supported=Game=="2.61";
                job??=Task.Run(Check);
                Directory.CreateDirectory(Home);
                File.WriteAllText(Path.Combine(Home,"ready-"+Current),Current);
                Logger.Log($"Crew {Current} menu ready, game {Game}");
                ShowNotes();
                next=Environment.TickCount64+2000;
                return;
            }
            if(job?.IsCompleted!=true) return;
            var done=job; job=null;
            bool explicitCheck=manual;manual=false;
            if(!done.IsCompletedSuccessfully){
                Logger.Log("Crew update check failed: "+done.Exception?.GetBaseException().Message);
                if(explicitCheck || !supported) MenuHook.DoOKMessage("Crew "+Current,"Update check unavailable. Try again later."+
                    (supported?"":" This game version is unverified."));
                return;
            }
            Result r=done.Result;
            Logger.Log($"Verified Crew release {r.Version}");
            bool newer=Version.Parse(r.Version)>Version.Parse(Current);
            if(newer && r.Games.Contains(Game)){
                panel.AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm,
                    $"Crew {Current}  →  {r.Version}   ({r.Bytes/1024} KB)\n\n{r.Notes}",
                    Panel_Confirmation.ButtonLayout.Button_2,"Update & Restart","Later",
                    Panel_Confirmation.Background.Transperent,new Action(()=>Begin(r)),null);
            } else if(!supported || (newer && explicitCheck))
                MenuHook.DoOKMessage("Crew "+Current,$"No compatible update for game {Game}. Check again after the next release.");
            else if(explicitCheck)
                MenuHook.DoOKMessage("Crew "+Current,"You're up to date.\n\n"+Notes);
        } catch(Exception e) {
            Logger.Log("Crew updater: "+e.Message);
            if(pending!=null) Failed();
        }
    }
}
