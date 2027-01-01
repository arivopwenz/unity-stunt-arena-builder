STUNT MAIN - permainan di atas arena

Butuh: StuntArena, StuntRider (salin sebagai Assets/StuntCharacters), StuntSuara, URP, Input System.
Karakter1..Karakter10 adalah nama contoh. Ganti dengan nama prefab karaktermu di PasangMain.cs (Urutan),
PasangRagdoll.cs, dan Data/ukuran_tubuh.json (buat dengan scripts/character/ukur_tubuh.py).

MENU "Stunt Main"
1  Pasang kamera, ganti karakter, dan 60 FPS
3  Pasang kamera bebas dan kamera tiap stage
4  Buat versi EXE 60 FPS
5  Pasang ragdoll dan barisan NPC (model NPC: scripts/character/npc_ringan.py)
7  Pasang film pembuka, roar, dan kepala raksasa melayang (ulangi setelah menu 5;
   butuh Assets/StuntMain/Kepala/Kepala_<nama>.fbx dari scripts/character/kepala_melayang.py)
8  Rekam gameplay lengkap otomatis (pengaturan: Rekaman/Gameplay/atur.txt, atau Rekaman/<nama map>/atur.txt)
9  Lanjutkan rekaman, satu bagian berikutnya
10 Bangun 5 map (butuh StuntPeta; patung dan warna NPC dari scripts/peta dengan karaktermu sendiri)
Buka Map / Map (bangun ulang satu map)
Tes Tombol / Tes FPS / Tes Ragdoll / Tes Film / Tes Kepala / Tes FPS EXE

TOMBOL
WASD jalan/gas   Shift lari   E naik/turun motor   Spasi lompat   P joget   G ragdoll   R ke start
1-9, 0 ganti karakter   , (koma) kamera drone   klik kanan + geser lihat   scroll jarak
F kamera bebas (WASD, E/Q, Shift, scroll kecepatan, Z/X zoom)   [ ] kamera stage   H tampilkan karakter
M map berikutnya   N map sebelumnya
O putar film pembuka   Spasi/Enter/Esc lewati film
