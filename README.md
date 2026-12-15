# 艾瑟瑞亚 · 繁荣悖论

## 0.2.1　第一章《泉水的价钱》

矿工们等着开工，酒馆却只接到了半桶水。受红袖之托，你将拜访古树青檀，找墨衡追查矿契，决定北坡矿井的去留。在街道旧井旁听完镇民的意见后，回酒馆投下最后一票。

[网页试玩旧版](https://dark-secret-guardian.github.io/Dark-secret-Guardian/) 仍使用原有 WebGL 包。下述章节内容在团结引擎工程和新版 Mac 本地构建中提供。游戏离线运行，不需要 API 密钥。

### 开始探索

在团结引擎 1.9.0（2022.3.62t8）中打开仓库根目录，等待资源导入完成。打开 `Assets/Scenes/Tavern.unity` 并点击播放。

- 金色笔触指引主线，米白色笔触标出其他互动点。点击标记就会自动走过去交互。对话气泡表示人物，放大镜表示调查，星光表示偶遇，箭头指向出口。街道连接酒馆、交易所和野外。
- 点击空地、按 WASD 或方向键移动，靠近标记后按 E 交互。用鼠标或数字键选择对话。分水图使用鼠标操作。
- 探索时按 J 或 Esc 打开手记，查看目标、证据和行动记录。关键行动完成后、切换场景时和最终表决前会自动存档。手记另有一格手动存档，新旅程会保留它。
- 存档记录所在场景和位置、任务、四项数值、灵晶与手记，保存在本机 PlayerPrefs 中。旧版存档缺少任务进度，本章使用独立存档。
- 生态降至 55 或以下，林地枯黄，镇上限水，交易所加收水费。可以去酒馆查看酒桶，或到交易所修复灵脉。任意一项数值归零会提前结束旅程。
- 除了开矿、封井，还可以收集三件水脉证据，留下十枚灵晶，在表决时提出修回水轮。每条水渠都有最低用水量，盈余分给谁会影响结局。

### 工程和构建

- `Assets`、`Packages` 和 `ProjectSettings` 构成完整工程。构建场景列表以 Tavern 为首，另含 Street、Exchange 和 Wilderness。
- `Assets/Resources/Dialogues` 包含三组人物对话和十个随机事件。各场景的 RandomEventTrigger 决定可出现的偶遇，已完成的事件在同一轮旅程中不会重复。
- `Assets/Scripts/Dialogue` 中的 DialogueUI 管理标题、存档和结局界面，SpringWorld 控制场景互动，SpringStory 串联任务，WaterPlan 处理分水。
- 在 Mac 编辑器中可直接构建 StandaloneOSX。批量构建时，将环境变量 `AESHERIA_APP` 设为目标 .app 的绝对路径，使用 `-batchmode -quit -projectPath "$PWD" -executeMethod BuildChapter.Mac`。
- 根目录的 `index.html`、`Build` 和 `TemplateData` 供 GitHub Pages 使用。更新网站需要安装对应的 WebGL 模块，重新构建并测试网页包。
