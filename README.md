# 艾瑟瑞亚 · 繁荣悖论

在酒馆接下红袖的委托，穿过街道，去野外寻找古树青檀。交易、开采与修复灵脉都会影响小镇的命运。

[在线试玩](https://dark-secret-guardian.github.io/Dark-secret-Guardian/)

## 打开工程

1. 在团结引擎 1.9.0（2022.3.62t8）中打开仓库根目录，等待资源导入完成。
2. 打开 `Assets/Scenes/Tavern.unity` 并点击播放。工程默认使用本地模拟旁白，无需配置 API 密钥。
3. 用 WASD 移动，靠近人物后点击「对话」。对话结束时点击文字区域关闭。

从酒馆右侧进入街道。街道左侧通往酒馆，右侧通往交易所，上方中央通往野外。野外左下角可以返回街道。

## 版本与目录

- `Assets`、`Packages` 和 `ProjectSettings` 构成可编辑工程。四个场景的源码基于提交 `7103a48`，从现有 WebGL 包补回了五份事件对话，并按场景配置了触发器。
- `Assets/Resources/Dialogues` 包含三组人物对话和十个随机事件。事件列表配置在街道、交易所和野外场景的 `RandomEventTrigger` 上。
- `index.html`、`Build` 和 `TemplateData` 是 GitHub Pages 使用的既有试玩版本，保留了原有行为。修改工程源码后需重新构建 WebGL 才能更新试玩内容。
