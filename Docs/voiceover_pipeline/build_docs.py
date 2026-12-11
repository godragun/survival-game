"""
Build LAST SIGNAL overview + technical documentation (DOCX + PDF).
Run from this folder:  python build_docs.py
"""
from __future__ import annotations

import json
import os
from pathlib import Path

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

ROOT = Path(__file__).resolve().parent
OUT = ROOT.parent
S = ROOT / "shots"
NAVY = RGBColor(0x1F, 0x3A, 0x5F)
STEEL = RGBColor(0x55, 0x55, 0x55)
ACCENT = RGBColor(0xC0, 0x45, 0x1A)


def shot(name: str) -> str:
    p = S / name
    if not p.exists():
        raise FileNotFoundError(p)
    return str(p)


def base_doc() -> Document:
    d = Document()
    for s in d.sections:
        s.top_margin = s.bottom_margin = Cm(2.0)
        s.left_margin = s.right_margin = Cm(2.2)
    st = d.styles["Normal"]
    st.font.name = "Calibri"
    st.font.size = Pt(11)
    st.element.rPr.rFonts.set(qn("w:eastAsia"), "Calibri")
    st.paragraph_format.space_after = Pt(6)
    st.paragraph_format.line_spacing = 1.15
    for name, size in (("Heading 1", 16), ("Heading 2", 13), ("Heading 3", 11.5)):
        h = d.styles[name]
        h.font.name = "Calibri"
        h.font.size = Pt(size)
        h.font.color.rgb = NAVY
        h.font.bold = True
    # page number footer
    p = d.sections[0].footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("LAST SIGNAL  |  Game Overview & Technical Documentation  |  Page ")
    r.font.size = Pt(8.5)
    r.font.color.rgb = STEEL
    run = p.add_run()
    run.font.size = Pt(8.5)
    for t, txt in (("begin", None), (None, "PAGE"), ("end", None)):
        if t:
            e = OxmlElement("w:fldChar")
            e.set(qn("w:fldCharType"), t)
            run._r.append(e)
        else:
            e = OxmlElement("w:instrText")
            e.set(qn("xml:space"), "preserve")
            e.text = txt
            run._r.append(e)
    d.sections[0].different_first_page_header_footer = True
    return d


def shade(cell, hex_: str) -> None:
    tcPr = cell._tc.get_or_add_tcPr()
    s = OxmlElement("w:shd")
    s.set(qn("w:val"), "clear")
    s.set(qn("w:color"), "auto")
    s.set(qn("w:fill"), hex_)
    tcPr.append(s)


def table(d, header, rows, widths=None):
    t = d.add_table(rows=1, cols=len(header))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, h in enumerate(header):
        c = t.rows[0].cells[i]
        c.text = ""
        r = c.paragraphs[0].add_run(h)
        r.bold = True
        r.font.size = Pt(10)
        r.font.color.rgb = RGBColor(255, 255, 255)
        shade(c, "1F3A5F")
    for row in rows:
        cells = t.add_row().cells
        for i, v in enumerate(row):
            cells[i].text = ""
            r = cells[i].paragraphs[0].add_run(str(v))
            r.font.size = Pt(9.5)
    if widths:
        for row in t.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
    d.add_paragraph()
    return t


def bullets(d, items):
    for it in items:
        p = d.add_paragraph(style="List Bullet")
        if isinstance(it, tuple):
            p.add_run(it[0]).bold = True
            p.add_run(it[1])
        else:
            p.add_run(it)


def numbered(d, items):
    for it in items:
        p = d.add_paragraph(style="List Number")
        if isinstance(it, tuple):
            p.add_run(it[0]).bold = True
            p.add_run(it[1])
        else:
            p.add_run(it)


def img(d, path, caption, w=15.0):
    d.add_picture(path, width=Cm(w))
    d.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
    c = d.add_paragraph(caption)
    c.alignment = WD_ALIGN_PARAGRAPH.CENTER
    if c.runs:
        c.runs[0].italic = True
        c.runs[0].font.size = Pt(9)
        c.runs[0].font.color.rgb = STEEL


def img_pair(d, path_a, cap_a, path_b, cap_b, w=7.4):
    """Two side-by-side images using a borderless 1x2 table."""
    t = d.add_table(rows=2, cols=2)
    t.autofit = True
    for i, (path, cap) in enumerate(((path_a, cap_a), (path_b, cap_b))):
        cell = t.rows[0].cells[i]
        cell.text = ""
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        run = p.add_run()
        run.add_picture(path, width=Cm(w))
        cell2 = t.rows[1].cells[i]
        cell2.text = ""
        cp = cell2.paragraphs[0]
        cp.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r = cp.add_run(cap)
        r.italic = True
        r.font.size = Pt(8.5)
        r.font.color.rgb = STEEL
    d.add_paragraph()


def cover(d, title2: str):
    for _ in range(4):
        d.add_paragraph()
    p = d.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("LAST SIGNAL")
    r.bold = True
    r.font.size = Pt(40)
    r.font.color.rgb = NAVY
    p = d.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("The Final Transmission")
    r.font.size = Pt(18)
    r.italic = True
    p = d.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("A Survival Adventure Beyond the Forgotten Island")
    r.font.size = Pt(12)
    r.font.color.rgb = STEEL
    d.add_paragraph()
    p = d.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run(title2)
    r.bold = True
    r.font.size = Pt(15)
    r.font.color.rgb = ACCENT
    return p


def callout(d, title: str, body: str):
    p = d.add_paragraph()
    r = p.add_run(title + "  ")
    r.bold = True
    r.font.color.rgb = ACCENT
    p.add_run(body)


# ---------------------------------------------------------------------------
# NARRATION SCRIPT (kept lean)
# ---------------------------------------------------------------------------
os.chdir(ROOT)
segs = json.load(open("segments_timed.json", encoding="utf-8"))


def mmss(t: float) -> str:
    return f"{int(t // 60)}:{t % 60:04.1f}"


d = base_doc()
cover(d, "Narration Script")
for line in [
    "Gameplay showcase voiceover  •  Video length 6:42 (1280×720, 30 fps)",
    "Voice: Microsoft neural TTS, en-US Christopher (male, American English)",
    "Unity 6 (6000.6.11f1)  •  URP  •  PC",
]:
    p = d.add_paragraph(line)
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
d.add_page_break()
d.add_heading("Narration Script — Scene by Scene", 1)
d.add_paragraph(
    "Each cue starts at the listed video time. Gaps between cues are intentional: they leave combat, "
    "boss roars and key visual moments to the original game audio."
)
for i, s in enumerate(segs, 1):
    d.add_heading(f"Cue {i}  •  {mmss(s['start'])} – {mmss(s['start']+s['dur'])}  •  {s['scene']}", 3)
    p = d.add_paragraph(s["text"])
    p.paragraph_format.left_indent = Cm(0.6)
d.add_heading("Full Script (continuous read)", 1)
d.add_paragraph(" ".join(s["text"] for s in segs))
d.save(str(OUT / "LAST_SIGNAL_Narration_Script.docx"))
print("script docx ok")

# ---------------------------------------------------------------------------
# MAIN DOCUMENTATION
# ---------------------------------------------------------------------------
d = base_doc()
cover(d, "Game Overview and Technical Documentation")
for line in [
    "Engine: Unity 6 (6000.6.11f1)  •  Universal Render Pipeline 17.6.0",
    "Platform: PC (Windows), offline single-player",
    "Built for the GAMORA Gaming Buildathon & Interactive Expo (SESA × IEEE Student Branch, University of Kelaniya)",
    "Repository: github.com/godragun/survival-game",
    "Team: Team Zeus  •  Document revision: expanded combat photography + systems deep-dive",
]:
    p = d.add_paragraph(line)
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER

# Cover collage — combat first impression
d.add_paragraph()
img_pair(
    d,
    shot("zb_fight_01.jpg"),
    "Infected combat on the island",
    shot("dragon_fight_01.jpg"),
    "Dragon chamber firefight",
)
d.add_page_break()

# ========== TOC-like outline ==========
d.add_heading("Document Contents", 1)
numbered(
    d,
    [
        "Game Overview — vision, genre, win condition",
        "Storyline and Chapters — six-chapter campaign arc",
        "World & Exploration — islands, sailing, horses, fishing",
        "Combat Showcase — zombie fighting (photo gallery)",
        "Boss Showcase — Four Evil Dragons fighting (photo gallery)",
        "Gameplay Systems — crafting, power grid, radio, dungeon",
        "Game Controls — complete input map",
        "Setup and Installation — Unity Hub through Play",
        "Technical Architecture — scripts, pipelines, save data",
        "Assets and Resources — third-party packs and licences",
        "Known Limitations & Future Work",
        "Conclusion",
    ],
)
d.add_page_break()

# ========== 1 ==========
d.add_heading("1. Game Overview", 1)
d.add_paragraph(
    "LAST SIGNAL is a first-person 3D survival adventure built in Unity 6 with the Universal Render Pipeline. "
    "After surviving an airplane crash near a remote tropical archipelago, the player explores the islands, breaks open supply crates, "
    "restores a derelict power grid, mines and smelts iron, crafts Low Poly Guns weapons, tames horses, fights infected enemies and "
    "four legendary dragons in a multi-floor dungeon, and recovers an ancient relic needed to repair a military radio. "
    "Transmitting the final signal from the radio overlook triggers a helicopter rescue and ends the game."
)
d.add_paragraph(
    "The design goal is a complete offline campaign loop: crash → scavenge → power → craft → travel → dungeon boss → radio → rescue. "
    "Every major system feeds that loop. Fishing and sailing feed food and travel. Mining and forging feed firepower. "
    "Combat clears quarantine zones and the dragon chamber. The Ancient Signal Core is the missing piece that makes the radio transmission possible."
)
table(
    d,
    ["Item", "Detail"],
    [
        ["Title / Subtitle", "LAST SIGNAL — The Final Transmission / A Survival Adventure Beyond the Forgotten Island"],
        ["Genre", "3D survival adventure: exploration, crafting, vehicles, and combat"],
        ["Perspective", "First person"],
        ["Engine", "Unity 6 (6000.6.11f1), URP 17.6.0, Input System 1.20.1, Cinemachine 6.6.0"],
        ["Platform / Mode", "PC (Windows) / offline single-player"],
        ["Primary scene", "Assets/Scenes/LastSignal_Island.unity"],
        [
            "Objective",
            "Survive, restore the island's communication system, recover the Ancient Signal Core from the dungeon, and transmit a rescue signal",
        ],
    ],
    [4.5, 11.5],
)
d.add_heading("Short pitch", 2)
d.add_paragraph(
    "Stranded on a forgotten island chain after a plane crash, you scavenge supplies, restore a ruined power grid, "
    "mine and forge iron into Low Poly Guns weapons, tame horses, and sail between islands. Beneath Dragon's Rest "
    "lies a dungeon of infected and four evil dragons, where the Ancient Signal Core waits. Recover it, repair the "
    "military radio, and send the last signal home."
)
img(d, shot("island_overview.jpg"), "Figure 1 – Archipelago overview: beaches, lagoon bridge, and Dragon's Rest beyond", 15)
img_pair(
    d,
    shot("t16.jpg"),
    "Figure 2a – Crash-site beach camp & trader",
    shot("t4.jpg"),
    "Figure 2b – Opening wreckage / shoreline",
)

# ========== 2 ==========
d.add_heading("2. Storyline and Chapters", 1)
d.add_paragraph(
    "The campaign is managed by CampaignStoryManager and ObjectiveTracker and is organised into six chapters. "
    "Each chapter unlocks the resources or tools the next one requires, so progression feels earned rather than gated by invisible walls alone."
)
chapters = [
    (
        "Chapter 1 — The Crash. ",
        "A Cinemachine airplane-crash cinematic (AirplaneCrashDirector) leaves the survivor on the beach beside the wreckage, "
        "with emergency crates, Survivor Log #1 and Harbor Master Nolant, who explains that the island was a military communication outpost.",
    ),
    (
        "Chapter 2 — The Forgotten Grid. ",
        "Tiered destructible crates (wooden, military, electrical, medical, rare) supply fuses, cables and medkits. "
        "Infected zombies roam the Quarantine Zone. The player repairs the generator, connects power-cable nodes and solves relay voltage-matching puzzles.",
    ),
    (
        "Chapter 3 — Iron Ridge: Forging Survival. ",
        "With power restored but the radio still missing a core part, the player sails south-east, picks up the "
        "Miner's Pickaxe, mines iron ore, cobalt and emerald, smelts iron ingots at the furnace, and crafts the Iron Ridge "
        "Dragon Slayer rifle and ammunition at Smith Nolant's bench. Low Poly Guns pistol / shotgun / assault start available for early combat.",
    ),
    (
        "Chapter 4 — The Wilds: Nature's Alliance. ",
        "On the north-west island, Hunter Nolant introduces wildlife. Hens give eggs, hunting gives meat and "
        "pelts, a cave tiger guards its den, and wild horses can be tamed (E or a mango), ridden and used to carry cargo in saddlebags.",
    ),
    (
        "Chapter 5 — The Decrepit Dungeon: Four Evil Dragons. ",
        "An Ancient Research Journal leads to Dragon's Rest Island. A five-floor dungeon "
        "(Forgotten Entrance, Infected Catacombs with key and locked gate, Hall of the Dead, Ancient Dragon Chamber, Golden Treasure Vault) "
        "ends with four bosses from the FourEvilDragonsHP pack — Terror Bringer (primary), Soul Eater, The Usurper, and Nightmare — "
        "and the treasure chest holding the Ancient Signal Core.",
    ),
    (
        "Chapter 6 — The Last Signal. ",
        "Back at the Military Radio Overlook, the Power Cell, Radio Module, Cable Connector and Ancient Signal Core are "
        "installed, the frequency and phase are tuned, and the transmission reaches 100%, triggering the lighthouse beacon and the helicopter rescue (RescueEndingDirector).",
    ),
]
bullets(d, chapters)
callout(
    d,
    "Naming note:",
    'the code and README call the relic the “Ancient Signal Core” (AncientSignalCorePickup), while some prompts may read '
    "“Ancient Signal Rod (Last Signal Relic)”. Prefer one name in the final build.",
)
img_pair(
    d,
    shot("t92.jpg"),
    "Figure 3a – Relay junction voltage-match puzzle",
    shot("generator_work.jpg"),
    "Figure 3b – Generator station restoration",
)
img_pair(
    d,
    shot("smith_forge.jpg"),
    "Figure 4a – Smith Nolant weapon forge",
    shot("radio_tune.jpg"),
    "Figure 4b – Military radio tuning overlook",
)

# ========== 3 ==========
d.add_heading("3. World & Exploration", 1)
d.add_paragraph(
    "The playable world is a multi-island archipelago generated and placed by LastSignalFullSceneBuilder and DungeonIslandBuilder. "
    "West Beach holds the crash camp, trader, and early crates. A lagoon bridge crosses into the quarantine / generator sector. "
    "Iron Ridge supports mining and forging. A wilds island supports hunting and horse taming. Dragon's Rest Island (+112, +112) "
    "hosts the surface outpost and the entrance to the five-floor subterranean dungeon."
)
d.add_heading("Travel systems", 2)
bullets(
    d,
    [
        (
            "Boat (IslandBoatController). ",
            "Walk to the lagoon dock, press E near the PolyPack skiff, then WASD to drive and Space to boost. "
            "A Boats-PolyPack Fishing_Rod is mounted on the skiff; press F to cast from boat or shore water.",
        ),
        (
            "Horse (WildAnimalAI). ",
            "Tame with E (or feed a mango), mount/dismount with E/R, gallop with Shift, use saddlebags with B/N.",
        ),
        (
            "Dungeon portals. ",
            "DungeonEntrancePortal and return anchors move the player between Dragon's Rest surface and Floor 1, then deeper via stairs.",
        ),
    ],
)
img_pair(
    d,
    shot("horse_ride.jpg"),
    "Figure 5a – Horse travel across the island",
    shot("t46.jpg"),
    "Figure 5b – Lagoon / dock exploration",
)

# ========== 4 ZOMBIE COMBAT ==========
d.add_heading("4. Combat Showcase — Infected / Zombie Fighting", 1)
d.add_paragraph(
    "Infected enemies are the first real combat pressure in LAST SIGNAL and remain a constant threat through Chapter 5. "
    "They are driven by ZombieEnemy (behaviour tree / state machine: idle → patrol → investigate → chase → attack → hit-react → death) "
    "and populated by ZombieZoneSpawner volumes. Spawn zones exist on the main-island quarantine sector past the lagoon bridge, "
    "around Dragon's Rest surface camps, and on multiple Decrepit Dungeon floors. Optional ZombieFootIK plants feet on uneven "
    "terrain so melee reads more solidly on slopes and dungeon rubble."
)
d.add_paragraph(
    "Combat is intentionally readable for a showcase audience: infected telegraph wind-ups, drop medkits/wood on death, and "
    "react to gunshot noise so players who spray the Low Poly Guns loadout can pull extra aggro. That feedback loop teaches "
    "risk management before the Four Evil Dragons fight, where noise also feeds DragonAwarenessSystem."
)
d.add_heading("How zombie combat plays", 2)
bullets(
    d,
    [
        ("Melee first. ", "Chapter 2 opens with the Survival Sword. Styles 1/2/3 change cadence; LMB combo, RMB power strike, G soft-drop/recall."),
        ("Firearms later. ", "Low Poly Guns: [6] pistol, [7] shotgun, [8] assault, [5] forged Dragon Slayer. LMB fire, RMB ADS, R reload."),
        ("Feedback. ", "Hitmarkers, brief hit-stop, Cinemachine impulse, blade trails, blood/impact bursts from ProceduralVfxFactory."),
        ("Risk & recovery. ", "Noise investigation + sprint aggro. Medkits heal with H. Quarantine loot funds the power-grid chapter."),
        ("Dungeon escalation. ", "Catacomb infected fight in torchlight corridors with less space to kite — guns and ammo discipline matter."),
    ],
)
callout(
    d,
    "Design note:",
    "Surface infected teach spacing and sword timing; dungeon infected force weapon swaps and ammo awareness before Floor 4 bosses.",
)
d.add_heading("4.1 Surface quarantine fight gallery", 2)
d.add_paragraph(
    "Chapter 2 frames after crossing the lagoon bridge. The player clears infected around the ruined quarantine shacks to reach "
    "crates, medkits, and the path toward GeneratorStation."
)
img_pair(
    d,
    shot("zb_fight_01.jpg"),
    "Figure 6a – Opening surface melee engagement",
    shot("zb_fight_02.jpg"),
    "Figure 6b – Firearm pressure on approaching infected",
)
img_pair(
    d,
    shot("zb_fight_03.jpg"),
    "Figure 6c – Close sword clash / hit reaction",
    shot("zb_fight_04.jpg"),
    "Figure 6d – Multi-enemy pressure during a loot run",
)
img_pair(
    d,
    shot("zb_fight_05.jpg"),
    "Figure 6e – Mid-combo Duelist style against quarantine infected",
    shot("zb_fight_06.jpg"),
    "Figure 6f – Aftermath: Infected Defeated + loot prompt",
)
img_pair(
    d,
    shot("zb_fight_07.jpg"),
    "Figure 6g – Continuing the quarantine sweep",
    shot("zb_fight_08.jpg"),
    "Figure 6h – Final surface kills before generator approach",
)
img(d, shot("cs_zombie1.jpg"), "Figure 7 – Cinematic framing of an infected threat (showcase still)", 14)

d.add_heading("4.2 Decrepit Dungeon infected gallery", 2)
d.add_paragraph(
    "From Floor 1–3 the dungeon mixes narrow corridors, torch lighting, and denser spawn pockets. Players typically enter with "
    "the Dragon Slayer already crafted, so rifle + melee hybrid play becomes the default."
)
img_pair(
    d,
    shot("dung_zombie_01.jpg"),
    "Figure 8a – Catacomb infected encounter",
    shot("dung_zombie_02.jpg"),
    "Figure 8b – Narrow corridor fight",
)
img_pair(
    d,
    shot("dung_zombie_03.jpg"),
    "Figure 8c – Torch-lit undead ambush",
    shot("dung_zombie_04.jpg"),
    "Figure 8d – Floor descent infected pack",
)
img_pair(
    d,
    shot("dung_zombie_05.jpg"),
    "Figure 8e – Rifle held on advancing dungeon infected",
    shot("dung_zombie_06.jpg"),
    "Figure 8f – Deep-floor undead pressure",
)

d.add_heading("4.3 Gate / guardian fights before the dragons", 2)
d.add_paragraph(
    "Dragon's Rest surface and the Hall of the Dead introduce tankier guardians that bridge zombie combat and full dragon bosses. "
    "They soak more DPS, punish standing still, and teach players to use pillars and magazine management."
)
img_pair(
    d,
    shot("guard_fight_01.jpg"),
    "Figure 9a – Gate guardian engagement",
    shot("guard_fight_02.jpg"),
    "Figure 9b – Sustained gunfire on a tanky guard",
)
img_pair(
    d,
    shot("guard_fight_03.jpg"),
    "Figure 9c – Finishing near Dragon's Rest",
    shot("guard_fight_04.jpg"),
    "Figure 9d – Entrance guardian under fire",
)
img_pair(
    d,
    shot("guard_fight_05.jpg"),
    "Figure 9e – Mid-fight guardian DPS",
    shot("guard_fight_06.jpg"),
    "Figure 9f – Clearing the last gate defender",
)

# ========== 5 DRAGON COMBAT ==========
d.add_heading("5. Boss Showcase — Four Evil Dragons Fighting", 1)
d.add_paragraph(
    "Floor 4 — the Ancient Dragon Chamber — is the combat climax of LAST SIGNAL. Four bosses from the FourEvilDragonsHP pack are "
    "spawned by DungeonIslandBuilder through FourEvilDragonFactory and driven by DragonController plus DragonAwarenessSystem. "
    "Only the primary Terror Bringer unlocks Vault_DragonSealBarrier; the other three are chamber guardians that teach patterns, "
    "soak ammo, and raise the stakes before the vault payoff."
)
d.add_paragraph(
    "The chamber is built around readability: a gold-hoard centrepiece, stone pillars for cover, boss HP / phase banners on the HUD, "
    "and telegraphed fire breath so a showcase audience can follow the fight without a tutorial dump. The forged Dragon Slayer "
    "([5]) is the intended DPS tool — earlier chapters exist so that rifle feels earned when Phase III begins."
)
table(
    d,
    ["Boss", "Role", "Approx. HP", "Notes"],
    [
        ["Terror Bringer (Red)", "Primary vault boss", "520", "Death shatters Vault_DragonSealBarrier → Floor 5"],
        ["Soul Eater (Grey)", "Chamber guardian", "220", "Warm-up target; does not unlock the vault"],
        ["The Usurper (Purple)", "Chamber guardian", "220", "Flanks gold-mound approaches; Phase III readable"],
        ["Nightmare (Green)", "Elite guardian", "280", "Higher HP than other non-primary dragons"],
    ],
    [4.5, 4.0, 2.5, 5.0],
)
d.add_heading("Boss fight design (systems)", 2)
bullets(
    d,
    [
        (
            "Stealth / awareness. ",
            "Sleeping or suspicious dragons track noise (gunshots, sprinting close). Pillars support a stealth first shot; failing stealth starts the fight early.",
        ),
        (
            "Armored scales. ",
            "Swords and starter guns deal little damage. Iron Ridge forging of the Dragon Slayer is the intended counter — narrative and systems aligned.",
        ),
        (
            "Phases. ",
            "As HP falls: faster turns, wing buffet, telegraphed fire breath, ignition flashes, ember cones, fireball bursts and phase auras (ProceduralVfxFactory).",
        ),
        (
            "Arena tools. ",
            "Pillars block breath cones; gold mound creates circling lanes; medkits and ammo crates reward preparation from earlier chapters.",
        ),
        (
            "Victory. ",
            "Primary boss death unlocks Floor 5 Golden Vault and the Ancient Signal Core chest — the radio's missing relic.",
        ),
    ],
)
callout(
    d,
    "Showcase tip:",
    "For the gameplay video, hold ADS on Terror Bringer during Phase III so muzzle flash, boss bar, and breath telegraph share one readable frame.",
)

d.add_heading("5.1 Ancient Dragon Chamber gallery", 2)
d.add_paragraph(
    "Primary chamber photography — opening engagement through Phase III and the slain aftermath. Frames are taken from the "
    "rebuilt Unity scene and the 6:42 gameplay showcase video."
)
img_pair(
    d,
    shot("dragon_fight_01.jpg"),
    "Figure 10a – Opening engagement in the dragon chamber",
    shot("dragon_fight_02.jpg"),
    "Figure 10b – ADS rifle fire on Terror Bringer",
)
img_pair(
    d,
    shot("dragon_fight_03.jpg"),
    "Figure 10c – Reposition around the gold mound",
    shot("dragon_fight_04.jpg"),
    "Figure 10d – Fire-breath telegraph / muzzle response",
)
img_pair(
    d,
    shot("dragon_fight_05.jpg"),
    "Figure 10e – High-intensity phase combat",
    shot("dragon_fight_06.jpg"),
    "Figure 10f – Chamber pressure as the boss closes distance",
)
img_pair(
    d,
    shot("dragon_fight_07.jpg"),
    "Figure 10g – Mid-phase Dragon Slayer volley",
    shot("dragon_fight_08.jpg"),
    "Figure 10h – Phase III final stand (Usurper framing)",
)
img_pair(
    d,
    shot("dragon_fight_09.jpg"),
    "Figure 10i – Late fight: medkit + sustained DPS",
    shot("dragon_fight_10.jpg"),
    "Figure 10j – Closing shots before the kill",
)
img_pair(
    d,
    shot("cs_dragon.jpg"),
    "Figure 11a – Hero framing of the sleeping / awakening dragon",
    shot("dragon_slain.jpg"),
    "Figure 11b – Boss slain / chamber aftermath",
)

d.add_heading("5.2 Drake / secondary boss gallery", 2)
d.add_paragraph(
    "Hall of the Dead and chamber guardians prepare the player for Terror Bringer. These fights mix infected leftovers with "
    "smaller dragons so the rifle's stopping power is proven before the vault seal."
)
img_pair(
    d,
    shot("drake_fight_01.jpg"),
    "Figure 12a – Guardian dragon / drake skirmish",
    shot("drake_fight_02.jpg"),
    "Figure 12b – Sustained DPS on a secondary boss",
)
img_pair(
    d,
    shot("drake_fight_03.jpg"),
    "Figure 12c – Closing a guardian kill",
    shot("drake_fight_04.jpg"),
    "Figure 12d – Hall of the Dead rifle engagement",
)
img_pair(
    d,
    shot("drake_fight_05.jpg"),
    "Figure 12e – Mixed infected + dragon pressure",
    shot("drake_fight_06.jpg"),
    "Figure 12f – Final guardian before Floor 4",
)
img_pair(
    d,
    shot("cs_dungeon.jpg"),
    "Figure 13a – Dungeon approach toward dragon floors",
    shot("vault_core.jpg"),
    "Figure 13b – Golden Vault / Ancient Signal Core payoff",
)

# ========== 6 ==========
d.add_heading("6. Gameplay Systems (Detailed)", 1)
d.add_paragraph(
    "Status is based on the C# source under Assets/Scripts and on systems demonstrated in the gameplay video / rebuilt scene."
)
table(
    d,
    ["Feature", "Implementation", "Status"],
    [
        ["First-person movement, sprint, jump, crouch, swim", "FirstPersonPlayerController", "Implemented"],
        ["Health, stamina, medkits, eating food", "PlayerHealth, GameHUD", "Implemented"],
        ["Interaction system (E / F)", "PlayerInteractor, IInteractable", "Implemented"],
        ["Breakable loot crates (multi-tier)", "WoodenCrateInteractable, LootDropController", "Implemented"],
        ["Inventory (HUD resource line)", "InventorySystem, ItemId", "Implemented"],
        ["Tree chopping & buildables", "ChoppableTree, BuildableStructure", "Implemented"],
        ["Generator, power cables, relay puzzle", "GeneratorStation, PowerCableNetwork, MiniGameOverlayController", "Implemented"],
        ["Mining, iron smelting", "IronOreNode, IronFurnaceStation", "Implemented"],
        ["Weapon crafting (Dragon Slayer)", "WeaponCraftingStation", "Implemented"],
        ["Sword combat (styles, combo, power strike)", "SurvivalSwordController", "Implemented"],
        ["Multi-gun combat (pistol/shotgun/assault/slayer)", "FirearmController, LowPolyGunVisual", "Implemented"],
        ["Zombie enemies & zone spawners", "ZombieEnemy, ZombieZoneSpawner, ZombieFootIK", "Implemented"],
        ["Four dragon bosses & stealth awareness", "DragonController, DragonAwarenessSystem, FourEvilDragonFactory", "Implemented"],
        ["Wildlife, hunting, horse taming/riding", "WildAnimalAI, HenEggPickup", "Implemented"],
        ["Boat transportation + mounted fishing rod", "IslandBoatController, FishingRodController", "Implemented"],
        ["NPC quests, dialogue and trader", "NpcQuestGiver, NpcDialogueOverlay, NpcTrader", "Implemented"],
        ["Dungeon floors, keys, gates, traps, treasure", "DungeonLevelManager, gates/traps/chests", "Implemented"],
        ["Radio repair, tuning & rescue ending", "MilitaryRadioStation, RescueEndingDirector", "Implemented"],
        ["Day/night, atmosphere, minimap", "DayNightCycle, AtmosphereDirector, CornerMinimapHUD", "Implemented"],
        ["Quick save / load", "CampaignSaveManager (JSON)", "Implemented"],
    ],
    [6.2, 6.5, 3.0],
)
d.add_heading("Power grid & radio loop", 2)
d.add_paragraph(
    "The Forgotten Grid chapter is a systems tutorial: find Fuse / Cable Connector / Power Cell / Radio Module in crates, "
    "energise GeneratorStation, walk PowerCableNetwork nodes, solve MiniGameOverlayController voltage puzzles, then later "
    "combine those parts with the dungeon relic at MilitaryRadioStation. Success fires lighthouse bloom and RescueEndingDirector."
)
img_pair(
    d,
    shot("t130.jpg"),
    "Figure 14a – Mining iron for weapon parts",
    shot("t152.jpg"),
    "Figure 14b – Exploration / mid-campaign traversal",
)

# ========== 7 ==========
d.add_heading("7. Game Controls", 1)
d.add_paragraph(
    "Taken from C# input checks (Unity Input System with legacy Input fallback). No Input Actions asset is required for core gameplay."
)
table(
    d,
    ["Action", "Key / Input", "Source"],
    [
        ["Move", "WASD / arrows", "FirstPersonPlayerController"],
        ["Jump / swim up / boat boost", "Space", "Player / IslandBoatController"],
        ["Sprint / horse gallop", "Shift", "Player / WildAnimalAI"],
        ["Crouch", "Left Ctrl or C", "FirstPersonPlayerController"],
        ["Look", "Mouse", "FirstPersonPlayerController"],
        ["Interact / board boat / mount prompts", "E or F", "PlayerInteractor / boats / animals"],
        ["Melee / power strike", "LMB / RMB", "SurvivalSwordController"],
        ["Sword style", "1 / 2 / 3 or Q", "SurvivalSwordController"],
        ["Sword ↔ pickaxe", "4 or X", "SurvivalSwordController"],
        ["Dragon Slayer rifle", "5", "FirearmController"],
        ["Tactical pistol", "6", "FirearmController"],
        ["Pump shotgun", "7", "FirearmController"],
        ["Assault rifle", "8", "FirearmController"],
        ["Aim / shoot / reload", "RMB / LMB / R", "FirearmController"],
        ["Drop / recall sword", "G", "SurvivalSwordController"],
        ["Medkit / eat food", "H / K", "PlayerHealth"],
        ["Flashlight", "T", "FirstPersonPlayerController"],
        ["Cast fishing rod", "F (when over water / on boat)", "FishingRodController"],
        ["Horse follow / stay / bags", "F / B / N", "WildAnimalAI"],
        ["Minimap / save / load / pause", "M / F5 / F9 / P or Esc", "HUD / CampaignSaveManager / GSM"],
    ],
    [5.8, 5.5, 4.7],
)

# ========== 8 ==========
d.add_heading("8. Setup and Installation", 1)
bullets(
    d,
    [
        "Install Unity Hub and Unity Editor 6000.6.11f1 (ProjectSettings/ProjectVersion.txt) with Windows Build Support.",
        "Clone github.com/godragun/survival-game and add the “My project” folder in Unity Hub.",
        "Packages restore from Packages/manifest.json (URP, Input System, Cinemachine, uGUI, TMP).",
        "Open Assets/Scenes/LastSignal_Island.unity. If incomplete, run LAST SIGNAL → Rebuild & Save Full Scene, then story expansion menus as needed.",
        "Press Play, click the Game view to lock the mouse, use WASD + mouse + E. Try [6] for the pistol and walk the dock for the boat.",
        "Windows build path example: My project/Builds/Last Signal.exe (when exported).",
        "No online services are required at runtime.",
    ],
)

# ========== 9 ==========
d.add_heading("9. Technical Architecture", 1)
d.add_paragraph(
    "Scripts live under Assets/Scripts (~90+ C# files), grouped by system. Editor builders "
    "(LastSignalFullSceneBuilder, DungeonIslandBuilder, LastSignalStoryExpansionMenu) reconstruct the archipelago, "
    "dungeon, dragons, boats and props deterministically so the scene can be rebuilt after asset imports."
)
table(
    d,
    ["System", "Key scripts", "Notes"],
    [
        ["Core / state", "GameStateManager, GameState", "Pause, flow, input gating"],
        ["Player", "FirstPersonPlayerController, PlayerHealth, PlayerInteractor", "Move, swim, boat flag, interact ray + boat assist"],
        ["Inventory & loot", "InventorySystem, ItemId, LootDropController", "Stackables + unique quest items"],
        ["Story", "CampaignStoryManager, ObjectiveTracker, StoryZoneTrigger", "Chapters & transient prompts"],
        ["Save", "CampaignSaveManager", "JSON in persistentDataPath"],
        ["Combat", "SurvivalSwordController, FirearmController, LowPolyGunVisual", "Melee + 4 gun slots from Low Poly Guns FBX"],
        ["Zombies", "ZombieEnemy, ZombieZoneSpawner, ZombieFootIK", "Zone leash AI + foot plant"],
        ["Dragons", "DragonController, DragonAwarenessSystem, FourEvilDragonFactory", "4 pack prefabs, phases, VFX breath"],
        ["Vehicles", "IslandBoatController, FishingRodController", "Board/drive + PolyPack rod cast"],
        ["Crafting", "IronOreNode, IronFurnaceStation, WeaponCraftingStation", "Ore → ingot → Dragon Slayer"],
        ["Grid & radio", "GeneratorStation, PowerCableNetwork, MilitaryRadioStation", "Puzzles + final TX"],
        ["Cinematics", "AirplaneCrashDirector, RescueEndingDirector", "Intro crash + heli ending"],
        ["VFX / world", "ProceduralVfxFactory, DayNightCycle, AtmosphereDirector", "Hits, fire breath, fog shifts"],
        ["UI", "GameHUD, CornerMinimapHUD, NpcDialogueOverlay", "Bars, boss bar, dialogue"],
    ],
    [3.2, 7.0, 5.8],
)
d.add_heading("Combat & boss data flow (summary)", 2)
numbered(
    d,
    [
        "Player fires FirearmController raycast → hit ZombieEnemy.TakeHit or DragonController.TakeRifleDamage.",
        "Gunshots call DragonAwarenessSystem.ReportNoise and ZombieEnemy.InvestigateNoise.",
        "Dragon HP phases update GameHUD boss bar; death of Terror Bringer disables Vault_DragonSealBarrier.",
        "ProceduralVfxFactory spawns tracers, muzzle flash helpers, fire cones, shockwaves and sparkles.",
    ],
)
img_pair(
    d,
    shot("cs_guard.jpg"),
    "Figure 15a – Surface guardian threat framing",
    shot("rescue_heli.jpg"),
    "Figure 15b – Helicopter rescue ending beat",
)

# ========== 10 ==========
d.add_heading("10. Assets and Resources Used", 1)
d.add_paragraph(
    "Asset folders in the project. A publisher or licence is listed only when project files show it; otherwise “Source not verified”. "
    "Unity Asset Store packages use the Standard Unity Asset Store EULA when sourced from that store."
)
table(
    d,
    ["Asset", "Publisher / source", "Licence evidence", "Used for"],
    [
        ["Stylized NPC - Peasant Nolant", "Winged Boots Studio (Asset Store)", "README in package", "All Nolant NPCs"],
        ["Island Assets", "Lylek Games", "Readme in package", "Island terrain props"],
        ["#NVJOB Water / Boids", "Nicholas Veselov (#NVJOB)", "MIT licence file", "Water, flocks"],
        ["Zero Fighter", "Klareh Games", "Documents.pdf", "Crash-intro plane"],
        ["Decrepit Dungeon LITE", "Unity Asset Store (local)", "Source not verified", "Dungeon modular set"],
        ["Dragon gold pile textures", "Infinity PBR (per README)", "Source not verified", "Hoard materials"],
        ["FourEvilDragonsHP", "Source not verified", "Source not verified", "4 dragon bosses"],
        ["Raptor3D", "Source not verified", "Source not verified", "Guardian creatures"],
        ["Animals FREE (ithappy)", "ithappy", "Source not verified", "Horses, hens, tiger"],
        ["FREE Zombie Male AAB", "Source not verified", "Source not verified", "Infected enemies"],
        ["Low Poly Guns", "Source not verified", "Source not verified", "Pistol/shotgun/assault/sniper viewmodels"],
        ["Boats - PolyPack", "Alstra Infinite / pack import", "Source not verified", "Skiff + Fishing_Rod"],
        ["Kenney Boat / Nature Kit", "Kenney (typically CC0)", "Not verified in files", "Props"],
        ["Free Island Collection / Yughues palms / Low Poly Fish", "Source not verified", "Source not verified", "Terrain flora / fish"],
        ["OfficialAssets (Bridge, Crate, Radio, Cable)", "Fab (per README)", "Source not verified", "Hero props"],
        ["Procedural meshes & VFX", "Team (code-generated)", "Original", "Effects, helpers, builders"],
    ],
    [4.2, 4.0, 3.4, 4.4],
)

# ========== 11 ==========
d.add_heading("11. Known Limitations", 1)
d.add_heading("Observed / README", 3)
bullets(
    d,
    [
        "Some pickups still use simple coloured placeholders in places.",
        "Relic naming can disagree between code (“Ancient Signal Core”) and some prompts (“Ancient Signal Rod”).",
        "Older README text mentioned a fully procedural dragon; the current build prefers FourEvilDragonsHP prefabs.",
        "Gun viewmodels may fall back to primitives if an FBX fails to load outside the Editor asset database path.",
    ],
)
d.add_heading("Partially implemented / not shown", 3)
bullets(
    d,
    [
        "No full-grid inventory window — resources appear on the HUD line.",
        "Intro airplane / rescue helicopter remain relatively simple cinematic rigs.",
        "Licence paperwork for several packs is not checked into the repository.",
        "Save/load and fishing are implemented in code; coverage in the short showcase video is limited.",
    ],
)

d.add_heading("12. Future Improvements", 1)
bullets(
    d,
    [
        "Replace remaining placeholder pickups with final props and icons.",
        "Add a proper inventory / crafting UI.",
        "NavMesh pathfinding and richer animation blending for zombies and dragons.",
        "More environmental storytelling (logs, audio diaries, lab ruins).",
        "LOD, occlusion culling, and GPU instancing passes for vegetation and dungeon props.",
        "Deeper survival meters (hunger/thirst/weather) if the campaign expands.",
        "Maintain a living asset & licence register in-repo.",
    ],
)

# ========== 13 ==========
d.add_heading("13. Conclusion", 1)
d.add_paragraph(
    "LAST SIGNAL unifies exploration, survival, crafting, animal companionship, sailing, infected combat and a four-dragon boss climax "
    "into one six-chapter campaign with a single clear goal: restore communication and get home. Technically, the project combines URP visuals, "
    "Cinemachine cinematics, physics boats and horses, Low Poly Guns firearms, FourEvilDragonsHP bosses, puzzle mini-games and a JSON save system, "
    "supported by editor rebuild tools (LastSignalFullSceneBuilder, DungeonIslandBuilder)."
)
d.add_paragraph(
    "The expanded combat galleries in Chapters 4 and 5 document that arc in still frames: quarantine sword fights, dungeon corridor ambushes, "
    "gate guardians, Hall of the Dead drakes, and the Ancient Dragon Chamber Phase III stand. Those encounters are not side content — they "
    "gate the Ancient Signal Core, which gates the radio, which gates the rescue. Every system leads to the final moment — when the radio is "
    "tuned, the lighthouse lights, and the last signal reaches the outside world."
)
d.add_paragraph(
    "Companion deliverables in this folder include the gameplay showcase video with voiceover "
    "(LAST_SIGNAL_Gameplay_With_Voiceover.mp4) and the timed narration script (LAST_SIGNAL_Narration_Script.docx)."
)
img(d, shot("t396.jpg"), "Figure 16 – Lighthouse beacon and helicopter rescue — campaign climax", 15)
img_pair(
    d,
    shot("t288.jpg"),
    "Figure 17a – Late-campaign traversal frame",
    shot("t340.jpg"),
    "Figure 17b – Pre-ending world atmosphere",
)

docx_path = OUT / "LAST_SIGNAL_Game_Overview_and_Technical_Documentation.docx"
d.save(str(docx_path))
print("doc ok", docx_path)

# ---------------------------------------------------------------------------
# PDF via reportlab (image-rich mirror of the DOCX structure)
# ---------------------------------------------------------------------------
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.lib.colors import HexColor, white, black
from reportlab.platypus import (
    SimpleDocTemplate,
    Paragraph,
    Spacer,
    Image,
    Table,
    TableStyle,
    PageBreak,
    KeepTogether,
    ListFlowable,
    ListItem,
)

pdf_path = OUT / "LAST_SIGNAL_Game_Overview_and_Technical_Documentation.pdf"
styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name="CoverTitle", fontName="Helvetica-Bold", fontSize=28, textColor=HexColor("#1F3A5F"), alignment=1, spaceAfter=8))
styles.add(ParagraphStyle(name="CoverSub", fontName="Helvetica-Oblique", fontSize=14, textColor=HexColor("#555555"), alignment=1, spaceAfter=6))
styles.add(ParagraphStyle(name="CoverMeta", fontName="Helvetica", fontSize=9, textColor=HexColor("#555555"), alignment=1, spaceAfter=3))
styles.add(ParagraphStyle(name="H1Doc", fontName="Helvetica-Bold", fontSize=14, textColor=HexColor("#1F3A5F"), spaceBefore=14, spaceAfter=8))
styles.add(ParagraphStyle(name="H2Doc", fontName="Helvetica-Bold", fontSize=12, textColor=HexColor("#1F3A5F"), spaceBefore=10, spaceAfter=6))
styles.add(ParagraphStyle(name="BodyDoc", fontName="Helvetica", fontSize=9.5, leading=13, spaceAfter=6))
styles.add(ParagraphStyle(name="Cap", fontName="Helvetica-Oblique", fontSize=8, textColor=HexColor("#555555"), alignment=1, spaceAfter=8))
styles.add(ParagraphStyle(name="BulletDoc", fontName="Helvetica", fontSize=9.5, leading=12, leftIndent=12, spaceAfter=3))


def P(text, style="BodyDoc"):
    return Paragraph(text, styles[style])


def _rl_image(path: Path, width: float):
    """Create a ReportLab Image with fixed draw size (never trust intrinsic wrap alone)."""
    from PIL import Image as PILImage

    if not path.exists():
        raise FileNotFoundError(path)
    with PILImage.open(path) as im:
        w, h = im.size
    aspect = (h / float(w)) if w else 0.56
    height = min(width * aspect, 9.0 * cm)
    width = height / aspect if aspect else width
    img = Image(str(path))
    img.drawWidth = width
    img.drawHeight = height
    img.hAlign = "CENTER"
    return img


def captioned(path: Path, caption: str, width=15.5 * cm):
    # Avoid KeepTogether+Image layout bugs; stack as separate flowables via a 1-col table.
    t = Table([[_rl_image(path, width)], [P(caption, "Cap")]], colWidths=[width + 0.2 * cm])
    t.setStyle(TableStyle([("ALIGN", (0, 0), (-1, -1), "CENTER"), ("VALIGN", (0, 0), (-1, -1), "TOP"), ("LEFTPADDING", (0, 0), (-1, -1), 0), ("RIGHTPADDING", (0, 0), (-1, -1), 0), ("TOPPADDING", (0, 0), (-1, -1), 2), ("BOTTOMPADDING", (0, 0), (-1, -1), 2)]))
    return t


def pair(path_a: Path, cap_a: str, path_b: Path, cap_b: str, width=7.6 * cm):
    # Nested 2x2: images on row 0, captions on row 1 — no KeepTogether in cells.
    t = Table(
        [
            [_rl_image(path_a, width), _rl_image(path_b, width)],
            [P(cap_a, "Cap"), P(cap_b, "Cap")],
        ],
        colWidths=[width + 0.35 * cm, width + 0.35 * cm],
    )
    t.setStyle(
        TableStyle(
            [
                ("VALIGN", (0, 0), (-1, -1), "TOP"),
                ("ALIGN", (0, 0), (-1, -1), "CENTER"),
                ("LEFTPADDING", (0, 0), (-1, -1), 3),
                ("RIGHTPADDING", (0, 0), (-1, -1), 3),
                ("TOPPADDING", (0, 0), (-1, -1), 2),
                ("BOTTOMPADDING", (0, 0), (-1, -1), 2),
            ]
        )
    )
    return t


def footer(canvas, doc_):
    canvas.saveState()
    canvas.setFont("Helvetica", 8)
    canvas.setFillColor(HexColor("#666666"))
    canvas.drawCentredString(A4[0] / 2, 1.2 * cm, f"LAST SIGNAL  |  Game Overview & Technical Documentation  |  Page {doc_.page}")
    canvas.restoreState()


story = []
story.append(Spacer(1, 2.2 * cm))
story.append(P("LAST SIGNAL", "CoverTitle"))
story.append(P("The Final Transmission", "CoverSub"))
story.append(P("A Survival Adventure Beyond the Forgotten Island", "CoverMeta"))
story.append(Spacer(1, 0.4 * cm))
story.append(P("<b>Game Overview and Technical Documentation</b>", "CoverSub"))
story.append(P("Unity 6 (6000.6.11f1) • URP • PC offline • Team Zeus", "CoverMeta"))
story.append(P("GAMORA Gaming Buildathon & Interactive Expo • github.com/godragun/survival-game", "CoverMeta"))
story.append(P("Expanded combat photography • systems deep-dive • showcase companion", "CoverMeta"))
story.append(Spacer(1, 0.5 * cm))
story.append(pair(S / "zb_fight_01.jpg", "Infected combat", S / "dragon_fight_01.jpg", "Dragon firefight"))
story.append(PageBreak())

story.append(P("1. Game Overview", "H1Doc"))
story.append(
    P(
        "LAST SIGNAL is a first-person 3D survival adventure built in Unity 6 (URP). After a plane crash on a remote tropical "
        "archipelago, the player scavenges crates, restores a derelict power grid, mines and forges Low Poly Guns weapons, sails "
        "and rides between islands, fights infected and four evil dragons in a multi-floor dungeon, recovers the Ancient Signal Core, "
        "repairs the military radio, and calls a helicopter rescue."
    )
)
story.append(
    P(
        "Design loop: <b>crash → scavenge → power → craft → travel → dungeon bosses → radio → rescue</b>. Fishing and sailing feed "
        "food and travel; mining and forging feed firepower; combat clears quarantine zones and the dragon chamber."
    )
)
story.append(captioned(S / "island_overview.jpg", "Figure 1 – Archipelago overview", 15.5 * cm))
story.append(pair(S / "t16.jpg", "Figure 2a – Beach camp", S / "t4.jpg", "Figure 2b – Crash shoreline"))

story.append(P("2. Storyline (Six Chapters)", "H1Doc"))
story.append(
    P(
        "<b>Ch.1 Crash</b> — wreckage, crates, Harbor Master Nolant. "
        "<b>Ch.2 Forgotten Grid</b> — quarantine infected, generator, cables, voltage puzzles. "
        "<b>Ch.3 Iron Ridge</b> — sail, mine, smelt, forge Dragon Slayer. "
        "<b>Ch.4 Wilds</b> — hunt, tame horse, cave tiger. "
        "<b>Ch.5 Decrepit Dungeon</b> — guardians, infected floors, Four Evil Dragons, Ancient Signal Core. "
        "<b>Ch.6 Last Signal</b> — radio repair, lighthouse, helicopter rescue."
    )
)
story.append(pair(S / "generator_work.jpg", "Generator restoration", S / "smith_forge.jpg", "Weapon forge"))
story.append(pair(S / "radio_tune.jpg", "Radio overlook", S / "t92.jpg", "Relay voltage puzzle"))

story.append(P("3. World & Exploration", "H1Doc"))
story.append(
    P(
        "Boats (PolyPack skiff + mounted Fishing_Rod, [F] cast), horses with saddlebags, and dungeon portals connect West Beach, "
        "quarantine/generator sector, Iron Ridge, the wilds, and Dragon's Rest. SeaFishSchool schools sell the lagoon as a living space."
    )
)
story.append(pair(S / "horse_ride.jpg", "Horse travel", S / "t46.jpg", "Lagoon / dock"))

story.append(P("4. Infected / Zombie Combat", "H1Doc"))
story.append(
    P(
        "ZombieEnemy + ZombieZoneSpawner drive patrol → investigate → chase → attack AI with optional ZombieFootIK. "
        "Players mix Survival Sword styles (1/2/3) and Low Poly Guns ([6] pistol, [7] shotgun, [8] assault, [5] Dragon Slayer). "
        "Gunfire alerts nearby infected and feeds DragonAwarenessSystem later. Surface fights teach spacing; dungeon fights teach ammo discipline."
    )
)
story.append(P("4.1 Surface quarantine gallery", "H2Doc"))
story.append(pair(S / "zb_fight_01.jpg", "Fig 6a – Surface melee", S / "zb_fight_02.jpg", "Fig 6b – Firearm pressure"))
story.append(pair(S / "zb_fight_03.jpg", "Fig 6c – Sword clash", S / "zb_fight_04.jpg", "Fig 6d – Multi-enemy fight"))
story.append(pair(S / "zb_fight_05.jpg", "Fig 6e – Duelist mid-combo", S / "zb_fight_06.jpg", "Fig 6f – Infected defeated / loot"))
story.append(pair(S / "zb_fight_07.jpg", "Fig 6g – Quarantine sweep", S / "zb_fight_08.jpg", "Fig 6h – Final surface kills"))
story.append(captioned(S / "cs_zombie1.jpg", "Fig 7 – Cinematic infected framing", 14 * cm))

story.append(P("4.2 Dungeon infected gallery", "H2Doc"))
story.append(pair(S / "dung_zombie_01.jpg", "Fig 8a – Catacomb infected", S / "dung_zombie_02.jpg", "Fig 8b – Corridor fight"))
story.append(pair(S / "dung_zombie_03.jpg", "Fig 8c – Torch ambush", S / "dung_zombie_04.jpg", "Fig 8d – Descent pack"))
story.append(pair(S / "dung_zombie_05.jpg", "Fig 8e – Rifle vs infected", S / "dung_zombie_06.jpg", "Fig 8f – Deep-floor pressure"))

story.append(P("4.3 Gate / guardian gallery", "H2Doc"))
story.append(pair(S / "guard_fight_01.jpg", "Fig 9a – Gate guardian", S / "guard_fight_02.jpg", "Fig 9b – Sustained DPS"))
story.append(pair(S / "guard_fight_03.jpg", "Fig 9c – Finish near Rest", S / "guard_fight_04.jpg", "Fig 9d – Entrance fire"))
story.append(pair(S / "guard_fight_05.jpg", "Fig 9e – Mid guardian fight", S / "guard_fight_06.jpg", "Fig 9f – Last gate clear"))

story.append(P("5. Four Evil Dragons Boss Showcase", "H1Doc"))
story.append(
    P(
        "Floor 4 (Ancient Dragon Chamber) spawns Terror Bringer (primary vault unlock, ~520 HP), Soul Eater (~220), "
        "The Usurper (~220), and Nightmare (~280) via FourEvilDragonFactory. Armored scales require the forged Dragon Slayer. "
        "Phases add wing buffet, telegraphed fire breath, ember cones and phase auras. Awareness/stealth tracks gunshot noise. "
        "Primary kill opens Floor 5 Golden Vault and the Ancient Signal Core."
    )
)
story.append(P("5.1 Ancient Dragon Chamber gallery", "H2Doc"))
story.append(pair(S / "dragon_fight_01.jpg", "Fig 10a – Chamber open", S / "dragon_fight_02.jpg", "Fig 10b – ADS rifle fire"))
story.append(pair(S / "dragon_fight_03.jpg", "Fig 10c – Reposition", S / "dragon_fight_04.jpg", "Fig 10d – Breath telegraph"))
story.append(pair(S / "dragon_fight_05.jpg", "Fig 10e – Phase intensity", S / "dragon_fight_06.jpg", "Fig 10f – Closing distance"))
story.append(pair(S / "dragon_fight_07.jpg", "Fig 10g – Slayer volley", S / "dragon_fight_08.jpg", "Fig 10h – Phase III stand"))
story.append(pair(S / "dragon_fight_09.jpg", "Fig 10i – Medkit + DPS", S / "dragon_fight_10.jpg", "Fig 10j – Closing shots"))
story.append(pair(S / "cs_dragon.jpg", "Fig 11a – Awakening frame", S / "dragon_slain.jpg", "Fig 11b – Boss slain"))

story.append(P("5.2 Drake / secondary boss gallery", "H2Doc"))
story.append(pair(S / "drake_fight_01.jpg", "Fig 12a – Drake skirmish", S / "drake_fight_02.jpg", "Fig 12b – Secondary DPS"))
story.append(pair(S / "drake_fight_03.jpg", "Fig 12c – Guardian kill", S / "drake_fight_04.jpg", "Fig 12d – Hall of the Dead"))
story.append(pair(S / "drake_fight_05.jpg", "Fig 12e – Mixed pressure", S / "drake_fight_06.jpg", "Fig 12f – Pre–Floor 4"))
story.append(pair(S / "cs_dungeon.jpg", "Fig 13a – Dungeon approach", S / "vault_core.jpg", "Fig 13b – Vault / Core"))

story.append(P("6. Systems & Controls", "H1Doc"))
story.append(
    P(
        "Core scripts: FirstPersonPlayerController, InventorySystem/ItemId, FirearmController + LowPolyGunVisual, "
        "SurvivalSwordController, IslandBoatController, FishingRodController, WeaponCraftingStation, MilitaryRadioStation, "
        "CampaignSaveManager, ProceduralVfxFactory, FourEvilDragonFactory, DragonController, ZombieEnemy."
    )
)
story.append(
    P(
        "Hotkeys: WASD move • E interact/board • 1–3 sword • 4 pickaxe • 5–8 guns • G drop sword • H medkit • "
        "F fish / horse follow • F5/F9 save/load • M minimap • T flashlight."
    )
)
story.append(pair(S / "t130.jpg", "Mining", S / "t152.jpg", "Traversal"))

story.append(P("7. Technical Notes", "H1Doc"))
story.append(
    P(
        "Unity 6 URP with editor rebuild pipelines (LastSignalFullSceneBuilder, DungeonIslandBuilder). Offline single-player only. "
        "Dragons: FourEvilDragonsHP. Guns: Low Poly Guns FBX. Boats/fishing: Boats PolyPack. "
        "Known gaps: some placeholder pickups, HUD-line inventory, incomplete in-repo licence register."
    )
)
story.append(pair(S / "cs_guard.jpg", "Guardian framing", S / "rescue_heli.jpg", "Rescue ending"))

story.append(P("8. Conclusion", "H1Doc"))
story.append(
    P(
        "LAST SIGNAL delivers a full crash-to-rescue campaign that blends exploration, crafting, vehicles, infected combat and a "
        "four-dragon boss climax. The galleries in Chapters 4–5 document that combat arc in detail. The final transmission — "
        "lighthouse lit, helicopter inbound — is the payoff every system builds toward."
    )
)
story.append(captioned(S / "t396.jpg", "Figure 15 – Lighthouse beacon and helicopter rescue", 15.5 * cm))
story.append(pair(S / "t288.jpg", "Late campaign", S / "t340.jpg", "Pre-ending atmosphere"))

doc = SimpleDocTemplate(
    str(pdf_path),
    pagesize=A4,
    leftMargin=1.8 * cm,
    rightMargin=1.8 * cm,
    topMargin=1.6 * cm,
    bottomMargin=1.8 * cm,
    title="LAST SIGNAL — Game Overview and Technical Documentation",
    author="Team Zeus",
)
doc.build(story, onFirstPage=footer, onLaterPages=footer)
print("pdf ok", pdf_path)
print("done")
