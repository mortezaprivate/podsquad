# PodSquad — Design Document

**Immersive Storytelling & Data Exploration for Whale Conservation**
DECO3801 — Brief 9

---

## 1. Concept

The player controls a humpback whale migrating from the Great Barrier Reef to Antarctica. Along the way, scripted encounters show how human activity has impacted this journey — shipping, fishing, pollution, sonar, and more. Each encounter is backed by real scientific data and research.

The game is a **linear migration journey** (the "main trunk") with **encounter branch-offs** that occur in a scripted sequence. Between encounters, the player swims freely within a corridor, managing oxygen, pinging companions, and following a navigation line.

The goal is not to "win" but to **experience** the migration and understand the threats through immersive, interactive storytelling.

---

## 2. Architecture (1-2 Developer Scale)

### Principles
- **One central manager** (`GameManager`) instead of seven singletons
- **C# events on owning classes** for direct communication (WhaleVitals → OxygenBarUI)
- **EventBus only for global broadcasts** (game over, companion death, segment transitions)
- **ScriptableObjects for data** (encounter definitions, migration segments)
- **Direct references** where natural (encounters access the player whale directly)

### System Overview

```
GameManager (singleton, DontDestroyOnLoad)
├── Game state (Menu → Playing → Paused → GameOver → Victory)
├── Player whale reference
├── Companion roster (List<CompanionData>)
├── Migration progress (0 → 1)
└── Scene loading (additive segments)

Player Whale (GameObject)
├── WhaleInput         — reads keyboard, exposes values
├── WhaleMovement      — swim/dive/bank (reads from WhaleInput)
├── WhaleVitals        — oxygen (0-100), health (hearts), surface detection
├── WhaleCall          — sonar ping, distortion, baby whispering
├── WhaleState         — state machine (Swimming/Entangled/Stunned/Dead)
├── WhaleGenerator     — procedural mesh (existing)
└── WhaleTail          — tail animation (existing)

Migration System
├── MigrationPath      — Catmull-Rom spline from waypoints
├── MigrationManager   — tracks progress, loads segments
└── NavigationLine     — LineRenderer showing path ahead, fades near threats

Encounter Framework
├── EncounterDefinition   — ScriptableObject: ID, effects, prefab, facts
├── EncounterEffect       — struct: type (OxygenDrain/CallDistort/etc), magnitude
├── EncounterTriggerZone  — collider in scene, references definition
└── BaseEncounterController — abstract lifecycle: Start/Update/End
```

### Communication Pattern

```
Direct C# events (most communication):
  WhaleVitals.OnOxygenChanged → OxygenBarUI
  WhaleVitals.OnHealthChanged → HealthHeartsUI
  WhaleCall.OnPingSent → CallIndicatorUI
  WhaleState.OnStateChanged → WhaleTail, WhaleMovement
  GameManager.OnCompanionLost → CompanionCountUI

EventBus (global broadcasts only):
  WhaleKilledEvent → GameManager
  CompanionLostEvent → AudioManager, UIManager
  NavLineVisibilityEvent → NavigationLine
  MigrationSegmentEnteredEvent → environment colour shifts
  EncounterEnteredEvent → fact cards, threat indicators
```

---

## 3. The Migration Journey

### Structure: 4 Acts

| Act | Segment | Emotional Arc | Encounters |
|-----|---------|---------------|------------|
| **1 — Bond** | GBR + Hervey Bay | Wonder → Care | Meet Pod, Breeding (name calf), Whale Watchers |
| **2 — Threaten** | Coastal Waters | Panic → Stress | Fishing, Rubbish, Commercial Shipping |
| **3 — Break** | Open Ocean | Urgency → Fear | Rescue Whale, Oil & Gas, Submarine |
| **Resolution** | Antarctica | Relief | Arrival, scoring, companion roll call |

### Main Trunk (between encounters)

The main trunk is the player **free-swimming within a corridor** guided by the navigation line. During this time:

- **Oxygen management** — must surface to breathe
- **Sonar pings** — press E to call, hear each living companion respond
- **Water shifts** — colour/temperature change gradually between segments
- **Companion pod** — NPC whales follow in formation behind the player
- **Environmental data** — debris density, water clarity reflect real data

This is the calm between storms. It builds attachment to the pod and the ocean.

### Encounter Types

**Forced (trigger zone spans full corridor — unavoidable):**
```
════════════════════════════════════════════ path
                ┌──────────────────┐
════════════════╡  ENCOUNTER ZONE  ╞════════
                └──────────────────┘
```
Used for: Fishing, Rubbish, Shipping, Oil & Gas, Submarine

**Optional (trigger zone off the main path — player chooses):**
```
════════════════════════════════════════════ path
          │
          │← audio cue heard from distance
          ▼
     ┌──────────┐
     │ ENCOUNTER │
     └──────────┘
          │
          ▼
════════════════════════════════════════════
```
Used for: Rescue Whale, Meet Pod

**Story beats (on path, not dangerous):**
Used for: Breeding, Whale Watchers, Arrival

---

## 4. Encounter Details

### 1.0 — Meet Pod (Act 1, Optional)
**What happens:** Player hears whale calls in the distance. If they swim toward the sound, they find a small pod. The whales join as companions.
**Effects:** None
**Resolution:** 3-4 NPCs join the companion roster
**Data:** Real pod size statistics for humpback whales

### 1.1 — Breeding (Act 1, Story Beat)
**What happens:** Calf spawns beside the player. Naming prompt appears. Tutorial for the "whispering" mechanic (click calf to communicate within 100m).
**Effects:** None
**Resolution:** Calf joins as permanent companion
**Data:** Calving season/location data for east Australian humpbacks

### 1.2 — Whale Watchers (Act 1, Story Beat)
**What happens:** Boat appears on the surface. Player engages from a safe distance. A swimmer drops into the water. Resting/diving briefly disrupted.
**Effects:** Resting interrupted, minor speed disruption
**Resolution:** Boat leaves
**Data:** Hervey Bay whale watching impact research. Calf pods dive more when vessels are within 300m. Swimmers cause 50% less resting time.

### 2.1 — Fishing (Act 2, Forced)
**What happens:** Net meshes appear in the water column. Colliding with one triggers Entangled state (mash to escape). A companion can collide and die.
**Effects:** Entanglement, oxygen drain, speed reduction
**Resolution:** Navigate through or escape entanglement
**Data:** Up to 80% of whales carry entanglement scars. EAC position affects entanglement risk.
**Companion death possible:** Yes — a companion can get caught in a net

### 2.2 — Rubbish (Act 2, Forced)
**What happens:** Debris field fills the water. Nets hanging from above block surfacing in zones. Microplastic particle effects.
**Effects:** PreventSurfacing (in zones), SpeedReduction
**Resolution:** Navigate through
**Data:** Humpback whales ingest ~200,000 pieces of microplastic per day. Entanglement can cause fatigue, compromised feeding, death.

### 2.3 — Commercial Shipping (Act 2, Forced)
**What happens:** Ship shadows pass overhead. Engine noise is overwhelming. Calls are distorted — can't hear companions. Calf gets separated. Player must find calf by pinging.
**Effects:** CallDistortion, NavigationDisrupt, companion separation
**Resolution:** Find calf by following ping responses through the noise
**Data:** ~20,000 whales killed by ship strikes yearly. Vessel traffic tripled 2013-2019 in whale habitats. Noise masks mother-calf communication.
**Companion death possible:** Yes — calf can be hit if not found in time

### 3.1 — Rescue Whale (Act 3, Optional)
**What happens:** Distress call heard. If player follows, they find a whale entangled in fishing gear, unable to surface. Player approaches and uses Call to communicate, then escorts the whale to the surface.
**Effects:** None (the rescued whale has effects on it)
**Resolution:** If saved, new companion joins. If ignored or whale dies, mourning beat.
**Data:** Companion whale behaviour in entanglement incidents. Whales lift entangled whales to surface to breathe.
**Companion gain possible:** Yes — rescued whale joins

### 3.2 — Oil & Gas (Act 3, Forced)
**What happens:** Seismic air gun pulses. Periodic stun effect (screen shake, brief immobility). Calls become distorted. Behaviour disrupted.
**Effects:** PeriodicStun, CallDistortion
**Resolution:** Escape the seismic survey zone
**Data:** Air gun frequency overlaps with humpback social calls. Tagged whales increase call rate in response. Potential masking of vocalisations.

### 3.3 — Submarine (Act 3, Forced — Final Gauntlet)
**What happens:** Submarine appears. Sonar pulses cause escalating damage. Navigation line disappears completely. Communication cut off. If the player stays too close for too long, death. Must navigate through blind.
**Effects:** ProximityDamage (escalating), NavigationDisrupt (total), CallDistortion (total)
**Resolution:** Survive passage
**Data:** RAN sonar causes decompression sickness symptoms, masking of biological sounds, abandonment of activities, tissue damage leading to injury or death.

### 3.4 — Arrival (Resolution, Story Beat)
**What happens:** Light returns. Ice appears. Krill swarms. The surviving pod arrives in Antarctica. Companion roll call — each named companion shown (alive or lost, with cause of death). Score screen.
**Effects:** None
**Resolution:** Game complete
**Data:** Antarctic feeding ground significance, migration distance statistics

---

## 5. Core Mechanics

### Oxygen
- Bar visible on HUD (0-100)
- Drains at `oxygenDrainRate` while submerged
- Refills at `oxygenRefillRate` while at the surface
- Encounters can increase drain rate (`oxygenDrainMultiplier`) or block surfacing (`canSurface = false`)
- At 0: player takes 1 heart of damage, oxygen refills to 20% (gasp)

### Health
- 3 hearts (integer, not a bar)
- Hearts shown as icons on HUD
- Screen reddening (vignette shader) as hearts decrease
- Lost by: oxygen depletion, collision with ships, submarine proximity, entanglement damage
- At 0: game over, score shown

### Sonar Ping / Whale Call
- Press E to send a ping
- `OverlapSphere` finds companions in range (80m)
- Each living companion responds (audio + visual ripple)
- Distortion from encounters suppresses responses randomly
- "Whispering" variant: short-range (15m), calf only, F key / interact

### Movement
- WASD free-roam within the migration corridor
- Space = ascend, Left Ctrl = descend
- Navigation line guides toward the next waypoint
- No mouse-look — camera follows whale direction
- Encounters can lock movement (Entangled, Stunned states)

### Companions
- Start alone, collect whales along the journey
- Each companion has a name (player-assigned or default)
- NPCs follow in formation behind the player
- Encounters can kill companions
- Final score based on how many survive to Antarctica

---

## 6. Data Integration (Brief Requirement)

### Environment reflects real data
| Data Source | What It Drives | Player Sees |
|---|---|---|
| Sea surface temperature (IMOS/AODN) | Water colour gradient per segment | Warm turquoise (GBR) → cold deep blue (Antarctic) |
| Microplastic concentration (NCEI) | Debris density in Rubbish encounter | More particles where data shows higher concentration |
| Vessel traffic (AIS) | Ship frequency in Shipping encounter | Ship count matches real lane density |
| Entanglement records | Net placement in Fishing encounter | Higher risk zones based on EAC proximity data |

### Fact cards after encounters
Brief educational cards shown after each encounter. Include:
- The real-world statistic or finding
- The data source / citation
- A brief "what you just experienced" connection

### Whale call audio
Real humpback whale recordings (NOAA/Cornell Bioacoustics Research Program) used for:
- Player sonar ping
- Companion responses
- Mother-calf whispering
- Distress call (rescue encounter approach cue)

---

## 7. Scenes

| Scene | Type | Contents |
|---|---|---|
| `Bootstrap` | Persistent | GameManager, AudioManager references, EventBus |
| `MainMenu` | Standalone | Title, name whale, start game |
| `Segment_GBR` | Additive | Reef geometry, warm water params, encounters 1.0-1.2 |
| `Segment_Coastal` | Additive | Open water, nets, ships, encounters 2.1-2.3 |
| `Segment_OpenOcean` | Additive | Dark water, oil rigs, submarine, encounters 3.1-3.3 |
| `Segment_Antarctic` | Additive | Ice, krill, arrival zone, encounter 3.4 |

Each segment is owned by one person to avoid scene merge conflicts.

---

## 8. Build Order

### Phase 1 — Foundation (Week 1-2)
- [x] EventBus
- [x] GameManager
- [x] Event types (VitalEvents, EncounterEvents, CompanionEvents, CallEvents, NavigationEvents)
- [x] Folder structure
- [x] WhaleInput (extracted from WhaleMovement)
- [x] WhaleVitals (oxygen + health)
- [x] WhaleState (state machine)
- [x] WhaleCall (sonar ping)
- [x] Encounter framework (Definition, Effect, TriggerZone, BaseController)
- [x] MigrationPath (Catmull-Rom spline)
- [x] MigrationManager (progress tracking)
- [x] NavigationLine (LineRenderer)
- [x] NPCWhaleAI (follow formation)
- [ ] Refactor existing WhaleMovement to read from WhaleInput
- [ ] Make OceanWavesStylised.SampleHeight() public
- [ ] Basic HUD (oxygen bar, health hearts)

### Phase 2 — Playable Loop (Week 2-4)
- [ ] Wire up WhaleVitals to OceanWavesStylised (surface detection)
- [ ] HUD: oxygen bar, health hearts, call indicator
- [ ] Place migration waypoints in scene
- [ ] Infinite ocean (re-centre grid on player)
- [ ] First forced encounter: Fishing (simplest threat)
- [ ] First story beat: Breeding (calf spawns, naming)
- [ ] Companion following works in-game

### Phase 3 — All Encounters (Week 4-7)
- [ ] Whale Watchers
- [ ] Rubbish
- [ ] Commercial Shipping (calf separation + find by ping)
- [ ] Rescue Whale (optional detour)
- [ ] Oil & Gas (seismic stun)
- [ ] Submarine (proximity death, total nav loss)
- [ ] Arrival (score, companion roll call)

### Phase 4 — Data & Polish (Week 7-10)
- [ ] Fact cards with real data/citations
- [ ] Real whale call audio integration
- [ ] Water colour/temperature per segment from data
- [ ] Health vignette shader
- [ ] Main menu + naming screen
- [ ] Victory/game over screens
- [ ] Leaderboard (local)
- [ ] Audio: ambient, threats, underwater filter
- [ ] Playtest + balance

---

## 9. File Structure

```
Assets/
├── Scenes/
│   ├── Bootstrap.unity
│   ├── MainMenu.unity
│   ├── Segment_GBR.unity
│   ├── Segment_Coastal.unity
│   ├── Segment_OpenOcean.unity
│   └── Segment_Antarctic.unity
│
├── Scripts/
│   ├── Core/
│   │   ├── EventBus.cs
│   │   ├── GameManager.cs
│   │   └── Events/
│   │       ├── VitalEvents.cs
│   │       ├── EncounterEvents.cs
│   │       ├── CompanionEvents.cs
│   │       ├── CallEvents.cs
│   │       └── NavigationEvents.cs
│   │
│   ├── Whale/
│   │   ├── Player/
│   │   │   ├── WhaleInput.cs
│   │   │   ├── WhaleMovement.cs ← refactor to read from WhaleInput
│   │   │   ├── WhaleVitals.cs
│   │   │   ├── WhaleCall.cs
│   │   │   └── WhaleState.cs
│   │   ├── NPC/
│   │   │   └── NPCWhaleAI.cs
│   │   └── Shared/
│   │       ├── WhaleGenerator.cs ← move via Unity Editor
│   │       └── WhaleTail.cs      ← move via Unity Editor
│   │
│   ├── Ocean/                     ← move existing ocean scripts here via Unity Editor
│   │
│   ├── Migration/
│   │   ├── MigrationPath.cs
│   │   ├── MigrationManager.cs
│   │   ├── MigrationSegment.cs
│   │   └── NavigationLine.cs
│   │
│   ├── Encounters/
│   │   ├── Framework/
│   │   │   ├── EncounterDefinition.cs
│   │   │   ├── EncounterEffect.cs
│   │   │   ├── EncounterTriggerZone.cs
│   │   │   └── BaseEncounterController.cs
│   │   ├── Act1_Bond/
│   │   ├── Act2_Threaten/
│   │   ├── Act3_Break/
│   │   └── Resolution/
│   │
│   ├── Camera/
│   ├── UI/
│   │   ├── HUD/
│   │   ├── Screens/
│   │   └── Encounter/
│   ├── Audio/
│   ├── Data/
│   └── Shaders/
│
├── Data/
│   ├── Encounters/    ← EncounterDefinition assets
│   ├── Segments/      ← MigrationSegment assets
│   └── Whales/        ← CompanionWhaleData assets
│
├── Prefabs/
│   ├── Player/
│   ├── NPCs/
│   ├── Encounters/
│   ├── Environment/
│   └── UI/
│
├── Audio/
│   ├── WhaleCalls/
│   ├── Ambient/
│   └── SFX/
│
├── Materials/
└── Settings/
```

---

## 10. Existing Scripts — Migration Plan

These scripts currently live in `Assets/Scripts/`. Move them through the **Unity Editor** (not filesystem) to preserve `.meta` references:

| Script | Move To | Changes Needed |
|---|---|---|
| `WhaleMovement.cs` | `Scripts/Whale/Player/` | Read from WhaleInput instead of Keyboard.current. Add `speedMultiplier`, `movementLocked` |
| `WhaleCamera.cs` | `Scripts/Camera/` | Add camera shake support |
| `WhaleGenerator.cs` | `Scripts/Whale/Shared/` | None |
| `WhaleTail.cs` | `Scripts/Whale/Shared/` | None |
| `OceanWavesStylised.cs` | `Scripts/Ocean/` | Make `SampleHeight()` public |
| `OceanFoam.cs` | `Scripts/Ocean/` | None |
| `UnderwaterEffect.cs` | `Scripts/Ocean/` | None |
| `OceanSurface.shader` | `Scripts/Shaders/` | Already here |
| `UnderwaterVolume.shader` | `Scripts/Shaders/` | Already here |
