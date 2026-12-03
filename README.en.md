<p align="center"><img src="docs/images/palico-companion.gif" alt="Palico Companion" width="240"></p>

<h1 align="center">Palico Companion</h1>

<p align="center">A tModLoader companion mod inspired by Monster Hunter's Felynes.</p>

<p align="center"><a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3824240391">Steam Workshop</a> · <a href="README.md">简体中文</a> · <a href="https://github.com/lbnandy/palico-companion/issues">Report an issue</a></p>

## Adventure together

- **Combat and support.** Give your Palico a weapon and fight side by side. Support gear can heal, shield, clear debuffs, throw pot bombs or send your Palico charging into a group with a Giga Barrel Bomb. When you're hurt, it can bring you nearby Hearts, too.
- **Gathering and exploring.** Your Palico can mine ore, chop and replant trees, tend herbs, fish, catch critters and collect items. It can also light up dark areas and point out nearby chests and Life Crystals.
- **Your own Palico.** Choose a name, outfit color and dye. Your Palico chats with you and reacts with emotes. Dialogue appears overhead by default, with chat fallback when off-screen; you can also choose overhead only, chat only, or both. You can pet it, feed it or fly it as a kite, too.

**Vanity and mounts**: The mod adds the Lance Gunn vanity set and a Pup R. mount. When you mount up, your Palico follows on a mount of its own. Pup R. can double jump and pounce into enemies.

![Ride with your Palico](docs/images/palamute-ride.gif)

The Zoologist sells the Palamute Saddle after the Eater of Worlds or Brain of Cthulhu. The Clothier sells the Lance Gunn outfit after Skeletron.

## Equipment and inventory

Choose between two attribute modes:

- **Player-stat inheritance**: Use the owner's stats without preparing a separate set of armor and accessories.
- **Independent equipment**: Equip your Palico with its own armor and accessories to gain their stats and effects.

Switch modes in **Companion abilities**; equipped items are kept.

Save multiple loadouts and switch between them. Your Palico can equip a main weapon, a minion staff and a sentry staff at the same time. After summoning its minions and placing its sentries, it switches back to its main weapon. Favorited gear can be shared across loadouts.

Unused main weapons are carried on the back or waist and move with your Palico. You can turn this off in the appearance settings.

Craft a backpack upgrade at the Palico Workbench to go from 24 slots to 36. In Hardmode, a second upgrade brings it to 48.

Your Palico has its own backpack for supplies and loot. Favorited items remain usable and stay in its backpack when you retrieve everything else. Give it access to selected chests, and it can put items away alongside others of the same type and restock its supplies.

![Base 24-slot backpack with separate ammo and potion slots](docs/images/04-equipment-independent-en.png)

## Installation and first steps

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3824240391), enable the mod and enter a world to meet your Palico. Requires **tModLoader 1.4.4**. Supports English, Simplified Chinese, single-player and multiplayer, including existing characters and worlds.

By default, `P` opens the panel, `K` recalls your Palico, and holding `V` while left-clicking assigns a work target. Rebind these in the game's control settings.

You can also bind a key to stow or call out your Palico. The panel supports gamepad controls, and clicking its sword button cycles through proactive, assist and passive modes. Passive mode keeps work, pickup and healing available.

Select **Stay here** at the bottom of the panel to have your Palico fight, pick up items or fish nearby. Select **Follow me** or recall your Palico to bring it back.

Craft and upgrade your Palico's work and support gear with collected materials. The in-game Palico Guide covers recipes, uses and upgrades.

![Palico Guide](docs/images/05-guide-en-compact.png)

## Customize your Palico’s abilities

Both attribute modes support three strength presets in **Companion abilities**: choose **Support** if you want to take the lead in combat, **Standard** to fight side by side, or **Strong** if you want to take it easy and let your Palico carry you. Standard is the default.

You can adjust damage, attack speed, health, targeting range, dodging, combat and follow speeds, work speed, and fishing speed. Targeting range does not change a weapon's own reach.

**Player-stat inheritance:** Your Palico inherits bonuses for its weapon's damage class, adjustable from 0% to 100%. Armor and accessory trigger effects are not copied. It also inherits 50% of the owner's standard bonus health regeneration by default; set this to 0 to keep only its own regeneration. Recovery after taking damage uses a separate timer.

**Independent equipment:** Defense, combat bonuses and equipment-based regeneration come from the Palico's own armor and accessories. Base life and mana still follow the owner's permanent upgrades.

Open **Stats** in the panel to see current values. See the [compatibility notes](docs/COMPATIBILITY.md#english) for inheritance rules and supported mod equipment.

You can also set how much extra health bosses get when a Palico joins the fight. This is off by default.

In multiplayer, each player chooses their own attribute mode. The host or server administrator manages shared settings such as strength multipliers.

## Optional integrations

- [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072): Your Palico can use special attacks on supported weapons and has dialogue for Calamity biomes and bosses.
- [Magic Storage](https://steamcommunity.com/sharedfiles/filedetails/?id=2563309347): Give your Palico access to storage so it can put items away and restock supplies.
- [Quality of Terraria](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634): Your Palico can mine ore veins and use unlimited ammo.
- [Thorium](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416): Your Palico can play Bard instruments to buff the party. You and your Palico can also heal each other with Healer weapons.
- [Secrets Of The Shadows](https://steamcommunity.com/sharedfiles/filedetails/?id=2843112914): Your Palico uses its own void meter when wielding void weapons.
- [Homeward Journey](https://steamcommunity.com/sharedfiles/filedetails/?id=2930931197): Equip your Palico with a mechanical backpack and claws in independent equipment mode to take its sentries along.

See [compatibility notes](docs/COMPATIBILITY.md#english) for weapon support and known limits.

## AI dialogue (Beta)

Your Palico has a memory of its own. It remembers what you’ve talked about and things you’ve done together. It can check your backpack for missing crafting materials, recommend weapons for your gear and world progress, and look things up on the official Wiki.

Through chat, you can direct your Palico in combat or at work, ask it to pass you an item or have it lead you back to a place you’ve found. With situational dialogue enabled, it occasionally has something to say when you pet it or defeat a boss together.

AI dialogue requires your own API key. Enable it in the mod settings, enter your key and choose a model. On Windows, you can save the key in the settings. On macOS and Linux, set the `PALICO_LLM_API_KEY` environment variable.

In multiplayer, select Chat in the Palico panel or press J to switch chat targets. You can also ask your Palico to change loadouts or use an equipped support skill.

## Feedback and development

When [reporting a bug](https://github.com/lbnandy/palico-companion/issues), please include your game and mod versions, which other mods you're using, whether you're playing solo or in multiplayer, how to reproduce the problem, and the log from that session. For weapon problems, include the weapon's name. A screenshot helps with visual issues.

[Building and development](docs/DEVELOPMENT.md#english) · [Contributing](CONTRIBUTING.md#english) · [Changelog](CHANGELOG.md) · [Third-party licenses](ThirdParty/README.md)

Created by [LBN](https://github.com/lbnandy). Code and text documentation use the [MIT License](LICENSE). Artwork is excluded from MIT; see the [artwork license](ART_LICENSE.txt). Third-party content retains its own licenses.
