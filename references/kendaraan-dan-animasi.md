# Kendaraan dan animasi

## StuntBike (fisika arcade)
- Rigidbody tanpa gravitasi bawaan; gravitasi, gas, rem, dan cengkeraman samping dihitung di `FixedUpdate`.
- Dua raycast ke bawah (depan dan belakang) memberi arah permukaan, jadi motor mengikuti ramp dan loop. Di atas 11 m/s motor ditekan ke lintasan.
- Miring, setang, putaran roda, dan standar hanya visual, diatur di `Update`.

## Klip naik dan turun
1. Skala motor dihitung dari tinggi badan dan panjang kaki.
2. Tulis kunci untuk pinggul, kaki, dan tangan pada 84 frame (2,8 detik), interpolasi PCHIP supaya tidak ada lompatan kecepatan.
3. IK dua tulang untuk kaki dan tangan. Target tangan: grip setang. Target kaki: pijakan.
4. Urutan: berdiri di kiri, pegang setang, ayunkan kaki kanan, duduk, naikkan standar, kaki ke pijakan.
5. Dismount dibuat terpisah, bukan memutar Mount terbalik.

**Cek:** jarak pose awal ke Idle di bawah 2 cm, tidak ada lompatan kecepatan antar frame, dan FBX yang dibaca ulang berbeda kurang dari 0,1 mm dari sumbernya.

## BikeRider
Jalan ke `MountPoint`, menempel dengan transisi 0,35 detik, mainkan Mount, lalu serahkan kendali ke motor. API: `Mount()` dan `Dismount()`.
