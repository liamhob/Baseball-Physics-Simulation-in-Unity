# Baseball Physics VR

A Unity-based baseball simulation project featuring realistic pitch physics, Magnus effect, and interactive batting mechanics.

## Features

### Baseball Physics Engine
- **7 Pitch Types** with unique movement characteristics:
  - Four-Seam Fastball
  - Two-Seam Fastball
  - Cutter
  - Slider
  - Curveball
  - Changeup
  - Knuckleball

- **Realistic Aerodynamics**:
  - Magnus force implementation (2.0x multiplier)
  - Drag forces based on velocity
  - Spin-dependent trajectory calculations
  - Pitch-specific calibration values

### Interactive Batting System
- **FloatingBatAimer**: Cursor-controlled bat aiming system
  - Mouse-driven bat positioning
  - Jelly-like pivot movement for realistic feel
  - 60-degree rotation constraints
  - Sweet spot indicator with visual circle
  - Adjustable bat physics parameters

### Automated Testing
- **PitchingSession**: Automatic pitch sequence system
  - Random pitch type selection
  - Strike/ball tracking
  - Live statistics display
  - Configurable pitch timing

- **StrikeZoneDetector**: Trigger-based detection
  - Real-time strike/ball determination
  - Debug logging for troubleshooting
  - Accurate collision detection with continuous dynamics

### Camera System
- **BatterPOVCamera**: First-person batter perspective
  - Fixed position behind strike zone
  - Automatic ball tracking
  - Smooth camera transitions

## Scripts

### Core Physics
- `BaseballAerodynamics.cs` - Handles drag, Magnus force, and spin physics
- `BaseballLauncher.cs` - Spawns and launches baseballs with pitch-specific parameters

### Batting Mechanics
- `FloatingBatAimer.cs` - Cursor-controlled bat positioning and rotation
- `TransparentStrikeZone.cs` - Visual strike zone with transparency control

### Game Systems
- `PitchingSession.cs` - Automated pitching sequence manager
- `StrikeZoneDetector.cs` - Strike/ball detection system
- `BatterPOVCamera.cs` - Camera controller for batter's perspective

## Calibrated Pitch Values

All pitches use Magnus multiplier of 2.0 with specific horizontal and vertical compensation:

| Pitch Type | Horizontal | Vertical |
|------------|-----------|----------|
| Four-Seam  | 0.003     | -0.03    |
| Two-Seam   | -0.02     | 0.08     |
| Cutter     | 0.0525    | 0.068    |
| Slider     | 0.035     | 0.086    |
| Curveball  | 0.0      | 0.143    |
| Changeup   | -0.018    | 0.102    |
| Knuckleball| 0.005     | 0.07     |

## Setup

1. Open project in Unity (Universal Render Pipeline)
2. Assign baseball prefab to BaseballLauncher
3. Configure strike zone trigger collider
4. Set up camera for BatterPOVCamera
5. Attach FloatingBatAimer to bat GameObject

## Controls

- **Mouse**: Move bat position (cursor-driven)
- **Batting**: Bat automatically aims at cursor position
- **Pitching**: Automatic sequence with configurable timing

## Technical Details

- **Unity Version**: Compatible with URP
- **Physics**: Continuous Dynamic collision detection for high-speed projectiles
- **Coordinate System**: 
  - X: Lateral (third to first base)
  - Y: Vertical (height)
  - Z: Pitcher to batter direction

## Key Positions

- Strike Zone Center: (0, 0.75, 18.4)
- Right-Handed Batter Pivot: (0.6, 0.75, 18.4)
- Camera Position: (0, 0.75, 19.9)

## Future Improvements

- Player model integration
- Hit detection and ball physics on contact
- Multiplayer support
- Advanced batting mechanics
- Pitch selection interface
- Performance analytics

## Credits

Inspired by Unity-3D-Magnus-Effect repository for Magnus force implementation.
