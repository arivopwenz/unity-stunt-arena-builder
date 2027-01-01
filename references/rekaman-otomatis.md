# Merekam gameplay otomatis

`Sutradara.cs` memainkan semua karakter dari start sampai finish sendiri, mengganti sudut kamera, dan merekam. Dijalankan lewat `RekamGameplay.cs`:
- **8. Rekam Gameplay Lengkap Otomatis**: semua segmen di `atur.txt`.
- **9. Lanjutkan Rekaman**: satu segmen berikutnya yang belum punya `selesai_XX.txt`.

Tiap scene map punya folder sendiri, `Rekaman/<nama scene>/`. Isi `atur.txt`:

```
lebar=3840
tinggi=2160
fps=30
bitrate=26000000
skala=1
video=1
foto=1
segmen=0-11
```
Segmen 0 = film pembuka, 1-10 = karakter, 11 = penutup.

## Urutan yang aman
1. **Latihan dulu**: 640x360, `video=0`. Jalan kira-kira secepat waktu nyata. Baca `log.txt` (JATUH, TABRAK, macet) dan lihat `lembar_XX_N.jpg`.
2. Untuk memeriksa animasi, isi `dekatDari`, `dekatSampai`, `dekatTiap` supaya bingkai utuh disimpan di detik itu.
3. Baru rekam 4K, **satu segmen per Play**, dan buka ulang Unity di antaranya. Di RAM 6 GB, merekam semuanya sekaligus membuat Unity crash di `MediaEncoder.AddFrame`.
4. Gabungkan dengan `ffmpeg -f concat -c copy`, lalu periksa durasi dan ukuran dengan `ffprobe`.

Sekitar 22 menit 4K30 pada 26 Mbps = 4,3 GB dan 2-3 jam di Radeon 610M. Cek sisa disk untuk bagian **dan** hasil gabungannya.

`Perintah.txt` boleh diisi rantai penuh (Buka Map, 9, Buka Ulang Unity, diulang 12 kali). Baris dihapus sebelum dijalankan dan menunggu Play selesai, jadi rantainya bertahan walau Unity dibuka ulang.

## Gagal yang ditemukan saat latihan
- **Jatuh sebelum platform finish:** laju di bibir ramp kurang dari 32 m/s. Sopir menambah gas sampai penuh dan tidak lagi mengerem karena rintangan jauh.
- **Motor terdorong mundur 40 m oleh bandul tanpa pengendaranya terlempar:** tabrakan bandul dan palu dengan motor diabaikan, kecuali untuk karakter yang memang dibiarkan terhantam.

## Menerjang barisan
- Tetap di motor, lurus sambil zigzag. Tidak turun, tidak putar balik.
- Jalur zigzag dipilih dari 96 gabungan panjang gelombang, lebar, dan fase: yang paling banyak menyapu barisan itu.
- `BarisanNPC.sapuMotor` membuat NPC di kiri dan kanan jalur ikut terpental (2,1 m), juga saat pengguna menyetir sendiri.
- Hasil latihan di lima map: 18-27 dari 27 NPC jatuh sekali lewat.
