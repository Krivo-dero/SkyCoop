using LiteNetLib.Utils;
using SkyCoopClient;
using SkyCoop;
using SkyCoopServer;
using static SkyCoopServer.DataStr;

static void Require(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
    Console.WriteLine("PASS " + description);
}

foreach (var (address, host, port) in new[] {
    ("", "127.0.0.1", 37855), (" host.example ", "host.example", 37855),
    ("127.0.0.1:1234", "127.0.0.1", 1234), ("::1", "::1", 37855),
    ("[::1]:65535", "::1", 65535) })
    Require(ServerAddress.TryParse(address, 37855, out var h, out int p) && h == host && p == port, "address " + address);
foreach (var address in new[] { "host:", "host:0", "host:65536", "host:no", "[::1", ":123", "http://host" })
    Require(!ServerAddress.TryParse(address, 37855, out _, out _), "reject " + address);

FilesManager.s_SaveDirectory = Path.Combine(Path.GetTempPath(), "skycoop-check-" + Guid.NewGuid());
var server = new Server(new ServerConfig { m_Seed = 123, m_ExperienceMode = "Stalker" });
var saved = new SceneData.SaveData {
    SceneName = "Coast", Openables = new() { ["Door"] = true },
    SpawnRegions = new() { new SpawnRegionInstance.SaveData { GUID = "test" } }
};
foreach (float respawn in new[] { 12.5f, float.PositiveInfinity, 0f }) {
    saved.SpawnRegions[0].NextRespawnAllowed = respawn;
    Require(FilesManager.SaveSceneToFile(saved, server), "write scene");
    var read = FilesManager.LoadSceneFromFile("Coast", server);
    Require(read.SpawnRegions[0].NextRespawnAllowed == respawn && read.Openables["Door"], "round trip " + respawn);
}
var live = new SceneData { m_SceneName = "Coast" };
server.m_ScenesData.m_LoadedScenes.Add("Coast", live);
var path = Path.Combine(FilesManager.s_SaveDirectory, "123", "Scenes", "Coast");
using (var locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
    server.m_ScenesData.UnloadScene(server, "Coast");
    Require(server.m_ScenesData.GetSceneData("Coast") == live, "retain scene after failed Windows file replacement");
    Require(FilesManager.LoadSceneFromFile("Coast", server).Openables["Door"], "preserve previous save");
}
server.m_ScenesData.UnloadScene(server, "Coast");
Require(server.m_ScenesData.GetSceneData("Coast") == null, "unload after successful retry");
var animal = new AnimalEntity { m_AiState = 1, m_LastUpdated = 1, m_IsBleeding = true };
Require(!animal.CanDespawn(20), "wounded animal retained");
animal.m_IsBleeding = false;
Require(!animal.CanDespawn(4) && animal.CanDespawn(20), "recent encounter retained until idle");
animal.m_Owner = 3;
Require(!animal.CanDespawn(20), "owned wildlife retained");
var group = new RandomAnimalSpawnObjectData { GUID = "pack", NumObjectsToSpawnStalker = 1,
    RerollAfterGameHours = 10, SpawnRegions = new() };
foreach (var (id, weight) in new[] { ("excluded", 0), ("selected", 10) }) {
    var data = new SpawnRegionData { GUID = id };
    group.SpawnRegions.Add(new AnimalSpawnElementData { Spawn = data, SpawnWeight = weight });
    live.m_AnimalSpawners.Add(id, new SpawnRegionInstance { m_Active = false, m_RandomBase = group, m_Data = data });
}
live.HandleAnimalSpawnersUpdate(server);
Require(live.m_AnimalSpawners["selected"].m_Active && !live.m_AnimalSpawners["excluded"].m_Active, "weighted group activates chosen region");
group.NumObjectsToSpawnStalker = 0;
server.m_Timeline.m_ElapsedInGameHours = 2;
live.HandleAnimalSpawnersUpdate(server);
Require(live.m_AnimalSpawners["selected"].m_Active, "group respects reroll interval");
server.m_Timeline.m_ElapsedInGameHours = 11;
live.HandleAnimalSpawnersUpdate(server);
Require(!live.m_AnimalSpawners["selected"].m_Active, "group rerolls after interval");
using (var blocker = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
    System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.Udp)) {
    blocker.ExclusiveAddressUse = true;
    blocker.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Any, 0));
    int occupiedPort = ((System.Net.IPEndPoint)blocker.LocalEndPoint).Port;
    server.StartServer(occupiedPort);
    Require(!server.m_IsReady && !server.m_Instance.IsRunning, "occupied UDP port never reports host ready");
}

double Run(PersonalSleep sleep, bool canHeal, int frames = 100000)
{
    double condition = 0;
    for (int i = 0; i < frames && !sleep.Complete; i++) condition += sleep.Advance(.125, canHeal).Condition;
    return condition;
}
var full = new PersonalSleep(8, 20, 100);
Require(full.Duration == 120 && Math.Abs(Run(full, true) - 64) < 0.001 && full.Complete,
      "8 hours takes 120 seconds and heals 80% of missing condition");
Require(full.Advance(1, true) == (0f, 0f), "completed sleep cannot pay twice");
var shortSleep = new PersonalSleep(2, 20, 100);
Require(shortSleep.Duration == 30 && Math.Abs(Run(shortSleep, true) - 16) < 0.001,
      "2 hours takes 30 seconds and has a proportional benefit");
var unsafeSleep = new PersonalSleep(8, 20, 100);
Require(Run(unsafeSleep, false, 480) == 0 && Math.Abs(Run(unsafeSleep, true) - 32) < 0.001,
      "missed healing while unsafe is not banked");
var interrupted = new PersonalSleep(8, 20, 100);
Require(Math.Abs(Run(interrupted, true, 240) - 16) < 0.001 && !interrupted.Complete,
      "interrupting after a quarter of the sleep only earns a quarter");
var hitch = new PersonalSleep(8, 20, 100);
Require(hitch.Advance(120, true).SleepGameSeconds == 60 && !hitch.Complete,
      "a stalled frame cannot complete a sleep");
var rules = new DataStr.GameRules();
var config = new DataStr.ServerConfig { m_GameMode = "Sandbox" };
Environment.SetEnvironmentVariable("SKYCOOP_PERSONAL_SLEEP", null);
Require(Timeline.UsePersonalSleep(config, rules), "sandbox with beds uses personal sleep");
rules.m_AsyncTimeline = true;
Require(!Timeline.UsePersonalSleep(config, rules), "existing async timeline is untouched");
rules.m_AsyncTimeline = false;
config.m_GameMode = "GunGame";
Require(!Timeline.UsePersonalSleep(config, rules), "non-sandbox mode is untouched");
config.m_GameMode = "Sandbox";
Environment.SetEnvironmentVariable("SKYCOOP_PERSONAL_SLEEP", "0");
Require(!Timeline.UsePersonalSleep(config, rules), "host opt-out preserves existing group rules");
Require(!Timeline.GroupTimeAllowed(true, 3, 3, true), "sleep never triggers shared acceleration");
Require(!Timeline.GroupTimeAllowed(true, 3, 2, true), "awake explorer stays on the normal timeline");
Require(Timeline.GroupTimeAllowed(true, 3, 3, false), "existing all-working behavior remains");
Require(Timeline.GroupTimeAllowed(false, 3, 3, true), "legacy group sleep remains available");
Require(!Timeline.GroupTimeAllowed(true, 0, 0, false), "empty server never votes to accelerate");
var newWriter = new NetDataWriter();
newWriter.Put(ServerSend.PersonalSleepProtocolMarker);
Require(new NetDataReader(newWriter.CopyData()).GetInt() == ServerSend.PersonalSleepProtocolMarker,
      "capability suffix round-trips as a four-byte marker");
