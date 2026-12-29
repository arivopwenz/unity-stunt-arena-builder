# Sound effect sintetis

Semua suara dibuat `scripts/sky-sfx/synth.py`, jadi tidak ada klaim hak cipta dari rekaman orang lain.

- **Mesin:** pulsa pembakaran 4 silinder dengan beda kecil antar silinder, dilewatkan ke resonansi knalpot, lalu `tanh`. Buat tiga putaran (idle, rendah, tinggi) dan campur di Unity berdasarkan putaran.
- **Loop mulus:** jumlah siklus harus bulat, dan noise dibentuk di domain frekuensi (FFT) sehingga ujung dan awalnya menyambung.
- **Whoosh dan boost:** beberapa pita noise yang puncaknya bergeser + nada naik + dentuman rendah.
- **Benturan:** noise cepat hilang + nada rendah turun + deretan resonansi logam acak.
- **Cincin:** nada akor berurutan dengan harmonik lonceng (2,756x dan 5,4x).

## Di Unity
- Gigi: `g = kecepatan / kecepatan maksimum x jumlah gigi`; naik gigi saat lewat 1,02, turun saat di bawah −0,12.
- Pemain `spatialBlend` 0,35; motor lain 1,0 dengan jarak maksimum 28 m.
- Rintangan: volume dan pitch mengikuti kecepatan ujungnya.

**Cek:** durasi, puncak, RMS, dan selisih sampel pertama-terakhir. Di Unity, ukur RMS dengan `AudioListener.GetOutputData`. Pengukuran hanya membuktikan suara keluar; kualitasnya tetap harus didengar manusia.
