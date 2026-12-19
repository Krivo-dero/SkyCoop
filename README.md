# Sky Co-op Crew 1.1.1 for Steam 2.61

Crew 1.1.1 removes the red Sky Co-op version label during multiplayer. On Crew 1.1.0, choose **Update & Restart** at the main menu or use **Multiplayer > Check for Updates**.

[Get the Windows update or full pack](https://github.com/Krivo-dero/SkyCoop/releases/tag/v1.1.1). For manual installation, exit the game, back up the two SkyCoop DLLs and extract the ZIP next to tld.exe. Existing Crew 1.0.2 players need the Update ZIP once. Keep both Mods and SkyCoopUpdater. The Full ZIP includes the dependencies for a clean install.

## Updates and patch notes

The main menu checks for a signed GitHub release. Choose Update & Restart to download it or Later to continue. Multiplayer > Check for Updates runs the check again. Patch notes appear once per version and can be reviewed by checking again when current. If GitHub is unavailable, verified game versions remain playable. The first release supports game 2.61 and the public2 network protocol. Older public2 servers that omit a protocol number are treated as protocol 2.

The helper verifies the ECDSA signature and SHA-256, accepts only the two mod DLLs and versioned updater files, backs up the old pair under SkyCoopUpdater/backups, and restarts through Steam. If the new game exits before reaching the menu, the helper restores the previous pair. It never force-closes a running game. Steam, MelonLoader, assets and other dependencies are separate. If a game update prevents the menu or mod loader from starting, manual repair may still be necessary.

## Preparing a release

Update both assembly versions, CrewUpdates.Notes, the updater project version and any supported game or protocol changes. Build SkyCoopClient and CrewUpdater in Release. On the original signing account run CrewUpdater/Package.ps1 -Out with an empty output directory. Run dotnet run --project CrewUpdaterTests -c Release -- followed by the absolute output directory. Upload the generated ZIP, crew.json and crew.json.sig together as assets of the matching vX.Y.Z latest release. Keep private signing material out of the repo. Losing the signing key requires a manually distributed trust update.

## Playing together

On a compatible Sandbox host, one hour of bed rest takes 15 real seconds. Friends can keep playing at normal speed. Eight safe hours restore up to 80% of the condition missing when rest began. Freezing, starvation and dehydration prevent healing during the affected time. Older hosts retain their group rules.

For a local build, put ModSettings.dll in dependencies/ and run `dotnet build SkyCoopClient -c Release`. Run `dotnet run --project Checks -c Release` on Windows for the regression suite. The Windows pack contains no dedicated service or private dashboard.

## Upstream project

# Game Version Compatibility

| Branch | Game Versions | Status |
|--------|--------------|--------|
| [Reborn](https://github.com/Filigrani/SkyCoop/tree/Reborn) | 2.60+ | Playable |
| [BeforeTFTFT](https://github.com/Filigrani/SkyCoop/tree/BeforeTFTFT) | 2.01 – 2.02 | Legacy Version |
| [main](https://github.com/Filigrani/SkyCoop/tree/main) | — | Legacy codebase (abandoned) |

> For setup help, join the [Discord](https://discord.gg/ydmufU2HHj).

# SkyCoop Reborn

**Sky Co-op Reborn** is multiplayer mod for [The Long Dark](https://store.steampowered.com/app/305620) game, that powered by [Melon Loader](https://github.com/LavaGang/MelonLoader) by [Lava Gang](https://github.com/LavaGang).

Reborn is not just updated versions of the mod from 2.02 versions of the game but writen by hand from ground up entirely new mod, to support newest versions of the game [The Long Dark](https://store.steampowered.com/app/305620), and latest [Melon Loader](https://github.com/LavaGang/MelonLoader) version.

# FAQ

- Q. **Is reborn made by same team as old mod?**
	A. Yes

- Q. **Is it AI slop?**
	A. No, mod is written by hand, almost 2 years of work of uneployeed labour was put in to it, you can look at [commits](https://github.com/Filigrani/SkyCoop/commits/Reborn/) to see history of our changes and obserer how reborn step-by-step end up being the modification it is today.

- Q. **Reborn supports DLCs?**
	A. Mod suppots playing simultaneously with players who don't have any DLCs, and with owners of Tales From The Far Territory and Iron Road, in any combinations. However, not all the conent of this DLCs is currently 100% synced.

- Q. **Is it 100% complete?**
	A. No, however major part of the work has already been done. Full list of features will be listed soon.

More FAQ in our [Discord](https://discord.gg/ydmufU2HHj).

We don't own [The Long Dark](https://store.steampowered.com/app/305620)! [The Long Dark](https://store.steampowered.com/app/305620) belong to [Hinterland Studio Inc](https://hinterlandgames.com/).
