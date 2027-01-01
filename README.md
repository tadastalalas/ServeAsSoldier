# Serve as Soldier

A mod for Mount & Blade II: Bannerlord. Enlist in a lord's party as a common soldier: march with him, fight in his battle line, and earn your pay, your gear and his trust. Rise from Private to Champion, then retire with honour, become a vassal, or desert.

Original mod by LL Muse, continued by Sly, now maintained by TadasTheLithuanian.

- **Download:** [Nexus Mods](https://www.nexusmods.com/mountandblade2bannerlord/mods/3242)
- **Game version:** 1.5.8
- **Required:** [Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006) 2.4.3 or newer
- **Optional:** War Sails, for service at sea; [Mod Configuration Menu](https://www.nexusmods.com/mountandblade2bannerlord/mods/612), for changing the settings in game
- **For other mods:** [API](Docs/PublicApi.md)

## Features

All features are described on the [Nexus page](https://www.nexusmods.com/mountandblade2bannerlord/mods/3242).

## Building

The build reads the game version from a file one folder above this one. Create `supported-game-versions.txt` there with the line `v1.5.8`, then run:

```
dotnet build ServeAsSoldier.csproj -c Release
```

## License

[MIT](_Module/LICENSE.txt)
