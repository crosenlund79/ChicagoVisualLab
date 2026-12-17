# Chicago Visual Lab

An isolated look-development project for Chicago, 1932. Nothing here is the game. Findings: `docs/VISUAL_LAB_REPORT.md`.

| Folder | What it is |
| --- | --- |
| `Runtime/`, `Shaders/` | the lab itself: three scenes and a line-up, style, cutaway, light and split-screen switches, capture, key test and benchmark |
| `Editor/` | the figure baker (a Unity port of the original's Godot baker), import rules, scene setup |
| `Resources/Lab/Ref/` | 107 pictures copied unchanged from ChicagoUnity (`claude/chicago-unity-u004-living-city`, 6e4a4db) for reference: the owner's own procedurally painted art, no purchased packages |
| `Resources/Lab/People10`, `People0`, `PeoplePixel` | baked here from the same rigs: 10 degrees (a check on the port), 0 degrees, pixel art |
| `Resources/Lab/Pixel`, `Painted`, `World` | drawn here by `Tools/art` |
| `Resources/Lab/Refined`, `Hybrid`, `Pixel/cars` | cars made here by `Tools/art/make_cars.py` from the outlines of the copied ones |
| `Resources/Lab/Fonts/` | Fredoka, SIL Open Font License (`Fredoka_OFL.txt`) |

Rebuild the art: `Tools/lab.ps1 Chicago.Lab.EditorTools.FigureBaker.Bake`, then `python Tools/art/paint_people.py`, `make_props.py`, `make_rooms.py`, `make_cars.py` (about five minutes), `make_world.py`.
