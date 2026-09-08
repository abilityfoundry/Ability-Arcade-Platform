# Endless Runner Smart Tutorial System User Guide

## Overview

The Endless Runner Smart Tutorial System is a system that automatically adjusts tutorial content based on player input capabilities. It can:

1. **Automatically assess player capabilities** - Determine if players can switch lanes, shoot, or jump based on input mode
2. **Intelligently filter tutorial content** - Only show tutorials for operations that players can perform
3. **Dynamic button icons** - Display specific button icons instead of abstract descriptions
4. **Instant hint system** - Provide help when players encounter difficulties

## System Components

### 1. EndlessRunnerTutorial.cs
Main tutorial system, responsible for:
- Assessing player input capabilities
- Filtering and displaying tutorial steps
- Managing tutorial flow

### 2. EndlessRunnerTutorialUI.cs
UI configuration tool, providing:
- One-click creation of complete tutorial UI prefabs
- Custom UI styles, colors, and fonts
- Quick setup of UI components

### 3. EndlessRunnerHintSystem.cs
Instant hint system, responsible for:
- Monitoring player game state (collisions, coin collection, etc.)
- Displaying contextually relevant hints at appropriate times
- Supporting multiple trigger conditions

### 4. EndlessRunnerTutorialTest.cs
Comprehensive testing script with:
- Complete system testing functionality
- Game event simulation
- Test report generation

### 5. ENDLESS_RUNNER_TUTORIAL_GUIDE.md
Detailed user guide

## Core Features

### Smart Capability Assessment
- **Single Button Mode**: Can only jump, double-tap to switch lanes, cannot shoot
- **Dual Button Mode**: Can jump, switch lanes, and shoot
- Automatically adjusts tutorial content based on input mode

### Dynamic Tutorial Content
- Use button icon placeholders: `{primary}`, `{secondary}`, `{jump}`, `{shoot}`, `{laneswitch}`
- Filter tutorial steps based on player capabilities
- Support automatic and manual progression

### Instant Hint System
- 3 consecutive collisions → Display avoidance hints
- 5 consecutive missed coins → Display collection hints
- 10 seconds without action → Display operation hints
- Low score state → Display scoring hints

## Quick Setup Steps

1. **Create Tutorial Manager**
   ```csharp
   // Create GameObject in scene, add components
   EndlessRunnerTutorial + EndlessRunnerTutorialUI
   ```

2. **Create UI**
   ```csharp
   // Right-click EndlessRunnerTutorialUI component → "Create Tutorial UI Prefab"
   ```

3. **Set Content**
   ```csharp
   // Right-click EndlessRunnerTutorial component → "Setup Default Tutorial Steps"
   ```

4. **Add Hint System**
   ```csharp
   // Create GameObject, add EndlessRunnerHintSystem component
   // Right-click component → "Setup Default Hint Content"
   ```

## Special Features

- **Personalized Experience**: Each player sees different tutorial content
- **Smart Hints**: Automatically help when players encounter difficulties
- **Dynamic Icons**: Display specific button icons instead of abstract descriptions
- **Easy to Extend**: Can easily add new tutorial types and hints
- **Complete Testing**: Provides comprehensive testing tools

## Player Capability Assessment

The system automatically assesses player capabilities based on `DynamicInputManager` input mode:

| Input Mode | Lane Switch | Shooting | Jumping |
|-----------|-------------|----------|---------|
| SingleButtonHolding | Double-tap | ❌ | ✅ |
| SingleButtonLite | Double-tap | ❌ | ✅ |
| DualButtonHolding | Secondary button | ✅ | ✅ |
| DualButtonLite | Secondary button | ✅ | ✅ |

## Tutorial Content Configuration

### Tutorial Step Structure
```csharp
public class TutorialStep
{
    public string title;           // Tutorial title
    public string description;     // Tutorial description
    public string instruction;     // Operation instructions
    public bool requiresLaneSwitch; // Whether lane switching is required
    public bool requiresShooting;   // Whether shooting is required
    public bool requiresJump;       // Whether jumping is required
    public bool isOptional;         // Whether tutorial is optional
}
```

### Button Icon Placeholders
You can use the following placeholders in tutorial text:
- `{primary}` - Primary button icon
- `{secondary}` - Secondary button icon
- `{jump}` - Jump button icon
- `{shoot}` - Shoot button icon
- `{laneswitch}` - Lane switch button icon

### Example Tutorial Content
```csharp
new TutorialStep
{
    title = "Jump to Avoid Obstacles",
    description = "When you encounter obstacles, you can jump to avoid them.",
    instruction = "Press {jump} to jump",
    requiresLaneSwitch = false,
    requiresShooting = false,
    requiresJump = true
}
```

## Hint System Configuration

### Hint Trigger Conditions
- **Consecutive Obstacle Collisions** - 3 consecutive obstacle hits
- **Consecutive Missed Coins** - 5 consecutive missed coins
- **Time Without Action** - 10 seconds without action
- **Low Score Threshold** - Score below 100 points

### Hint Content Structure
```csharp
public class HintData
{
    public string hintType;        // Hint type
    public string message;         // Hint message
    public bool requiresLaneSwitch; // Whether lane switching is required
    public bool requiresShooting;   // Whether shooting is required
    public bool requiresJump;       // Whether jumping is required
    public float priority;          // Priority
}
```

## Customizing Tutorials

### Adding New Tutorial Steps
1. Edit the `tutorialSteps` array in the `EndlessRunnerTutorial` component
2. Set appropriate title, description, and instructions
3. Set capability flags based on operation requirements
4. Use button icon placeholders

### Adding New Hint Types
1. Edit the `hints` array in the `EndlessRunnerHintSystem` component
2. Set hint type and message
3. Configure trigger conditions and capability requirements

### Customizing UI Styles
1. Adjust color settings in the `EndlessRunnerTutorialUI` component
2. Set font resources
3. Adjust animation parameters
4. Click "Apply UI Style" to apply changes

## Integration with Existing Games

### Integration in CartGameManager
```csharp
public class CartGameManager : MonoBehaviour
{
    private EndlessRunnerTutorial tutorial;
    private EndlessRunnerHintSystem hintSystem;
    
    void Start()
    {
        tutorial = FindObjectOfType<EndlessRunnerTutorial>();
        hintSystem = FindObjectOfType<EndlessRunnerHintSystem>();
        
        // Start tutorial
        if (tutorial != null)
        {
            tutorial.StartTutorial();
        }
    }
    
    // Record player actions
    public void OnPlayerAction()
    {
        if (hintSystem != null)
        {
            hintSystem.RecordPlayerAction();
        }
    }
}
```

### Integration in Game Objects
```csharp
// In Obstacle.cs
public class Obstacle : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Show obstacle-related hints
            EndlessRunnerHintSystem hintSystem = FindObjectOfType<EndlessRunnerHintSystem>();
            if (hintSystem != null)
            {
                hintSystem.ShowHint("obstacle");
            }
        }
    }
}
```

## Debugging and Testing

### View Player Capabilities
```csharp
EndlessRunnerTutorial tutorial = FindObjectOfType<EndlessRunnerTutorial>();
string capabilities = tutorial.GetPlayerCapabilityDescription();
Debug.Log($"Player Capabilities: {capabilities}");
```

### View Hint Status
```csharp
EndlessRunnerHintSystem hintSystem = FindObjectOfType<EndlessRunnerHintSystem>();
string status = hintSystem.GetHintStatus();
Debug.Log($"Hint Status: {status}");
```

### Manually Trigger Tutorials
```csharp
// Show specific tutorial
tutorial.ShowSpecificTutorial("Jump");

// Check if tutorial should be shown
bool shouldShow = tutorial.ShouldShowTutorial("Lane Switch");
```

## Best Practices

1. **Progressive Tutorials** - Start with basic operations, gradually introduce complex features
2. **Contextual Relevance** - Show relevant hints when players need them
3. **Avoid Information Overload** - Only show one tutorial step at a time
4. **Provide Skip Options** - Let players choose to skip tutorials
5. **Test Different Input Modes** - Ensure all input modes have appropriate tutorials

## Troubleshooting

### Common Issues

**Q: Tutorial not displaying**
A: Check if `showTutorialOnStart` is enabled, ensure UI components are properly referenced

**Q: Button icons not displaying**
A: Ensure `DynamicInputManager` is properly configured with button icons

**Q: Hint system not working**
A: Check if `CartGameManager` reference is correct, ensure game data is updating normally

**Q: UI styles not applying**
A: Ensure font resources are assigned, click "Apply UI Style" button

### Debug Commands
- Right-click `EndlessRunnerTutorial` component and select "Setup Default Tutorial Steps"
- Right-click `EndlessRunnerHintSystem` component and select "Setup Default Hint Content"
- Right-click `EndlessRunnerTutorialUI` component and select "Create Tutorial UI Prefab"

## Extension Features

### Adding New Input Capabilities
1. Add new capability assessment in the `EvaluatePlayerCapabilities()` method
2. Add corresponding capability flags in `TutorialStep` and `HintData`
3. Update filtering logic to support new capabilities

### Adding New Tutorial Types
1. Create new tutorial steps or hint types
2. Add handling in corresponding display logic
3. Update UI to support new content types

### Internationalization Support
1. Extract tutorial text to localization system
2. Dynamically load text based on language settings
3. Ensure button icons display correctly in different languages

This smart tutorial system provides a personalized learning experience for the Endless Runner game, ensuring that each player receives appropriate guidance based on their capabilities. 