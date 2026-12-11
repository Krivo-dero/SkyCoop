# Sky Co-op Reborn 1.0.0.2 (unofficial)

## Installing the update

Start with a working Reborn Public Beta 1 or 1.0.0.1 installation on each PC. Exit the game, keep a backup of the existing client and server DLLs outside the game directory, and back up your world before playtesting. Copy Mods/SkyCoopClient.dll and Mods/SkyCoopServer.dll into the game's Mods folder on the host and every guest. The other assets in Mods are the original beta assets. Keep your existing dependencies. The startup log should show Sky Co-op REBORN 1.0.0.2. To roll back, restore the previous DLLs and, if needed, the pre-test save.

## Scope of verification

Release compilation succeeded. The Windows checks exercise address parsing, actual server bind failure, scene persistence including infinite respawn timers, a locked-file save failure and retry, and wildlife cleanup and weighted selection. Save, sleep, research and confirmation hooks were checked against generated metadata from TLD 2.61. Live two-PC gameplay, voice devices, graphics and cross-household connectivity still need testing.

## Issue review

The numbers refer to https://github.com/Filigrani/SkyCoop/issues . Each entry describes the extent of the work, including reports still open.

| Reports | Outcome in this build |
| --- | --- |
| 131, 132 | Scene files now round-trip infinite respawn times. Scene and server file writes use same-directory replacement. Failed scene writes retain the loaded scene for retry. The earlier wait-dialog and voice polling fixes are included. Voice starts on the main thread, polls push-to-talk there, and stops its microphone when disconnected. |
| 130 | Retains the full server-name/seed label through the final disconnect save. Includes first-save labeling and refreshed slot lookup from 1.0.0.1. Previously lost or unlabeled characters still require separate recovery. Crash/rejoin needs a real client test. |
| 133 | Validates join addresses and port ranges, reports a failed socket bind, and stops hosting before attempting to connect to a failed listener. Voice-port failure can leave gameplay running. The reporter's intermittent LAN failure is still unconfirmed. |
| 117, 127 | Includes reliable ordered clothing updates from 1.0.0.1. Check clothing on rejoin and region changes with a guest. |
| 112, 124 | Rest uses the selected duration and tracks the server clock. Full-rest wakeup and manual cancellation still apply. Reading participates in the shared readiness vote and preserves fractional progress when the speed changes. Mixed sleep/read sessions need a two-player test. |
| 118 | Sandbox fatigue uses the game's native positive fatigue gain. Other modes keep their existing multiplier. Loot density and reports of unlimited sprint remain unverified. |
| 121, 129 | Inactive spawners retain owned, bleeding and recently encountered wildlife. Weighted groups activate the selected region and respect their reroll interval. The controlling copy of an animal no longer has its HP forced to zero on stun. These fixes address specific causes; the overall wolf population and lethal hits still need gameplay tests. |
| 109, 111, 119, 128 | Settled local torches, flares and stones are sent as drops even if released without a throw. Corrected fresh/burning timer checks, burning torch mesh selection and the condition sent for throws. Remote projectile visuals avoid sending a second drop. Lantern illumination and lighting one torch from another remain unconfirmed. |
| 110, 115, 116 | Screen brightness, dark interiors and the progress overlay need renderer-level reproduction; still open. |
| 122, 123 | Carcass harvesting and snares still need synchronized gameplay state. In this beta the server explicitly removes a dead animal. Enabling a client harvest control alone would leave players with inconsistent resources. |
| 114, 125, 126 | Startup cougar behavior, frostbite recovery and mismatched prepper caches need paired game evidence. Still open. |
| 120 | The optional postbuild.cmd is no longer required. To compile, place ModSettings.dll in dependencies/ and run dotnet build SkyCoopClient/SkyCoopClient.csproj -c Release. NuGet restores the project references. The game also needs the separate voice and networking runtime libraries used by the original beta. |
| 27, 59, 62, 68, 69, 70, 73, 75, 76, 82, 86, 90, 92, 93, 95, 96, 97, 100, 101 | These predate the Reborn public beta and include legacy gameplay reports, launcher issues and documentation requests. They have no independent fix claim in this build. |

Run the isolated checks on Windows with dotnet run --project Checks/Checks.csproj -c Release. The included source patch applies to RebornV1 (d141b5e). Upstream copyright and license are in LICENSE.
