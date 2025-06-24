# Endless Runner Tutorial System Setup Guide

## Quick Setup Steps

### 1. Add Tutorial Components to Scene

#### Option A: Add to Existing GameObject
1. Select your main game manager or create a new GameObject
2. Add the following components:
   - `EndlessRunnerTutorial`
   - `EndlessRunnerHintSystem` (optional, for in-game hints)
   - `EndlessRunnerTutorialTest` (optional, for testing)

#### Option B: Create Dedicated Tutorial Manager
1. Create a new GameObject named "TutorialManager"
2. Add the tutorial components listed above

### 2. Configure Tutorial UI

#### Required UI Elements
You need to assign these UI elements in the `EndlessRunnerTutorial` component:

```
Tutorial Panel (GameObject):
├── Tutorial Title (TextMeshProUGUI)
├── Tutorial Description (TextMeshProUGUI) 
└── Tutorial Instruction (TextMeshProUGUI)
```

**Note**: No buttons required! The tutorial is fully automated.

#### UI Setup Steps
1. Create a Canvas if you don't have one
2. Create a Panel for the tutorial (set as inactive by default)
3. Add the required TextMeshProUGUI components
4. Assign all references in the `EndlessRunnerTutorial` component
5. Add a CanvasGroup component to the panel for smooth fade animations

### 3. Configure Settings

#### EndlessRunnerTutorial Settings
- **Show Tutorial On Start**: `true` (recommended)
- **Tutorial Display Time**: `3f` (seconds per step)
- **Auto Advance**: `true` (required for automation)
- **Fade In Time**: `0.5f` (smooth appearance)
- **Fade Out Time**: `0.5f` (smooth disappearance)

#### EndlessRunnerHintSystem Settings (Optional)
- **Hint Display Time**: `3f`
- **Hint Fade Time**: `0.5f`
- **Consecutive Missed Coins**: `5`
- **Time Without Action**: `10f`

### 4. Connect to Game Systems

#### Reference Assignment
Make sure the tutorial system can access:
- `CartGameManager.Instance` (for game state and player actions)
- `DynamicInputManager.instance` (for input mode detection)
- `ButtonIconHelper` (for button icons)

### 5. Test the System

#### Automatic Testing
1. Play the scene
2. Complete input device calibration
3. Tutorial should automatically start and progress
4. No player interaction required!

#### Manual Testing
- Use `EndlessRunnerTutorialTest` component for additional testing
- Right-click on component and select test options

## How It Works

### Automatic Tutorial Flow
1. **Game Start**: Tutorial automatically begins after 1 second delay
2. **Content Filtering**: Only shows tutorials for player's input capabilities
3. **Auto-Advance**: Each step automatically progresses after display time
4. **Smooth Animations**: Fade in/out for professional appearance
5. **Auto-Hide**: Tutorial automatically disappears when complete

### Smart Triggering
The system automatically shows relevant tutorials when:
- Player performs their first jump
- Player switches lanes for the first time
- Player shoots for the first time
- Player collects multiple coins

### MultiReact Mode Compatible
- **No UI Interaction Required**: Players stay in MultiReact mode
- **Automatic Timing**: Tutorials appear at the right moments
- **Non-Intrusive**: Smooth animations don't interrupt gameplay
- **Contextual**: Content adapts to player's actual actions

## Advanced Configuration

### Custom Tutorial Steps
You can customize tutorial content by:
1. Selecting the `EndlessRunnerTutorial` component
2. Right-clicking and selecting "Setup Default Tutorial Steps"
3. Modifying the tutorial steps in the inspector
4. Set custom display times for each step

### Custom Hint Content
For the hint system:
1. Select the `EndlessRunnerHintSystem` component
2. Right-clicking and selecting "Setup Default Hint Content"
3. Modify hint conditions and messages

### Button Icon Integration
The system automatically uses the button icons from `DynamicInputManager`:
- No additional setup required
- Icons are automatically replaced in tutorial text
- Works with all supported input devices

## Troubleshooting

### Common Issues

#### Tutorial Not Starting
- Check `showTutorialOnStart` is set to `true`
- Ensure `DynamicInputManager` is properly initialized
- Verify UI elements are assigned
- Check that `CartGameManager.Instance` exists

#### Tutorial Not Auto-Advancing
- Ensure `autoAdvance` is set to `true`
- Check that `tutorialDisplayTime` is not too long
- Verify the tutorial panel has a CanvasGroup component

#### Button Icons Not Showing
- Ensure input device calibration is complete
- Check `ButtonIconHelper` is accessible
- Verify sprite assets are properly configured

#### Wrong Tutorial Content
- Check input mode detection in `DynamicInputManager`
- Verify player capability assessment
- Test with different input modes

### Debug Information
Use the `EndlessRunnerTutorialTest` component to:
- View current input mode
- Check player capabilities
- Test tutorial content filtering
- Verify button icon replacement

## Integration with Existing Code

### CartGameManager Integration
The tutorial system automatically detects:
- Game state changes
- Player actions (jumps, lane switches, shots)
- Score and distance tracking
- Coin collection

### DynamicInputManager Integration
The system automatically:
- Detects input mode changes
- Updates tutorial content accordingly
- Uses correct button icons

### Style Manager Integration
If you have a style system:
- Tutorial content can be themed
- Button icons adapt to current style
- UI elements follow style guidelines

## Performance Considerations

### Optimization Tips
- Tutorial UI is only active when needed
- Smooth fade animations are efficient
- Auto-triggering prevents unnecessary tutorials
- Minimal impact on game performance

### Memory Management
- Tutorial content is loaded once
- UI elements are reused
- No memory leaks from event subscriptions
- Clean disposal when tutorial ends

## Benefits of Automated System

### For Players
- **Seamless Experience**: No interruption to gameplay
- **Contextual Learning**: Tutorials appear when relevant
- **No Confusion**: No need to figure out how to interact with tutorial
- **Accessible**: Works for all input capabilities

### For Developers
- **Easy Setup**: Minimal configuration required
- **Automatic Adaptation**: Content adapts to player capabilities
- **Professional Appearance**: Smooth animations and timing
- **MultiReact Compatible**: No mode switching required 