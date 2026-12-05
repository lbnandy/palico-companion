<p align="center"><img src="docs/images/palico-companion.gif" alt="Palico Companion" width="240"></p>

# Palico Companion

A Terraria companion mod inspired by the Felynes of Monster Hunter. Your palico fights, mines, fishes, and sorts items alongside you. It has its own backpack and loadouts, and can inherit your stats or wear armor and accessories of its own. Supports single-player and multiplayer.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3824240391) · [GitHub releases](https://github.com/lbnandy/palico-companion/releases) · [Changelog](CHANGELOG.md) · [简体中文](README.md)

## Getting started

Enable the mod in tModLoader. By default, press `P` to open the palico panel and `K` to recall your palico. The in-game guide covers loadouts, support gadgets, and where to get the Palamute Saddle and Lance Gunn vanity set.

**AI chat (Beta)** lets your palico remember conversations, look things up on the wiki, and offer advice based on your gear and world progress. You can also ask it to hand you an item or change what it's doing. To use chat, get an API key from your AI provider, enable chat in the mod settings, and select a model. On Windows, enter the key in the settings. On macOS and Linux, set the `PALICO_LLM_API_KEY` environment variable.

## Building from source

Use tModLoader 1.4.4 and .NET 8. From tModLoader's mod sources folder, clone the repository under its internal mod name, install the dependencies listed in the [development guide](docs/DEVELOPMENT.md#english), and choose **Build + Reload** in tModLoader.

```sh
git clone https://github.com/lbnandy/palico-companion.git PalicoCompanion
```

The [development guide](docs/DEVELOPMENT.md#english) also covers command-line builds. See [compatibility notes](docs/COMPATIBILITY.md) for weapon behavior, mod integrations, and known limitations. To contribute a change, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Feedback and licensing

Please [open an issue](https://github.com/lbnandy/palico-companion/issues) with your mod version, whether you were playing solo or in multiplayer, steps to reproduce, and the log from that session. If it only happens with certain gear or mods enabled, include their names.

Code and written documentation are licensed under [MIT](LICENSE). See the separate terms for [artwork](ART_LICENSE.txt) and [third-party content](ThirdParty/README.md).
