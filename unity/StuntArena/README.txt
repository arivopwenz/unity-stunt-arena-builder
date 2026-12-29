STUNT ARENA - environment arena untuk Unity 2021.3 ke atas (URP atau Built-in)

CARA PASANG
1. Buka project Unity (template 3D URP disarankan).
2. Klik dua kali StuntArena.unitypackage, lalu Import.
3. Menu atas: Stunt Arena > 1. Bangun Scene Arena. Tunggu sampai selesai.
4. Menu atas: Stunt Arena > 2. Set Kualitas Bayangan (500 m).
   Menu ini mengubah pengaturan kualitas/URP Asset project.
5. Tekan Play. Kamera akan keliling arena otomatis.

KENDARAAN
- Taruh di bawah objek "SpawnPoints": Spawn_1-8 (mobil/motor), Heli_1-4, Boat_1-6.
- Kendaraan perlu Rigidbody dan Collider. Panah kuning (BoostPad) menambah kecepatannya.
- 1 unit = 1 meter. Lebar jalur tersempit 8 m, jadi mobil selebar 2-3 m paling pas.

KUSTOMISASI
- Warna dan tekstur: folder Materials. Ubah Base Color atau Base Map; semua objek yang memakainya ikut berubah.
- Bentuk arena: tarik potongan dari folder Prefabs ke scene.
- Gerakan rintangan: komponen ObstacleMotion (speed, amount, period).
- Kamera sendiri: matikan komponen CinematicCamera di Main Camera.
- Bangun ulang membuat scene baru. Scene lama dan material yang sudah diubah tidak ditimpa.
