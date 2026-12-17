# Chicago Visual Lab: findings

M001, 17 December 2026. Nothing here has been ported to ChicagoUnity.

## Recommendation

1. **Keep the existing painted style for the world.** Buildings, roads, cars, grass and the chapel hold together well.
2. **Pixel-art people are the one change worth trying in the game.** They stand out 18 to 31 % more from what is behind
   them, cost the same to draw, and come from the same 3D rigs, so nobody has to draw frames by hand.
3. **Don't move the figures to true 0°.** They fit the straight-down buildings better, but people become hats and
   shoulders: they cover about 15 % less of the screen outdoors and lose some contrast.
4. **Don't convert the street props.** Pixel hydrants, mailboxes and papers look much the same at
   game size, and people stand out no better among them (28 to 29 % against 26 to 27 %). Pixel furniture is
   only worth it indoors, and only if the people change too.
5. **The cemetery works, in either style.** I would build it painted, so the green matches the streets around it.

Whether crisp pixel people next to soft painted cars look good is a matter of taste, and it decides point 2. Press `1` and
`3` in the street scene and judge it moving, at the game's own zoom.

## What is real here

- **Every picture is captured from the built Windows player.** None is a mockup. Only cropping, scaling and labels were added.
- **A, current style:** your own figure sheets and street art, copied unchanged.
- **B, true 0°:** new bakes from your rigs, which I ported from Godot to a Unity editor tool. As a check, the port re-baked the
  10° sheets: the outlines overlap 99 % with yours, and the mean colour difference is under 1.3 %.
- **C, pixel art:** new, from the same rigs. Each art pixel is chosen from the material, light and height under it; the sheets
  are not shrunken pictures. At 1080p and the on-foot zoom, one art pixel is exactly 2 x 2 screen pixels.
- **Light:** ChicagoUnity's formulas for lamps, hour and noir colour, rebuilt. Rain and the vignette are left out.
- **Cemetery and chapel:** made here in both treatments, since the game has none. "Existing style" there means my painting in that style.

## The pictures

| | |
| --- | --- |
| The same four people, game scale and 2x | [game scale](screenshots/01_lineup_game_scale.png), [2x](screenshots/02_lineup_2x.png) |
| Street, all four looks | [night](screenshots/03_street_night_game_scale.jpg), [day](screenshots/04_street_day_game_scale.jpg), [night at 2x](screenshots/05_street_night_2x.jpg) |
| Speakeasy, all four looks | [game scale](screenshots/06_speakeasy_game_scale.jpg) |
| Cemetery | [gate at night](screenshots/07_cemetery_gate_night_game_scale.jpg), [graves at 1.7x](screenshots/08_cemetery_graves_2x.jpg), [the whole block by day, dusk and night](screenshots/09_cemetery_block_hours.jpg) |
| Animation | [walk cycles](screenshots/walk_cycles.gif), [street](screenshots/motion_street_current_vs_hybrid.gif), [speakeasy](screenshots/motion_speakeasy_current_vs_hybrid.gif), [cemetery](screenshots/motion_cemetery_current_vs_hybrid.gif) (existing left, hybrid right) |

![Street at night, four looks](screenshots/03_street_night_game_scale.jpg)
![The whole block](screenshots/full_cemetery_block_dusk_current.jpg)

## The three kinds of figure

| | A: current 10° | B: overhead 0° | C: pixel art |
| --- | --- | --- | --- |
| Readability | Good by day, soft in the dark | Weakest: hat and shoulders | Best: dark outline, clear steps of tone |
| Contrast with the background, against A | baseline | 0 to 9 % lower | 18 to 31 % higher |
| Screen area covered, against A | baseline | 8 to 17 % less | 8 to 13 % more (the outline) |
| Who is who | Coat, face and legs show | Only hat and shoulder colours are left | As A, but small detail is lost |
| Fit with buildings and cars | Leans slightly; nobody notices | Exact | Same lean as A, harder edges than the cars |
| Walk | Stride reads well | Legs mostly hidden | Stride reads well |
| Zooming and turning | Free | Free | Wants a steady zoom, must not be rotated |
| Work for one more figure | One outfit description | The same | The same, plus a look at the result (the policeman's cap needed a lighter tone) |

Contrast is the mean CIELAB difference between a figure and the same view without people, shadows left out, over six views.
Raw numbers: `screenshots/readability.json`.

## Hybrid: more coherent, softer?

- **It is not softer.** Pixel art makes things crisper and harder. The softest look is the current one.
- **Street: least coherent.** People gain, props don't. At the game's zoom it holds together; closer in, crisp people beside
  soft cars is obvious.
- **Speakeasy: people and furniture match.** People stand out 29 % more than in the current art, against 18 % with pixel people
  alone. Part of that is size: I drew the pixel chairs slightly larger than yours.
- **Cemetery: most coherent.** Stones, trees and grass suit both treatments.
- **Driving is the weak spot.** The car camera zooms between 0.9 and 1.12, where an art pixel is not a whole number of screen
  pixels. A special filter in the sprite shader keeps the pixels even, slightly softened ([comparison](screenshots/10_pixel_zoom_3x.png)).

## Green space in a dense city

- **The contrast is strong.** A 940 x 620 map-pixel yard with sidewalks fills the screen on foot, so you forget the street until you reach the fence.
- **Landmarks carry it.** The chapel roof, the angel where the paths cross and the named gate make it easy to find your way.
- **Tree crowns hide people,** so they fade when Danny walks under them. The game would need the same.
- **Height works for you and against you.** From straight above, the spire hides most of the chapel's front; you see it only from the south.

## Performance

RTX 3070 Ti, i5-12600K, 1920 x 1080, release build, two runs that agree. Medians in milliseconds from the second run:

| Scene | People | CPU, all four looks | GPU, all four looks |
| --- | --- | --- | --- |
| Street | 11 | 0.36 | 0.19 |
| Street with a crowd | 511 | 0.84 to 0.86 | 0.43 to 0.44 |
| Speakeasy | 23 | 0.28 to 0.29 | 0.14 |
| Cemetery | 8 | 0.47 to 0.48 | 0.30 |

- **Style does not affect speed.** The looks differ by less than the runs do. These are small scenes, so this says nothing about the full game's frame rate.
- **Memory favours the baked sheets.** Seven figures take 7.7 MB baked and compressed, against 11.1 MB as uncompressed pixel art.
- **Files on disk favour pixel art:** 0.4 MB against 3.6 MB for the same seven figures. Props also take less memory: 0.3 MB against 1.9 MB.

## Bringing it into ChicagoUnity

Estimated from reading the `claude/chicago-unity-u004-living-city` branch, not from trying it.

| Change | Complexity | What it takes |
| --- | --- | --- |
| Unity baker (no Godot) | Low to medium | Useful whatever style you choose: U004 noted that new frames needed Godot. 7 figures are ported; the others need their outfits carried over |
| True 0° figures | Low to medium | The same sheets with a new foot position, plus the gun-aiming and lying sheets |
| Pixel people | Medium | 102 sheets today (48 standing and walking, 47 lying, 7 aiming). The grid of poses and directions is the same, but sprites need the pixel shader, and three habits have to go: tilting figures for gestures, the ±5 % body size, and turning lying figures freely |
| Pixel furniture | Medium | 78 interior pictures. Anything placed at an angle needs a drawing for each direction |
| Pixel street props | Medium | 49 pictures, little gain |
| Cemetery and chapel | Medium | One free block, its collision and map entry, the ground shader for grass and gravel, sloped roofs, fading crowns |

**If you want to go on:** pixel people behind a switch in ChicagoUnity, for one street and one room, with the gestures redrawn as poses.

**A cheaper idea I have not tested:** much of C's lead probably comes from its dark outline. Giving the current sheets a firmer
outline and more contrast would be a small change to their finishing step.

## Limits

- Readability is a contrast measurement plus my own eye. No player has compared them yet.
- Only Danny, the policeman, two civilians and three extras exist in all three styles; only standing, walking and sitting.
- I checked the live window once. Scenes, looks, hours, fog and zoom were set by the player's own capture runs, not by key presses.
- The keys, and Danny walking into walls and graves, are untested.

## Running it

`ChicagoVisualLab.exe`: `1` to `4` switch the art, `Tab` the scene, `L` the hour, `F` the fog, `P` the light per art pixel, wheel to
zoom, `Z` back to the game's zoom, `WASD` and `Shift` to move, `H` hides the key list.

Capture again: `-shots <folder>`, `-clips <folder>`, `-bench <file>`, then `python Tools/art/compare.py <shots> <clips>`.
