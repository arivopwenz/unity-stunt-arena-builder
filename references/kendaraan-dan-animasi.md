# Kendaraan dan animasi

## StuntBike (fisika arcade)
- Rigidbody tanpa gravitasi bawaan; gravitasi, gas, rem, dan cengkeraman samping dihitung di `FixedUpdate`.
- Dua raycast ke bawah (depan dan belakang) memberi arah permukaan, jadi motor mengikuti ramp dan loop. Di atas 11 m/s motor ditekan ke lintasan.
- Miring, setang, putaran roda, dan standar hanya visual, diatur di `Update`.

### Supaya terasa halus
- Setang lewat `SmoothDamp` (0,13 detik), gas lewat `MoveTowards`. Input papan ketik yang hidup-mati tidak lagi terasa menyentak.
- Miring dihitung dari **gaya belok**: `atan(v * laju putar / 30)`, lalu lewat pegas (frekuensi 11, redaman 1,75). Motor terasa berat dan sedikit berayun saat berganti arah.
- Roda depan terangkat sampai 5 derajat saat tancap gas, roda belakang saat rem keras. Putarannya bertumpu pada roda yang tetap di tanah, jadi ban tidak tenggelam.

## Badan pengendara (`GayaPengendara.cs`)
Ditulis di `LateUpdate` sesudah animasi, dipasang otomatis oleh `BikeRider`, dan berlaku untuk semua karakter:
1. Simpan posisi tangan dan kaki dari klip Ride.
2. Geser pinggul ke dalam belokan, rundukkan punggung saat ngebut, angkat badan saat terbang, redam dengan pegas saat mendarat, tolehkan kepala ke arah belokan dengan mata tetap mendatar.
3. IK dua tulang mengembalikan tangan ke setang dan kaki ke pijakan.

Di luar layar Animator berhenti menulis tulang. Bandingkan pinggul dengan hasil terakhir supaya pose tidak menumpuk.

## Klip naik dan turun
1. Skala motor dihitung dari tinggi badan dan panjang kaki.
2. Tulis kunci untuk pinggul, kaki, dan tangan pada 84 frame (2,8 detik), interpolasi PCHIP supaya tidak ada lompatan kecepatan.
3. IK dua tulang untuk kaki dan tangan. Target tangan: grip setang. Target kaki: pijakan.
4. Urutan: berdiri di kiri, pegang setang, ayunkan kaki kanan, duduk, naikkan standar, kaki ke pijakan.
5. Dismount dibuat terpisah, bukan memutar Mount terbalik.

**Cek:** jarak pose awal ke Idle di bawah 2 cm, tidak ada lompatan kecepatan antar frame, dan FBX yang dibaca ulang berbeda kurang dari 0,1 mm dari sumbernya.

## BikeRider
Lari kecil kalau jauh, melambat dan berputar menghadap motor saat mendekat, menempel dengan transisi 0,28 detik, mainkan Mount pada kecepatan 1,35 kali, motor sedikit tertekan saat diduduki, lalu serahkan kendali ke motor. API: `Mount()` dan `Dismount()`.
