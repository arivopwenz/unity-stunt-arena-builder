# Kemas dan pasang otomatis

## Format .unitypackage
Arsip `tar.gz`. Setiap aset punya folder bernama guid berisi `asset`, `asset.meta`, dan `pathname`. Pakai guid tetap, misalnya `md5("paket:" + path)`, supaya import ulang tidak memutus referensi. Lihat `scripts/packaging/pack_unitypackage.py`.

**Wajib:** tulis blok importer lengkap di `.meta`.

## Pemasang bertahap (`unity/Installer/PasangAsset.cs`)
Domain reload menghapus state, jadi nomor langkah disimpan di file di luar `Assets`:
1. `[InitializeOnLoad]` membaca `Pasang_Langkah.txt`.
2. Tunggu 6 detik tanpa compile dan import.
3. Naikkan nomor **sebelum** menjalankan langkah, supaya crash tidak menjadi putaran tanpa akhir.
4. Tulis semua error ke `Pasang_Log.txt`, yang bisa dibaca dari luar Unity.

Hapus atau ganti nama `Pasang_Langkah.txt` setelah selesai.

## Komputer pengguna
- Pilih versi Unity dari nomor versi material URP pada aset yang dibawa pengguna (versi 11 berarti Unity 6).
- Unity menampilkan "Missing signature" untuk paket tanpa tanda tangan. Lanjutkan hanya untuk paket yang asalnya jelas.
- Pantau sisa disk; folder `Library` bisa tumbuh beberapa GB.
