# 推箱子游戏（Sokoban）

> **2026 年游戏开发课程项目** · 基于 Unity 的 2D 推箱子益智游戏

## 项目说明

本项目是 2026 年游戏开发课程的课程实践项目。玩家控制角色在网格地图中移动，把所有箱子推到黄色目标点上即可过关。游戏共 4 关，难度递进，包含撤销、提示、星级评分、存档和音效等完整功能。

## 运行环境

- Unity 2022.3.61t14（团结引擎 1.6.13 亦可）
- 2D 项目模板，无需额外配置

## 快速开始

1. 克隆本仓库：

   ```bash
   git clone https://github.com/yelvsu12138/ZhiTuiFangZhen.git
   ```

2. 用 Unity Hub 打开仓库根目录（含 `Assets`、`ProjectSettings` 的这一层）。
3. 打开 `Assets/Scenes/Menu.scene`，点击 Play 即可开始游戏。
4. 也可直接打开 `Assets/Scenes/Game.scene` 调试关卡（默认从第 1 关开始）。

## 操作说明

| 按键 | 功能 |
| --- | --- |
| `W` `A` `S` `D` / 方向键 | 移动角色、推动箱子 |
| `Z` | 撤销上一步 |
| `R` | 重新开始当前关卡 |
| `H` | 提示：显示建议方向和最优剩余步数（BFS 求解） |
| `空格` | 通关后进入下一关；全部通关后返回主菜单 |
| `Esc` | 返回主菜单 |

## 功能特性

- **4 个递进关卡**：关卡数据以文本格式存放在 `Assets/Resources/Levels/`，便于编辑与扩展。
- **BFS 最优解提示**：`HintSolver` 对当前局面做广度优先搜索，给出建议方向、最少剩余步数，并识别无解局面。
- **星级评分**：依据 BFS 计算出的本关最优步数评定星级，成绩保存在本地。
- **无限撤销**：`UndoManager` 记录每步移动与箱子状态，支持回退到任意步。
- **音效反馈**：移动、推箱、箱子到位、通关四种音效，通过 `Resources.Load` 动态加载。
- **菜单与选关**：主菜单可选择已解锁关卡，通关后展示总星数总结画面。
- **规则层与表现层分离**：`GameGrid` 负责纯逻辑判定，`GameManager` 负责生成物体、播放动画与音效，便于调试和复用。

## 目录结构

```
.
├── Assets/
│   ├── Prefabs/                # 墙、地板、目标、箱子、玩家预制体
│   ├── Resources/
│   │   ├── Audio/              # 游戏音效（wav）
│   │   └── Levels/             # 关卡文本数据 level1~4.txt
│   ├── Scenes/
│   │   ├── Menu.scene          # 主菜单 / 选关
│   │   ├── Game.scene          # 游戏主场景
│   │   └── SampleScene.scene   # 初始模板场景
│   └── Scripts/                # 全部 C# 脚本
├── Packages/                   # Unity 包管理配置
└── ProjectSettings/            # 项目设置
```

## 主要脚本

| 脚本 | 职责 |
| --- | --- |
| `GameManager.cs` | 总控：加载关卡、生成物体、输入处理、流程调度 |
| `GameGrid.cs` | 规则层：网格、碰撞、推箱判定（纯逻辑） |
| `HintSolver.cs` | BFS 求解器，用于提示与星级最优步数 |
| `LevelLoader.cs` | 读取 `Resources/Levels` 下的关卡文本 |
| `UndoManager.cs` / `MoveRecord.cs` | 撤销栈与单步状态记录 |
| `SaveManager.cs` | 星级、解锁进度等本地存档 |
| `UIController.cs` | 关卡 HUD、提示文本、胜负面板 |
| `AudioManager.cs` | 按名称加载并播放音效 |
| `Box.cs` / `MenuManager.cs` | 箱子表现与菜单选关逻辑 |

## 说明

- 忽略规则见 `.gitignore`，Unity 自动生成的 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等目录不纳入版本管理。
- 本项目仅用于课程学习与展示。
