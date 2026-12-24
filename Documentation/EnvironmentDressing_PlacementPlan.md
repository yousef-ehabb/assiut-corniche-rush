# Environment Dressing — Placement Plan (Track 1 & Track 2)

Status: **PLAN ONLY — NOT applied to any scene.** No scene file was edited, no asset was moved/renamed/deleted, no backup was needed because nothing was changed.
Prepared: 2026-12-24 13:30 (local) · Scope: decorative roadside / promenade / harbor dressing on both race tracks only.

## Why it was not applied

Antigravity is actively driving the Unity Editor and re-saving project files through its own live bridge (`Assets/Editor/AgyLiveBridge.cs`). A coordinated edit was therefore impossible without risking a collision:

| Time | Evidence |
|---|---|
| 13:22:21–22 | Antigravity re-saved `MainMenu.unity`, `Track1_Corniche.unity` (3,373,927 B), `Track2_NightCorniche.unity` (4,421,978 B) |
| 13:23:49 | `Logs/Editor.log` + `Temp/agy_res.txt` rewritten after bridge opened Track2, entered/exited Play, reopened MainMenu |
| 13:27:22 | `MainMenu.unity` saved again (size changed 340,757 → 340,776 B) |
| 13:27:59 | `Logs/Editor.log` (1,008,271 B) and `Temp/agy_res.txt` written again (`OK|opened=Assets/Scenes/MainMenu.unity`) |
| 13:29:36 | 13 Unity/Antigravity processes still running; `Assets/Editor/AgyLiveBridge.cs` still present; no `agy_req.txt` at that instant, bridge idle only between requests |

Rule followed: *"If Unity Editor is locked/busy by Antigravity work, prepare a placement list/plan and wait/report instead of corrupting scenes — coordinate, don't overwrite Antigravity changes."*

Nothing is broken. Everything below is ready to execute once the Editor is idle and Antigravity's work is finished.

---

## 1. Rules every placement follows

- Environment dressing only. Untouched: garage, `MenuManager.cs`, `VehicleSelection.cs`, `CarController.cs`, car models/materials (Antigravity is editing `RealisticCC0/Cars/NightSUV` + `PatrolInterceptor`), UI, checkpoints, power-up pads, spawn points, cameras, `RaceManager`, road meshes, barriers, skid marks, player `VisualModel` hierarchies.
- **No colliders** on any new object. Everything is also outside the outer guardrail so nothing can ever intrude on the driving line; if a cloned prefab unexpectedly carries a collider, the Collider component is removed on the clone only.
- **No scripts, no world-builder, no runtime generator.** Fixed hand-authored static placements saved in the scene.
- **Ground-height caution:** Track 1 pavement top is `y=0`, beach sand top is `y=-0.45`; Track 2 road is `y≈2.3–2.4`, harbor waterfront / East Harbor Pier top `y=3.0 / 2.9`, South Lighthouse Pier top `y=1.1`. Placing at the wrong y makes objects float or sink.
- Prefer **cloning existing RealisticCC0 prefab instances** already in the same scene's Environment root (`DatePalm`, `CoconutPalm`, `ModernStreetLight`, `HighwayBillboard`): they carry the correct materials, tint and `*_NightEmission.png` glow, so Track 2 night lighting stays consistent.
- **Kenney packs are second-phase / optional.**
 Reasons: `Assets/ThirdParty/Kenney/*` contains only `.fbx`/`.meta`/`.txt` — no standalone textures or materials. Their materials come from the FBX defaults and may render flat grey/white. They must be visually checked on one test instance before batch placement.

## 2. What exists already (must not be duplicated / blocked spots)

**Track 1 (`Track1_Corniche.unity`)**
- Driving band between guardrails, centre lines at `z≈-63`, `z≈+63`, `x≈±77`; outer barriers at `z≈±70.63`, `x≈±84.63`; inner barriers at `z≈±55.45`, `x≈±69.45`.
- Existing Environment items: Date/Coconut palms at `z≈-73.5` (scl 4.67/4.68) and `z≈-49` (second row); 11 `ModernStreetLight` at `z=-71.21` (x=-76,-46,-16,14,44,74) and `z=+71.21` (x=-72,-32,8,48,88); billboards at (53.97,-48.98), (-55.98,51.97), (53.97,51.98); buildings at `z≈-32..-34` and `z≈+92`; two trams at `(-16.01, 0.08, 77)` and `(26.01, 0.08, 77)`.
- Safe decoration bands: beach/sand `z≈-76…-86, y=-0.45` (palm row at -73.5), north promenade `z≈74…82, y=0` (tram at z=77, buildings front ≈82.5+), east/west open flanks `|x|≥89, y=0`, and the completely open **north infield** `x∈[-64,64], z∈[4,52], y=0` (south of it has the buildings and palm row; billboards sit near `(±54, 52)`).

**Track 2 (`Track2_NightCorniche.unity`)**
- Driving band centre lines `z≈-77`, `z≈+77`, `x≈-91`, and east bridge `x≈89–98` (elevated ramp up to `y≈7.4`). Outer barriers `z≈±84.51`, west `x≈-98.6`, east `x≈97.2`.
- Existing Environment items: 10 `ModernStreetLight` (south rim z=-84.51, corners, west/east), 3 billboards `(23.97,-3,-61.97)`, `(54.96,-3,47.98)`, `(-45.01,3,95.96)`, 1 tram `(-4.01, 3.08, 100.0)`, 8 buildings on north `z≈113.9–114.1, y=3.0` and 9 buildings on east `x≈118, y=2.9`; south harbor buildings 3 at `z≈-112, y=1.1`; 11 `ConcreteBridgePier`; `HarborBeaconLight_0..3` at `x=97, y=6.2, z=-65/-15/35/85` and `_4..6` at `(28/58/88, 5.5, -96)`.
- Safe decoration bands (solid ground outside the outer barrier only):
  - **North Harbor Waterfront slab** (`y=3.0`, spans `z≈93…163`, `x≈±230`): usable strip `z≈93.5…102`, avoiding existing billboard near x=-45 and tram near x=-4, z=100.
  - **South Lighthouse Pier** (`y=1.1`, spans `z≈-126…-98`, `x≈10.5…105.5`): usable front strip `z≈-98.3…-100.5`, shallow because building fronts are at z≈-100.3 (x≈84), -104 (x≈56), -105.7 (x≈28).
  - **East Harbor Boardwalk** (`y=2.9`, spans `x≈96…140`, `z≈-110…130`): usable strip `x≈99…105.5` between east barrier (97.2) and east building fronts (≈107.4–110).
  - **NOT usable:** the west flank outside `x≈-98.6` has no ground (open bay water at `y=-5.8`) — nothing is placed there; gap `z≈84.5…93` on the north side is unbuilt; the elevated bridge/ramp zone on the east must not be touched.

---

## 3. Track 1 — Phase 1 placements (59 items, all RealisticCC0 clones)

All items are **clones of prefab instances already present in Track 1's Environment root** (`DatePalm`, `CoconutPalm`, `ModernStreetLight`, `HighwayBillboard`), parented under new grouping objects inside/next to the Environment root. Clone = duplicate the existing instance block and rewrite its transform; materials, textures and any night-emission maps come along unchanged. **Colliders: none** (strip if the source instance carries one). Nothing sits on the road band (`|z|≤70.6` / `|x|≤84.6`); the infield group stays inside the inner barriers (`|z|≤55.45` / `|x|≤69.45`).

### 3.1 Beach palm row (`Dressing_T1_BeachPalms`)
| Field | Value |
|---|---|
| Asset | alternate `DatePalm` / `CoconutPalm` (existing south-row instances, scl 4.67–4.68) |
| Count | **12** |
| Position | `x = -77, -63, -49, -35, -21, -7, 7, 21, 35, 49, 63, 77` · `y = -0.45` · `z = -78.5` |
| Yaw | 0 ± small per-item variation (0/90/180/270 mix, as existing rows do) |
| Scale | (3.9, 3.9, 3.9) alternating (4.0, 4.0, 4.0) |
| Band | beach sand top `y=-0.45`, `z∈[-104,-72]`; row sits behind the existing `z≈-73.5` palm row and before the sea edge |
| Collider | none |
| Note | Existing south palms are at `z≈-73.5` (12) and `z≈-49` (6). This row extends the palm grove seaward; keep `y=-0.45` exactly or trunks float/sink. |

### 3.2 North promenade palms (`Dressing_T1_Promenade`)
| Field | Value |
|---|---|
| Asset | `CoconutPalm` / `DatePalm` clone |
| Count | **11** |
| Position | `x = -80, -64, -48, -32, -16, 0, 16, 32, 48, 64, 80` · `y = 0` · `z = 80.8` |
| Yaw | 0/90/180/270 variation |
| Scale | (3.7, 3.7, 3.7) / (3.8, 3.8, 3.8) alternating |
| Band | north pavement `y=0`; behind the `z=+71.21` lamp row and the two trams at `z=77`, in front of building fronts (≈`z=82.5+`) |
| Collider | none |
| Note | Trams sit at `(-16.01, 0.08, 77)` and `(26.01, 0.08, 77)`; palms are 3.8 m behind them at `z=80.8`, clear horizontally. Verify the two near `x=-16` and `x=32` against the tram pantograph silhouette in the first render. |

### 3.3 East/West flank palms + lamps (`Dressing_T1_Flanks`)
| Field | Value |
|---|---|
| Assets | palms: `DatePalm`/`CoconutPalm` clone; lamps: `ModernStreetLight` clone (scl 4.33 already in scene) |
| Palms | **10** — `x = ±94`, `z = -48, -24, 0, 24, 48`, `y = 0`, yaw varied, scl (4.2, 4.2, 4.2) |
| Lamps | **6** — `x = ±89.5`, `z = -44, 0, 44`, `y = 0`, yaw `+90` (west side, arm toward road) / `-90` (east side), scl (4.33, 4.33, 4.33) |
| Band | pavement outside the outer barrier (`|x|≈84.63`), `x∈[84.6, 100]`, `z∈[-72, 140]` |
| Collider | none |
| Note | Lamp yaw assumes the arm reaches toward local −X/+X after ±90° yaw; confirm on the first clone and flip sign if the arm points away from the road. Clones keep the prefab's glowing lamp material (`*_NightEmission.png`); if the source `ModernStreetLight` carries a realtime `Light` component, keep it only if frame time holds, else enable emission-only on flank clones. |

### 3.4 Infield "Corniche Park" (`Dressing_T1_Park`)
Completely empty infield north half, `x∈[-64, 64]`, `z∈[4, 52]`, ground `y=0` (pavement slab). South infield holds the three buildings and the two corner billboards — do not enter `z<0`.

| Item | Asset | Count | Positions `(x, 0, z)` | Yaw | Scale |
|---|---|---|---|---|---|
| Park palms | `DatePalm`/`CoconutPalm` clone | **12** | `(±56, 12)`, `(±28, 12)`, `(±56, 44)`, `(±28, 44)`, `(±62, 28)`, `(±24, 28)` | varied 0/90/180/270 | (4.0, 4.0, 4.0) |
| Park lamps | `ModernStreetLight` clone | **6** | `(±42, 10)`, `(±42, 45)`, `(±16, 28)` | 0 (default) | (4.0, 4.0, 4.0) |
| Park billboards | `HighwayBillboard` clone | **2** | `(0, 0, 47)` and `(0, 0, 8)` | `180` at z=47 · `0` at z=8 | (7.2, 7.2, 7.2) |

- Billboard front is assumed local **+Z**: yaw 0 faces +Z (north), yaw 180 faces −Z (south). Verify with the first clone and rotate in 90° steps if needed. At scl 7.2 a billboard is ≈10.3 m wide × ≈13.6 m tall × ≈2.4 m deep — the `z=47` board's back edge clears the inner barrier at `z≈55.45` by ≈6 m, and the `z=8` board clears the building zone (`z<0`) by ≈6.5 m.
- Lamps at `(±42, 10)` / `(±42, 45)` / `(±16, 28)` have ≥7 m clearance to every palm trunk. Total park-group items: **20**.

### 3.5 Track 1 Phase 1 totals
| Area | Palms | Lamps | Billboards | Items |
|---|---|---|---|---|
| Beach row | 12 | 0 | 0 | 12 |
| North promenade | 11 | 0 | 0 | 11 |
| East/West flanks | 10 | 6 | 0 | 16 |
| Corniche Park | 12 | 6 | 2 | 20 |
| **Total** | **45** | **12** | **2** | **59** |

All 59 reuse existing RealisticCC0 materials; **0 new assets imported, 0 colliders, 0 scripts, 0 edits to road/barriers/checkpoints/power-ups/HUD** in this track. Expected visual: Track 1 gains a second palm row on the beach, a tree-lined north promenade, flanking palm/street-lamp avenues on both side straights, and a green park (palms + lit lamps + two billboards) filling the empty north infield.

---

## 4. Track 2 — Phase 1 placements (57 items, all RealisticCC0 clones)

Same clone rule as Track 1, using Track 2's own instances (`DatePalm`, `CoconutPalm`, `ModernStreetLight`, `HighwayBillboard`) so the night materials / `*_NightEmission.png` glow stay identical to the rest of the harbor. **Colliders: none.** Nothing is placed on the road band, the elevated east bridge/ramp deck, the west side (`x<-98.6`, open bay water) or the unbuilt north gap `z≈84.5…93`.

### 4.1 North Harbor Waterfront (`Dressing_T2_Waterfront`) — slab top `y=3.0`, z≈93…102
| Item | Asset | Count | Positions | Yaw | Scale |
|---|---|---|---|---|---|
| Waterfront lamps | `ModernStreetLight` clone | **7** | `(-92, 3, 94.6)`, `(-34, 3, 94.6)`, `(-20, 3, 94.6)`, `(8, 3, 94.6)`, `(30, 3, 94.6)`, `(76, 3, 94.6)`, `(88, 3, 94.6)` | 180° (arm toward track, −Z) | (4.33, 4.33, 4.33) |
| Waterfront billboards | `HighwayBillboard` clone | **2** | `(-68, 3, 95.0)` and `(56, 3, 95.0)` | 180° (face −Z toward track) | (7.2, 7.2, 7.2) |
| Waterfront palms | `CoconutPalm` / `DatePalm` clone | **14** | `x = -88, -76, -64, -52, -30, -18, 12, 24, 36, 48, 60, 72, 84, 96`, `y = 3.0`, `z = 100.2` | varied 0/90/180/270 | (4.0 / 4.1) alternating |

Clearances (at scl 7.2 a billboard is ≈10.3 m wide in x, ≈2.45 m deep in z):
- Existing waterfront billboard `(-45.01, 3, 95.96)` and tram `(-4.01, 3.08, 100.0)` are untouched; the new billboards sit at x = −68 (spans −73.2…−62.8) and x = 56 (spans 50.8…61.2), and the palm row deliberately skips the tram gap (`x = -6…10`).
- Billboards at `z = 95.0` span `z = 93.8…96.2`, giving ≈4 m to the palm row at `z = 100.2` (crowns should clear; if a crown brushes the back of a board, nudge that palm to `z = 101` or drop its scl to 3.7).
- Palm row sits just in front of building fronts (`z≈102–106`); if fronds poke a facade in the first render, move only the offending palm ≈1 m toward the road (`z = 99.2`). Palm at `x = -52` is ≈3.5 m diagonally from the existing billboard's near corner — check and shift to `x = -55` if it visually touches.
- Lamp `x = -34` is 5.8 m from the existing billboard's edge, clear.

### 4.2 South Lighthouse Pier (`Dressing_T2_SouthPier`) — top `y=1.1`, front strip z≈−98.3…−100.5
| Item | Asset | Count | Positions | Yaw | Scale |
|---|---|---|---|---|---|
| Pier palm pairs | `CoconutPalm` / `DatePalm` clone | **8** | `x = 15, 21, 39, 45, 67, 73, 97, 103`, `y = 1.1`, `z = -99.8` | varied | (3.4, 3.4, 3.4) |
| Pier lamps | `ModernStreetLight` clone | **3** | `(30, 1.1, -99.4)`, `(56, 1.1, -99.4)`, `(91, 1.1, -99.4)` | 0° (arm toward track, +Z) | (4.0, 4.0, 4.0) |

- Existing `HarborBeaconLight_4..6` ornaments sit at `(28, 58, 88, y=5.5, z=-96)`; the new lamps are ≈3.6–4.5 m diagonal from them (not coincident). If the glows read cluttered, move lamps to `x = 36, 66, 95` (still between palm pairs).
- Shallow strip: the building fronts behind are at `z≈-105.7` (Corniche x=28), `-104` (ArtDeco x=56), `-100.3` (Egyptian x=77.4…92.8). Palm pairs were kept off the building footprints (x=39/45 clear of ArtDeco start ≈49.4; x=97/103 east of the Egyptian block). Lamp `x=91` stands ≈0.9 m in front of the Egyptian front plane — verify visually; if flush, shift it to `z=-98.6`.
- Piers pan `x=10.5…105.5`; palm at `x=103` is 2.5 m inside the east edge.

### 4.3 East Harbor Boardwalk (`Dressing_T2_EastBoardwalk`) — top `y=2.9`, usable strip x≈99…105.5
| Item | Asset | Count | Positions | Yaw | Scale |
|---|---|---|---|---|---|
| Boardwalk lamps | `ModernStreetLight` clone | **7** | `x = 99.6`, `y = 2.9`, `z = -102, -84, -48, -8, 28, 78, 118` | −90° (arm toward track, −X) | (4.0, 4.0, 4.0) |
| Boardwalk billboards | `HighwayBillboard` clone | **2** | `(101.8, 2.9, -66)` and `(101.8, 2.9, 62)` | −90° (face −X toward track) | (7.2, 7.2, 7.2) |
| Boardwalk palms | `CoconutPalm` / `DatePalm` clone | **14** | `x = 104.0`, `y = 2.9`, `z = -98, -84, -56, -42, -28, -14, 0, 14, 28, 42, 84, 98, 112, 126` | varied | (3.5 / 3.6) alternating |

This row was explicitly spaced around obstacles (unlike a blind even step):
- **Elevated east bridge/ramp** (`x≈89–98`, rising to `y≈7.35` over `z≈2.33…25.66`): lamps and palms here stay at least ≈8 m clear of the ramp footprint in z; no lamp/billboard at `z≈2–26`.
- **Existing `HarborBeaconLight_0..3`** (`x=97, y=6.2, z=-65/-15/35/85`): lamps sit ≈7–37 m away in z (≥7.5 m diagonally), never coincident; billboards avoid them too.
- **Billboard footprints**: at scl 7.2 each billboard spans `z ± 5.15` (`-71.15…-60.85` and `56.85…67.15`) and `x = 100.6…103.0`. The palm row has a 28 m and a 42 m gap there, and lamps stay ≥10 m clear of billboard edges in z (pole at x=99.6 would otherwise stand 0.8 m in front of a board face).
- Boardwalk runs `z≈-110…130`; end palms/lamps stay ≥2 m inside the pier ends. East building fronts are at `x≈107.4–110`, leaving ≈4.5–7 m behind the palm row.

### 4.4 Track 2 Phase 1 totals
| Area | Palms | Lamps | Billboards | Items |
|---|---|---|---|---|
| North Harbor Waterfront | 14 | 7 | 2 | 23 |
| South Lighthouse Pier | 8 | 3 | 0 | 11 |
| East Harbor Boardwalk | 14 | 7 | 2 | 23 |
| **Total** | **36** | **17** | **4** | **57** |

Expected visual: Track 2 gains a lit palm-lined northern waterfront (extending the existing row/billboard rhythm), lamp + palm pairs on the south lighthouse pier between the three buildings, and a continuous promenade of night-glowing lamps, palms and two new billboards along the east harbor side — turning the dark outer rim into a lit corniche without adding a single collider or touching the bridge, barriers or road.

<!-- APPEND -->
