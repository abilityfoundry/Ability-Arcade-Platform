# Endless Runner Tutorial System - Queued Auto-Trigger

## Changes Made

### Added Tutorial Queue System
**Problem:** New tutorials were interrupting current tutorials, making them hard to read.

**Solution:** Implemented a tutorial queue system that waits for current tutorial to finish before showing the next one.

## Current Behavior

### Pre-Game Tutorial
1. Game starts → Show "Press button to start" (5 seconds)
2. Player presses button → Game starts, tutorial disappears

### In-Game Tutorials (Queued Auto-Trigger)
Tutorials are queued and shown sequentially:

- **Jump Tutorial**: Triggers when player jumps for the first time
- **Lane Switch Tutorial**: Triggers when player switches lanes for the first time  
- **Shoot Tutorial**: Triggers when player shoots for the first time
- **Coin Tutorial**: Triggers when player collects multiple coins

### Tutorial Queue Behavior
1. When a tutorial is triggered, it's added to the queue
2. If no tutorial is currently showing, the queue starts processing
3. Each tutorial shows for its full duration
4. After tutorial ends, there's a fade out animation
5. Then there's an interval before the next tutorial
6. Queue continues until all tutorials are shown

### Tutorial Display
- Each tutorial shows for its specified time (3.5-4.5 seconds)
- Fade out animation (0.5 seconds)
- 1-second interval between tutorials
- **No interruption**: New tutorials wait in queue
- Smooth fade in/out transitions

## Settings

### Tutorial Settings
- **Show Tutorial On Start**: `true` (enables tutorial system)
- **Auto Advance**: `false` (disabled auto-advance sequence)
- **Tutorial Display Time**: `4f` seconds
- **Tutorial Interval Time**: `1f` second
- **Fade Out Time**: `0.5f` second

### Individual Tutorial Times
- Jump Tutorial: `4f` seconds
- Collect Coins: `3.5f` seconds  
- Switch Lanes: `4f` seconds
- Shoot Enemies: `4f` seconds
- Combine Actions: `4.5f` seconds

## Technical Changes

### New Variables
- `tutorialQueue`: Queue to store pending tutorials
- `isProcessingQueue`: Flag to track queue processing state

### New Methods
- `ProcessTutorialQueue()`: Processes tutorials in sequence
- `ClearTutorialQueue()`: Clears all pending tutorials
- `GetQueueStatus()`: Returns current queue status

### Modified Methods
- `ShowSpecificTutorial()`: Now adds to queue instead of showing immediately
- Removed `AutoHideSpecificTutorialWithInterval()`: Replaced with queue system

### Benefits
- ✅ No tutorial interruption
- ✅ Complete tutorial reading time
- ✅ Sequential tutorial display
- ✅ Smooth transitions
- ✅ Better user experience
- ✅ Queue management system 