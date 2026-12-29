STUNT GRAFIK - untuk project Superhero Stunt (Unity 6.6, URP)

CARA PASANG
1. Tutup aplikasi lain, terutama browser (RAM 6 GB).
2. Buka project Superhero Stunt, klik dua kali StuntGrafik.unitypackage, Import (Import Anyway kalau ditanya).
3. Menu atas: Stunt Grafik > 1. Terapkan Grafik Ultra 4K. Tunggu sampai selesai.
4. Buka Console. Laporannya menulis OK / LEWAT / GAGAL untuk tiap efek.

Scene lama SuperheroStunt tidak diubah. Hasilnya scene baru: Assets/Scenes/SuperheroStunt_4K.
Material arena (normal map, kilap) dipakai bersama kedua scene.

SAAT PLAY (klik dulu layar Game)
F9  = foto 4K (3840 x 2160)
F10 = mulai / berhenti merekam video 4K 30 fps tanpa suara
Hasil ada di folder Rekaman di dalam project. Di layar akan lambat, tapi videonya tetap mulus.

MODE
Stunt Grafik > 2. Mode Ringan : untuk mengedit
Stunt Grafik > 3. Mode Ultra  : untuk merekam

MENGATUR SENDIRI
- Warna, bloom, motion blur : objek "Grafik Ultra" (Volume)
- Cahaya volumetrik         : StuntGrafik/Generated/CahayaVolumetrik (Kekuatan sinar, Kepadatan kabut)
- Pantulan lantai           : StuntGrafik/Generated/Lantai_Pantul (Kekuatan pantulan)
- Kalau berat               : kecilkan Resolusi di "Cermin Air" dan "Cermin Lantai"
- Subsurface ke objek lain  : pilih objeknya, lalu Stunt Grafik > 4
