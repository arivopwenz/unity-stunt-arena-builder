# Kamera, ragdoll, NPC, dan 60 FPS

## Kamera yang tidak bikin pusing (`KameraStunt.cs`)
- Horizon selalu datar. Kamera tidak pernah ikut miring bersama motor.
- Yaw memakai `SmoothDampAngle` (0,55 detik, maksimum 95 derajat/detik) dan ditahan saat motor terbalik di loop.
- Di loop kamera berayun ke samping lingkaran (0,75 detik), mengikuti motor satu putaran penuh, lalu kembali ke belakang.
- Saat ngebut pandangan melebar 9 derajat dan kamera mendekat 0,9 m.
- Motion blur mati total di FPS rendah.
- Drone memakai laju pemain untuk mendahului: `titik + laju * waktuHalus`. Tanpa ini pemain keluar dari gambar saat ngebut.
- `KameraBebas.cs` menonaktifkan karakter, dan `PasangKameraStage.cs` mencari angle tiap stage dengan raycast (stage terlihat, matahari di belakang kamera). Selalu lihat fotonya; sebagian tetap perlu dipilih manual.

## Ragdoll (`Ragdoll.cs`)
1. 11 badan: pinggul, dada, kepala, lengan atas/bawah, paha, betis. Tangan dan kaki jadi kolider tambahan.
2. Ukuran kolider diukur dari mesh (`scripts/character/ukur_tubuh.py`), bukan ditebak.
3. Sendi dibuat pada **pose istirahat** (dari bindpose), lalu pose animasi dikembalikan. Batas sendi dihitung dari pose saat sendi dibuat, jadi membuatnya di tengah animasi menghasilkan batas yang salah.
4. Sudut X pada `ConfigurableJoint` berlawanan tanda dengan `Quaternion.AngleAxis`.
5. Redaman lewat `slerpDrive` (spring 0) membuat tubuh terasa berat.
6. Pinggul dilepas dari induknya selama ragdoll supaya akar karakter bisa mengikuti pinggul untuk kamera dan logika.
7. Fisika dibuat saat jatuh dan dibuang sesudahnya. Mengaktifkan ulang GameObject bersendi akan merusak batas sendi.
8. Bangun dua tahap: tergeletak ke jongkok bertumpu, lalu berdiri. Campuran langsung ke berdiri terlihat seperti papan.

## Barisan NPC (`NPC.cs`, `BarisanNPC.cs`)
- Model dipangkas ke sekitar 8.500 segitiga dan satu material (`npc_ringan.py`). Hapus juga fcurve tulang yang dibuang, kalau tidak eksportir FBX melewati animasinya.
- Di atas 70 m dipakai mesh diam 1.700 segitiga. NPC berpindah mode bergiliran, 6 per frame.
- NPC berdiri memakai kolider trigger, jadi motor tidak tersangkut. Motor melempar mereka ke kiri/kanan sehingga barisan samping ikut jatuh.
- NPC tepat di depan lensa disembunyikan sesaat.

## 60 FPS di GPU terintegrasi
- **Ukur layar kosong dulu.** Di Radeon 610M, Play di editor hanya 56-66 FPS walau tidak ada yang digambar. Beban itu milik Unity Editor, jadi jawabannya versi EXE, bukan mengurangi arena.
- `Penjaga60.cs` menaik-turunkan render scale (0,5 sampai 1,0). Hanya karakter yang dipakai yang aktif.
- `Pemanasan.cs` menampilkan semua sudut, karakter, dan satu ragdoll di balik layar "Memuat..." supaya tidak tersendat.
- Tes EXE beberapa saat setelah build selesai. Tepat sesudah build, RAM masih penuh dan angkanya jauh lebih rendah.

| Radeon 610M, 1080p | Rata-rata | 1% terendah |
|---|---|---|
| Ultra di editor | 6,5 | 3 |
| Ringan di editor | 35-57 | 3-38 |
| EXE, naik motor | 59,9 | 51 |
| EXE, menabrak 27 NPC | 59,9 | 49 |

Lima map dalam satu kali jalan, Unity Editor masih terbuka di belakang (RAM 6 GB):

| Map | Naik motor | 1% terendah |
|---|---|---|
| Kota Neon | 59,6 | 39,5 |
| Gunung Lava | 35,5 | 1,4 (sekali tersendat 2,4 detik) |
| Kerajaan Es | 53,1 | 8,0 |
| Negeri Permen | 57,4 | 19,9 |
| Stasiun Galaksi | 60,0 | 58,5 |

Sendatan panjang itu kemungkinan dari RAM yang penuh, belum diukur ulang dengan editor ditutup.

## Tes otomatis
`TesOtomatis.cs` menekan tombol lewat keyboard virtual Input System, memotret, dan menulis log. `Perintah.cs` menjalankan menu dari `Perintah.txt`, jadi Unity bisa dikendalikan dari file tanpa mengambil layar pengguna.

Bug yang hanya ketahuan dari tes ini:
- Karakter tembus lantai kalau frame tersendat: panjang raycast harus memakai kecepatan frame itu.
- Celah ramp yang mustahil dilewati pada kecepatan maksimum motor: hitung `jarak = v * sqrt(2h/g)` untuk tiap celah.
- Field private bertahan setelah reload kode di editor tetapi `Dictionary` tidak: periksa isinya, bukan hanya `null`.
