# Third-party notices

`External/DiscordRPC` contains code from [discord-rpc-csharp](https://github.com/Lachee/discord-rpc-csharp), copyright 2021 Lachee, licensed under MIT. Its license is included at `External/DiscordRPC/LICENSE`. It is built as `DiscordRPC.dll`, which is embedded in the Zetori plugin DLL and loaded from memory.

Gorilla Tag, Unity, BepInEx, Harmony, and other game or framework assemblies are build dependencies. They are not included in a release.

MP4 export runs [FFmpeg](https://ffmpeg.org/) as a separate program. If a compatible local copy is unavailable, Zetori downloads and verifies [Gyan Doshi's FFmpeg 9.1 essentials build for Windows](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) from GitHub. [Gyan's Windows builds](https://www.gyan.dev/ffmpeg/builds/) are licensed under GPLv3. FFmpeg is not bundled in the plugin.

The fonts below are licensed under the SIL Open Font License, Version 1.1, included at `Resources/Fonts/OFL.txt`. The fonts and that license file are embedded in the Zetori plugin DLL.

- Anton: Copyright 2020 The Anton Project Authors (https://github.com/googlefonts/AntonFont)
- Bangers: Copyright 2010 The Bangers Project Authors (https://github.com/googlefonts/bangers)
- Bebas Neue: Copyright 2019 The Bebas Neue Project Authors (https://github.com/dharmatype/Bebas-Neue)
- Orbitron: Copyright 2018 The Orbitron Project Authors (https://github.com/theleagueof/orbitron), with Reserved Font Name "Orbitron"
- Oswald: Copyright 2016 The Oswald Project Authors (https://github.com/googlefonts/OswaldFont)
- Press Start 2P: Copyright 2012 The Press Start 2P Project Authors (cody@zone38.net), with Reserved Font Name "Press Start 2P"
- Roboto Mono: Copyright 2015 The Roboto Mono Project Authors (https://github.com/googlefonts/robotomono)
- Russo One: Copyright (c) 2011-2012 Jovanny Lemonad (jovanny.ru), with Reserved Font Name "Russo"

The surface detail that ZFX Shaders adds to snow, rock, bark and planks is made from these [Poly Haven](https://polyhaven.com/) textures, released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The packed versions are in `Tools/Shaders/Assets/Zetori/Materials` and in the shader bundle.

- [Snow 02](https://polyhaven.com/a/snow_02) by Rob Tuytel
- [Rock Face 03](https://polyhaven.com/a/rock_face_03) by Dario Barresi and Rico Cilliers
- [Bark Brown 02](https://polyhaven.com/a/bark_brown_02) by Rob Tuytel
- [Weathered Brown Planks](https://polyhaven.com/a/weathered_brown_planks) by Dimitrios Savva and Rico Cilliers

`Resources/Icons/Glyphs/bell.svg` is the `bell` icon from [Lucide](https://github.com/lucide-icons/lucide), used under the ISC license:

> Copyright (c) for portions of Lucide are held by Cole Bemis 2013-2022 as part of Feather (MIT). All other copyright (c) for Lucide are held by Lucide Contributors 2022.
>
> Permission to use, copy, modify, and/or distribute this software for any purpose with or without fee is hereby granted, provided that the above copyright notice and this permission notice appear in all copies.
>
> THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.

The Steam and Meta logos in `Resources/Icons/` show a player's platform. They are trademarks of Valve Corporation and Meta Platforms, Inc.; Zetori is not affiliated with either.
