# Chicago Visual Lab: findings

v0.2.0 (M002), 17 December 2026. It adds cars, interiors, rain and split-screen to v0.1; the [v0.1 findings](#v01-people-props-and-the-cemetery)
follow below. Nothing here has been ported to ChicagoUnity.

## Recommendation

| | Keys | Why |
| --- | --- | --- |
| **1. Try this in the game** | `3` + `6`: pixel people, refined painted cars, painted props | People and cars both gain where each needs it. Cars still turn freely and keep their lettering |
| **2. Cheapest step** | `1` + `6`: current people, refined cars | Same style as today, only clearer. Nothing else has to change |
| **3. If you want a pixel-art game** | `4` + `7`: pixel people, furniture and cars | One pixel size for everything that moves or can be touched. Only worth it if you go all the way |

- **I would leave out `8`, the hybrid cars.** Crisp chrome on soft paint puts two kinds of picture inside one object, and up close it looks unfinished.
- **I would leave out `2`, the overhead people.** They again stand out 4 to 8 % less than the current ones.
- **Pixel art helps people much more than cars.** People gain 23 to 35 %, cars only 2 to 7 %. Refining the painted cars gains 9 to 12 %.

The contrast figures are measured. Which one looks *right* is my judgement from captures, so decide it in the running game: press `X`.

## Four kinds of car

![Street at night, four combinations](screenshots/v0.2/03_street_night.jpg)

All four share silhouette, wheel positions and size. Seven cars: two sedans, a closed coupe, two cabriolets, a police car and a taxi.

| | 5 Painted | 6 Refined painted | 7 Pixel | 8 Hybrid |
| --- | --- | --- | --- | --- |
| What it is | Your pictures, unchanged | The same paint at twice the resolution: darker edges and seams, cleaner chrome, fuller colour | Redrawn from the same outlines, 32 directions | Painted body, pixel chrome, glass, lamps and signs |
| Contrast with the road, against 5 | baseline | 9 to 12 % higher | 2 to 7 % higher | 1 to 4 % higher |
| Contrast at the outer edge | baseline | 1 to 8 % higher | 10 % lower to 1 % higher | 5 to 12 % higher |
| Turning | Smooth | Smooth | Steps of 11.25° | Body smooth, details in steps |
| Lettering | Yes | Yes | No: "POLICE" and "TAXI" don't fit, so a star and dark marks stand in | No |
| Texture memory, all seven | 0.5 MB | 1.8 MB | 10.7 MB, uncompressed | 11.2 MB with the bodies |

- **Why pixel cars gain so little:** their dark outline helps against a pale sidewalk but disappears on dark asphalt.
- **They don't look like toy arcade cars.** Long bonnets, separate wings and running boards survive at this size.
- **Pictures:** [all cars at game scale](screenshots/v0.2/01_cars_game_scale.png), [2x](screenshots/v0.2/02_cars_2x.png), [turning](screenshots/v0.2/cars_turning.webp), [street by day](screenshots/v0.2/04_street_day.jpg)

## The questions you asked

**Pixel density.** People, props, furniture and cars all use the same art pixel: exactly 2 x 2 screen pixels at 1080p and the game's on-foot
zoom. Roads, floors and buildings stay painted in every mode. The hybrid cars are the only objects that mix the two.

**Silhouettes.** Pixel people are the clear winner: 39 to 50 % more contrast at the edge on the street and in the rooms. For cars, the refined and hybrid edges are best.

**Painted against pixel.** Pixel people beside *soft* painted cars look like two games. Beside the refined cars the gap is smaller, because those have firm dark edges too.

**Cars against people.** Cars are too small in every style, and the garage makes it obvious. A sedan is 87 map pixels long, four times
Danny's shoulder width; a real one would be about eight or nine times. This comes from your car art, so I kept it.

![Garage, four combinations](screenshots/v0.2/10_garage_2x.jpg)

**Furniture and rooms.** Pixel furniture fits pixel people well and looks heavy beside the current ones. Pieces come out about 5 % larger
because of their outline. Painted floors work under both. [Rooms north](screenshots/v0.2/08_rooms_north_night.jpg), [rooms south](screenshots/v0.2/09_rooms_south_night.jpg), [chapel](screenshots/v0.2/11_chapel_2x.jpg)

**Doors and clearance.** Danny needs 18 map pixels; house doors are 32 wide, the club's 46, garage gates 92. Scripted key presses walked Danny
through the club, the grocer's and its store room, the lounge, the garage and the chapel without getting stuck.

**Light.** One light field falls on every style, and lamps, windows and headlights are the same. No style looked out of place in it.

**Rain and darkness.** The order of the styles stays the same. Night rain takes 16 to 20 % off everyone's contrast on the street. Pixel people in night rain
still stand out as much as today's people do by day (22.3 against 22.0). [Street in the rain](screenshots/v0.2/05_street_rain.jpg), [2x](screenshots/v0.2/06_street_rain_2x.jpg), [moving](screenshots/v0.2/rain_painted_vs_pixel.webp)

**Speed.** Style makes no measurable difference. RTX 3070 Ti, i5-12600K, 1920 x 1080, release build, medians in milliseconds from two runs:

| Street | CPU | GPU |
| --- | --- | --- |
| Any combination, 48 people | 0.33 to 0.36 | 0.23 to 0.24 |
| Cutaway | 0.40 to 0.42 | 0.29 |
| Rain | 0.34 to 0.35 | 0.39 |
| Split-screen | 0.57 | 0.25 |
| Split-screen, cutaway and rain | 0.63 to 0.68 | 0.43 |
| 548 people | 1.00 to 1.30 | 0.53 to 0.55 |
| 548 people, split-screen | 1.96 to 2.06 | 0.78 to 0.79 |

**Does split-screen make comparing easier?** Yes, for small differences. Painted and refined cars are hard to tell apart from memory and obvious
side by side. Each half shows only half the width, though, so judge the overall mood on one full picture and switch with the number keys.

![Split-screen in the rain](screenshots/v0.2/12_split_screen_rain.jpg)

## Cutaway

![Roofs on and cutaway](screenshots/v0.2/07_cutaway_day.jpg)

- `V` takes off roofs and upper walls. Floors, low walls, doorways, furniture, people and lamps stay. Rain and fog stay outside.
- **With roofs on, the house Danny is in opens by itself** and closes behind Danny ([animation](screenshots/v0.2/walking_indoors_split_screen.webp)). I would want this in the real game.
- The street has eleven furnished houses: flats, offices, a grocer's, a barber's, a workshop, a billiard hall and a club. The speakeasy has a lounge and a garage with two cars.
- Background buildings around the speakeasy stay closed, because there is nothing inside them. In the cemetery, only the chapel opens.

## Controls

| Key | |
| --- | --- |
| `1` `2` `3` `4` | people: current, overhead, pixel, pixel with props and furniture |
| `5` `6` `7` `8` | cars: painted, refined, pixel, hybrid |
| `V` | roofs on, or cutaway |
| `X` | split-screen; `Q` and `E` choose the left or right half for `1` to `8` and `V` |
| `Tab` | next scene: line-up, street, speakeasy, cemetery (`Shift`+`Tab` goes back) |
| `L`, `R`, `F` | day, dusk, night; rain; fog |
| `WASD` or arrows, `Shift` | walk, run |
| Wheel, `Z` | zoom, back to the game's zoom |
| `P` | light per art pixel |
| `H`, `Esc` | all keys, nothing or one line; quit |

People and cars never reset each other, and scene, hour and split-screen keep both choices.

## What is real, and limits

- **Every picture is captured from the built Windows player.** None is a mockup. Only cropping and labels were added.
- **Contrast** is the mean CIELAB difference between a car or person and the same view without it, shadows left out; "edge" is the outer 4 screen
  pixels. Cars: 11 views, people: 6. The chapel at night is an outlier at the edge (+134 %). Numbers: `screenshots/v0.2/contrast.json`.
- **No player has compared the styles yet.** I judged captures, not a play session.
- **Keys were tested by the player itself** feeding key presses to the lab, not by a person at a keyboard.
- **Cars are scenery.** Moving ones follow fixed paths and drive through Danny; parked ones block the way. People can be walked through.
- **The "coupe" pictures in ChicagoUnity are open cars,** so they are the cabriolets here, and Lefty's closed car is the coupe.

Capture again: `-shots <folder>`, `-clips <folder>`, `-tour <folder>`, `-bench <file>`, then `python Tools/art/compare.py <shots> <clips> <tour>`.

## Bringing cars and cutaway into ChicagoUnity

Estimated, not tried.

| Change | Complexity | What it takes |
| --- | --- | --- |
| Refined cars | Low | Same pictures at twice the size; each car needs its outlines traced once |
| Pixel cars | Medium to high | 32 drawings per car, plus damage, wheels and doors in every direction |
| House opens when you enter | Depends on how rooms are stored there | Low walls, doorways, and light and rain per room |

# v0.1: people, props and the cemetery

M001, 17 December 2026. Kept as written then. Where v0.2 says something else, v0.2 counts.

## Recommendation in v0.1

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
- The keys, and Danny walking into walls and graves, were untested in v0.1. v0.2 tests the keys and the doors.
