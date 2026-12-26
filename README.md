# Fairy Game: The Fourth Fairy

**Team:** Rumejsa Aliu, Rumesa Ramadani
**Course:** Computer Graphics, Winter 2026/27, International Balkan University

**Live version:**https://rumejsa-aliu.github.io/fairy-game/ 

## Description
A small 3D exploration game in a magical village. You are the fourth fairy. You help three fairies: brew a potion, find lost items and water flowers. Each gives you a keepsake. With all three, the Starlight cottage appears and you get your wings.

## Controls
WASD: move | Mouse: look | Space/Shift: fly up/down | E: interact | Q: put back / watering can | V: camera view | L: fairy lights | M: mute | P: pause | Esc: free mouse

## Topic mapping
| Requirement | Where | How |
|---|---|---|
| Transform hierarchy | FireflyOrbit → Lantern → Point Light | Children follow the parent |
| Scripted transforms | MagicFloat | Move, rotate, scale with deltaTime |
| Quaternions | PotionQuest, BeeFlutter | LookRotation and Slerp |
| Camera switch | TempPlayer (V) | FOV 75 / 60 |
| Blender model | StarLantern | Built with a Blender Python script, UV unwrapped |
| Procedural mesh | PondBuilder, FairyStyler | Disc and tubes made in code |
| Curves | WelcomeCeremony, SceneryBuilder | Bézier (De Casteljau) |
| PBR + normal map | Starlight_LanternBrass | Albedo, normal, metallic/smoothness |
| Animated UV, tiling | FairyWater shader | Scrolling, repeating noise |
| Procedural texture, skybox | SceneUpgrade, DreamSky | Panoramic night sky |
| Custom lighting | StarlightLambertBlinnPhong | Lambert + Blinn-Phong |
| Transparent / emissive | Jar glass, water, stars | Alpha blending, emission |
| Lights and shadows | village scene | Directional, point, spot |
| Probes | StarlightCottage | Placed, not baked |
| Post-processing | Global Volume, Main Camera | FXAA, tonemapping, bloom, vignette, Linear space |
| Raycasting | PotionQuest, ExplorerQuest | Look and press E |
| Keyframes with easing | CottageDoor | Door clip created in code |
| Physics | CauldronTrigger, ExplorerItem | Rigidbody and triggers |
| Particles | Fireflies, stardust, puffs | Particle systems |
| Input, menu, audio | FairyUI, FairyAudio | Input System, sounds made in code |

## Model, View, Projection
The Model matrix places an object in the village, the View matrix shows it from the camera, and the Projection matrix adds perspective.

## Why quaternions
They store a rotation as one turn around one axis, so two axes cannot line up (no gimbal lock).

## Texture filtering
Lantern textures use bilinear filtering with mipmaps, which reduces flickering far away.

## Not implemented
Rigged character with Animator, baked lighting, occlusion culling data.

## How to run
Unity 6000.3.27f1, URP. Open Assets/Scenes/village.unity and press Play. Build: File → Build Profiles → Web.

## Team contribution
- Rumejsa: setup, village, lights, player, potion and explorer quests, UI, audio, ending
- Rumesa: gardener and explorer houses, pond, bee house, gardener quest, fairy look

## Credits
Model, textures and sounds were made with our own scripts. Engine and packages: Unity, URP, Input System.

## AI tools
Claude (anthropic)
