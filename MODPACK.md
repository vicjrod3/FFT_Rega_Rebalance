# Regabond v2.4 mod stack (Reloaded-II)

Written 2026-12-20. Load order top to bottom (first loads first; in Reloaded-II the list is top = loads first,
lower mods win conflicts).

| # | Mod | ModId | Version | Required? | Author | Download (archive / source) | Own update source? |
|---|---|---|---|---|---|---|---|
| 1 | FFTIVC Mod Loader | `fftivc.utility.modloader` | 1.7.5 | **Required** | Nenkai | Nexus mod 4; github.com/Nenkai/fftivc.utility.modloader | Yes (GitHub release) |
| 2 | WotL Restoration | `WotLCharacters` | 3.1.0 | **Required** (base content) | Dana Crysalis | Nexus mod 33 | No |
| 3 | Sortie+ | `fftivc.formation.sortieplus` | 1.1.0 | Optional (only once story scaling accounts for more units); **below WotL Restoration** (its README) | yuz | Nexus mod 199 | No |
| 4 | Mod Studio Framework | `fftivc.utility.modstudio.eventsetup` | 2.0.7 | Only if new Mod Studio jobs are added | Mod Studio | github.com/Zodi-ark/Mod-Studio-Event-Setup | Yes (GitHub release) |
| 5 | **Regabond's Rebalance v2.4** | `FFT.Regabonds.Rebalance` | 2.3 → 2.4 (working copy) | **Required** | Regabond | Not published yet (working copy in this folder) | **No** |
| 6 | Shared JP | `fftivc.mechanics.sharedjp` | 0.1.14 | **Required** (general JP pool) | masklovesmirror | Nexus mod 197 | No |
| 7 | Rampart | `fftivc.ability.rampart` | 2.1.1 | Recommended | yuz | Nexus mod 193 | No |
| 8 | ~~Pincer Attack~~ | `fftivc.ability.pincerattack` | 1.0.0 | **On hold: not compatible with WotL Restoration** (switches itself off; leave unticked) | yuz | Nexus mod 196 | No |
| 9 | Overwatch | `fftivc.ability.overwatch` | 1.0.0 | Recommended | yuz | Nexus mod 205 | No |
| 10 | Monster Equipment | `fftivc.equipment.monsterequip` | 1.0.1 | Recommended (steal/break part inactive with WotL) | yuz | Nexus mod 198 | No |
| 11 | FFT Treasure Master | `prawl.fft.treasuremaster` | 1.8.1 | Optional QoL | prawl | Nexus mod 92 | No |
| 12 | Reset Any Move | `fftivc.qol.moveundo` | 0.2.0 | Optional QoL | masklovesmirror | Nexus mod 194 | No |
| 13 | Katana Reforged | `ffttic.katanareforged` | 1.0.1 | Optional QoL | Pélos | Nexus mod 106; github.com/mpelos/FFTKatanaReforged | Yes (GitHub release) |
| 14 | Generics Chant Again | `fftivc.misc.genericschant` | 1.4.0 | Optional (cosmetic) | spican | Nexus mod 28 | No |
| 15 | Unit Control | `fftivc.unitcontrol` | 1.2.0 | Optional (testing: AI vs AI; needs ff16.utility.framework). Not with Multiplayer | Dicene | Nexus mod 132 | No |
| 16 | Special Characters Can Go on Errands | `fftivc.gameplay.specialerrands` | 0.3.0 | Optional, **wait**: the author marks 0.3 as an untested test build | Marchand | Nexus mod 147 | No |

Nexus mod numbers come from the downloaded archive names in `E:\Dev\FFT\_survey` (Nexus names downloads
`<name>-<mod id>-<version>-<time>`); they are the mod pages on the Final Fantasy Tactics: The Ivalice Chronicles
Nexus game page.

Why the order matters: Regabond's Knight Parry and Squire Reequip sit in innate slot 2 so Rampart (Knight slot 1)
and Pincer (Squire slot 1) can be loaded below it without erasing them. Overwatch's JP cost (900) overrides
Regabond's 480 for Aim +20 because it loads later. See DESIGN.md for the full reasoning and the "don't combine" list (Multiple Abilities stays on it), and
research/companions.md for the 2026-12-21 check of Sortie+, Unit Control, Errands and Multiple Abilities.

## Why there is no .r2pack yet

A Reloaded-II pack (`.r2pack`) contains no mod files. It lists mod ids, and on install Reloaded-II **downloads** each
mod through that mod's own update source (GitHub release, GameBanana or NuGet, set in the mod's ModConfig.json
PluginData). The pack does not enable mods or set load order. (Checked in Reloaded-II source:
`Reloaded.Mod.Loader.Update/Packs/ReloadedPack.cs`, `InstallModPackDialogViewModel.cs`.)

Today only the mod loader, Mod Studio Framework and Katana Reforged have their own update source. Regabond
(installed v2.3 and the working copy) has only `GitHubDependencies` (that lists its dependency, the mod loader,
not an update source for Regabond itself). So a pack built now would install almost nothing.

## Building the .r2pack later

1. Publish Regabond v2.4 somewhere Reloaded-II can update from:
   - GitHub: a repo with a release whose asset is the mod zip, plus `"GitHubRelease": {"UserName": ..., "RepositoryName": ...}` in ModConfig.json PluginData; or
   - GameBanana: upload the mod and add the `GameBanana` item id in PluginData.
   Build the release with Reloaded-II's "Publish" (right-click the mod > Publish) so the `*.ReleaseMetadata.json`
   is created alongside the zip.
2. Do the same check for each companion mod: newer versions may have added update sources; if a mod still has none,
   it cannot be in the pack (list it in the pack readme as a manual Nexus download instead).
3. In Reloaded-II, install and enable the stack in the order above for FINAL FANTASY TACTICS.
4. Go to the game's mod list (Manage Mods), select the mods, and choose **Create Mod Pack** (Edit Pack dialog).
   Only mods with update support appear.
5. Set the pack name, a readme (paste the table above, including the manual downloads and the load order), and
   preview images. Order the items as in the table.
6. Save the `.r2pack`. Users drag it into Reloaded-II, which downloads the listed mods. They still need to enable
   them and check the order (the pack doesn't set it), so keep the order in the readme.

## Until then: setting it up on this PC

Either copy the mod folders from the archives in `E:\Dev\FFT\_survey` into `C:\Reloaded-II\Mods` and sort them in
Reloaded-II by the table, or ask Claude to do it (backs up `C:\Reloaded-II\Apps\fft_enhanced.exe\AppConfig.json` first).
