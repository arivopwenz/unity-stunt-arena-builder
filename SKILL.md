---
name: unity-stunt-arena-builder
description: Membangun game atau scene video stunt 3D di Unity URP dari nol - arena modular, motor dan animasi naik-turun, grafik sinematik, SFX sintetis, tes FPS, kamera bebas dan drone, ragdoll, barisan NPC, film pembuka, kepala dan patung raksasa, banyak map bertema dari satu arena, perekam gameplay 4K otomatis, build EXE 60 FPS, dan pemasangan otomatis ke project. Pakai saat diminta membuat arena stunt, map bertema, environment, kendaraan, rekaman gameplay, atau paket .unitypackage untuk Unity.
---

# Unity Stunt Arena Builder

Alur lengkap untuk membuat scene stunt 3D orisinal di Unity 6 (URP): model dibuat secara prosedural di Blender lewat Python, dikirim sebagai data + FBX, lalu disusun otomatis oleh script Editor.

## Aturan isi
- Buat **karakter, nama, bentuk, warna, level, dan suara sendiri**. Video referensi dipakai untuk memahami *jenis* pengalaman (ritme, tinggi arena, jenis rintangan, palet cerah), bukan untuk disalin.
- Jangan mengambil audio, model, logo, atau tekstur dari video atau game orang lain. Kalau pengguna membawa model sendiri, simpan di project-nya saja dan jangan ikut diunggah ke repo publik.
- Beri tahu pengguna kalau asetnya berisiko hak cipta sebelum mereka menerbitkan video.

## Skill dan alat yang dipakai
| Skill / alat | Dipakai untuk |
|---|---|
| `unity:using-unity` | Indeks panduan Unity (URP, fisika, paket, CLI) |
| `computer-use` | Menjalankan Unity Hub dan Unity Editor di komputer pengguna |
| `built-in-browser` | Menonton referensi |
| Shell di komputer pengguna | Menulis file ke `Assets`, membaca `Logs/Editor.log` |
| Blender 5 sebagai modul Python (`bpy`) | Model, rig, animasi, render preview |
| numpy, scipy, OpenCV, Pillow | Tekstur, langit HDR, sound effect |
| `mcs` (Mono) dan `glslangValidator` | Cek C# dan HLSL sebelum masuk Unity |
| ffmpeg / ffprobe | Video preview dan pemeriksaan rekaman |

## Alur kerja
Kerjakan berurutan. Tiap tahap punya pemeriksaan sendiri; jangan lanjut kalau gagal.

### 1. Analisis referensi
Catat: urutan zona, tinggi dan lebar lintasan, jenis rintangan, palet, sudut kamera, ritme potongan. Hasilnya daftar kebutuhan, bukan salinan level.

### 2. Arena modular — `scripts/arena`
1. `kit.py`: modul (platform, ramp, loop, tabung, bandul, palu, cincin). Satu unit = satu meter.
2. `layout.py`: daftar instance (modul, posisi, rotasi, skala, warna, gerakan) dan titik spawn.
3. `world.py`: terrain, kota, hutan, laut. `textures.py`: tekstur dan normal map prosedural.
4. `scene.py` + `render.py`: preview di Cycles dari beberapa kamera.
5. `export.py`: FBX per modul + `arena_layout.json`.

**Koordinat:** Blender (x, y, z) menjadi Unity (−x, z, −y). FBX: `apply_scale_options='FBX_SCALE_ALL'`, `axis_forward='-Z'`, `axis_up='Y'`, `bake_space_transform=True` untuk benda statis.
**Cek:** baca ulang FBX dan bandingkan pusat serta ukuran dengan JSON.

### 3. Motor — `scripts/bike`
`bike.py` membuat body, setang, standar, dan dua roda sebagai objek terpisah supaya bisa berputar dan miring. Detail: [references/kendaraan-dan-animasi.md](references/kendaraan-dan-animasi.md).

### 4. Rig dan animasi
Skeleton humanoid dengan nama tulang seragam di semua karakter, tipe rig **Generic**. Klip: Idle, Walk, Run, Wave, tarian, Mount, Ride, Ride_Left, Ride_Right, Dismount. Klip Mount/Dismount ditulis relatif terhadap titik `MountPoint` di sisi kiri motor supaya transisinya tidak melompat.

### 5. Script Unity — `unity/`
| Folder | Isi |
|---|---|
| `StuntArena` | `ArenaBuilder` menyusun scene dari JSON; rintangan bergerak; boost pad; kamera sinematik |
| `StuntRider` | `StuntBike` (fisika arcade), `BikeRider` (naik/turun), `StuntInput` (Input System lama dan baru), `StuntCamera` |
| `StuntGrafik` | Langit HDR, volumetrik, pantulan planar, subsurface, partikel, color grading, perekam 4K |
| `StuntSuara` | 20 SFX, suara mesin bergigi, rintangan, tes FPS |
| `StuntMain` | Third person, drone, kamera bebas, kamera tiap stage, ganti karakter, lompat, mati di laut, NPC, film pembuka, kepala melayang, 60 FPS, build EXE, tes otomatis, pembuat map bertema, sutradara rekaman |
| `StuntPeta` | Shader laut, patung, dan hologram; model serta tekstur lima tema (neon, lava, es, permen, galaksi) |
| `Installer` | Pemasang bertahap yang tahan domain reload, dan `Perintah.cs` untuk menjalankan menu dari file |

`StuntRider` disalin ke project sebagai `Assets/StuntCharacters`.

### 6. Grafik
Lihat [references/grafik-urp.md](references/grafik-urp.md). Selalu siapkan dua mode: **Ultra** untuk merekam dan **Ringan** untuk bermain dan mengedit.

### 7. Suara
Lihat [references/sfx-sintetis.md](references/sfx-sintetis.md).

### 8. Kamera, ragdoll, NPC, dan 60 FPS
Lihat [references/gameplay-kamera-ragdoll.md](references/gameplay-kamera-ragdoll.md).

### 9. Film pembuka dan kepala raksasa melayang
Lihat [references/film-dan-kepala-melayang.md](references/film-dan-kepala-melayang.md). Lintasan dan kepala melayang tanpa penyangga; kepala punya versi kecil dan super raksasa.

### 10. Map bertema
Lihat [references/map-bertema.md](references/map-bertema.md). Satu arena menjadi lima dunia tanpa mengubah scene dasar. Model dan teksturnya dibuat di `scripts/peta`.

### 11. Rekam gameplay otomatis
Lihat [references/rekaman-otomatis.md](references/rekaman-otomatis.md). Selalu latihan di resolusi kecil sebelum merekam 4K.

### 12. Kemas dan pasang
Lihat [references/pasang-otomatis.md](references/pasang-otomatis.md) untuk format `.unitypackage`, `.meta`, dan pemasang otomatis.

### 13. Tes sebelum bilang selesai
- [ ] Tidak ada `error CS` di `Logs/Editor.log`
- [ ] Tidak ada objek pink (shader gagal)
- [ ] Play: jalan, naik, gas, rem, turun
- [ ] FPS diukur di kedua mode (F8), angkanya dilaporkan apa adanya
- [ ] `Tes Tombol` dan `Tes Ragdoll` selesai tanpa error, fotonya dilihat
- [ ] `Tes Film` dan `Tes Kepala`: wajah utuh di foto, `film.txt` tanpa TEMBUS, TUMPUK, KENA
- [ ] FPS versi EXE diukur (`Tes FPS EXE`, atau `Tes FPS EXE Semua Map`)
- [ ] Tiap map: lembar foto dilihat, satu karakter sampai finish, angka NPC jatuh dicatat
- [ ] Rekaman video dibuka dengan `ffprobe`, bukan hanya dilihat ukurannya
- [ ] Yang belum dites disebutkan ke pengguna

## Pelajaran penting
| Gejala | Penyebab | Solusi |
|---|---|---|
| "Error assigning CUBE texture" | `.meta` hanya berisi guid; Unity 6.6 membacanya sebagai format lama | Tulis blok importer lengkap, `textureShape: 1` |
| Shader "out of memory during compilation", editor crash | RAM 6 GB dan editor lain terbuka | Tutup aplikasi lain, pakai scene kosong saat setup, `UnloadUnusedAssetsImmediate` per aset, matikan fitur URP yang tidak perlu |
| Paket lama dibuka di Unity baru | API berubah | `#if UNITY_6000_0_OR_NEWER` (`linearVelocity`, `PhysicsMaterial`) |
| MP4 "moov atom not found" | Encoder tidak ditutup saat Play berhenti | `Dispose()` di `OnDisable` |
| Compile ulang di tengah Play | Script diubah saat Play | Hentikan Play dulu, baru tulis file ke `Assets` |
| Tangan atau kaki lepas dari motor | Kaki lebih pendek dari jarak ke tanah | Batasi skala motor dengan panjang kaki, turunkan pinggul |
| Gambar buram saat melaju | Motion blur dihitung dari frame yang sangat lambat | Intensitas 0,12 dan clamp 0,02 |
| Play di editor mentok di bawah 60 FPS | Beban Unity Editor | Ukur layar kosong, lalu buat EXE |
| Karakter tembus lantai saat tersendat | Raycast lebih pendek dari jarak jatuh satu frame | Hitung panjangnya dari kecepatan frame itu |
| Ragdoll terpelintir | Sendi dibuat di tengah animasi | Buat di pose istirahat, lalu kembalikan pose |
| Kepala melayang terlihat bolong dari bawah | Leher terpotong tanpa tutup | `tutup_lubang` di `kepala_melayang.py` |
| Pose jongkok berkendara terbawa setelah terlempar | Parameter `Riding` masih menyala | Matikan dan putar `Locomotion` di `BikeRider.Lepas` |
| Kamera menembus lintasan di loop | Titik pandang memakai atas dunia, bukan atas motor | Ayunkan kamera ke samping lingkaran selama loop (`KameraStunt`) |
| NPC ditabrak satu per satu terasa lambat | Hanya yang tersentuh yang jatuh | `BarisanNPC.sapuMotor` dan jalur zigzag |
| Platform "melayang" masih tampak berpenyangga | Kaki modul atau alas tiang properti ada di bawah permukaan | Hapus kakinya, naikkan alas tiangnya |

## Cara bekerja dengan pengguna
- Jangan menutup aplikasi pengguna tanpa izin, dan cek perubahan yang belum disimpan.
- Buat scene baru, jangan menimpa scene lama.
- Laporkan angka asli, termasuk yang jelek.
