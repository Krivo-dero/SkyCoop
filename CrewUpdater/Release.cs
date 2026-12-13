using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Crew;

internal record Release(string Version, string[] Games, int Protocol, string Hash, long Bytes, string Notes)
{
    internal const string Key = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEPCq9VIGx/oFALFNhdxUCsjClJAmIdmA+s2d+UsTvnFStqWdSLbjbr0zScIx7NDtFmJdHiRkNmdjTzStWExdzkw==";
    const string Repo = "https://github.com/Krivo-dero/SkyCoop/releases/";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 16*1024*1024 };

    internal static Release Verify(byte[] data, byte[] signature, string publicKey)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
        if (data.Length > 8192 || !ecdsa.VerifyData(data,signature,HashAlgorithmName.SHA256))
            throw new InvalidDataException("Invalid release signature.");
        var r = JsonSerializer.Deserialize<Release>(data) ?? throw new InvalidDataException();
        if (!System.Version.TryParse(r.Version,out var v) || v.ToString(3)!=r.Version ||
            r.Games is not {Length: >0} || r.Protocol < 1 || r.Bytes is <=0 or >16777216 ||
            !Regex.IsMatch(r.Hash, @"\A[A-Fa-f0-9]{64}\z") || r.Notes is not {Length: >0 and <=320})
            throw new InvalidDataException("Invalid release details.");
        return r;
    }

    internal static async Task<Release> Latest()
    {
        var url=Repo+"latest/download/crew.json";
        var data=await Http.GetByteArrayAsync(url);
        var signature=await Http.GetByteArrayAsync(url+".sig");
        return Verify(data,signature,Key);
    }

    internal Task<byte[]> Download() => Http.GetByteArrayAsync(Repo+$"download/v{Version}/SkyCoop-Crew-Update-{Version}-win64.zip");
    internal bool Eligible(string current,string game) =>
        System.Version.Parse(Version)>System.Version.Parse(current) && Games.Contains(game);

    internal static readonly string[] Mods={"SkyCoopClient.dll","SkyCoopServer.dll"};
    internal static readonly string[] Helper={"SkyCoopUpdater.exe","SkyCoopUpdater.dll","SkyCoopUpdater.deps.json","SkyCoopUpdater.runtimeconfig.json"};
    internal void Extract(byte[] payload,string stage)
    {
        if (payload.LongLength!=Bytes || !Convert.ToHexString(SHA256.HashData(payload)).Equals(Hash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Update checksum mismatch.");
        using var zip=new ZipArchive(new MemoryStream(payload),ZipArchiveMode.Read);
        var allowed=Mods.Select(n=>"Mods/"+n).Concat(Helper.Select(n=>$"SkyCoopUpdater/{Version}/"+n)).ToHashSet();
        long left=32*1024*1024;
        foreach(var entry in zip.Entries)
        {
            if (!allowed.Remove(entry.FullName) || (left-=entry.Length)<0) throw new InvalidDataException("Unexpected file.");
            string path=Path.Combine(stage,entry.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path);
        }
        if (allowed.Count!=0) throw new InvalidDataException("Incomplete update.");
        foreach(var n in Mods)
            if (AssemblyName.GetAssemblyName(Path.Combine(stage,"Mods",n)).Version?.ToString(3)!=Version)
                throw new InvalidDataException("Wrong mod version.");
    }
}
