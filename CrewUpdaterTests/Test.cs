using Crew;
using System.IO.Compression;
using System.Security.Cryptography;

void Check(bool ok,string name){
    if(!ok) throw new Exception(name);
    Console.WriteLine("PASS "+name);
}
void Reject(Action act,string name){
    try {act();} catch(InvalidDataException){Check(true,name);return;}
    throw new Exception(name);
}
string folder=args[0];
var data=File.ReadAllBytes(Path.Combine(folder,"crew.json"));
var signature=File.ReadAllBytes(Path.Combine(folder,"crew.json.sig"));
var r=Release.Verify(data,signature,Release.Key);
Check(r.Eligible("1.0.2","2.61") && !r.Eligible("1.0.2","2.62") &&
    !r.Eligible(r.Version,"2.61") && !r.Eligible("99.0.0","2.61"),"game compatibility, current version, downgrade");
data[1]^=1;
Reject(()=>Release.Verify(data,signature,Release.Key),"tampered manifest");
var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
var stage=Path.Combine(root,"stage");
var zip=File.ReadAllBytes(Path.Combine(folder,$"SkyCoop-Crew-Update-{r.Version}-win64.zip"));
zip[0]^=1;
Reject(()=>r.Extract(zip,stage),"modified payload");
zip[0]^=1;
using(var m=new MemoryStream()){
    using(var z=new ZipArchive(m,ZipArchiveMode.Create,true))z.CreateEntry("../unexpected");
    var bad=m.ToArray();
    var altered=r with {Bytes=bad.Length,Hash=Convert.ToHexString(SHA256.HashData(bad))};
    Reject(()=>altered.Extract(bad,stage),"unexpected path");
}
r.Extract(zip,stage);
var mods=Directory.CreateDirectory(Path.Combine(root,"Mods")).FullName;
foreach(string name in Release.Mods.Append("Other.dll"))File.WriteAllText(Path.Combine(mods,name),name);
var install=new Install(root,r.Version);
install.Apply(stage,r.Notes);
Check(File.Exists(Path.Combine(install.Home,r.Version,"SkyCoopUpdater.exe")) && !File.Exists(install.Ack),"new helper installed, no stale health flag");
install.Restore();
Check(Release.Mods.Append("Other.dll").All(n=>File.ReadAllText(Path.Combine(mods,n))==n),"rollback restores both originals and leaves unrelated mods alone");
r.Extract(zip,stage+"2");
File.Delete(Path.Combine(stage+"2","Mods",Release.Mods[1]));
try{new Install(root,r.Version).Apply(stage+"2",r.Notes);throw new Exception("incomplete transaction");}
catch(FileNotFoundException){}
Check(Release.Mods.All(n=>File.ReadAllText(Path.Combine(mods,n))==n),"second DLL failure rolls back the first");
