# Sky prompts

Three built-in skies are ElevenLabs paintings: `noon.jpg`, `sunset.jpg` and `aurora.jpg`. They were made
with model `gpt-image-2.5-sunburst`, aspect ratio 2:1, 4K, medium quality. Each prompt is the shared
opening, one sky, then the shared ending. Prepare the result with `prepare.py`:

- `noon.png`: `--sun 0.537 40.6 1.9`
- `sunset.png`: no options
- `aurora.png`: `--soft`

The other nine are painted by script from the untouched noon and sunset images:

- `rework.py` repaints them as `dawn`, `candy`, `storm`, `lava`, `neon` and `kingdom`.
- `space.py` paints `galaxy`, `nebula` and `giant`.

Their prompts are below too, for replacing them with paintings of their own. A new image needs its real
sun position in `Sky/SkyCatalog.cs`. A catalogue entry without an image is hidden in the game.

## Opening

360-degree equirectangular skybox panorama for a stylized low-poly VR jungle game, 2:1, full 360 degrees
wide and 180 degrees tall. The horizon line sits exactly at the vertical middle of the image and is
perfectly level across the whole width.

## Skies

- **dawn.jpg**: Upper half: first light. The sun is a small soft disc just above the horizon at the exact horizontal centre. Rose and pale gold bands rise into powder blue, with low ribbons of cloud lit pink from below. Lower half: pale peach mist between faint jungle ridges at the horizon.
- **noon.jpg**: Upper half: a deep saturated azure midday sky. The sun is a small white disc 50 degrees above the horizon at the exact horizontal centre. Towering bright cumulus with crisp faceted planes and pale blue shadows stand all around the horizon. Lower half: light blue haze over faint green jungle ridges at the horizon.
- **sunset.jpg**: Upper half: a late golden-hour sunset. The sun is a small bright disc low above the horizon at the exact horizontal centre. Monumental cumulus towers catch burning orange and coral light on the sun side and fall into dusty violet shadow on the far side; the zenith deepens to teal-indigo. Lower half: warm amber mist with faint jungle ridges at the horizon.
- **aurora.jpg**: Upper half: a deep clear night. Tall curtains of aurora sweep in long folded ribbons, emerald at the hem, turning cyan and then magenta-violet at the tips. Behind them small sharp stars, a faint diagonal Milky Way and a small crescent moon at two thirds of the width. Lower half: dark blue-teal mist with faint snowy pine ridges at the horizon.
- **kingdom.jpg**: Upper half: high above the weather in bright afternoon light, sun 35 degrees up at the exact horizontal centre. Floating islands of sculpted cloud, stacked like terraces, cream and gold with lilac shadows. Lower half: an endless soft floor of white cloud.
- **storm.jpg**: Upper half: a dark thunderstorm. Heavy slate and bruised-violet shelf clouds spiral overhead, lit from inside in two places by pale electric blue light; a thin strip of sickly yellow sky at the horizon. Lower half: dark rain haze.
- **galaxy.jpg**: Upper half: a moonless night with the Milky Way arching across the whole sky, warm gold at its core and cool blue at its edges, with dark dust lanes and dense small stars. Lower half: near-black blue mist with jungle canopy silhouettes at the horizon.
- **nebula.jpg**: Upper half: deep space. Vast sculpted nebula clouds in magenta, teal and ember orange with soft inner glow, small sharp stars and one distant spiral galaxy. Lower half: the same nebula fading to even dark violet.
- **giant.jpg**: Upper half: twilight on an alien world. An enormous banded gas giant in cream and rust with thin tilted rings fills a third of the sky at the exact horizontal centre, two small moons beside it, stars in the dark indigo zenith. Lower half: dusky mauve haze with faint rocky ridges at the horizon.
- **lava.jpg**: Upper half: a volcanic sky. Rolling charcoal ash clouds lit deep red and orange from below, thin glowing cracks between them, drifting embers. Lower half: glowing red-orange haze with faint volcano silhouettes at the horizon.
- **neon.jpg**: Upper half: a stylized synth night. A large soft striped sun in hot pink and orange sits on the horizon at the exact horizontal centre, magenta fades through violet to deep navy with a few stars and thin neon-edged clouds. Lower half: dark violet haze with faint sharp mountain silhouettes at the horizon.
- **candy.jpg**: Upper half: a pastel morning. Puffy cotton-candy clouds in pink, mint and lavender float on a pale turquoise sky, sun 25 degrees up at the exact horizontal centre. Lower half: soft pink mist.

## Ending

The very top edge of the image is one smooth even colour (it wraps to a single point overhead). The lower
half gets plainer and darker toward the bottom edge. Medium: gouache-like digital matte painting, clean
shapes, smooth gradients, rich but controlled colour. The left and right edges must match so the image
tiles horizontally. No text, no characters, no buildings, no foreground, no frame, no lens flare.
