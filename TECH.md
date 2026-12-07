# Waiting Simulator 2026 — Technology Plan

Status: **engine and language decided: Godot 4 + C#** (locked 2026-10-11). Pre-prototype. Companion to [DESIGN.md](DESIGN.md). Records the stack, why, and what to verify during the prototype.

Project constraints that drove the decision:
- **Platforms:** PC (Windows, Linux) and Steam Deck only. No consoles.
- **Team:** no prior experience with Godot or Unity.
- **Assets:** mostly AI-generated art and audio, normalized by script.
- **Workflow:** mostly AI-assisted ("vibe") coding with Claude Code.

## 1. What the design demands from the tech

Pulled from DESIGN.md; every choice below is checked against this list.

| Requirement | Source | Tech implication |
|---|---|---|
| First-person 3D, low-fi, crude models, stiff animation | §3 | No need for a high-end renderer. Iteration speed matters more than fidelity. |
| Strict rules, loose feel | §2.4, §10 | Gameplay outcomes must not depend on engine physics. Jank is cosmetic. |
| Sim separate from presentation, plain C# | §13.1 | Sim lives in its own assembly with no engine references. |
| Deterministic fixed tick, seeded RNG | §13.2 | Own tick loop and own PRNG; replays and leaderboards rely on it. |
| Player and NPC behind one agent interface, input as commands | §13.3-4 | Input is sampled into per-tick command structs and fed to the sim. |
| Imperfect information, audio cues, missable announcements | §2.3, §7 | Audio is a gameplay system: spatialization, occlusion, ducking, randomized barks. |
| Body language is the readout | §8 | Animation state machine driven by sim events, plus procedural head look and lean. |
| Gamepad from day one | §10 | Action-based input mapping, no hard-coded keys. |
| Arcade leaderboards split by difficulty, seeded twists | §4, §9 | Platform leaderboards; replays as a verification path later. |
| Multiplayer later, server authority, per-client visibility | §14 | Sim must run headless outside the engine. |

## 2. Stack at a glance

| Area | Choice |
|---|---|
| Engine | **Godot 4 (.NET build), C#. Decided.** Pinned to 4.7.2 by the game's `Godot.NET.Sdk` version; upgrade deliberately. |
| Simulation | Separate `WaitingSim` C# class library on .NET 10 (the client targets the same), no engine references, unit-tested with xunit v3. Solution file: `WaitingSimulator.slnx`. |
| Game client | Godot project that references `WaitingSim` and does only presentation, input and audio. |
| Tick | 60 Hz fixed step, owned by the sim driver (accumulator), render interpolation between snapshots. |
| RNG | Own PCG32 in the sim (`Rng`), seeded. Never `System.Random` or engine RNG in sim code. |
| Physics | Sim owns gameplay movement and collision (simple 2D circles vs. static shapes). Engine physics (Jolt) only for cosmetic wobble. |
| Audio | Godot built-in audio for the prototype. Evaluate FMOD Studio before room mode. AI-generated voice and SFX, variants made by script. |
| Animation | Humanoid clip library (Mixamo or similar), retargeted in Godot; `AnimationTree` state machine; procedural look-at and lean modifiers. |
| Art pipeline | AI-generated models and textures, normalized by a headless Blender script; one look-unifying shader; shared NPC skeleton (see §5.3). |
| Data and tuning | Traits, level scenarios and tuning knobs as JSON loaded by the sim. Hot reload in debug builds. |
| Input | Godot InputMap actions (keyboard, mouse, gamepad). Steam Input on top later. |
| Platform services | Steamworks via Steamworks.NET (or Facepunch.Steamworks): leaderboards, achievements, later networking. |
| Future netcode | Headless .NET server running `WaitingSim`; transport via Steam Networking Sockets or LiteNetLib. |
| Source control | Git + Git LFS for binaries (`.blend`, audio, textures). |
| CI | GitHub Actions: build and test `WaitingSim` on every push; headless Godot export for tagged builds. |

## 3. Engine decision: Godot 4 + C#

**Decided.** Unity 6 was the main alternative. It was rejected because its advantages don't apply to this project. Other engines (Unreal, web stacks, Bevy) were ruled out earlier as too heavy or too immature for a feel-driven game.

### Why Godot
- **No consoles.** Unity's biggest advantage (first-party console support) is irrelevant. Godot is excellent on Linux and Steam Deck, with small builds.
- **No prior engine experience.** Godot is smaller and faster to learn, and this game uses only a fraction of either engine.
- **AI-generated assets.** Unity's asset store advantage is gone. AI 3D tools output glTF, which Godot imports natively.
- **Fits the scope.** Crude models, a handful of rooms, tens of NPCs. Godot's light editor and fast play loop favor iterating on feel, which is where this game lives.
- **No licensing exposure.** MIT license, no revenue tiers or seat fees.
- **Text scenes and resources** merge cleanly in Git and are easy for Claude Code to read and edit.
- **Jolt built in** (the default for new 3D projects since 4.6), plenty for cosmetic wobble.

### Why C#
- **Compiler feedback for AI-assisted coding.** Claude Code sees build errors and fixes them before anything runs. With GDScript, many errors only show up at runtime.
- **A real engine-free simulation library.** The rules (§13.1 of DESIGN.md) become a plain .NET library that is unit-tested with `dotnet test` without launching Godot, reused by the headless runner and, later, by a multiplayer server.
- **Determinism is easier to enforce** with static types, structs and full control over RNG.
- **Modern .NET and tooling:** current C#, Rider or VS Code, Steamworks.NET and LiteNetLib.

### Accepted costs
- **Audio tooling is the weakest link.** Godot's built-in audio may be enough; otherwise FMOD through a community integration. Spike before room mode (§5.1).
- **No browser build.** Godot 4.7 cannot export C# to the web. Not a goal. Android export of C# is experimental; it is used only for playtest builds on a phone.
- **Most Godot tutorials are GDScript.** They translate to C# almost line for line.
- **Consoles would mean a third-party port** with weak C# support. Out of scope by decision; revisit only as a post-launch business question.

## 4. Simulation architecture

### 4.1 Project layout
```
/sim/WaitingSim/            .NET class library, zero engine references
/sim/WaitingSim.Tests/      xUnit tests, golden replays
/sim/WaitingSim.Runner/     console app: headless runs, bot players, tuning sweeps
/game/                      Godot project; references WaitingSim
/data/                      JSON: traits, levels, tuning presets
/art/                       raw AI outputs and Blender sources (LFS)
/tools/                     Blender normalization script, audio variant scripts
/docs/                      ADRs, glossary, agent rules, handoff notes
```

### 4.2 Tick and time
- 60 Hz fixed step. All durations are stored in ticks (grace window 1.5 s = 90 ticks), so timing rules are exact integers.
- The client's `Driver` runs the accumulator from `_Process`: it steps the sim 0-6 times per frame (a longer hitch drops the rest, slowing the game rather than stalling it) and blends visuals between the previous and current snapshot. Do not tie the sim to `_PhysicsProcess` or engine physics settings.
- The client builds its scene in code from a level file (`data/levels/`): the lane, the agents in spawn order (any marked `"cutter": true`), which one the player drives, the clerk's spot, the level's seed and, optionally, the entrance newcomers arrive at and the exit people done with the line walk out of (`LineStep.Exiting`, then `Gone`: out of view and in nothing's way; without an exit they stop beside the lane). The lane is painted on the floor (`LaneMarking`): a fill over exactly the shape the sim counts as in the lane, a strip per segment and a disc at each point, with tape along the edges. The fill is pale while the player is in the line, amber while they are out with their place held, and red when they are out of it or refused a place. While the place is held, even with the player back in the lane falling in behind someone, an amber bar lies across the lane at it (the snapshot's `HeldAlong`), shrinking as the hold runs out. Agents and the clerk are low-poly humanoid figures built in code: head, hair, torso, limbs, hands and shoes are lofts of twelve-sided cross-sections shaded as rounded shapes, the face's marks and glasses small boxes: `Figure` owns their parts, proportions and colors, and picks each agent's height (±5%), build, clothes, hair and what it wears (a hood, a cap, a backpack, glasses, a beard, long hair, a bob, a bun, long sleeves, a belt bag) from its id. Its head turns on the neck and each arm bends at the elbow, so `Gestures` can pose a stage's body language (`Gesture`, a `Bend` per arm) over the walking swing, so a replay looks the same. Set dressing, placed by `SetDressing` from the level's data and built by `Furniture`, is only looked at. A level file's `title` and `dressing` (`theme`: postOffice, pharmacy, airport or deli; `sign`; up to four `posters`) are read by the client alone (`Dressing`); a theme picks the room's `Palette` and its furniture, and a level without them is a post office named for its file. Posts along a lane are joined by belts wherever two neighbors on one edge stand clear of the lane. `-- --camera above` looks straight down on the room, `-- --camera clerk` down the line from the clerk's place with its ceiling off. every level stands in a room round its clerk (a back wall with a sign, windowed side walls darker below a rail, a tiled drop ceiling with light panels, plants in the back corners; floor tiles each a shade apart); a post office line gets a counter with a glass window between the clerk and the front, posts along both edges of the lane and chairs along a wall; a pharmacy shelves of boxes, a green cross and freestanding shelf units clear of the lane and the ways in and out; airport security an X-ray machine, a walk-through arch and trays; a crowd's counter carries a deli display under glass and lamps, with shelves of tins behind.
- The game opens on `Menu.tscn`, built in code from `MenuItems`. A campaign day is a sim type (`DayPlan` read from `data/days/`, `Day` moved on by each stop's outcome, ticks and points), so its clock and twists are tested without a window; the client holds the day in progress (`Campaign`) across the scenes of its stops, and the bests in `BestsKept`.
- Pause, slow-motion debugging and fast-forward are all just "step N times".

### 4.3 Commands in, events out
- Each tick the client samples input into a `Command`. NPC brains produce the same type, which satisfies §13.3-4 directly. The line is the sim's own brain: an agent given no command that tick is moved by the line (§4.6). It carries the move vector and whether the agent glances back; look yaw, phone and interact join it as the rules that read them land. Replays record only moves: a replay sets up no small talk, the one rule glancing back feeds.
- The sim emits typed events: `ZoneChanged` (a change into the gap zone is a gap opening), `GraceExpired`, `Bumped`, `StageChanged` (the stage an agent shows), `PatienceRanOut`, `CutterEntered`, `LeftLane`, `ReenteredLane`, `SpotLost`, `CutIn`, `CutInMissed`, `CalledNumber`, `KickedOut`, `ReachedCounter`.
- Presentation maps events to animation, audio and camera. The sim never knows a sound exists.

### 4.4 Movement and the "strict rules, loose feel" split
This is the most important technical call in the plan.
- **The sim owns gameplay movement.** The player is a circle on the floor plane with velocity, acceleration and friction (the "slippery walking" from §10 is sim parameters, so it is deterministic and tunable). NPCs are circles too. Level collision is a few static boxes and segments exported from the Godot scene into level data.
- **Bump detection and rebound are computed in the sim** (circle overlap plus a small impulse between the two centers), so the zone table in §6 is exact. With `bodies` in `data/tuning.json`, every agent is a circle of `radiusMeters`: one that walks into another is pushed back out and bounces off with `rebound` of the speed it walked in at, and the one walked into stays put; two walking into each other alike share the push. Two radii stay under the bump zone, so walking into someone is still a bump. An agent done with the line takes up no room. A tuning without `bodies` (as in older replays) lets agents walk through each other.
- **Engine physics is cosmetic only.** Head bob, camera sway, the bag and coffee wobble and the NPC stumble are driven from sim events and never feed back into positions.
- Spacing zones are measured along the lane polyline (projection onto the lane), not as raw Euclidean distance, so curved and snaking lines work.
- Escape hatch: if hand-rolled collision becomes a burden in room levels, the engine character controller can drive the player and its position can be fed into the sim as input. This loses strict determinism for that mode, so treat it as a fallback.

### 4.5 Determinism
- Integer ticks for all timers, an own PRNG with serializable state, no `Dictionary` iteration-order dependence, no wall-clock reads, and no engine calls in sim code.
- Floats are fine for v1 positions; same build on the same platform replays identically in practice. Every N ticks, record a state hash in replays; a hash mismatch flags drift. Move to fixed-point only if cross-platform replay verification becomes a real requirement.
- **Golden replay tests:** `sim/WaitingSim.Tests/Replays/` holds replay files (format version 1): a seed, the lane, the agents to spawn, every change of command, and the state hash every second and after the last tick. Each carries its own tuning and traits, so a data change never moves a golden. The tests play every file and fail at the first tick whose hash differs; `waitingsim-runner replay <file>` does the same from the command line, and `--record` rewrites the hashes.

### 4.6 Patience and agents
- An agent spawned with a `Trait` has patience: a value, and the stage it is really in. Each tick it drains while the person ahead holds a gap open past the grace window, recovers while they stay tight on theirs, and takes a one-off hit when the person behind walks into it. Rates and stage limits (with the hysteresis margin) are in `data/tuning.json`; a trait scales the rates and names the stages it shows, so a hidden stage looks like the last shown one before it. Traits are records in `data/traits.json`, which keeps the "fixed vs. random per run" question (§8) a data change.
- The ripple is a small state machine per agent (`LineStep`): standing, noticed, stepping up, being served, leaving, done. An agent notices once the person ahead is `noticeMeters` past the spacing it likes, steps up after a reaction delay, and stops where braking leaves it at that spacing. The front walks up to the counter at the front of the lane, is served, then walks out of the lane to the side, stopping early if it bumps into someone out there. Durations and the spacing are drawn per agent within the ranges in `data/tuning.json`'s `ripple`, each agent from its own RNG stream, so nothing an agent does changes another's draws. A tuning without `ripple` (as in older replays) leaves agents without commands standing still.
- Stepping out and back in (`stepOut` in `data/tuning.json`): an agent that leaves the lane keeps its place in the line at the spot it left for `spotHoldTicks`, so the person behind measures spacing and zones to that spot. Stepping back in ahead of whoever stood behind returns to it. Stepping in within `bumpBelowMeters` ahead of whoever stands just ahead of the held place falls in behind them: the place stays held, and the agent returns to it once it stands ahead of whoever stood behind, or is refused a place when the hold runs out first. Anywhere else ahead of someone is a cut in, made only into a gap the person behind has left open past its grace window, with bump-free room on both sides, and costs them `pastGraceHit`; anything else is a miss and costs them `missHit`. `gapHit` and `looseHit` are still read so older tuning files load, and unused. Everyone the cut in passes (in the line, behind the spot taken and ahead of the agent's held place, or anywhere behind it once the place is gone) takes `passedHit`, and the person cut in front of takes `passedHit` for each person passed on top of `pastGraceHit`; a tuning without `passedHit` charges nothing for passing. A missed cut in leaves the agent refused a place until it steps out. Standing in the lane refused a place blocks whoever in the line stands just behind it: their patience drains at `patience.gapDrainPerSecond`, and running out kicks the blocker out (`Line.Blocking`). A tuning without `stepOut` keeps the older rule: out of the lane is out of the line, and stepping in anywhere joins it.
- Cutters (`cutter` in `data/tuning.json`): an agent spawned as a cutter waits out of the lane until some gap has stayed open `afterGraceTicks` past its grace window, walks to the middle of the nearest such gap and slides in wherever it enters the lane, reported as `CutterEntered`. The person behind the one it got ahead of takes `blameHit`, and that one's tally counts a cutter let in. A gap that closes first sends the cutter back to waiting; a tuning without `cutter` leaves cutters standing.
- Arrivals (`arrivals` in `data/tuning.json`, and a level's `entrance`): a newcomer arrives at the entrance `intervalTicks` after the last, drawn from the sim's RNG, with a trait drawn from the level's traits, and is reported as `Arrived`. It walks (`LineStep.Arriving`) beside the lane to its spacing behind the back of the line, steps in there and joins. A `cutterShare` of newcomers (drawn from the sim's RNG, while fewer than `maxCutters` cutters wait beside the line) come as cutters instead (`Arrived.Cutter`): one walks up beside the lane (`LineStep.Prowling`), turns to the nearest gap left open past grace and `afterGraceTicks` and slides in by the cutter rule once level with it, and at the front with no gap walks back to join the back. Nobody arrives while another is on the way, or while the back of the line is within the loose zone of the lane's end. A tuning without `arrivals`, or a level without an entrance, has no newcomers; the next arrival's tick is in the state hash only when there are arrivals. The client builds a figure for each agent as it appears.
- Distractions (`distractions` in `data/tuning.json`, each optional). The dropped ticket (`droppedTicket`): the level hands the player a ticket (`Sim.HandTicket`), which slips `intervalTicks` after it was last picked up while the player stands in the line, landing half a meter outside the lane beside them (`TicketDropped`, the snapshot's `TicketAt`), and is picked up within `pickupMeters` (`TicketPickedUp`). Reaching the counter with it on the floor is `TurnedAway`: refused a place like a kick-out, a `NoTicket` mistake, and the end of the level. The next slip's tick and where the ticket lies are in the state hash only when there is a ticket.
- Small talk (`smallTalk` in `distractions`): the level has whoever stands behind the player talk to them (`Sim.TalkTo`) `intervalTicks` after the last talk ended, for `talkTicks`, both drawn from the sim's RNG, and only someone with patience who is not yet annoyed starts one (`SmallTalkStarted`, the listener's snapshot `SmallTalkEndsAt`). Each tick the listener's command glances back counts as listening; at the end (`SmallTalkEnded`), listening for `listenShare` of the talk gives the talker `listenedRecovery` patience, and less costs them `ignoredHit`. The talk's state is in the state hash only when there is small talk.
- The phone (`phone` in `distractions`): the level gives the player a phone (`Sim.GivePhone`) that buzzes `buzzTicks` after the last buzz, drawn from the sim's RNG, adding a message while fewer than `maxUnread` wait (`PhoneBuzzed`, the snapshot's `Unread`), until the player's level ends. A command with `Phone` set holds it up (`PhoneUp`); `readTicks` in a row read one message (`MessageRead`), and each tick up while in the line counts toward screen time (`Tally.PhoneTicks`). A phone command is never also a glance back. The phone's state is in the state hash only when there is a phone.
- Staring (`staring` in `data/tuning.json`): an agent whose command glances back for `afterTicks` in a row stares at the person behind (`StaredAt`, the snapshot's `Staring`), draining their patience `drainPerSecond` scaled by their trait until it looks away. Glancing back while being made small talk is listening and restarts the count. Each agent's glance is in the state hash only when there is staring; a tuning without it lets glancing back cost nothing.
- Letting someone ahead (`letPast` in `data/tuning.json`, with `stepOut`): an agent out of the lane with its place held whose command lets past waves the person behind it past (`WavedPast`). They get `recovery` patience back and the place ahead of them; the agent's held place moves to halfway between them and the person behind them (or the tight spacing behind them, with nobody there), held behind that person and for a full `spotHoldTicks` again, so stepping back in there is returning. The ripple walks the one waved past up into the place.
- Score (`score` in `data/tuning.json`): an agent's tally also counts its courtesies (small talk listened to or ignored, people let past). `Score.Of` prices a finished run from its tally: `served` points for being served, each item's `points` per time, never below 0, stamped with the first of `stamps` it reaches; a run that was not served scores 0 with the `void` stamp. Scoring reads only the tally, so it never moves a replay.
- NPC behavior beyond the ripple grows the same way (react, push past). Behavior trees are overkill at this scale.

A crowd level (`"kind": "crowd"` in its level file, read by `CrowdLevel`) runs in `Crowd`, a second `ISim` beside the line's `Sim`: the same agents, commands, patience stages, traits, events and snapshots, with no lane. A counter edge and the clerk's side of it replace the lane. Each agent's `ArrivedAt` and id are the invisible line. `Clerk` sweeps the glance, asks ("Yes?", `Picked`), hears call outs and serves. Bodies in a crowd are soft: `Jostle` eases overlapping agents apart by `give` of the overlap each tick (never closer than 0.6 of touching), the one closing faster taking three quarters, so pressure carries through the crowd. A closing speed above `shoveMetersPerSecond` is a shove: it drains the one shoved, and a crowd lets the shover through after a while. `Blame` records who cost whom what, so a `PatienceRanOut` moves out the culprit (`KickedOut`). Agents nobody commands make for a spot of their own at the counter, step round whoever is in the way or lean on them at `pressShare` of walking pace, and sway by `swayShare` in a direction drawn from their own random stream; a cutter pushes straight in. The client plays a crowd in its own scene (`Crowd.tscn`, `CrowdClient`), and `play` runs one with a crowd bot. Replays are line-only so far.

### 4.7 Headless runner as a design tool
When an agent's patience runs out it pushes past the person ahead, who is kicked out (`KickedOut`) before anyone reaches the counter that tick: its held place goes, the line refuses it a place until it steps out, and an agent the line moves walks off. Each agent carries a tally of its mistakes (bumps, gaps left open past grace, places lost, cutters let in, cut ins missed and made) and the ticks it reached the counter and was kicked out, all in its snapshot; the tally names the worst. The state hash leaves these records out: nothing later depends on them. `play` runs a level from `data/levels/` with a scripted bot until the player reaches the counter or is kicked out and reports which, the time and the tally (`--json`); a test plays every shipped level that way.

`WaitingSim.Runner` plays thousands of lines with scripted bot players and outputs patience curves and kick-out rates per trait mix. `sweep` is the first: every trait in `data/traits.json` as the person behind an attentive, a slow and a distracted bot, 30 people back in a line the ripple moves, making small talk if the tuning has it, with the mean final patience, how often patience ran out, grace expiries and a patience curve sampled every 10 s. Use it to tune grace windows, drain rates and cutter frequency before playtests, and to sanity-check that difficulty modifiers in arcade mode behave as intended.

## 5. Presentation

### 5.1 Audio (gameplay-critical)
Room levels depend on hearing your call through noise, so audio is not polish.
- **Synthesized now:** every sound is made in code at load (`Synth`, `Sounds`), so there are no audio assets and nothing of unclear license. Speech is a buzzing voice through three vowel resonances (`Formant`), said as `Segment`s: a sigh, "tsk, tsk, hmm", "excuse me?", "ugh, honestly", "oh, come on", "hm?", "thanks", and small talk as a mumble of made-up syllables. Each agent speaks in one of four voices picked from its id, and the worse the stage, the lower and longer the complaint. A bump is a thud and an "oof", a dropped ticket a paper flutter, the phone a double buzz. Each cue plays from an `AudioStreamPlayer3D` on the agent; footsteps (`Footfalls`, one per 0.6 m walked) play from another at its feet, so the line is heard moving on; and the room loops a ventilation rumble, the hum of the lights and a far-off murmur under everything.
- **Prototype:** Godot buses (Voices, Announcements, Ambience, Phone, UI), `AudioStreamPlayer3D` with attenuation, low-pass and reverb bus effects, raycast-based occlusion, and ducking when the phone is raised.
- **Before room mode, spike FMOD Studio** (free for small-budget indies) through the community Godot integration. Parameter-driven mixes (TV loudness, crowd density, "phone focus") and randomized containers for mumbles and coughs are what FMOD is good at. Adopt it if the spike shows the integration is stable from C#.
- **Announcements and voices:** AI-generated deadpan voices (ElevenLabs or similar). Variants (clear, mumbled, through a PA, half-masked by noise, other language) are produced by ffmpeg or sox scripts in `/tools/`. Number and name announcements are assembled from short fragments, so the sim can call any number.
- **SFX:** AI-generated or library sounds for sighs, coughs, shuffling, bumps and room ambience, with several variants each so repetition doesn't give cues away.

### 5.2 Animation
- A shared humanoid skeleton for all NPCs and the clerk. A clip library covering idle, shuffle, step, sigh, watch check, foot tap, lean in, tap shoulder, push past and stumble.
- **Placeholders now:** `Motion` poses each figure from the stage it shows (sway, a foot-tap bob, a lean into the line from confronting on) and a stumble when the person behind walks into it, timed in ticks so a replay shows the same. Agents face the front of the lane, and their arms and legs swing with the speed the sim gives them. Each face (eyes, brows, a two-part mouth) shows the stage the agent shows, from `Face`'s table, each stage angrier than the one before, and blinks every few seconds; the clerk looks bored.
- An `AnimationTree` state machine keyed by `StageChanged` and movement events. Stage hysteresis lives in the sim, so animation never flickers.
- Procedural layers for readability: head look-at toward the player (especially when the player glances back), torso lean into personal space, and a little noise. Stiffness is on-brand, so no blending polish is needed.

### 5.3 Art (AI-generated)
- **Generation:** AI 3D tools (Meshy, Tripo, Rodin or similar) for props and clothing; AI image tools for textures, posters and signage. Keep the raw outputs in `/art/raw/` so they can be re-processed.
- **Normalization:** a headless Blender Python script in `/tools/` fixes scale and pivot, reduces triangle counts, strips or bakes materials onto the shared palette, and exports `.glb`. Every asset goes through it; nothing is imported by hand.
- **One look-unifying shader** over everything (flat or posterized lighting, muted color ramp, optional dithering). It hides inconsistencies between generated assets and *is* the "Simulator 20XX" look. Slight wrongness reads as style.
- **Now:** `Toon.gdshader` lights every surface in three hard bands (unlit, half, full), facet by facet so primitives read as low-poly and cel shaded, or by smooth normals for a figure's rounded parts, optionally tiles a floor or glows, and `Outline.gdshader` draws an ink line round figures and furniture from their pushed-out back faces, about as thick on screen near as far. `Toon` hands out one material per color and edging. Both run on the mobile and compatibility renderers, so the Android build gets the same look.
- **Characters:** all NPCs and the clerk share one humanoid skeleton so every patience-stage animation works on every body. Use MPFB2 base bodies or Mixamo's auto-rigger, with AI-generated clothing and textures on top.
- **Licensing:** check each tool's terms for commercial use, and fill in Steam's AI-generated content disclosure on the store page.
- Performance is a non-issue at expected counts (under 50 skinned characters on screen); no LOD or crowd system needed for v1.

### 5.4 UI
- Godot Control nodes. Deadpan HUD text ("POSITION: 14") reads sim snapshots only.
- Difficulty (§11) is purely a presentation flag that changes which HUD widgets are shown. The sim is identical across difficulties, which matches the design. `Hud` turns a snapshot and the difficulty into the HUD's text; the client starts on the difficulty `-- --difficulty easy|normal|hard` names, or without one the last the player picked, F2 cycles it, and the smoke run logs the HUD text after the overlay. What the player picked is kept in `user://settings.json` (`Settings`, format version 1: `{ "version": 1, "difficulty": "hard" }`), written each time F2 cycles; a missing, damaged or newer file plays on normal with the problem logged, and a newer one is never saved over. On easy `StageMark` floats a mark over each figure past calm. The HUD, notices and how to play are labels on a pale panel as wide as their text, hidden while empty.

### 5.5 Input
- InputMap actions, registered in code by `Controls` with their default keys, mouse buttons and gamepad inputs: `move_forward`, `move_back`, `move_left`, `move_right`, the four `look_` directions of the right stick (the mouse turns the head directly), `glance_back` (hold), and `let_past` (a press, which the driver hands the sim as one tick's command even in a frame that steps no tick). `phone` joins when its rule lands. Hold vs. toggle for the phone is a setting in the input layer, not the sim.
- Glancing back turns the view, not the body: walking still follows the way the body faces.
- Look sensitivity and dead zones per device. Steam Input later gives free remapping on Steam Deck and gamepads.

## 6. Platform, services and multiplayer

- **Target:** Windows and Linux on Steam, Steam Deck verified. macOS optional. No consoles.
- **Leaderboards:** Steam leaderboards, one board per level × difficulty. Optionally attach replays as UGC for later verification. Seeded twists (§9) keep runs comparable.
- **Saves:** campaign state (battery, fatigue, reputation, paperwork) is a sim data object serialized to JSON. Steam Cloud syncs the save folder.
- **Multiplayer (later):** the same `WaitingSim` runs in a headless .NET server process. Clients send `Command`s and receive filtered snapshots containing only what each player could see (§14 visibility doubles as anti-cheat). For co-op without dedicated servers, use host-authoritative play over Steam Networking Sockets (Steam relay handles NAT); use LiteNetLib if leaving Steam. Avoid the engine's high-level multiplayer API so networking stays engine-independent.

## 7. Tooling and workflow

- **Repo:** monorepo as in §4.1. Git LFS for `*.blend`, `*.wav`, `*.ogg`, `*.png`, `*.psd`, `*.glb`.
- **CI (GitHub Actions):** on every push to main and every pull request, `./gate.sh`: in the gate image (`ci/gate.Dockerfile`, the .NET SDK and Godot pinned), build everything, run every test, import the game with headless Godot and fail if that changes any file, then start the game headless (`-- --smoke`) and fail unless it quits by itself. Once the gate passes, `./export.sh` exports with headless Godot in the image's android stage: a Linux build that must pass the same smoke runs, which proves an exported build finds its data (`ShippedData` unpacks the `data/` the export packs), and a debug Android APK built with Gradle (Godot's prebuilt Android template only carries .NET 9), uploaded as the run's artifact. The export restores unlocked, since the lock files describe no runtime or export configuration; the gate before it holds every restore to them.
- **Debug tools:** the debug overlay (F3) shows the tick, the seed, and each agent's zone, spacing, grace left, patience and stage; the smoke run logs the same text. F5 re-reads `data/` and restarts the level on it (`TuningReload`); a file with problems keeps the level running and shows and logs each problem with its file and field. Still to come: a record-and-replay hotkey; a "step one tick" pause mode. These cost little given the architecture and are essential for tuning the hidden meter (§8 readability risk).
- **AI-assisted development (Claude Code):**
  - `AGENTS.md` (imported by `CLAUDE.md`) loads the engineering rules in `docs/agents/rules/`, adapted from the agentic-coding-practices repo. `simulation.md` and `godot.md` hold this project's architecture rules: no engine calls in `WaitingSim`, commands in, events out, ticks not seconds, no Godot 3 APIs.
  - Claude Code writes code, tests, scenes, shaders, data and tooling, and verifies with `dotnet build`, `dotnet test` and `godot --headless`. The human playtests, judges feel and visuals, and curates assets.
  - Keep `.tscn` files small; build repetitive content (NPC spawns, level geometry) from data in code, since large hand-edited scenes break easily.
  - Run Claude Code locally next to the editor so it can launch the game and read its output.
  - Feel is tuned in JSON with hot reload by the human, not by asking for constant changes. Report problems with debug-overlay values, not impressions.
- **Editor tooling:** a simple Godot editor plugin to export lane polylines, collision shapes and spawn points from a level scene into the level JSON the sim loads.

## 8. Risks and how the prototype tests them

| Risk | Mitigation / prototype check |
|---|---|
| Sim-owned movement feels worse than engine controller | Build the movement model first; tune inertia in the runner and in-game with live JSON reload. |
| Godot audio too limited for room mode | FMOD spike before room mode (§5.1). |
| AI assets look inconsistent | Mandatory normalization script plus the unifying shader; reject generations that don't survive both. |
| AI-written code breaks rules silently | Golden replay tests and unit tests in CI; the rules in `docs/agents/rules/`, enforced by analyzers where possible. |
| Float determinism drift | State hashes in replays plus golden replay tests in CI. |
| Hidden meter unreadable | Debug overlay plus runner data to separate "the tuning is wrong" from "the cue is unclear". |

## 9. Open technical questions

- FMOD vs. built-in audio: decided by the spike.
- Fixed-point positions: only if cross-platform replay verification is needed.
- Replay storage and leaderboard verification depth for arcade (trust client, spot-check replays, or full server re-sim).

## 10. First steps

The live list is [TODO.md](TODO.md).

1. Create the `sim/` solution: `WaitingSim`, tests and runner. Implement tick loop, PRNG, `Command`, lane projection, spacing zones and the grace timer with unit tests.
2. Add patience with stages and hysteresis, plus JSON traits. Write the runner's first bot sweep.
3. Create the Godot project: first-person camera, input actions, the sim driver with interpolation, and capsule placeholders for the person ahead, the person behind and the clerk.
4. Wire events to placeholder audio and animation, and add the debug overlay.
5. Play the §18 slice. Only then commit to art, FMOD or engine-specific tooling.
