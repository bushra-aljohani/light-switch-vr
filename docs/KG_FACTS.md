# Knowledge graph facts

Inventory of the unchanged `Assets/_Project/Data/kg.json` for the course submission. 24 nodes and 27 edges. Sources below reproduce each item's stored provenance; missing citations are stated explicitly, not invented. The four-group circuit, roles and behaviour rules are a **simplified educational model**, not a verified anatomical circuit.

This document includes instructor-facing hidden roles. Runtime AI grounding and the no-answer-leak filter are unchanged. The graph's `verify: false` fields are metadata values, not evidence that this submission pass independently checked a claim.

The graph records three `nobel_2026: true` attributes and an owner-confirmed Nobel press-release claim. That press release could not be retrieved during this pass; these are labelled as stored project claims below. Nothing in the graph, story or AI was edited.

## Node facts

| ID / type | Stored facts | Source recorded in the graph |
|---|---|---|
| `karl_deisseroth` / scientist | Karl Deisseroth: Neuroscientist at Stanford. His team showed that ChR2 can switch on mammalian nerve cells with millisecond blue-light pulses (2005). Attributes: nobel_2026=true. Nobel attribute is a stored project claim; not independently verified here. | Official Nobel Prize press release, 5 October 2026 (confirmed by Bushra); Boyden et al., Nature Neuroscience 8:1263 (2005) |
| `peter_hegemann` / scientist | Peter Hegemann: Biophysicist who studied how green algae sense light and helped discover the channelrhodopsins. Attributes: nobel_2026=true. Nobel attribute is a stored project claim; not independently verified here. | Official Nobel Prize press release, 5 October 2026 (confirmed by Bushra); Nagel et al., PNAS 100:13940 (2003) |
| `georg_nagel` / scientist | Georg Nagel: Biophysicist who showed that channelrhodopsin-2 is a light-gated channel (2003). Attributes: nobel_2026=true. Nobel attribute is a stored project claim; not independently verified here. | Official Nobel Prize press release, 5 October 2026 (confirmed by Bushra); Nagel et al., PNAS 100:13940 (2003) |
| `chr2` / protein | Channelrhodopsin-2 (ChR2): A light-sensitive channel protein from a green alga. Blue light opens it; positive ions flow into the cell. | No citation stored on this item; project teaching model in `kg.json`. |
| `chlamydomonas` / organism | Chlamydomonas reinhardtii: A single-celled green alga. It swims toward light using two flagella and a red eyespot. | No citation stored on this item; project teaching model in `kg.json`. |
| `exp_nagel_2003` / experiment | Nagel et al. 2003: Showed in egg cells that ChR2 is a channel that opens with blue light and lets positive ions in. | Nagel et al., PNAS 100:13940 (2003) |
| `exp_deisseroth_2005` / experiment | Boyden, Deisseroth et al. 2005: Put ChR2 into mammalian nerve cells. Each short blue-light pulse made one nerve signal (spike), even at 20 to 30 pulses per second. | Boyden et al., Nature Neuroscience 8:1263 (2005) |
| `exp_fear_lab` / experiment | Causal Lab experiment: Light up one cell group at a time in a circuit and watch what the mouse does. Then repeat with a control mouse. | No citation stored on this item; project teaching model in `kg.json`. |
| `control_condition` / concept | Control condition: The same light on the same group, but in a mouse that never learned fear. It shows whether the behaviour depends on the memory or on the light alone. | No citation stored on this item; project teaching model in `kg.json`. |
| `blue_light` / concept | Blue light: Light of about 470 nanometres. It is the key that opens ChR2. | No citation stored on this item; project teaching model in `kg.json`. |
| `spike` / concept | Nerve signal (spike): A brief electrical pulse that runs along a nerve cell's axon. | No citation stored on this item; project teaching model in `kg.json`. |
| `mouse_learned` / animal | Mouse that learned fear: A mouse that earlier learned to link a place and a sound with a mild scare. Attributes: learned_fear=true. | No citation stored on this item; project teaching model in `kg.json`. |
| `mouse_naive` / animal | Control mouse: A mouse that never learned fear. Attributes: learned_fear=false. | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_sound` / cell_group | Group ?: A group of nerve cells that carry ChR2. Hidden role: Sound-sensing cells. | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_memory` / cell_group | Group ?: A group of nerve cells that carry ChR2. Hidden role: Fear-memory cells (the answer). Attributes: stores_fear_memory=true. | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_freeze` / cell_group | Group ?: A group of nerve cells that carry ChR2. Hidden role: Freezing-command cells (downstream relay). | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_walk` / cell_group | Group ?: A group of nerve cells that carry ChR2. Hidden role: Walking-command cells. | No citation stored on this item; project teaching model in `kg.json`. |
| `beh_freezing` / behaviour | Freezing: The mouse stops moving and stays still. | No citation stored on this item; project teaching model in `kg.json`. |
| `beh_alert` / behaviour | Alert (ears up): The mouse stops for a moment and lifts its ears. | No citation stored on this item; project teaching model in `kg.json`. |
| `beh_walking` / behaviour | Walking faster: The mouse walks faster. | No citation stored on this item; project teaching model in `kg.json`. |
| `stim_tone` / stimulus | Warning tone: A sound that the mouse that learned fear links to the scare. It drives the sound-sensing cells; in the mouse that learned fear it also recalls the fear memory. | Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 |
| `amber_light` / concept | Silencing light (simplified): An amber light that switches the lit cells off for as long as it shines, so they cannot fire. Real optogenetics has light-driven inhibitors (pumps such as halorhodopsin and Arch). Simplified educational model. | Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `concept_sufficiency` / concept | Sufficient: Switching these cells on is enough to produce the behaviour. It is shown by activation (blue light), compared with a control. | Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 |
| `concept_necessity` / concept | Necessary for freezing to the tone: Without these cells working, freezing to the tone does not happen. It is shown by silencing (amber light) while the tone plays. It says nothing about other kinds of freezing. | Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |

## Relationship facts

| From → relation → to | Condition / meaning | Source recorded in the graph |
|---|---|---|
| `georg_nagel` → **discovered** → `chr2` | described as a light-gated channel | No citation stored on this item; project teaching model in `kg.json`. |
| `peter_hegemann` → **discovered** → `chr2` | with Nagel | No citation stored on this item; project teaching model in `kg.json`. |
| `georg_nagel` → **discovered** → `exp_nagel_2003` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `peter_hegemann` → **discovered** → `exp_nagel_2003` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `karl_deisseroth` → **discovered** → `exp_deisseroth_2005` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **expressed_in** → `chlamydomonas` | natural home | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **expressed_in** → `grp_sound` | added to the cells for the experiment | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **expressed_in** → `grp_memory` | added to the cells for the experiment | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **expressed_in** → `grp_freeze` | added to the cells for the experiment | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **expressed_in** → `grp_walk` | added to the cells for the experiment | No citation stored on this item; project teaching model in `kg.json`. |
| `blue_light` → **activates** → `chr2` | opens the channel; positive ions flow in | No citation stored on this item; project teaching model in `kg.json`. |
| `chr2` → **causes** → `spike` | positive ions entering make the cell fire | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_sound` → **projects_to** → `grp_memory` | weak=true. recall="tone". blue light on the hearing cells alone is too weak to fire the fear-memory cells (weak); with the tone on, in a mouse that learned fear, the recalled memory makes them fire (recall) | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_memory` → **projects_to** → `grp_freeze` | when="learned_fear". only passes the signal if a fear memory was learned | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_freeze` → **causes** → `beh_freezing` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_sound` → **causes** → `beh_alert` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `grp_walk` → **causes** → `beh_walking` | Direct relationship in the teaching graph. | No citation stored on this item; project teaching model in `kg.json`. |
| `stim_tone` → **drives** → `grp_sound` | the tone drives the sound-sensing cells (the tone excites the sound-sensing cells) | Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 |
| `amber_light` → **silences** → `grp_sound` | cells that carry the light-driven silencer stop firing while lit | Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `amber_light` → **silences** → `grp_memory` | cells that carry the light-driven silencer stop firing while lit | Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `amber_light` → **silences** → `grp_freeze` | cells that carry the light-driven silencer stop firing while lit | Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `amber_light` → **silences** → `grp_walk` | cells that carry the light-driven silencer stop firing while lit | Zhang F, Wang LP, Brauner M, et al. Multimodal fast optical interrogation of neural circuitry. Nature 446:633-639 (2007). doi:10.1038/nature05744 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `grp_memory` → **sufficient_for** → `beh_freezing` | when="learned_fear". lit alone (blue), it makes a mouse that learned fear freeze; the control mouse does not | Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 |
| `grp_freeze` → **sufficient_for** → `beh_freezing` | lit alone (blue), it makes both mice freeze | Tovote P, Esposito MS, Botta P, et al. Midbrain circuits for defensive behaviour. Nature 534:206-212 (2016). doi:10.1038/nature17996 |
| `grp_memory` → **necessary_for** → `beh_freezing` | necessary for freezing to the tone in the mouse that learned fear (context-specific) | Liu X, Ramirez S, Pang PT, et al. Optogenetic stimulation of a hippocampal engram activates fear memory recall. Nature 484:381-385 (2012). doi:10.1038/nature11028 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `grp_freeze` → **necessary_for** → `beh_freezing` | necessary for freezing to the tone, but it also freezes the control mouse when lit, so it is a relay, not the memory | Tovote P, Esposito MS, Botta P, et al. Midbrain circuits for defensive behaviour. Nature 534:206-212 (2016). doi:10.1038/nature17996 ; Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |
| `grp_sound` → **necessary_for** → `beh_freezing` | necessary for freezing to the tone because the mouse must hear the tone | Chow BY, Han X, Dobry AS, et al. High-performance genetically targetable optical neural silencing by light-driven proton pumps. Nature 463:98-102 (2010). doi:10.1038/nature08652 |

## Graph-level facts and provenance

| Field | Stored value / meaning | Source |
|---|---|---|
| version | 2 | Project graph metadata |
| title | Light Switch knowledge graph (DRAFT for review) | Project graph metadata |
| note | Simplified educational model. Offline lab partner: answers come from walking this graph (BFS) plus the sentence templates in qa_presets.json. Citations confirmed by Bushra; the 2026 Nobel statement is confirmed by the official press release of 5 October 2026. | Project author note; Nobel statement has the verification limitation above |
| edge flag `when` | edge only passes the signal if the condition holds for the mouse used (learned_fear) | Project propagation/BFS semantics |
| edge flag `weak` | the signal is drawn travelling along the edge but fades at the end; behaviour paths (BFS) skip weak edges | Project propagation/BFS semantics |
| edge flag `recall` | edge is strong only when the tone is on AND the mouse learned fear (tone-evoked memory recall); otherwise it is weak | Project propagation/BFS semantics |
| edge types | `discovered`, `expressed_in`, `activates`, `projects_to`, `causes`, `silences`, `sufficient_for`, `necessary_for`, `drives` | Project schema |
| empty attributes / generic labels | Empty `attrs` objects assert no extra attributes; `Group ?` deliberately hides the role. | Project presentation/schema |

## Reference links

- [Nagel et al. (2003), PNAS, ChR2 as a directly light-gated cation channel](https://doi.org/10.1073/pnas.1936192100).
- [Boyden et al. (2005), Nature Neuroscience, millisecond optical control](https://doi.org/10.1038/nn1525).
- [Liu et al. (2012), Nature, optogenetic recall of a fear-memory engram](https://doi.org/10.1038/nature11028).
- [Zhang et al. (2007), Nature, multimodal optical interrogation](https://doi.org/10.1038/nature05744).
- [Chow et al. (2010), Nature, optical neural silencing](https://doi.org/10.1038/nature08652).
- [Tovote et al. (2016), Nature, defensive-behaviour circuits](https://doi.org/10.1038/nature17996).

Links identify the papers cited by the graph; they do not establish that the exact fictional four-group topology, tone-recall path, necessity claims or downstream-control behaviour were demonstrated in those papers. `stim_tone` cites Liu (2012), but the tone-to-sound-group and recall implementation here remain model-specific. Unsourced descriptions of algae, action potentials and the control procedure are retained as unsourced entries.

Graph SHA-256 at inventory: `8b72008ed8f757ea6ee6c9dfef5fcfcbb057dcda60f50a7f945c7feb693fd029`.
