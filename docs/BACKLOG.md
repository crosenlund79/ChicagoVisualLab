# Backlog - deferred, not approved

Findings recorded during approved work. An entry here is never permission to implement it.

| Date | Observation | Context |
| --- | --- | --- |
| 2026-12-17 | Untested: a firmer outline and more contrast on the existing 10-degree sheets might give much of pixel art's readability for little work | M001 |
| 2026-12-17 | The Unity figure baker can replace the Godot one for new poses in ChicagoUnity; 7 figures' outfits are ported | M001 |
| 2026-12-17 | At 0 degrees one baked direction could be rotated by the engine instead of 16; the painted light would turn with it | M001 |
| 2026-12-17 | Unity sets `UnityConnectSettings.m_Enabled` to 1 whenever the lab opens, because the project is linked to a Unity cloud project; left uncommitted | M001 |
| 2026-12-17 | Answered in M003: the lab's cars were too small because the lab copied sizes from before ChicagoUnity's U002.5, which made cars 1.5 times as large | M002 |
| 2026-12-17 | Untested: the refined cars' treatment (darker edges, fuller colour, twice the resolution) on the current painted people. It did more for cars than pixel art did | M002 |
| 2026-12-17 | Opening only the house the player is in worked well and could suit ChicagoUnity | M002 |
| 2026-12-17 | The lab's streets (184 map pixels) are narrower than ChicagoUnity's since U002.5 (320, avenues 420). Cars at 150 % need the wider streets, so that size is only in the line-up | M003 |
| 2026-12-17 | Pixel people use 16 directions and step between them. `LabTurn.Nearest` could turn them evenly too, as it does for cars | M003 |
| 2026-12-18 | Key `9` now reaches 180 % on the 184-pixel streets, which only fit two lanes up to 120 %: from 130 % cars passing each other overlap near the middle line | 0.3.1 |
