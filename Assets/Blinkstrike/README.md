# Blinkstrike prototype

Open Assets/Scenes/Blinkstrike.unity and press Play.
Build from Blinkstrike > Build Windows game. Output: Builds/Windows/Blinkstrike.exe.
Keep the entire Windows build folder together when sharing the game.

Controls: WASD move, mouse aim, left mouse shoot, Space jump, R retry, Escape pause.
Level 2 unlocks Shift dash. Level 3 unlocks kill-teleport: hold right mouse while shooting a target.
One enemy projectile hit ends the attempt. Clear all targets to unlock the next level.
Medals depend on clear time. Best times, unlocked levels, sensitivity and volume use PlayerPrefs.

Current scope: four prototype arenas, four enemy types, menu, pause, settings, save data and procedural shot sound.
Visuals are placeholder primitives. Level geometry is created at runtime from explicit layouts in GameController.
The concept's multi-floor arenas, flanking AI, final weapon/enemy artwork, animation and full audio are still pending.
Manual validation so far: editor compilation, menu, first level startup and defeat screen.
Full playthrough, ability edge cases, save/reload and standalone gameplay still require testing.
The course's team presentation and shared GitHub repository are separate deliverables; no remote repository was created or modified.
