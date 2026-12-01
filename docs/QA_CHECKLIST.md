# Manual QA checklist

Run on the **built player**, not only in the Editor. Record the Unity version,
platform and date next to the result.

## Start-up
- [ ] Game starts without errors in the console / `Player.log`.
- [ ] Lobby is visible; all buttons react to the mouse (hover and click).
- [ ] Driver name and colour can be changed; the name field shows typed text.
- [ ] Settings: the Mute toggle shows its state; muting silences the engine hum.

## Practice match
- [ ] **Practice Alone** starts a countdown, then a 3-minute round with 4 bots.
- [ ] No pink / magenta materials anywhere (arena, karts, ramps, projectiles).
- [ ] Both ramps are visible from above; karts can drive up them.
- [ ] Driving, steering, brake / reverse and the follow camera feel correct.
- [ ] Loot boxes spin, can be picked up, and respawn.
- [ ] Each weapon fires; shield and ice shells are see-through, not solid.
- [ ] Explosions, pickups and shots play sound and show effects.
- [ ] Tab shows the leaderboard; kills and deaths update.
- [ ] Round ends, the results phase shows, and the next round starts.

## Menus
- [ ] Esc opens the menu; Esc again closes it.
- [ ] **Leave Match** returns to a working lobby; a second match can be started.
- [ ] **Quit Game** closes the player (not shown on WebGL).

## Online (needs the Node server)
- [ ] Wrong server address: lobby shows an error, **Practice Alone** still works.
- [ ] Quick Battle / Create Room / Join by Code connect to a running server.

## Performance
- [ ] Stable frame rate for a full round; memory does not keep growing.
