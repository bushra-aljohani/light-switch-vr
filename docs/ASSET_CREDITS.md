# Asset Credits

| Asset | Used in | Source | License |
|---|---|---|---|
| `Palette.asset`, `FoundationVolume.asset`, materials `Dust`, `FloorDark`, `GlowCyan` | Foundation | Procedurally generated (Claude Code via Unity Editor scripts) | Own work |
| `DustSoft.png` (soft round particle texture) | Dust particles | Procedurally generated (Claude Code, pixel formula) | Own work |
| `InfoPanel` prefab and all scripts in `Assets/_Project/Scripts` | All scenes | Written by Claude Code, reviewed by Bushra | Own work |
| XR Origin rig prefab (`Complete XR Origin Set Up Variant`), `VRTemplateAssets` | Foundation (rig only) | Unity VR project template | Unity template license (Unity Companion License / project template terms) |
| XR Interaction Toolkit 3.6.1, sample "XR Interaction Simulator", Starter Assets | Rig, Editor testing | Unity Technologies, Package Manager | Unity Companion License |
| TextMeshPro essentials | Text | Unity Technologies | Unity Companion License |
| `Neuron.fbx`, `Channel.fbx`, `Algae.fbx`, `Mouse_Stylised.fbx` | Phase 2 onward | Procedurally generated in Blender 5.3 with Python scripts (`art_source/*.py`, Claude Code); source file `art_source/LightSwitch_HeroAssets.blend` | Own work |
| `ScreenshotTool.cs` (Editor menu) | Documentation | Written by Claude Code | Own work |
| `Organic.shader` (`LightSwitch/Organic`) | All scenes | Written by Claude Code | Own work |
| 20 materials in `Art/Materials` (NeuronSoma/Axon/Dendrites, MembranePatch, ChannelHalfA/B, Algae*, Mouse*, Wand*, LightBeam, DialGlow, ControllerGrey, Floor, Dust) | All scenes | Procedurally generated (Unity, colours from `Palette`) | Own work |
| Meshes `MembranePatch`, `BeamCone` | ChannelPatch, wand | Procedurally generated in Unity (code) | Own work |
| Wand and dial bodies | Neuron | Unity primitives (cylinder, sphere, cube) with our materials | Own work |
| Crackle sound | Neuron | Procedurally generated at runtime (`ProceduralAudio.cs`); no audio file | Own work |
| `XRKnob` script (dial) | Neuron | Unity VR project template (`Assets/VRTemplateAssets/Scripts/XRKnob.cs`), used unchanged | Unity template license |
| `kg.json`, `qa_presets.json` (knowledge graph and question templates) | Causal Lab partner | Written by Claude Code from Bushra's brief. Facts cited: Nagel et al., PNAS 100:13940 (2003); Boyden et al., Nature Neuroscience 8:1263 (2005); official Nobel Prize press release, 5 October 2026 (confirmed by Bushra) | Own work, citations as listed |
| Materials CircuitNode, CircuitEdge, MonitorGlass, MonitorFloor; procedural meshes (low-poly icosphere, tubes) | Causal Lab | Procedurally generated (Unity, code) | Own work |
| `NeuronPyramidal.fbx` and `art_source/neuron_pyramidal.py` (mesh built from a real reconstruction) | Neuron scene, ModelPreview | **Source data:** NeuroMorpho.Org neuron **NMO_113909, name 27_den_ax** (archive Lin_Zhang), downloaded by Bushra from https://neuromorpho.org/neuron_info.jsp?neuron_name=27_den_ax (file `27_den_ax.CNG.swc`, kept OUTSIDE the repository). **Mesh:** generated in Blender from that file with a Python script (Claude Code); simplified, truncated and re-scaled as listed in the section below. | CC BY 4.0 (stated on https://neuromorpho.org/useterm.jsp). Attribution: see the citations and the in-scene credit line below |
| OpenRouter (openrouter.ai) web service, optional | AI lab partner (`OpenRouterLabPartner.cs`) | External service, called only if the user sets `OPENROUTER_API_KEY` on their own computer; the key is not in the project. Model default `openai/gpt-4o-mini` (OpenAI), changeable | Service terms of OpenRouter and the chosen model provider; no assets copied |
| `Scene CausalLab` start screen, guided mode, wand aiming, `RuleCheck.cs`, `AiTests.cs`, `SceneLink.cs` | Causal Lab, Editor tools | Written by Claude Code | Own work |
| Poly Haven / Poly Pizza / Sketchfab / AI generators | — | None used. Libraries and generators were switched off in Blender. | — |

Any future Poly Haven or Poly Pizza asset must be added here with its link and license.


## NeuroMorpho.Org neuron NMO_113909 (27_den_ax): full attribution (CC BY 4.0)

**Citations to use in any publication, video or report that shows this neuron (all three are required by the NeuroMorpho Terms; the NMO ID is optional):**
1. The original paper that describes the reconstruction (citation supplied by Bushra, matches the PMID and DOI given by NeuroMorpho): Lin, H.-M., Kuang, J.-X., Sun, P., Li, N., Lv, X., & Zhang, Y.-H. (2018). Reconstruction of intratelencephalic neurons in the mouse secondary motor cortex reveals the diverse projection patterns of single neurons. Frontiers in Neuroanatomy, 12, 86. https://doi.org/10.3389/fnana.2018.00086 (PMID 30425624).
2. NeuroMorpho.Org (RRID:SCR_002145).
3. Tecuatl C, Ljungquist B, Ascoli GA (2024) Accelerating the continuous community sharing of digital neuromorphology data. FASEB BioAdv 6(7):207-221. doi: 10.1096/fba.2024-00048
4. (optional) NeuroMorpho.Org ID of the neuron: NMO_113909.

**In-scene credit line (Neuron scene, instruction panel footer):** "Neuron shape: NeuroMorpho.Org NMO_113909 (RRID:SCR_002145), simplified model".

**Metadata exactly as returned by the official NeuroMorpho API** (https://neuromorpho.org/api/neuron/name/27_den_ax, read 2026-11-22):
neuron_id 113909; neuron_name "27_den_ax"; archive "Lin_Zhang"; species "mouse"; strain "C57BL/6J"; gender "Male"; age_classification "adult" (min_age 56, max_age 60, age_scale "Day");
**brain_region ["neocortex","prefrontal","prelimbic","layer 2-3"]**; cell_type ["principal cell","pyramidal"]; domain "Dendrites, Soma, Axon"; physical_Integrity "Dendrites & Axon Complete";
stain "AAV + eGFP"; protocol "in vitro"; slicing_direction "horizontal"; slicing_thickness "1"; objective_type "water"; magnification "60"; reconstruction_software "Amira"; original_format "Amira.swc";
attributes "No Diameter, 3D, Angles"; shrinkage_reported "Reported", shrinkage_corrected "Corrected" (no values given); soma_surface "37.5012"; surface "100572.0"; volume "11565.8";
deposition_date "2019-02-12"; upload_date "2019-08-19"; reference_pmid ["30425624"]; reference_doi ["10.3389/fnana.2018.00086"]; note "" (empty); no reference title field.
The NeuroMorpho info page shows: Primary Brain Region neocortex, Secondary prefrontal, Tertiary "prelimbic, layer 2-3", Total Length 69593.8 um, and "Related Article Reference": "Reconstruction of Intratelencephalic Neurons in the Mouse Secondary Motor Cortex ..." (first part verbatim; the helper quoted the end of the title as "Reveals the Diverse Projection Patterns of Single Neurons.").

**REGION NOTE (resolved by Bushra, 2026-11-22): no contradiction.** NeuroMorpho's metadata puts this neuron in the prelimbic (prefrontal) cortex, layer 2-3, while the related article's title names the mouse secondary motor cortex (MOs). Per Bushra's reading of the paper, the study reconstructed 36 intratelencephalic (IT) neurons "nearby or in MOs", so a prelimbic layer 2-3 location is consistent with the article title. (This reading was supplied by Bushra; Claude Code could not open the PubMed page to check it.) Both statements are recorded here: metadata = neocortex / prefrontal / prelimbic / layer 2-3; article title = ... Mouse Secondary Motor Cortex .... Project wording: "a mouse cortical layer 2-3 pyramidal neuron (NeuroMorpho NMO_113909, Lin et al. 2018)".

**What the file contains (measured by Claude Code):** 117,359 points: 3 soma points (one point soma, radius 1.73 um), 4,245 dendrite points (type 3 only, no separate apical type; total length 4.9 mm), 113,111 axon points (total length 64.7 mm; farthest tip 6.92 mm from the soma). **All neurite radii are the same value (0.23 um): the file has no real diameters** (matches the API attribute "No Diameter"). The axon is attached to a point of a dendrite stem (point 4) a few micrometres from the soma.

**Changes made to the real data (also in docs/DECISIONS.md D-047 to D-052):**
- Truncated axon: only the first 450 um of the main axon plus 4 collaterals (about 220 um each, at most one short side branch of 90 um each) are shown; the real axon continues for several millimetres. Tips of collaterals get swollen terminals (added; the file has no boutons). The main axon simply ends (tapers) at the cut.
- Diameters are designed, not measured: dendrite radius tapers with the size of the sub-tree (about 10x exaggerated); axon and collateral radii are fixed values; the soma (1.7 um in the file) is an enlarged ellipsoid (about 16 x 25 um) with a nucleus inside.
- Added structures that are NOT in the data: myelin sheaths and nodes of Ranvier (intermittent, on the main axon only), dendritic spines (150 placed at random on thin distal dendrites), nucleus, boutons.
- Point positions are simplified (Ramer-Douglas-Peucker, 1 to 1.25 um tolerance) and the whole cell is rotated so the kept axon runs along +X, then tilted; scale is 1 Blender unit = 50 um.


## Sources for the necessity and sufficiency upgrade (knowledge graph `kg.json`)
Confirmed by Bushra as the correct papers. Page ranges and DOIs were written by Claude Code from memory: spot-check them before the final report.
1. Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 (sufficiency: reactivating memory cells makes mice freeze)
2. Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 (light-driven silencing, halorhodopsin)
3. Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 (light-driven silencing, Arch)
4. Tovote P, Esposito MS, Botta P, et al. Midbrain circuits for defensive behaviour. Nature 534:206-212 (2016). doi:10.1038/nature17996 (freezing command pathway: the relay group)
The circuit, the tone and the amber silencing light are a simplified teaching model inspired by these papers, not a reproduction of any of them. "Silencing light (simplified)": light-driven inhibitors exist in real optogenetics. New code and the procedural warning tone: procedurally generated, no third-party assets.


## Lab bench scene (2026-11-29)
| Asset | Used in | Source | License |
|---|---|---|---|
| Scripts in `Scripts/CausalLab/Bench/`, `Editor/BenchBuilder.cs`, `Editor/BenchSelfTest.cs` | Lab bench | Written by Claude Code | Own work |
| Materials in `Art/Materials/Bench/` (room, bench, dial, bell, cards, chambers, mouse, beam, hologram) and `Data/BenchPalette.asset`, `Data/BenchVolume.asset` | Lab bench | Procedurally generated (Unity, code) | Own work |
| Icons (snowflake, ears-up, arrows, dash, plus, ring, rounded rectangle, down arrow) | Evidence board, mice, partner, guide | Drawn from code at run time (`BenchIcons.cs`), no image files | Own work |
| Partner chime | Lab bench | Generated at run time (`BenchPartner.MakeChime`), no audio file | Own work |
| Mouse in the chambers | Lab bench | Our own `Mouse_Stylised.fbx` (Blender, procedural) with new bench materials and poses | Own work |
| `docs/design/bench_concept.png` | Design reference only (not in the build) | Concept image supplied by Bushra (author of the image not stated) | To be confirmed by Bushra |
| Kenney Furniture Kit, Poly Haven, the rat pack | **Not used** | | |

- **Clarity pass (2026-11-30):** no new third-party assets. New own work: `BenchIntro.cs` (the story, with a procedural music pad generated at run time and the existing procedural chime and tone), `BenchRoles.cs`, `BenchViewLock.cs`, the ear icon (drawn from code).


## Design assets for the bench UI (2026-11-30)
| Asset | Used in | Source | Author | Licence |
|---|---|---|---|---|
| Inter Regular, SemiBold, Bold (`Assets/ThirdParty/Inter/*.ttf`, licence file `LICENSE.txt` next to them) and the TextMeshPro SDF font assets made from them (`Assets/_Project/Resources/BenchStyle/`) | All bench UI text | https://github.com/rsms/inter (release v4.1) | The Inter Project Authors | SIL Open Font License 1.1 |
| Lucide icons: ear, snowflake, eye, minus, chevrons-right, play, skip-forward, rotate-ccw, check, x, chevron-left, chevron-right, brain, target, flask-conical, message-circle, arrow-left, arrow-right, footprints, sparkles, zap, bell-ring, file-text, pencil (`Assets/ThirdParty/Lucide/svg` as downloaded, `Resources/Lucide/*.png` white PNGs drawn from the SVG files with a headless browser; licence file `LICENSE.txt` and `SOURCE.txt` next to them) | Board, mice, intro, buttons, circuit labels | https://github.com/lucide-icons/lucide | Lucide Icons and Contributors (some icons derived from Feather, Cole Bemis) | ISC (Feather-derived icons: MIT) |
- Only font and image files were taken. No third-party scripts, editor extensions, installers or packages. The XR Interaction Toolkit sample packages, Kenney, Quaternius, Poly Haven and Kenney Audio were **not used** in this step.
- `Editor/BenchStyleSetup.cs` (own work) turns the TTF files into SDF font assets and sets the icon import settings.

- **Polish pass (2026-11-30):** no new third-party assets. `BenchBatching.cs` and `BenchWandGuard.cs` are own work. The only icon set is Lucide (see above).

- **Hand test 3 (2026-12-01):** no third-party art. The XRI **Spatial Keyboard** sample (Unity, from the XR Interaction Toolkit package via the Package Manager, under `Assets/Samples/XR Interaction Toolkit/3.6.1/Spatial Keyboard`) was imported for typing in a headset. It is an official Unity package sample. No CC0 props were added (Priority 4 not done).


- Controlled baseline (2026-12-02): no new art, audio, fonts, third-party code or packages installed. Baseline PNGs capture existing project. Unity AI Assistant 2.23.0-pre.1 and package/config changes were already present, inspected and retained. Priority 4 assets unstarted.


## Submission assets (2026-12-12)

| Asset | Source / credit | Licence / treatment |
|---|---|---|
| Cute_Lab_Mouse | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; source blend/GLB in art_source/Kimi; 7,681 triangles, four-legged unrigged mesh |
| Lab_Control_Knob | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; 1,140 triangles |
| Brass_Service_Bell | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; 1,744 triangles |
| Modern_Lab_Wall_Shelf | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; 4,272 triangles |
| Potted_Lab_Plant | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; 7,014 triangles |
| Modern_Lab_Sink | AI-generated with Kimi 3D by Bushra, edited in Blender | Owner-supplied FBX; 2,340 triangles |
| Wood table 001 | https://polyhaven.com/a/wood_table_001 | CC0; 1K colour + normal textures; local SOURCE_LICENSE.txt |
| Granite tile | https://polyhaven.com/a/granite_tile | CC0; 1K colour + normal textures; local SOURCE_LICENSE.txt |
| Plastered wall 02 | https://polyhaven.com/a/plastered_wall_02 | CC0; 1K colour + normal textures; local SOURCE_LICENSE.txt |
| Quest comfort vignette | Installed official XRI 3.5.1 Starter Assets/TunnelingVignette | Existing Unity package sample/licence; reused unchanged |
| Crystal ball, pedestal, fixed frame, path, partner stand, gate/spike accents, mouse contact shadows | Procedurally generated by Codex for this project | Own simple geometry/shaders; no third-party scripts |
| Crystal gate and neuron | Existing project ChannelPatch and NeuroMorpho assets | Existing credits/licences above still apply; copied, not moved |

Kimi total: 24,191 source triangles, each model below 15k. Source metallic/smoothness/colours remapped to URP Lit. Generated mouse ORM packing preserves metallic and smoothness. No Arabic package or font added.

## Story video — 2026-12-13

- **Light_Switch_Story.mp4**: story animation supplied by Bushra in Assets/_Project/Video/; 72 s, 1920×1080. Source media is unchanged. Unity VideoPlayer displays it on the entrance crystal exhibit with video audio disabled. Owner-supplied work; no external CC0 licence is inferred.
- Crystal pedestal/screen frame, two lab title cards, path and selection/beam visuals: procedurally generated project presentation by Codex following Bushra's layout and text. No new third-party scripts or packages.

All six Kimi entries above retain the requested credit: **AI-generated with Kimi 3D by Bushra, edited in Blender**.

### Post-story guidance

Turn-around text, Go to bench button and right-stick pedestal hint are project-generated uGUI/TextMeshPro presentation following Bushra's exact instruction. Existing path/materials reused. No additional third-party asset or package.

## Headset-feedback UI/audio fixes

No new third-party assets or packages. Bell press reuses the project's procedurally generated ProceduralAudio.WarningTone. Availability/meaning plaques, plain result rows, Thinking/Send text and claim recap are project-generated uGUI/TextMeshPro. Existing Inter fonts remain OFL; generated atlas changes are not staged in this fix.

## Submission video tooling - 2026-12-13

- Unity Recorder **com.unity.recorder 5.1.8**, official Unity Technologies package, explicitly approved by Bushra. Its installed LICENSE.md states Unity Companion License for source and Unity Package Distribution License otherwise. Package Manager also resolves the official OpenImageIO binding and Timeline dependencies. No third-party recording extension or asset was imported.
- Corner label and automated camera/input script: project-generated Editor tooling by Codex. Story animation remains Bushra's supplied video; all existing Kimi/model/material/font credits continue to apply. No new artwork or music was introduced.


## Course website - December 14

Website HTML, story video and supplied artwork are from Bushra's Light Switch.zip. Original filenames retained under docs/site; the archive's story video is unchanged. Four site JPGs are mechanically resized versions of the existing automated-demo stills; claim.jpg uses the successful claim result. Three full-resolution original PNGs were copied to docs/screenshots for README. These are screenshots of existing credited project assets, not new generated artwork. Existing Kimi credit remains: AI-generated with Kimi 3D by Bushra, edited in Blender. No third-party Unity package or extension was added.
