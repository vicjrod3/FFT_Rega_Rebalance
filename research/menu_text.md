# Custom live text in menus (research, 2026-12-21)

Goal: put our own live text on game screens. First use: "JP Pool: 20" on the job/learn screens. Later use: live
damage numbers in descriptions. Nothing here has run in game yet.

## 1. Prior art

**FFT Multiplayer** (MIT-0 source, readable) writes its own text onto game screens in four places:
- ready-to-skip marks with player names;
- a "Controller: name" row on the party menu's unit card;
- its own rows in the Settings screen;
- a status window.

It never hooks a text routine. How it works:

- **The UI is a node tree.**
  - A registry of UI agents, each with addons/widgets and layers of nodes.
  - Node fields: name at +0x08, next sibling at +0x20, type at +0x34 (1 layer, 2 image, 3 text, 0xC reference).
  - Text nodes keep a std::string at +0xD8 (size +0xE8, capacity +0xF0), plus a text key at +0xF8 (the game's text id).
  - Each frame a TextBoard component puts its key back on its text node. A node laid out with a key takes the key's text.
- **It sets text with the game's own setter**, called from the game thread: `SetText(node, utf8)`, the function with
  signature `40 53 48 83 EC 20 48 8B D9 48 85 D2 74 51 48 8D 81 D8 00 00 00 48 83 78 18 10 72 03`.
- **New rows** are copies of an existing node made with the UI library's node copy and linked after the original:
  - `CloneNodeSig` and `InsertAfterSig`.
  - The copy's text key is cleared before its text is set, else the game puts its own text back at the next layout.
- **The UI registry** is found through `SetFastForwardBoard` (`SetBoardSig`, `mov rax,[rip+registry]` at +0x0A).
- It also has a read-only UI probe ("ui agents", "ui tree <addr>") for finding a screen's nodes by name.

Same author's closed mods:
- **Shared JP** shows pool figures in the job list's Total/Next and the battle job panel.
- **Multiple Abilities** "rewrites the game's row texts as the card fills them" (per Multiplayer's notes).

So the node route is proven on this exe by at least two mods.

Not readable or not used: Nenkai's modloader and the Mod Studio loader structures (no-AI notice), the Shared JP and
Multiple Abilities binaries. Treasure Master, Sortie Plus and Unit Control are data/gameplay mods; their readmes don't
mention custom UI text.

## 2. The placeholder route (`<num=lnum0>`)

- The tags are FF16Tools' rendering of binary control codes. The strings "lnum", "num=" and "color=" don't exist in
  the exe, so the codes are parsed by opcode, not by name.
- The number registers (lnum0..n) are filled by each screen's code just before it formats a line. They're
  per-screen and short-lived: we'd have to find the fill site for each screen and write after it, before the format.
  That needs a hook or exact timing, so it's no safer than the node route and much harder to find.
- **Verdict: not worth it** while the node route exists.

## 3. Why the 0x3DBD60 hook blanked the UI

- 0x3DBD60 is the text row lookup (table, row) -> row. It's called from many UI paths, very often, and early, on the
  title screen.
- Likely causes:
  - (a) Callers rely on registers the function itself never touches (the compiler knows this for local functions).
    A managed Reloaded hook clobbers the volatile registers.
  - (b) Our probe ran ReadProcessMemory and a lock on every call, during the first frames.
- Either way, a text-routine hook is the riskiest route and isn't needed: the node route sets text *after* the game
  builds it.

## 4. Where the pool line would go

- **Learn screen:** the header with the unit's "JP" number, or the help line at the bottom.
- **Job grid:** the help line "Change to a different job or learn new abilities." is a natural spot for
  "JP Pool: 20 (spendable in any job)".
- A cloned line under the header JP ("Pool 20") would look most native. It needs the node copy, as Multiplayer's
  Controller row does.

## Routes, ranked

| # | Route | Feasibility | Risk |
|---|---|---|---|
| 1 | **Node text:** find the screen's text node, set our text with the game's setter on the game thread (or a cloned node) | High: proven by Multiplayer, signatures known | Low/medium. No text-routine hook; mistakes show as wrong text, not crashes, if every pointer is checked |
| 2 | Placeholder registers | Low: per-screen fill sites unknown | Medium: needs timing or hooks |
| 3 | Fixed text hook (asm, registers preserved) on the row lookup | Medium | High: it already blanked the UI once |

## First step

A read-only probe, built into Regabond:
- When the learn-screen JP callback fires (our hook from 2.8.4, already on the game thread), walk the UI registry
  once and write every agent's text nodes to the battle log: name, text and key.
- Do the same when the job grid's callback fires.
- It writes nothing to the game.

Regabond's test: open the job grid and one learn screen, then quit. From the log I pick the node to write to. Step two
sets "JP Pool: N" on that node with the game's setter and checks it stays after the game redraws.

Credit: the UI node layout, the text setter and the node copy come from FFT Multiplayer's source (MIT-0); credit it
if published.

## Found (2.8.11 probe) and used (2.8.12)
- Job/learn screens: UI at agent +0x58 (about 229 widgets), widget "Status".
  - Help line: Status/LayerRoot/TextArea (ref) -> LayerRoot/Text, plain text with key 0. It reads "Change to a different job or learn new abilities." on the grid and "Use a job's JP to learn abilities." on the learn screen.
  - Also there: ButtonJob/TextBoardNextJp/TextBoardJp/Num (the job's JP, "305") and UnitInfoLeft/.../TextJobJp.
- The battle HUD UI (about 1,400 widgets) stays "shown" in menus; skip it.
- 2.8.12 appends "   JP Pool: N" to exactly those two help strings with the game's SetText (0x3F0F8C), on the per-frame input update. It finds the node 0.4 s after a learn list is built, and leaves any other text alone.
