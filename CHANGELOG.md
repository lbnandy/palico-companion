# Changelog

## 1.3.4 — 2026-12-27

### 简体中文

- 修复与旅人归途同用时，呆猫击中敌怪或 Boss 后可能导致目标直接消失的问题。
- 适配 Lag Remover，避免呆猫的射弹因距离判定错误被提前清除。
- 修复呆猫使用「猫猫的誓约魔剑（独立版）」系列武器时只朝一个方向攻击的问题。
- 修复呆猫使用 Lunar Veil 双生剑时，切换形态后攻击方式不变的问题。
- 改进 AI 对话与 LM Studio 等本地模型服务的兼容性，支持要求使用 JSON Schema 的服务。

### English

- Fixed an issue with Homeward Journey that could cause enemies and bosses to disappear when hit by a palico.
- Fixed an issue with Lag Remover that could remove a palico's projectiles too early due to an incorrect distance check.
- Fixed palicos attacking in only one direction with weapons from the standalone MaomaoOathblades mod.
- Fixed palicos using the same attack after switching weapon forms with Ish N Yire from Lunar Veil.
- Improved AI dialogue compatibility with LM Studio and other local servers that require JSON Schema.

## 1.3.3 — 2026-12-23

### 简体中文

- 新增呆猫招募券。击败世界吞噬怪或克苏鲁之脑后，可在呆猫工作台制作，使用后永久招募第二只呆猫。
- 两只呆猫的装备、背包和成长各自独立，可分别设置行为和属性模式。点击头像切换指挥对象，挖矿时两只呆猫会分工。
- 联机默认每人同时带一只呆猫，房主可在「呆猫能力」中允许每人同时带两只。
- 修复呆猫使用代达罗斯风暴弓等武器时，连续攻击中出现额外停顿的问题。
- 改进呆猫使用 Lunar Veil（Stellamod）的盾、钉、法球和蓄力武器时的攻击表现。
- 修复与法狗之魂 2.0 同用时呆猫挥剑可能导致的崩溃，并修复部分剑、矛和召唤飞剑在联机时的攻击与同步问题。
- 适配 Inventory Drag，可按住 Shift 拖动取出呆猫背包里的物品，避免拖动时误删物品。

### English

- After defeating the Eater of Worlds or Brain of Cthulhu, craft a Palico Recruitment Voucher at the Palico Workbench to permanently recruit a second palico.
- Each palico has its own gear, inventory and progress. You can set their behavior and stat modes separately. Click a portrait to switch who you command. Both palicos can split the work when mining.
- Multiplayer defaults to one active palico per player. The host can allow two per player in the palico settings.
- Fixed extra pauses between attacks with the Daedalus Stormbow and other weapons.
- Improved how palicos use shields, nails, orbs and charged weapons from Lunar Veil (Stellamod).
- Fixed a crash when palicos swung swords with Fargo's Souls 2.0, along with multiplayer issues affecting swords, spears and the sword summoned by the Ancient Hallow Enchantment.
- Added Inventory Drag support. Hold Shift and drag to take items from your palico's inventory without accidentally trashing them.

## 1.3.2 — 2026-12-21

### 简体中文

- 呆猫的每秒伤害单独显示在玩家下方，弹幕、仆从和哨兵造成的伤害也计入呆猫，不再重复计入玩家。
- 可以给呆猫投喂蜂蜜瓶、蜂蜜鱼、蘑菇和蛋酒，喂蜂蜜瓶还有专属台词。
- 开启增益共享后，呆猫也能享受篝火、红心灯笼和星星瓶的效果，包括更好的体验提供的便携增益。
- 给呆猫改名后，AI 对话中发给它的消息也会显示新名字。
- 适配法狗之魂 2.0，修复同时启用时的加载报错。
- 适配灾厄大修的大比目鱼技能、SHPC 模块和鬼伞符咒。
- 适配 Complete I-Frame Remover，呆猫的攻击也会遵循该模组的无敌帧规则。
- 修复与 Oxygen 同用时，呆猫在屏幕外反复消失、重召和攻击异常的问题。
- 修复呆猫使用会减少仆从栏位的主武器时反复召唤、消耗法力的问题。
- 修复呆猫被旅人归途的永落鲸击倒时可能导致联机掉线的问题。
- 修正呆猫使用灾厄月光弓时的瞄准偏差。
- 修复其他模组替换原版贴图时，大桶爆弹贴图可能加载失败的问题。
- 修复部分光照模式下低分辨率时呆猫显示模糊的问题。

### English

- Your palico's DPS now appears below yours. Its projectiles, minions and sentries count toward its DPS instead of yours.
- You can now feed your palico Bottled Honey, Honeyfin, Mushrooms and Eggnog. Bottled Honey comes with new dialogue.
- Buff sharing now includes Campfires, Heart Lanterns and the Star in a Bottle, including portable buffs from Quality of Terraria.
- Messages you send in AI chat now use your palico's custom name.
- Added support for Fargo's Souls 2.0 and fixed a loading error when both mods were enabled.
- Added support for Calamity Overhaul's Halibut skills, SHPC modules and Kikasa talismans.
- Palico attacks now follow Complete I-Frame Remover's immunity rules.
- Fixed palicos repeatedly disappearing, respawning and failing to attack properly offscreen with Oxygen enabled.
- Fixed repeated summoning and mana drain when a palico's main weapon reduces minion capacity.
- Fixed a multiplayer disconnect that could occur when a palico was knocked out by the World's End Everlasting Falling Whale in Homeward Journey.
- Improved aim with Calamity's Lunarian Bow.
- Fixed a loading error with Giga Barrel Bomb textures when other mods replaced vanilla textures.
- Fixed blurry palico sprites at low resolutions in some lighting modes.

## 1.3.1 — 2026-12-05

### 简体中文

- 新增独立的「坐骑与时装」指南页签，可查看呆狗鞍和猎仁时装的获取方式，也可以在 AI 对话里问呆猫。
- 通过 AI 对话索要物品时，呆猫会面向你递出物品，收到时会显示拾取提示。
- 调整呆猫骑乘时头顶台词和表情的位置。
- 适配 Fervent Arms，解决给呆猫穿上防具后反复出现召回特效、无法行动的问题。
- 适配 Overhauled Item Animations，解决专用服务器上看不见呆猫的问题。
- 减少呆猫使用武器和钓鱼时的临时内存分配。

### English

- Added a Mounts and Vanity tab to the Palico Guide with unlock details for the Palamute Saddle and Lance Gunn set. You can also ask your palico about them in AI chat.
- When you ask for an item in AI chat, your palico turns to hand it to you and a pickup notification shows what you received.
- Adjusted overhead dialogue and emote positions while your palico is riding.
- Added compatibility with Fervent Arms to prevent repeated recall effects and a loss of actions when your palico wears armor.
- Added compatibility with Overhauled Item Animations so your palico stays visible on dedicated servers.
- Reduced temporary memory allocations when your palico uses weapons or fishes.

## 1.3

### 简体中文

- 新增呆狗坐骑和猎仁时装。呆狗能二段跳和扑击，玩家骑行时呆猫也会骑上自己的呆狗。
- 新增可选的 AI 对话（Beta）。呆猫可以记住对话、根据装备和世界进度给建议、查官方 Wiki，也能按聊天指令行动或递东西。
- 修复与 Vacuum Bags 同用时，呆猫在专服共享增益或喝血药后消失、无法重新叫出的问题。

### English

- Added the Palamute mount and the Lance Gunn vanity set. The Palamute can double jump and pounce, and your palico can ride alongside you.
- Added optional AI chat (beta). Your palico can remember conversations, suggest gear for your stage of the game, look things up on the official Wiki, follow orders and hand you items.
- Fixed palicos disappearing on dedicated servers with Vacuum Bags when sharing buffs or drinking a healing potion.

## 1.2.18 — 2026-11-26

### 简体中文

- 修复联机从魔法存储连续取物时界面闪烁、反复报错的问题。
- 修复联机领取呆猫的物品或钱币时异常退出，重连后可能无法操作物品栏的问题。
- 调整呆猫的星尘守卫绘制顺序，避免守卫遮住呆猫。

### English

- Fixed flickering and repeated errors when withdrawing items from Magic Storage in multiplayer.
- Fixed the inventory becoming unresponsive after reconnecting if the game closed unexpectedly during an item or coin transfer from the palico.
- Adjusted the draw order of the palico’s Stardust Guardian so it no longer covers the palico.

## 1.2.17 — 2026-11-25

### 简体中文

- 修复联机时呆猫被反复重新生成后，服务器可能持续占用更多内存的问题。

### English

- Fixed a server memory leak that could occur when a palico was repeatedly respawned in multiplayer.

## 1.2.16 — 2026-11-25

### 简体中文

- 支持 Ore Excavator 连锁挖矿，沿用其矿物白名单和连锁上限。
- 改善跟随时的转身：原地转身瞄准呆猫时，它不会绕到身后，移动中掉头时，它会等你经过再跟上。
- 修复雄祖之护等灾厄真近战武器在敌人还没进入攻击范围时提前空挥的问题。
- 修复联机时部分武器缺少命中音效或挥动音效的问题，避免同一声音重复播放。

### English

- Added Ore Excavator support. Palico follows its ore whitelist and excavation limit.
- Improved following when you turn. Palico no longer circles behind you when you turn in place to aim at it, and lets you pass when you reverse direction.
- Fixed Palico swinging certain Calamity true melee weapons, such as Grand Dad, before enemies came within reach.
- Fixed missing hit and swing sounds for some weapons in multiplayer and prevented duplicate playback.

## 1.2.15 — 2026-11-20

### 简体中文

- 改善呆猫使用鞭子时的站位，目标在攻击范围内时减少不必要的贴近。
- 修复呆猫与 Terraria Origins 同时启用时可能导致模组加载失败的问题。

### English

- Improved Palico’s positioning with whips so it keeps its distance when the target is already within reach.
- Fixed a loading failure that could occur when Palico Companion and Terraria Origins were enabled together.

## 1.2.14 — 2026-11-17

### 简体中文

- 新增 4 个弹药格、1 个血药格和 1 个蓝药格，与背包同页显示，不占背包容量。
- 专属格沿用拾取、取用和补货逻辑；整理和全部取回保留其中的补给，钱币按原版规则收纳。
- 箱子和魔法存储补货优先选择恢复量更高的药水；喝血药兼顾恢复量和当前缺血，保留原有冷却。
- 修复玩家与呆猫整理高亮互相干扰、呆猫格子高亮错位的问题。
- 新增哨兵武器栏，可与主武器、仆从武器同时配装，保留原有召唤上限。
- 支持旅人归途机械背包：手动装卸机械爪，沿用原模组的装配规则和效果，使用可拖动的独立装配窗口。
- 满载机械爪保留携带的哨兵；普通地面哨兵只在战斗需要时补放，修复鬼爪等放置时因转身抓取失败的问题。
- 修复呆猫面板顶部部分空白无法拖动的问题。
- 修复金属反光染料在头像中的光照方向随主人转身错误翻转的问题。
- 修复与 CIVE 同用时反复提示、攻击失败的问题，沿用主人的武器分组和连招配置，并支持联机。

### English

- Added four ammunition slots, one healing-potion slot and one mana-potion slot on the backpack page without reducing backpack capacity.
- Dedicated supplies reuse pickup, consumption and restocking. Sort and Take All preserve these reserves; coins follow native inventory rules.
- Chest and Magic Storage restocking prefer stronger potions. Healing considers restoration and missing health while preserving existing cooldowns.
- Fixed sorting highlights leaking between the player and companion inventories and appearing on the wrong companion slots.
- Added a dedicated sentry weapon slot alongside the main and minion weapon slots, preserving existing summon limits.
- Added Homeward Journey mechanical backpack support with manual claw installation, native placement rules and effects, and a separate draggable assembly window.
- Full claws retain carried sentries. Ground sentries are replaced only when combat requires it. Fixed turning during placement preventing claws, including Ghost Claws, from grabbing sentries.
- Fixed part of the companion panel header not supporting dragging.
- Fixed reflective dye lighting on portraits incorrectly flipping when the owner turns.
- Fixed repeated CIVE prompts and failed companion attacks. Companions reuse the owner's weapon groups and sequences, including multiplayer support.

## 1.2.13 — 2026-11-17

### 简体中文

- 呆猫与玩家现在可以通过圣骑士护盾、升级品及沿用同机制的模组饰品互相分摊伤害，沿用原有效果和生效条件。
- 修复炼金 NPC Lite 组合药剂的部分增益未共享给呆猫的问题，支持玩家背包及“更好的体验”药水袋来源。
- 修复呆猫击杀敌人未正常累计旗帜计数的问题，近战、远程和召唤物击杀均可正常累计。
- 修复钥匙剑等近战武器一轮攻击异常重复命中的问题，保留原有伤害、攻速和弹幕效果。
- 修复呆猫活动时，魔法存储刷新合成配方可能报错、无法正常制作的问题。

### English

- Players and companions can now share damage through the Paladin's Shield, its upgrades and modded accessories using the same effect, preserving their native effects and activation conditions.
- Fixed some AlchemistNPC Lite combination-potion benefits not being shared with companions, including sources in the player's inventory and Quality of Terraria potion bag.
- Fixed companion kills failing to count toward enemy banners. Melee, ranged and minion kills now contribute normally.
- Fixed abnormal repeated hits during a melee attack with weapons such as the Keybrand, preserving existing damage, attack speed and projectile effects.
- Fixed errors when Magic Storage refreshes crafting recipes while a companion is active, which could interrupt crafting.

## 1.2.12 — 2026-11-16

### 简体中文

- 新增两档呆猫背包扩容：24→36→48 格，均在同一页显示，并加入专用图标与指南说明。
- 新增攻击速度倍率和状态栏缩放设置；伤害倍率最低可调至 1%，索敌范围最低可调至 25%。
- 完善摸摸时的人物与呆猫动作，取消摸摸动作冷却，可连续点击或按住摸摸。
- 打开箱子时优先保留箱子交互，避免右键误打开呆猫背包而打断整理。
- 修复呆猫使用魔法武器自动补蓝时，可能导致玩家部分配方暂时无法合成的问题。
- 呆猫不再承受饥荒联动世界的饥饿效果；喂食原有效果保留。
- 修复普通减益在呆猫倒地后残留，导致复活后连续中毒倒地的问题。
- 呆猫免受自己投出的火箭、手雷等爆炸物误伤，修复异常死亡提示和刷墓碑问题；武器主动耗血机制保留。
- 修复普通火把在部分照明环境下反复拿出、收起的问题。
- 修复灾劫异宇星凝召唤套装特效可能导致崩溃的问题。
- 适配灾厄的灾劫之尖啸、气功念珠团队增益，单人主人也能获得呆猫提供的原有效果。
- 修复灾厄大修鬼槊蓄满后不投出、鬼伞的小鬼数量未正确反映呆猫召唤位的问题。
- 按获取阶段调整伙伴道具稀有度，并补齐新增设置的图标。

### English

- Added two companion backpack upgrades, from 24 to 36 and then 48 slots, with a single-page layout, dedicated icons and guide entries.
- Added attack-speed and status-bar scale settings. Damage can now be reduced to 1%, and targeting range to 25%.
- Improved player and companion petting animations. Removed the petting action cooldown; repeated clicks and holding the button are supported.
- Prioritized chest interactions while a chest is open, preventing accidental companion inventory opening from interrupting item management.
- Fixed companion automatic mana recovery sometimes making player crafting recipes temporarily unavailable.
- Removed hunger penalties from the companion in Don't Starve crossover worlds while preserving feeding benefits.
- Fixed ordinary debuffs surviving companion defeat and causing repeated poison-related defeats after revival.
- Prevented companion self-damage from its own rockets, grenades and similar explosives, fixing incorrect death messages and gravestone spam. Deliberate weapon life costs remain unchanged.
- Fixed repeated torch drawing and stowing under certain lighting conditions.
- Fixed a crash involving Catalyst's Intergelactic summoner armor effects.
- Added support for Calamity's Affliction and Trinket of Chi team effects, including sharing their native benefits with the owner in singleplayer.
- Fixed Calamity Overhaul's Erlanglaive failing to release after charging and Kikasa's canopy ghosts displaying the wrong companion minion capacity.
- Adjusted companion item rarity to match progression and added icons for the new settings.

## 1.2.11 — 2026-11-14

### 简体中文

- 新增钓鱼快捷按钮，可切换自动、协同、关闭；协同模式下跟着玩家钓鱼。
- 原地形开关改为自动、协同、关闭三档；协同模式只响应玩家的挖掘、砍树和铺设，不主动找活干。
- 修复部分火把绘制异常导致呆猫反复闪回的问题。
- 修复玩家站在崖边时，呆猫反复掉下去、飞回来的问题。
- 改善近战空挥、短武器打不到贴地小怪，以及隔着障碍物无效攻击的问题。
- 优化远程跟随和战斗归队，减少不必要的后退及被敌人挡住后无法归队的情况。
- 修复鬼妖村正中断后无法造成伤害、攻击距离判断不准和背负动画乱动的问题。
- 修复日耀盾没有跟随呆猫自身朝向的问题。
- 补上魔锤、彩虹喵刀的弹道补偿；精金投斧等已适配的抛物线武器够不到时，会靠近再攻击。
- 修复魔锤联机连击引用错误，以及虚空召唤噬渊鞭挞的特效位置和幻影召唤问题。

### English

- Added a fishing shortcut button with Automatic, Cooperative and Off modes; cooperative fishing follows the owner's fishing activity.
- Expanded the existing terrain toggle into Automatic, Cooperative and Off modes; cooperative work responds to the owner's digging, tree cutting and building instead of starting tasks on its own.
- Fixed repeated companion respawns caused by missing torch flame textures.
- Fixed repeated falling and flying back when following an owner at a cliff edge.
- Improved melee reach, short weapons against small ground enemies, and attacks blocked by terrain.
- Improved ranged following and combat regrouping, reducing unnecessary retreating and cases where enemies prevented the companion from returning.
- Fixed Murasama's interrupted attacks, reach estimation and animated stowed appearance.
- Fixed the Solar Shield facing the owner's direction instead of the companion's.
- Added ballistic compensation for Triactis' True Paladinian Mage-Hammer of Might and Meowmere; supported ballistic weapons such as the Adamantite Throwing Axe approach when their current position cannot reach the target.
- Fixed multiplayer Triactis hammer combo links, and Call of Void Ystralyn effects and phantom summoning.

## 1.2.10 — 2026-11-13

### 简体中文

- 呆猫台词新增自动、仅头顶、仅聊天栏、两处显示四种模式，默认自动；离屏或文字显示不全时补到聊天栏，同一句只补一次。
- 头顶台词会为表情气泡留出空间，联机时仍仅主人可见。
- 修复联机时呆猫佩戴灾厄钨钢电池导致召唤物消失、反复补召并消耗魔力的问题，保留召唤伤害加成及客户端特效。

### English

- Added Automatic, Overhead only, Chat only, and Both dialogue display modes. Automatic is the default and adds a line to chat once if the companion is off-screen or the full text cannot fit.
- Overhead dialogue leaves room for emotes and remains private to the owner in multiplayer.
- Fixed companion minions disappearing and being repeatedly resummoned at a mana cost when wearing Calamity's Wulfrum Battery in multiplayer. Summon damage bonuses and client visuals are preserved.

## 1.2.9 — 2026-11-12

### 简体中文

- 修复与额外饰品栏模组同用时，拿着饰品移到呆猫栏位会导致部分界面消失、无法装备的问题。
- 修复 Accessories+ 的专用栏限制导致呆猫无法装备翅膀、靴子、盾牌及永恒之魂等饰品的问题。
- 修复联机更换装备时，面板上的工作／攻击按钮闪烁的问题。

### English

- Fixed parts of the companion panel disappearing and accessories becoming impossible to equip when hovering a held accessory over slots with extra accessory-slot mods enabled.
- Fixed Accessories+ dedicated-slot restrictions preventing the companion from equipping wings, boots, shields, and accessories such as the Soul of Eternity.
- Fixed the work and combat buttons flickering when changing equipment in multiplayer.

## 1.2.8 — 2026-11-11

### 简体中文

- 呆猫现在可以自动开门，通过后会在周围无人挡门时关门；关闭环境改动后不会开关门。
- 修复关闭自动暂停、打开背包时，部分模组可能导致呆猫反复传送、无法攻击或召唤的问题。
- 修复与 Use Duplicated Accessories 同开时，呆猫只有第一个饰品栏能装备的问题。
- 修复与灾熵遗产同开时呆猫无法正常攻击的兼容问题。
- 修复与幻想时间同开时，呆猫弹幕可能引发更新异常、伤害飘字停顿的问题。
- 修复 Low Health Effects 将呆猫受伤误显示为玩家受伤红屏的问题。
- 修复荒漠灾虫等蠕虫 Boss 的额外血量加成，以及部分 Boss 进入战斗后漏加血的问题。
- 补齐福达凝胶等灾厄召唤饰品提供的仆从栏位，正确处理升级饰品的效果。

### English

- The companion can now open doors and close them after passing when the doorway is clear. Disabling environmental changes also disables this behavior.
- Fixed compatibility issues that could cause repeated teleporting or prevent attacks and summoning while the inventory was open with autopause disabled.
- Fixed only the first companion accessory slot accepting items when Use Duplicated Accessories was enabled.
- Fixed companion attacks not working correctly with Calamity Entropy Legacy.
- Fixed companion projectiles causing update errors and stalled damage numbers with Fantasy Time.
- Fixed Low Health Effects showing a player damage flash when the companion was hurt.
- Fixed extra boss health scaling for worms such as the Desert Scourge and for bosses that become hostile after spawning.
- Added missing minion capacity from Calamity summoning accessories such as Voltaic Jelly, with proper handling of upgraded accessories.

## 1.2.7 — 2026-11-11

### 简体中文

- 修复驻守钓鱼仍按主人所在环境决定渔获的问题，改为使用呆猫所在地的群系与深度。
- 修正驻守时部分状态文字仍显示“跟随主人”的问题。
- 修复与灾劫同开时，专用服务器上的增益处理可能导致呆猫异常的问题。
- 修复与 Lan’s Unlimited Pets 同开时重复出现宠物栏的问题。
- 补充天界档支援装备的月后成长：蜜虫的持续治疗随生命上限提高，贯通回旋镖的护甲穿透随世界进度提高。

### English

- Fixed stationed fishing using the owner's environment for catches instead of the companion's local biome and depth.
- Corrected status text that could still show “Following you” while stationed.
- Fixed a Catalyst compatibility issue where buff processing could disrupt the companion on dedicated servers.
- Fixed duplicate pet slots when used with Lan’s Unlimited Pets.
- Extended Celestial support equipment progression: Vigorwasp healing over time scales with maximum health, and Piercing Boomerang armor penetration scales with post-Moon Lord world progression.

## 1.2.6 — 2026-11-10

### 简体中文

- 工作与支援装备扩展为五档成长，新增加固与天界升级，补充月后成长并保留旧存档进度。
- 加快普通召唤武器补齐召唤物的速度，减少复活后的重新召唤等待。
- 调整近战、鞭子的接敌距离及远程跟随站位，改善大范围危险区域的躲避。
- 补齐灾厄潜行的消耗、恢复与联机同步，避免连续触发潜行攻击。
- 适配聚魂圣物，完善相关治疗与自疗判定。
- 狱火环跟随“更好的体验”的透明度设置，并新增只隐藏光环的开关。
- 修复继承模式下部分增益重复增加防御、生命／魔力上限和召唤容量的问题。
- 修复与 Aiko 的世界同开时部分武器无法造成伤害的兼容问题。

### English

- Expanded work and support equipment to five progression tiers, adding Reinforced and Celestial upgrades, post-Moon Lord growth, and migration of existing upgrades.
- Sped up replenishing minions with standard summon weapons, including after recovery.
- Adjusted melee and whip approach distances and ranged combat positioning, and improved avoidance of large hazardous areas.
- Completed Calamity stealth consumption, recovery and multiplayer synchronization to prevent repeated stealth strikes.
- Added support for Ragnarok's healing relic and refined healing and self-healing checks.
- Inferno rings now respect Quality of Terraria's opacity setting, with a separate option to hide only the ring.
- Fixed some buffs applying defense, maximum health/mana and summon capacity bonuses twice in inherited-stat mode.
- Fixed a compatibility issue with Aiko's world that prevented some weapons from dealing damage.

## 1.2.5 — 2026-11-10

### 简体中文

- 修复与东方小祖宗（Ultimate Pet Force）同开时，呆猫在联机中可能消失的问题。
- 独立配装下，挖矿、砍树、建造和钓鱼相关加成改为使用呆猫自身装备的效果。
- 修复卸下护甲后部分套装效果可能残留的问题。
- 补齐冰盾、甲虫护盾和日耀护盾的显示，沿用原版效果与动画。

### English

- Fixed a compatibility issue with Ultimate Pet Force that could make the Palico disappear in multiplayer.
- In independent equipment mode, mining, woodcutting, building, and fishing bonuses now use the Palico's own equipment effects.
- Fixed some armor set effects remaining active after removing armor.
- Added native visuals and animations for ice, beetle, and solar shields.

## 1.2.4 — 2026-11-09

### 简体中文

- 新增驻守／跟随切换，呆猫可留在驻守点附近战斗和工作；召回或收起后恢复跟随。
- 拾取设置新增黑名单、白名单和仅钱币模式。
- 照明可选择关闭、仅手持火把或自动放置火把。
- 饰品栏新增原版可见性开关，随配装保存，并沿用饰品自身的隐藏规则。
- 改善战斗中的跟随和闪避，减少为追随主人而放弃安全位置的情况。
- 补齐呆猫自身负面效果的处理，包括部分法狗战斗环境施加的减益。
- 在安全环境下适配灾厄、更好的体验的复活加速，战斗中仍保留恢复等待。
- 新增部分陷阱、岩浆、反复倒地和再次挑战 Boss 时的情景台词。
- 进一步修复灾厄弹幕延后绘制特效时可能引发的崩溃。

### English

- Added Stay / Follow commands. Your Palico can fight and work near its assigned position; recalling or stowing it restores Follow mode.
- Added pickup blacklist, whitelist, and coins-only modes.
- Added lighting choices: off, hold torches only, or place torches automatically.
- Added native accessory visibility toggles, saved per loadout and respecting each accessory's own hide-visual behavior.
- Improved combat following and evasion to reduce leaving safe positions just to catch up with the owner.
- Completed handling of the Palico's own debuffs, including some Fargo combat-environment penalties.
- Added support for faster recovery from Calamity and Quality of Terraria in safe conditions, while retaining the recovery wait during combat.
- Added situational dialogue for traps, lava, repeated knockouts, and Boss rematches.
- Further fixed crashes caused by deferred drawing of Calamity projectile effects.

## 1.2.3 — 2026-11-09

### 简体中文

- 修复与部分版本的更好的体验、灾厄同开时，因接口差异导致的模组加载失败。
- 修复部分灾厄弹幕特效在特殊绘制路径下可能导致的战斗崩溃。
- 补齐 Koishi 原版武器重做中幻影弓等蓄力弓的松手发射处理，沿用武器自身的蓄力规则。
- 修复部分子弹幕改变伤害类型后，联机额外数据读取异常的问题。

### English

- Fixed mod loading failures caused by API differences in some versions of Quality of Terraria and Calamity.
- Fixed combat crashes caused by certain Calamity projectile effects using alternate rendering paths.
- Added release-to-fire handling for charge bows such as Phantasm in Koishi's vanilla weapon rework, preserving each weapon's native charge rules.
- Fixed multiplayer extra-data read errors when some child projectiles change their damage class after spawning.

## 1.2.2 — 2026-11-09

### 简体中文

- 两种属性模式均可共享常规药水及利器站、弹药箱、水晶球、施法桌、战争桌的增益；修正继承模式中部分属性重复计算的问题。
- 新增减伤继承比例设置，默认 100%，设为 0 可关闭常规减伤继承。
- 修复共享狱火药水时伤害触发过于频繁的问题，并补上呆猫周围的原版火圈显示。
- 补齐共享药水的部分受击效果，以及瑟银灵感、耗竭和药水冷却的更新处理。
- 呆猫使用瑟银吟游诗人武器时，面板改为显示自身灵感；调整属性面板的信息和间距，使其与呆猫面板等高。
- 修复部分模组组合下，异常弹幕数据导致呆猫召唤失败、反复闪光传送的问题，并加固相关钓鱼和弹幕处理。
- 修正部分法狗装备效果可能触发的异常玩家同步，补齐中英文设置及指南说明。

### English

- Both attribute modes can now share ordinary potion buffs and buffs from Sharpening Stations, Ammo Boxes, Crystal Balls, Bewitching Tables and War Tables. Fixed some stat bonuses being applied twice in inheritance mode.
- Added a damage-reduction inheritance setting, defaulting to 100%; set it to 0 to disable ordinary damage-reduction inheritance.
- Fixed shared Inferno Potions dealing damage too frequently and added the native fire-ring visual around the Palico.
- Added missing on-hit effects from shared potions and corrected Thorium inspiration, exhaustion and potion-cooldown updates.
- When using a Thorium bard weapon, the companion panels now show the Palico's own inspiration. Refined the stats layout to match the main panel's height.
- Fixed malformed projectile data in some mod combinations preventing companion summons and causing repeated teleport flashes, with related fishing and projectile handling fixes.
- Fixed unintended player synchronization from some Fargo equipment effects, and updated bilingual settings and guide text.

## 1.2.1 — 2026-11-08

### 简体中文

- 独立配装模式新增共享玩家药水增益的开关，默认开启；同步补齐部分永久资源与恢复升级。
- 能穿透地形的武器现在可以隔墙索敌并攻击，普通武器仍遵守原有阻挡规则。
- 修复部分模组组合下持火把、荧光棒及钓鱼相关的异常，改善联机持物显示。
- 修复岩浆附近可能反复传送的问题，改为利用飞行离开岩浆并寻找安全落点。
- 补齐阿瑞斯外骨骼的自动模块选择，修复联机显示、跟随位置及特斯拉连线同步。
- 调整无限大地等持握近战武器的攻击距离与动作、音效表现。
- 调整背负武器的大小限制和部分携带姿势，减少细长武器被过度缩小的情况。
- 修复部分灾厄及法狗复合饰品效果导致的绘制崩溃，并补齐相关联机效果与持续伤害处理。

### English

- Added a default-on option to share the owner's potion buffs in independent equipment mode, with additional permanent resource and regeneration upgrades.
- Weapons that can pass through terrain can now acquire and attack targets through walls; ordinary weapons retain their obstruction checks.
- Fixed torch, glowstick and fishing issues with some mod combinations, and improved multiplayer held-item presentation.
- Fixed repeated teleporting near lava by using return flight to escape lava and find a safe landing position.
- Added automatic module selection for Ares' Exoskeleton and fixed multiplayer visibility, follow positioning and Tesla arc synchronization.
- Adjusted attack reach, motion and sound for held melee weapons including Earth.
- Adjusted carried-weapon size limits and selected carrying poses to reduce excessive shrinking of thin weapons.
- Fixed rendering crashes from some Calamity and Fargo composite accessory effects, along with related multiplayer effects and damage-over-time handling.

## 1.2 — 2026-11-08

### 简体中文

- 新增独立配装模式，可为呆猫装备护甲和饰品；也可继续选择继承玩家属性，切换模式时保留装备。
- 新增首次见面的属性模式选择、属性面板和套装奖励提示，调整相关设置的分类与显示。
- 接入护甲、套装及饰品的多种被动效果，补充灾厄、瑟银相关适配。
- 补齐法狗装备的被动效果、计时和资源恢复，修正多人服务器上的效果执行中断；修复装备致死保命、生命／魔力基础值及切换模式清空保命冷却的问题。
- 部分支援装备升级后会缩短冷却时间。
- 新增传送音效独立开关，并调整反复传送相关处理。
- 呆猫拾取物品时也会遵守主人的负重石限制。
- 修复与 MEAC 同开时，永夜刃等武器可能朝向错误，以及挥剑中断后呆猫无法继续攻击或召唤的问题。
- 修复 Koishi 原版武器重做中部分枪械打空弹匣后不换弹的问题，并修正联机换弹状态同步。
- 修复同时装备召唤武器时，反复尝试召唤可能打断弑君等武器预热的问题。
- 修复与灾厄、法狗同开时，清理呆猫弹幕可能报错、导致突变体转阶段中断的问题。
- 修复呆猫接触终灾黑洞后反复触发玩家死亡提示、却不正常倒地的问题；保留黑洞原本的持续伤害和呆猫复活保护。
- 更新呆猫指南及中英文提示，补充属性模式、装备与收藏共用等说明。

### English

- Added independent equipment mode with armor and accessory slots, alongside player-stat inheritance. Equipment is retained when switching modes.
- Added an attribute-mode choice on first meeting, a stats panel and armor-set bonus tooltips; reorganized related settings and conditional visibility.
- Added support for various passive armor, set and accessory effects, including additional Calamity and Thorium integrations.
- Added missing Fargo equipment passives, timers and resource recovery, and fixed interrupted effect updates on dedicated servers. Fixed equipment death prevention, permanent life/mana baselines and revival cooldowns being cleared when switching modes.
- Upgrading selected support gadgets now reduces their cooldowns.
- Added a separate teleport-sound toggle and adjusted repeated-teleport handling.
- Companion item pickups now respect the owner's Encumbering Stone.
- Fixed incorrect aiming with MEAC weapons such as Night's Edge, and companions becoming unable to attack or summon after an interrupted melee attack.
- Fixed some guns from Koishi's vanilla weapon rework failing to reload after emptying their magazines, and corrected multiplayer reload-state synchronization.
- Fixed repeated summon attempts interrupting weapon windup, including Kingsbane, when a summon weapon is also equipped.
- Fixed errors during companion projectile cleanup with Calamity and Fargo's Souls that could interrupt the Mutant's phase transition.
- Fixed repeated player-death notifications without proper companion knockdown when the Palico touches Supreme Calamitas's maelstrom. Native continuous damage and companion respawn protection are preserved.
- Updated the Palico Guide and bilingual tooltips for attribute modes, equipment and shared favorites.

## 1.1.7 — 2026-11-07

### 简体中文

- 新增战斗属性继承比例（0%～100%），按武器职业继承主人的伤害、暴击、攻速、击退、穿甲等数值加成；新配置默认 100%，旧配置维持原有行为，可自行开启。护甲、饰品的特殊触发效果不随之复制。
- 瑟银治疗武器现在可以按各自原本的规则治疗呆猫，包括生命涌动法杖等追踪治疗；修正自疗、多人治疗与目标收回后的处理。
- 呆猫复活后的无敌时间调整为 3 秒，减少刚起身就再次被击倒的情况。
- 修复虚空召唤的狱烬聚能枪无法正常攻击，以及灾熵“切换装备时清空潜行条”可能阻止呆猫使用武器的问题。
- 改进 Koishi 原版武器重做的蓄力弓、Homura 的换弹与后坐力，以及空想归途部分弓枪的瞄准和持握显示。
- 修复嗡鸣绞轮等持续使用武器在联机中的输入同步与显示问题；补充 MEAC 弹幕额外数据的联机兼容处理。
- 调整灾厄螺丝刀等部分近战武器的接敌距离，减少停在实际命中范围外的问题。

### English

- Added a combat-stat inheritance slider (0–100%). Weapons inherit a proportion of the owner's damage-class bonuses, including damage, critical chance, attack speed, knockback and armor penetration. New configurations default to 100%; existing configurations retain their previous behavior and can opt in. Armor and accessory trigger effects are not copied.
- Thorium healing weapons can now heal the Palico according to their native rules, including Life Surge Staff homing heals. Improved self-healing, multiplayer healing and handling of recalled patients.
- Increased post-revival invulnerability to 3 seconds to reduce immediate knockdowns.
- Fixed the Call of Void energy gun's missing attacks and Calamity Entropy's equipment-change stealth setting potentially preventing Palico weapon use.
- Improved charged bows from Koishi's vanilla weapon rework, Homura magazine and recoil handling, and aiming and held-weapon visuals for supported Lostbelt Journey bows and guns.
- Fixed multiplayer input and visual synchronization for sustained-use weapons such as Buzzkill, and added compatibility for MEAC projectile extra-data synchronization.
- Adjusted engagement distances for several Calamity melee weapons, including the Wulfrum Screwdriver, to avoid stopping outside their effective hit range.

## 1.1.6 — 2026-11-04

### 简体中文

- 收藏主武器、召唤武器或支援装备后，切换配装时可共用同一件装备；目标栏位已有装备时仍使用该配装自己的装备。取消收藏后留在当前配装。
- 改进铁制飞斧等部分灾厄投掷武器及原版飞刀、手里剑、普通箭矢的抛物线瞄准，减少直线瞄准导致攻击提前落地的问题。
- 修复手柄操作面板按钮后，焦点可能跳回左上角的问题。
- 修正配装按钮悬停描边底部缺失和多余细线，并保留收藏装备栏位的配装颜色。

### English

- Favorited main weapons, summon weapons and support equipment can now be shared between loadouts when the matching destination slot is empty. Occupied slots retain their own equipment; unfavoriting leaves the item in the current loadout.
- Improved ballistic aiming for supported Calamity throwing weapons, including the Iron Francisca, and vanilla throwing knives, shurikens and basic arrows, reducing shots that fall short of their targets.
- Fixed controller focus jumping back to the top-left button after panel actions.
- Fixed missing bottom outlines and stray lines on hovered loadout buttons, and preserved loadout slot colors for favorited equipment.

## 1.1.5 — 2026-11-04

### 简体中文

- 新增背负武器显示，默认开启，可在外观设置中关闭。未使用的主武器按类型背在身后或挂在腰间，随动作移动，飞行时也保留；消耗类投掷武器有剩余时显示一件。
- 修复虚空召唤的刻尘者、奈萨里奥等武器只朝固定方向平射的问题。
- 修复灾厄 T 粒子炮等部分武器蓄满后不释放的问题，沿用武器自身的蓄力、射击和冷却过程。
- 修正部分武器弹幕出射时可能立即撞地的问题。

### English

- Added carried weapon visuals, enabled by default and configurable under Appearance. Unused main weapons sit on the back or waist by type, follow the Palico's poses and remain visible during flight. Consumable throwing weapons display one item while the stack remains.
- Fixed Call of Void weapons such as Dust Carver and Neltharion firing only in a fixed horizontal direction.
- Fixed some Calamity weapons, including the Tau Cannon, not releasing after a full charge. Their native charging, firing and cooldown behavior is retained.
- Corrected some weapon projectiles colliding with the ground immediately upon launch.

## 1.1.4 — 2026-11-03

### 简体中文

- 新增回血继承比例设置，默认继承主人通用附加回血的 50%，可调为 0～100%；受伤恢复计时仍独立计算。
- 新增瑟银 Boss、探索、治疗和演奏情景台词，中英文各 56 句。
- 改进蓄力、松手释放与持续使用武器的处理，支持带电爆破炮的完整充能和持续光束，并补充部分灾厄武器适配。
- 修复与 Amulet of Many Minions 同时启用时，召唤武器可能导致呆猫消失或命中时报错的问题。
- 修复开启 PvP 时呆猫的武器和弹幕可能伤到玩家的问题。
- 回收的同种消耗性投掷武器优先补回仍有余量的武器槽。
- 装备槽不再提供收藏操作并保持原有颜色；背包收藏仍可正常使用，一键取回时会保留。
- 调整部分近战武器的接敌距离，减少有一定攻击距离却仍然贴脸的情况。
- 修复 Terraria Overhaul 的瞄准与专用服务器输入兼容问题，并去掉呆猫触发的脚步、起跳和落地音效。
- 同时提供 tModLoader 2026.8.3.0 与 2026.9.3.1 构建。

### English

- Added an inherited health regeneration setting: 50% of the owner's standard bonus regeneration by default, adjustable from 0% to 100%. The Palico keeps its own recovery timer after damage.
- Added 56 lines per language for Thorium bosses, exploration, healing and music.
- Improved charging, release-to-fire and sustained-use weapons, including the Charged Blaster Cannon's full charge sequence and beam, plus support for additional Calamity weapons.
- Fixed missing companions and minion-hit errors when using summon weapons alongside Amulet of Many Minions.
- Fixed Palico weapons and projectiles potentially damaging players in PvP.
- Recovered matching consumable throwing weapons now refill a nonempty equipped stack first.
- Equipment slots no longer offer favorite toggling and retain their normal colors. Backpack favorites remain usable and protected from bulk withdrawal.
- Refined engagement distance for several melee weapon behaviors, reducing unnecessary contact with enemies.
- Fixed Terraria Overhaul aiming and dedicated-server input compatibility, and suppressed footsteps, takeoff and landing sounds triggered by the Palico.
- Includes builds for tModLoader 2026.8.3.0 and 2026.9.3.1.

## 1.1.3 — 2026-11-03

### 简体中文

- 修复部分灾厄盗贼武器蓄力后不出手的问题。
- 修正部分近身武器的接敌距离，以及鱼骨回旋镖投出时可能立即撞地的问题。
- 修复灾厄与瑟银同时启用时，武器攻击距离适配互相覆盖的问题。

### English

- Fixed some Calamity rogue weapons failing to release after charging.
- Corrected engagement distance for a close-range Calamity weapon and prevented Fishbone Boomerang throws from starting inside the ground.
- Fixed weapon reach integrations overriding each other when Calamity and Thorium are both enabled.

## 1.1.2 — 2026-11-03

### 简体中文

- 新增独立召唤武器栏，可放入随从或哨兵武器。补召或部署后切回主武器，支持与鞭子及其他武器配合使用。
- 配装同步保存召唤武器；旧存档中的召唤武器会自动移入新槽位。
- 支持灾厄的消耗型盗贼武器，修正部分弹幕出生位置过低、立即撞地消失的问题。
- 修复部分灾厄武器在联机时弹幕尚未初始化就参与绘制造成的异常。
- 修复新版 tModLoader 中打开呆猫设置可能崩溃的问题。

### English

- Added a separate slot for minion or sentry weapons. Your Palico returns to its main weapon after summoning or deploying, allowing summons to accompany whips and other weapons.
- Loadouts now include the summon weapon. Summon weapons in older saves automatically move to the new slot.
- Added support for consumable Calamity rogue weapons and corrected low projectile origins that could cause immediate ground collisions.
- Fixed premature rendering of some Calamity weapon projectiles in multiplayer before their native initialization.
- Fixed a crash when opening Palico settings on newer tModLoader builds.

## 1.1.1 — 2026-11-02

### 简体中文

- 新增可自定义的收回／叫出呆猫快捷键。
- 新增主动进攻／协同进攻／不攻击三种模式，点击剑形按钮循环切换。协同模式在主人命中或指定目标、主人或呆猫受击后参战；不攻击模式仍保留工作、拾取和治疗。
- 接入原版手柄界面导航，支持背包、配装、指南、外观与改名操作。
- 修正呆猫背包中的武器提示框错误使用玩家属性的问题。
- 改进旅人归途专用服务器兼容，去掉固定版本号限制。
- 新增暗影奥秘（SOTS）刀光与虚空资源适配。
- 修复雀杖召唤物在呆猫头上停留时反复消失、重新召唤的问题。
- 调整特大桶爆弹炸飞落地后的短暂停顿与起身衔接。

### English

- Added an optional keybind to stow or call out your Palico.
- Added proactive, assist and passive combat modes, cycled by clicking the sword button. Assist mode engages enemies the owner hits or marks, or retaliates when the owner or Palico is hit. Passive mode retains work, pickup and healing.
- Added native gamepad navigation for inventory, loadouts, the guide, appearance and naming.
- Fixed weapon tooltips in the Palico inventory incorrectly using the owner's stats.
- Improved Homeward Journey dedicated-server compatibility without a fixed-version restriction.
- Added Secrets of the Shadows (SOTS) trail and void-resource integration.
- Fixed Finch Staff minions repeatedly disappearing and being resummoned while perched on the Palico.
- Refined the brief landing pause and get-up sequence after a Giga Barrel Bomb blast.

## 1.1 — 2026-11-01

### 简体中文

- 接入画师新版角色、推车与举桶动画；UI 头像和模组图标改用新版素材。
- 新增投喂、特大桶爆弹、猫车演出与呆猫风筝。
- 新增瑟银乐器、治疗与投掷武器联动。
- 新增状态卡拖动、可自定义显隐快捷键、染色范围、可调索敌距离和默认关闭的 Boss 生命补偿。
- 调整收藏物品的使用与批量取回规则，修正钓鱼奖励、命中判定和拾取拉扯。
- 修复已复现的部分弹幕、枪械、界面和联机兼容问题；更新装备名称与部分冷却、伤害。

### English

- Integrated the artist's new character, cart and barrel animations; replaced UI portraits and mod icons with the new artwork.
- Added feeding, the Giga Barrel Bomb, cart death scenes and Palico kite flying.
- Added Thorium instrument, healing and throwing-weapon integration.
- Added draggable HUD placement, an optional HUD keybind, dye scope, configurable targeting range and an opt-in boss health bonus.
- Revised favorite-item use and bulk retrieval; corrected fishing rewards, hit rules and competing item pickup.
- Fixed reproduced projectile, gun, UI and multiplayer compatibility cases; revised equipment names and selected cooldowns and damage.

## 1.0.6 — 2026-10-24

### 简体中文

- 更新角色与头像美术及界面头像尺寸，玩法沿用 1.0.5。

### English

- Updated artwork and portrait sizing; gameplay remained based on 1.0.5.

## 1.0.5 — 2026-10-24

### 简体中文

- 新增暂停环境改动按钮及可自定义快捷键，建房时可暂停呆猫的自动挖掘、采集和放置行为。
- 调整挖掘协助的触发判断，开始建造时停止旧的挖掘任务，减少修补房屋时的误拆。
- 新增工作速度、钓鱼速度的独立设置，默认均为 100%，不随强度预设改变。
- 将设置分类统一为「呆猫能力」「战斗能力」，更新中英文说明。

### English

- Added an environment-work toggle and an optional keybind to pause automatic digging, planting and block placement while building.
- Refined digging-assistance detection. Starting construction now cancels stale digging tasks, reducing unwanted excavation during repairs.
- Added separate work-speed and fishing-speed settings, both defaulting to 100% and independent of strength presets.
- Renamed the settings categories to Companion abilities and Combat abilities, with updated English and Simplified Chinese descriptions.

## 1.0.4 — 2026-10-24

### 简体中文

- 修复与积分商店同时启用时，购买商品可能扣除积分却无法获得物品的问题。

### English

- Fixed purchases deducting points without granting items when used with Point Shop.

## 1.0.3 — 2026-10-24

### 简体中文

- 修复部分情况下界面绘制异常导致鼠标指针消失、状态卡无法恢复显示的问题。
- 修正进入世界和切换窗口时的指令快捷键状态处理。

### English

- Fixed interface rendering errors that could hide the cursor and prevent the status card from recovering.
- Fixed command hotkey state handling when entering a world or switching windows.

## 1.0.2 — 2026-10-23

### 简体中文

- 新增辅助、标准和强力三档预设，也可分别调整伤害、生命与防御继承、战斗移速、跟随与工作移速、主动闪避。
- 默认命中伤害和战斗移速调整为原来的 75%，主动闪避改为标准；生命与防御仍默认继承玩家的 75%。跟随与工作移速保持不变。
- 联机时共用服务器的强度设置，房主可在游戏内修改。调整生命上限保留当前血量比例，不会复活倒地的呆猫。
- 统一设置下拉框和预设按钮的文字样式，并补充中英文说明。

### English

- Added Support, Standard and Strong presets, with individual controls for damage, inherited health and defense, combat movement, following and work movement, and active evasion.
- Default hit damage and combat movement are now 75% of their previous values, with Standard evasion. Health and defense still default to 75% of the player's values; following and work movement are unchanged.
- Multiplayer uses shared server balance settings, editable in-game by the host. Changing maximum health preserves the current health percentage and does not revive a downed Palico.
- Unified dropdown and preset-button typography, with updated English and Simplified Chinese descriptions.

## 1.0.1 — 2026-10-23

### 简体中文

- 补充装备使用与换装台词，减少连续触发的重复发言。
- 修正采矿拾取、收竿后的转向，以及拾取和存放物品时持续闭眼的问题。
- 修正天顶剑剑光的位置，并改善敌人替换后的选敌与攻击距离判断。
- 修正灾厄诘责、发条弓、麦格纳炮蓄力后不释放的问题。

### English

- Added equipment reactions and reduced chatter during repeated actions.
- Fixed pickup while mining, turning after reeling in a catch, and prolonged eye closing after collecting or storing items.
- Corrected Zenith trail positioning and target tracking when an NPC slot is reused.
- Fixed charged attacks with Calamity's Condemnation, Clockwork Bow and Magna Cannon.

## 1.0.0 — 2026-10-22

### 简体中文

- 首次发布：呆猫伙伴。
- 战斗、采集、照明与探索协助。
- 支援装备、工作装备、升级与游戏内指南。
- 独立背包、配装切换、箱子授权与物资补充。
- 名字、衣服配色、染料、台词与表情。
- 单人、多人、简体中文与英文；可选魔法存储、更好的体验、灾厄联动。

### English

- First release of Palico Companion.
- Combat, gathering, lighting and exploration assistance.
- Support and work equipment, upgrades and an in-game guide.
- A separate backpack, saved loadouts, chest permissions and restocking.
- Names, outfit colors, dyes, dialogue and emotes.
- Single-player, multiplayer, English and Simplified Chinese; optional Magic Storage, Quality of Terraria and Calamity integrations.
