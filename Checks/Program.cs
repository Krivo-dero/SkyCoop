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
