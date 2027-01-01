# Banyak map dari satu arena

Lintasan, kolider, dan rintangan tetap satu. Yang berganti adalah dunianya: material, langit, laut, hiasan, patung, formasi NPC, dan pahlawan awal. Semua lewat `unity/StuntMain/Editor/BangunPeta.cs` (menu **Stunt Main > 10. Bangun 5 Map**), jadi map bisa dibangun ulang kapan saja.

## Aturan
- Buka scene dasar, **simpan dengan nama baru dulu**, baru ubah. Scene dasar tidak pernah ditulis.
- Material arena digandakan per tema ke `Assets/StuntPeta/<Tema>/Mat`. Aset asli dan profil post-processing asli tidak disentuh.
- Angka acak memakai benih tetap per map, supaya hasil bangun ulang sama.
- Simpan lembar foto dari semua kamera stage setiap selesai membangun (`Foto`), lalu lihat gambarnya. Salah terang hampir tidak pernah ketahuan dari log.

## Isi satu tema
| Bagian | Cara |
|---|---|
| Material | Aturan dari nama (`Deck_Orange` = jenis + warna). Satu `switch` per jenis, satu palet 12 warna per tema |
| Langit | Panorama 4096 x 2048, kabut dan ambient Trilight diambil dari warnanya |
| Laut | `Lautan.shader`: satu shader untuk lava, es, sirup, kisi neon, dan kabut, beda angka saja |
| Patung | `Patung.shader` (triplanar + urat menyala + salju atau krim di atas) atau `Hologram.shader` |
| Hiasan | `scripts/peta/model.py`: landmark, gapura, tiang, alas platform, benda terbang |
| Cuaca | `CuacaPeta.cs`: satu sistem partikel yang mengikuti kamera, maksimum 420 butir |
| Posisi pahlawan | `FilmPembuka.urut` dan `formasi`, ditambah karakter awal yang berbeda |

## Menaruh benda besar tanpa menghalangi
Tolak posisi kalau: memotong kotak benda lain, terlalu dekat jalur motor (11 m untuk patung, 26 m untuk landmark), jalur drone (7 m), atau kamera stage (9 m). Patung yang tidak muat digeser ke luar, lalu dikecilkan 22% tiap 15 kali gagal. Ganti jenis landmark tiap 60 kegagalan; tanpa itu satu model yang terlalu besar membuat seluruh daftar macet.

## Salah terang yang pernah terjadi
- **Retakan lava di mana-mana:** lantai, patung, dan laut memakai pola yang sama kuatnya sehingga patung hilang. Pola laut dibuat 2,5 kali lebih besar, nyala patung diturunkan ke sepertiga.
- **Es dan permen putih polos:** matahari 1,85 di atas lantai putih. Turunkan matahari ke 1,35-1,45, gelapkan ambient, naikkan kontras dan saturasi.
- **Pahlawan jadi siluet di malam hari:** lantai boleh gelap, tetapi matahari dan ambient harus cukup terang. Naikkan keduanya dan gelapkan bahan lantainya.
- **Tekstur karakter gelap di patung terang:** pakai gamma (`_Cerah` 0,45-0,8), bukan menaikkan eksposur.
- **Tulisan di papan iklan terpotong atau terbalik:** pakai pola simetris, bukan huruf.

## Pindah map
`PetaInfo.cs`: M = berikutnya, N = sebelumnya. `RuntimeInitializeOnLoadMethod` hanya jalan sekali, jadi `Pemanasan` juga mendengarkan `SceneManager.sceneLoaded`.
