# Unity Stunt Arena Builder

Skill dan kode sumber untuk membuat scene stunt 3D orisinal di Unity 6 (URP). Mulai dari [SKILL.md](SKILL.md).

- `scripts/` pembuat arena, motor, langit HDR, dan sound effect (Python + Blender)
- `unity/` script, shader, model arena, dan suara siap salin ke `Assets`
- `scripts/character/` ukur tubuh untuk ragdoll dan pembuat NPC ringan
- `scripts/character/kepala_melayang.py` kepala karaktermu menjadi patung raksasa yang melayang
- `scripts/peta/` model, langit, dan tekstur lima tema; patung dari karaktermu; warna NPC
- `references/` penjelasan teknis tiap bagian

## Fitur `StuntMain`
Third person tenang, drone, kamera bebas, 19 kamera stage, ganti 10 karakter, lompat, ragdoll, barisan NPC yang bisa ditabrak, film pembuka 22 shot, kepala raksasa melayang dalam dua ukuran, lima map bertema dari satu arena (kota neon, gunung lava, kerajaan es, negeri permen, stasiun galaksi), perekam gameplay 4K otomatis, dan build EXE 60 FPS di GPU terintegrasi. Tombol dan menu: [unity/StuntMain/README.txt](unity/StuntMain/README.txt).

`CharacterSetup.cs` membutuhkan karaktermu sendiri beserta `characters.json`. Repo ini tidak berisi karakter atau aset pihak ketiga.
