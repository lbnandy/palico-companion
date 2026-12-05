<p align="center"><img src="docs/images/palico-companion.gif" alt="呆猫伙伴" width="240"></p>

# 呆猫伙伴 · Palico Companion

一个受《怪物猎人》艾露猫启发的 Terraria 伙伴模组。呆猫可以跟你一起打怪、挖矿、钓鱼和整理物品，也有自己的背包和配装。它可以继承你的属性，也可以穿自己的护甲、戴自己的饰品。支持单人和联机。

[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3824240391) · [GitHub 下载](https://github.com/lbnandy/palico-companion/releases) · [更新记录](CHANGELOG.md) · [English](README.en.md)

## 开始游玩

在 tModLoader 里启用模组后，默认按 `P` 打开呆猫面板，按 `K` 召回。配装、支援装备、呆狗坐骑和猎仁时装的获取方式都可以在游戏内指南里查看。

**AI 对话（Beta）** 可以记住你们聊过的事，根据装备和世界进度查 Wiki、给建议，也能让呆猫递东西或切换行动。要使用这个功能，需要向 AI 服务商获取 API 密钥，在模组设置里启用对话并选择模型。Windows 可以直接在设置里填密钥，macOS 和 Linux 使用环境变量 `PALICO_LLM_API_KEY`。

## 从源码构建

使用 tModLoader 1.4.4 和 .NET 8。在 tModLoader 的模组源码目录运行以下命令，然后按[开发说明](docs/DEVELOPMENT.md)准备编译依赖，在游戏里选择「构建并重新加载」。

```sh
git clone https://github.com/lbnandy/palico-companion.git PalicoCompanion
```

[开发说明](docs/DEVELOPMENT.md)也包含命令行构建步骤。[兼容说明](docs/COMPATIBILITY.md)记录了武器与其他模组的联动方式和已知限制。提交改动前请看[贡献指南](CONTRIBUTING.md)。

## 反馈与许可

遇到问题可以[提交 Issue](https://github.com/lbnandy/palico-companion/issues)。请附上模组版本、单人或联机、复现步骤和当次游戏日志。如果只在特定装备或模组组合下出现，也请写出名称。

代码和文字文档采用 [MIT 许可证](LICENSE)。美术素材和第三方内容分别遵循[美术素材许可](ART_LICENSE.txt)和[第三方许可](ThirdParty/README.md)。
