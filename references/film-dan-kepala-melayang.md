# Film pembuka, roar, dan kepala raksasa yang melayang

## Arena tanpa penyangga
Lintasan dan patung terasa lebih ajaib kalau benar-benar melayang. Yang perlu dihapus bukan hanya tiang besar:
- kaki di sudut platform dan papan lompat, menara tengah spiral, rangka penahan loop (`scripts/arena/kit.py`);
- tiang properti yang alasnya lebih rendah dari permukaan platform. Dari bawah ia terbaca sebagai penyangga. Naikkan alasnya ke permukaan dan pendekkan tingginya.

Setelah mengubah modul: ekspor ulang FBX-nya, perbarui `center` dan `size` di `arena_layout.json`, dan pastikan urutan slot material tidak berubah. Scene lama lalu ikut berubah tanpa disusun ulang.

## Kepala (`scripts/character/kepala_melayang.py`)
- Pakai karakter milik sendiri. Repo ini tidak menyertakan modelnya.
- Leher yang dipotong itu **bolong** dan kelihatan dari bawah begitu kepalanya melayang. Script menutupnya dengan kipas segitiga.
- Satukan titik kembar dulu (`remove_doubles`). Kalau tidak, tepi UV dibaca sebagai lubang dan leher tidak tertutup.

## Penempatan (`PasangFilm.cs`)
- Dua ukuran: kecil 25-44 m di dekat lintasan, super raksasa 80-135 m di luar lintasan (150-300 m). Yang besar di belakang yang kecil memberi rasa skala.
- `lihat` adalah titik datangnya pemain, supaya wajah terlihat dari depan.
- Jangan terlalu tinggi. Pusat wajah setara lintasan lebih terlihat daripada wajah di atas pemain.
- Di area akhir, kamera yang menunduk memotong kepala besar. Naikkan titik pandang kamera dan jauhkan kepalanya.
- Script mencatat `TEMBUS` (mengenai benda lain), `TUMPUK` (dua kepala berpotongan), dan `DEKAT`/`KENA` (jalur drone). Targetnya nol.
- Tiap kepala bertanduk, bertopi, atau berambut tinggi memakai pengali `Kali`, supaya ukuran wajahnya tetap setara.

## Gerak (`KepalaRaksasa.cs`)
Naik turun 3,5% dari tinggi (maksimum 3,5 m), menoleh ke kamera sampai 26 derajat, dan mengaum kalau didekati. Yang raksasa mengayun lebih pelan, bersuara lebih berat, dan terdengar dua kali lebih jauh.

## Film (`FilmPembuka.cs`)
22 shot: drone melewati arena, karakter mengaum, NPC, tiap stage, rintangan, lalu penutup pelan di start. Mulai sendiri di EXE, `O` untuk memutar lagi, Spasi/Enter/Esc untuk melewati.
- Setelah hot reload, array private menjadi kosong, bukan `null`: periksa `Length`.
- Karakter di luar layar bisa tidak dianimasikan. Offset pose yang ditambah tiap frame akan menumpuk, jadi bandingkan dulu dengan nilai terakhir yang ditulis.

## Suara (`scripts/sky-sfx/roar_kaget.py`)
Roar dan teriakan disintesis dari sumber glotal dan formant, bukan rekaman siapa pun.
