# Endless Runner Tutorial System Setup Guide

## Overview
The Endless Runner tutorial system provides contextual help that appears when needed, designed for users with accessibility needs. The system automatically adapts to different input modes and provides simple, clear instructions with actual button icons.

## Important: BaseButton Navigation System
This tutorial system is designed to work with the existing BaseButton navigation system. Players can only interact with buttons using their bound input method (not mouse/keyboard directly). The system automatically sets up navigation between tutorial buttons so players can use their bound controls to navigate between "Confirm" and "Skip" options.

## Features
- **Emergent Design**: Tutorial messages appear when relevant, not as a forced sequence
- **Multi-Input Mode Support**: Automatically detects and adapts to different input configurations
- **Contextual Help**: Shows help when player performs specific actions for the first time
- **Progress Tracking**: Saves tutorial completion status
- **Accessibility Focused**: Designed for users who cannot use standard controllers
- **English Language**: All text is in English for consistency
- **Button Icon Display**: Shows actual button icons instead of text descriptions
- **Simple UI**: Only "Confirm" and "Skip" buttons for clarity
- **BaseButton Integration**: Works with existing input binding system

## Input Modes Supported
The tutorial system supports all input modes from DynamicInputManager:
- **Single Button Holding**: Press and hold to jump, release to move forward
- **Single Button Lite**: Tap to jump, double-tap to switch lanes
- **Dual Button Holding**: Primary button for jump, secondary for lane switching/shooting
- **Dual Button Lite**: Primary button for jump, secondary for lane switching/shooting

## Tutorial Flow

### Automatic Detection
1. System checks if tutorial was previously completed
2. Detects current input mode from DynamicInputManager
3. Shows welcome message automatically (if enabled)

### Emergent Messages
The tutorial shows contextual help when:
- **Welcome Message**: Appears at game start (requires confirmation)
- **Movement Help**: Appears after first jump (requires confirmation)
- **Coin Help**: Appears after collecting first coin (auto-hides)
- **Obstacle Help**: Appears after hitting first obstacle (auto-hides)
- **Advanced Help**: Appears after first lane switch or shot (requires confirmation)

### Message Types
- **Require Confirmation**: Player must click "Confirm" to continue
- **Auto-Hide**: Message disappears automatically after a delay

## Setup Instructions

### 1. Add Tutorial Components
1. Add `EndlessRunnerTutorial` component to your game manager or a dedicated tutorial manager GameObject
2. Add `TutorialUI` component to your tutorial UI canvas

### 2. Configure Tutorial UI
In the TutorialUI component, assign the following UI elements:
- **Tutorial Panel**: Main tutorial overlay panel
- **Title Text**: Text component for message titles
- **Description Text**: Text component for message descriptions
- **Instruction Text**: Text component for input instructions
- **Confirm Button**: BaseButton component to confirm understanding (only shown when needed)
- **Skip Button**: BaseButton component to skip the entire tutorial
- **Highlight Overlay**: Visual highlight for important objects
- **Arrow Indicator**: Arrow pointing to important elements

### 3. Configure Button Icons (Important!)
To display actual button icons instead of text descriptions:

#### 3.1 Create Button Icon UI Elements
1. Create two TextMeshPro UI Text components for button icons
2. Add `DynamicButtonIcon` script to each text component
3. Configure the DynamicButtonIcon components:
   - **Primary Action Icon**: Set `isPrimary = true`
   - **Secondary Action Icon**: Set `isPrimary = false`
   - **Text Mesh Pro Component**: Assign the TextMeshPro component

#### 3.2 Assign Button Icon References
In the EndlessRunnerTutorial component, assign:
- **Primary Action Icon**: Reference to the primary button's DynamicButtonIcon
- **Secondary Action Icon**: Reference to the secondary button's DynamicButtonIcon
- **Instruction Text**: Reference to the instruction text component

### 4. Configure Tutorial Settings
In the EndlessRunnerTutorial component:

#### Basic Settings
- **Enable Tutorial**: Toggle to enable/disable the tutorial system
- **Auto Start Tutorial**: Automatically show welcome message when game begins
- **Skip Tutorial If Completed**: Skip tutorial for returning players

#### References
- **Tutorial UI**: Reference to the TutorialUI component
- **Cart Movement**: Reference to the player's CartMovement component
- **Game Manager**: Reference to the CartGameManager component
- **Primary Action Icon**: Reference to the primary button's DynamicButtonIcon
- **Secondary Action Icon**: Reference to the secondary button's DynamicButtonIcon
- **Instruction Text**: Reference to the instruction text component
- **Confirm Button**: Reference to the confirm BaseButton component
- **Skip Button**: Reference to the skip BaseButton component

### 5. Integrate with Game Objects
Update the following scripts to notify the tutorial system:

#### Coin Script
```csharp
// In the CollectCoin() method
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
if (tutorial != null)
{
    tutorial.OnCoinCollected();
}
```

#### Obstacle Script
```csharp
// In the HitPlayer() method
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
if (tutorial != null)
{
    tutorial.OnObstacleHit();
}
```

#### CartMovement Script
```csharp
// In the Jump() method
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
if (tutorial != null)
{
    tutorial.OnJumpPerformed();
}

// In the SwitchLane() method
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
if (tutorial != null)
{
    tutorial.OnLaneSwitchPerformed();
}

// In the Shoot() method
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
if (tutorial != null)
{
    tutorial.OnShotFired();
}
```

## Button Icon Display System

### How It Works
1. **Dynamic Detection**: The system detects the current input device (Xbox, PS5, Keyboard, etc.)
2. **Icon Selection**: Automatically selects the appropriate icon set for the device
3. **Text Formatting**: Uses TextMeshPro sprite tags to display button icons
4. **Real-time Updates**: Icons update automatically when input mode changes

### Supported Devices
- **Xbox Controllers**: Shows Xbox button icons
- **PlayStation Controllers**: Shows PS4/PS5 button icons
- **Nintendo Switch**: Shows Switch button icons
- **Keyboard/Mouse**: Shows keyboard key icons
- **Quest Controllers**: Shows Quest button icons
- **Fallback**: Shows generic button icons

### Icon Display Format
The system uses TextMeshPro sprite tags to display icons:
- `<sprite="XBOX" name="button-a">` for Xbox A button
- `<sprite="PS5" name="cross">` for PlayStation X button
- `<sprite="Keyboard and Mouse_Grey" name="space">` for spacebar

### Example Output
Instead of showing "Press Primary Button", the system will show:
- "Press [A Button Icon] to Jump" (Xbox)
- "Press [X Button Icon] to Jump" (PlayStation)
- "Press [Space Icon] to Jump" (Keyboard)

## Tutorial Messages

### Welcome Message
- **Trigger**: Game start
- **Requires Confirmation**: Yes
- **Content**: Basic game introduction

### Movement Help
- **Trigger**: First jump
- **Requires Confirmation**: Yes
- **Content**: Control instructions with button icons

### Coin Help
- **Trigger**: First coin collected
- **Requires Confirmation**: No (auto-hides)
- **Content**: Coin collection explanation

### Obstacle Help
- **Trigger**: First obstacle hit
- **Requires Confirmation**: No (auto-hides)
- **Content**: Obstacle avoidance tips

### Advanced Help
- **Trigger**: First lane switch or shot
- **Requires Confirmation**: Yes
- **Content**: Advanced control instructions

## Debug Features

### Context Menu Options
- **Reset Tutorial Progress**: Clears saved completion status
- **Force Start Tutorial**: Manually start tutorial
- **Test Show Tutorial**: Test tutorial UI display
- **Test Hide Tutorial**: Test tutorial UI hiding

### Manual Control
```csharp
// Skip tutorial
tutorial.SkipTutorial();

// Reset progress
tutorial.ResetTutorialProgress();

// Force start
tutorial.ForceStartTutorial();
```

## Customization

### Adding Custom Messages
1. Add new state tracking variables in EndlessRunnerTutorial
2. Create new ShowXxxHelp() methods
3. Call them from appropriate event handlers

### Modifying Instructions
1. Update the text generation methods:
   - `GetMovementDescription()`
   - `GetPrimaryActionText()`
   - `GetSecondaryActionText()`
   - `GetAdvancedControlsDescription()`

### Visual Customization
1. Modify TutorialUI component settings
2. Adjust animation durations and effects
3. Customize colors and visual elements

## Troubleshooting

### Common Issues
1. **Tutorial not starting**: Check if `enableTutorial` is true and `autoStartTutorial` is enabled
2. **Messages not appearing**: Ensure player actions are properly notifying the tutorial system
3. **Input instructions incorrect**: Verify DynamicInputManager is properly configured
4. **UI not displaying**: Check TutorialUI component references and canvas setup
5. **Button icons not showing**: Verify DynamicButtonIcon components are properly configured
6. **Wrong button icons**: Check if the correct input device is detected

### Debug Steps
1. Use Context Menu options to test individual components
2. Check Console for error messages
3. Verify all required references are assigned
4. Test with different input modes
5. Check DynamicButtonIcon configuration

## Best Practices

1. **Test with All Input Modes**: Ensure tutorial works with all supported input configurations
2. **Accessibility First**: Design instructions for users with limited mobility
3. **Clear Visual Feedback**: Use highlights and animations to guide attention
4. **Contextual Timing**: Show help when it's most relevant
5. **Skip Option**: Always allow players to skip the tutorial
6. **Save Progress**: Remember tutorial completion to avoid repetition
7. **Button Icons**: Always use button icons instead of text descriptions
8. **Device Detection**: Test with different input devices to ensure proper icon display

## Integration with DynamicInputManager

The tutorial system is designed to work seamlessly with the existing DynamicInputManager:
- Automatically detects input mode changes
- Provides context-appropriate instructions
- Supports all input configurations
- Maintains consistency with the main input system
- Displays accurate button icons for the current device

This ensures that players receive accurate guidance regardless of their chosen input method, making the game accessible to users with various accessibility needs.

## 在Unity场景中的设置步骤

### 1. **创建Canvas**
1. 在Hierarchy中右键 → UI → Canvas
2. 设置Canvas的Render Mode为 **"Screen Space - Camera"**（适合VR）
3. 将Canvas的Camera设置为您的VR相机
4. 确保Canvas的Sort Order设置合适（建议设置为较高值，如10）

### 2. **创建Tutorial Panel**
1. 在Canvas下创建UI → Panel，命名为"TutorialPanel"
2. 设置Panel的背景色为半透明黑色（Alpha约0.8）
3. 调整Panel大小覆盖整个屏幕
4. 初始状态设置为非激活（取消勾选Active）

### 3. **创建UI元素**
在TutorialPanel下创建：

#### **文本元素**
- **TitleText** (Text - TextMeshPro)：标题，白色，字体大小24-32
- **DescriptionText** (Text - TextMeshPro)：描述，浅灰色，字体大小16-20
- **InstructionText** (Text - TextMeshPro)：指令，黄色，字体大小14-16

#### **按钮图标**
- **PrimaryActionIcon** (Text - TextMeshPro)：左侧按钮图标
- **SecondaryActionIcon** (Text - TextMeshPro)：右侧按钮图标

#### **按钮（重要：必须使用BaseButton）**
- **ConfirmButton** (Button + BaseButton)：确认按钮，文本"OK"
  - 添加Button组件
  - 添加BaseButton组件
  - 设置NextButton和LastButton引用
- **SkipButton** (Button + BaseButton)：跳过按钮，文本"Skip Tutorial"
  - 添加Button组件
  - 添加BaseButton组件
  - 设置NextButton和LastButton引用

### 4. **添加脚本组件**

#### **在Canvas上添加TutorialUI**
1. 选择Canvas
2. 添加`TutorialUI`组件
3. 配置所有引用（拖拽对应的UI元素）
4. **重要**：确保ConfirmButton和SkipButton引用的是BaseButton组件，不是Button组件

#### **在游戏管理器上添加EndlessRunnerTutorial**
1. 选择您的游戏管理器GameObject
2. 添加`EndlessRunnerTutorial`组件
3. 配置所有引用
4. **重要**：确保ConfirmButton和SkipButton引用的是BaseButton组件

### 5. **配置DynamicButtonIcon**
1. 为PrimaryActionIcon添加DynamicButtonIcon组件，设置Is Primary = true
2. 为SecondaryActionIcon添加DynamicButtonIcon组件，设置Is Primary = false

### 6. **测试**
运行游戏测试教程系统是否正常工作
- 使用绑定的输入方式在按钮间导航
- 测试确认和跳过功能
- 验证按钮图标显示 

## 核心机制

### 输入模式切换
- **问题**: EndlessRunner 游戏使用 `GameInputMode.MultiReact` 模式，这会直接执行游戏动作（跳跃、切换车道、射击），而不是UI导航
- **解决方案**: 教程系统在显示教程时临时切换到 `GameInputMode.None` 模式，让UI导航正常工作
- **恢复**: 教程结束后自动恢复到原始的游戏输入模式

### 关键代码位置
```csharp
// 在 EndlessRunnerTutorial.cs 中
private GameInputMode originalGameInputMode;

void ShowTutorialMessage(TutorialMessage message)
{
    // 临时切换到UI导航模式
    DynamicInputManager.currentGameInputMode = GameInputMode.None;
    // ... 显示教程
}

void HideTutorial()
{
    // 恢复原始游戏输入模式
    DynamicInputManager.currentGameInputMode = originalGameInputMode;
}
```

## Unity 编辑器设置

### 1. 创建教程UI Canvas
- 创建新的 Canvas，设置为 **Screen Space - Camera**
- 将 Canvas 的 Camera 设置为 VR 相机
- 确保 Canvas 在场景中可见

### 2. 创建教程面板
在 Canvas 下创建以下层级结构：
```
TutorialCanvas (Canvas)
├── TutorialPanel (Panel)
│   ├── TitleText (TextMeshProUGUI)
│   ├── DescriptionText (TextMeshProUGUI)
│   ├── InstructionText (TextMeshProUGUI)
│   ├── ConfirmButton (Button with BaseButton component)
│   └── SkipButton (Button with BaseButton component)
```

### 3. 配置按钮组件
- 为 ConfirmButton 和 SkipButton 添加 `BaseButton` 组件
- 设置按钮的导航引用：
  - ConfirmButton.NextButton = SkipButton
  - ConfirmButton.LastButton = SkipButton
  - SkipButton.NextButton = ConfirmButton
  - SkipButton.LastButton = ConfirmButton

### 4. 配置 EndlessRunnerTutorial 组件
在 EndlessRunnerTutorial 脚本中设置以下引用：
- **TutorialUI**: 拖拽 TutorialUI 脚本组件
- **ConfirmButton**: 拖拽确认按钮
- **SkipButton**: 拖拽跳过按钮
- **PrimaryActionIcon**: 拖拽主要动作图标
- **SecondaryActionIcon**: 拖拽次要动作图标
- **InstructionText**: 拖拽指令文本

### 5. 配置 TutorialUI 组件
在 TutorialUI 脚本中设置以下引用：
- **TutorialPanel**: 拖拽教程面板
- **TitleText**: 拖拽标题文本
- **DescriptionText**: 拖拽描述文本
- **InstructionText**: 拖拽指令文本
- **ConfirmButton**: 拖拽确认按钮
- **SkipButton**: 拖拽跳过按钮
- **PrimaryActionIcon**: 拖拽主要动作图标
- **SecondaryActionIcon**: 拖拽次要动作图标

## 测试步骤

### 1. 基本功能测试
1. 启动游戏
2. 观察是否自动显示欢迎教程
3. 使用绑定的输入设备导航按钮
4. 确认按钮导航正常工作

### 2. 输入模式切换测试
1. 在游戏中按下跳跃按钮，确认执行跳跃动作
2. 当教程显示时，按下相同按钮，确认执行UI导航
3. 教程结束后，再次按下跳跃按钮，确认恢复游戏动作

### 3. 涌现式教程测试
1. 收集第一个金币，观察是否显示金币教程
2. 碰到第一个障碍物，观察是否显示障碍物教程
3. 执行第一次跳跃，观察是否显示移动教程
4. 切换车道或射击，观察是否显示高级教程

## 故障排除

### 问题1: 教程不显示
- 检查 `enableTutorial` 是否设置为 true
- 检查 `autoStartTutorial` 是否设置为 true
- 检查 TutorialUI 引用是否正确设置

### 问题2: 按钮导航不工作
- 确认 Canvas 设置为 Screen Space - Camera
- 检查按钮是否有 BaseButton 组件
- 确认按钮导航引用正确设置
- 检查 DynamicInputManager 是否正确初始化

### 问题3: 输入模式切换不工作
- 检查 EndlessRunnerTutorial 是否正确获取了原始输入模式
- 确认教程显示时 `currentGameInputMode` 被设置为 `None`
- 确认教程隐藏时恢复到原始模式

### 问题4: 按钮图标不显示
- 检查 DynamicButtonIcon 组件是否正确配置
- 确认图标引用在 TutorialUI 中正确设置
- 检查按钮图标是否在正确的层级中

## 高级配置

### 自定义教程消息
可以通过修改 `EndlessRunnerTutorial.cs` 中的教程消息来定制内容：
```csharp
TutorialMessage message = new TutorialMessage
{
    title = "自定义标题",
    description = "自定义描述",
    instruction = "自定义指令",
    usePrimaryIcon = true,
    primaryActionText = "主要动作",
    displayDuration = 5f
};
```

### 添加新的触发条件
在相应的事件处理方法中添加新的教程触发逻辑：
```csharp
public void OnCustomEvent()
{
    // 检查是否应该显示教程
    if (shouldShowCustomTutorial)
    {
        ShowCustomTutorial();
    }
}
```

## 注意事项

1. **输入模式管理**: 确保教程系统正确管理输入模式切换，避免影响游戏体验
2. **性能考虑**: 教程系统使用协程和动画，注意性能影响
3. **VR兼容性**: 确保UI在VR环境中正确显示和交互
4. **多语言支持**: 教程文本目前为英文，如需多语言支持需要额外配置

## 更新日志

- **v2.0**: 添加输入模式切换机制，解决UI导航问题
- **v1.0**: 基础涌现式教程系统 