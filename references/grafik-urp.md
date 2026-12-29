# Grafik sinematik di URP

Salin URP Asset dan Renderer yang ada, lalu ubah salinannya. Aset asli pengguna tetap utuh.

| Efek | Cara |
|---|---|
| Langit HDR | `scripts/sky-sfx/sky.py`: gradien atmosfer + awan noise dengan bayangan sendiri + piringan matahari. Arah azimut mengikuti `Skybox/Panoramic`: `u = 0.5 - atan2(z, x) / 2π` |
| Ambient | Mode Trilight, warnanya dirata-rata dari langit HDR, jadi tidak perlu bake |
| Bayangan lembut | Shadow map 4096, 4 cascade (0,045 / 0,14 / 0,40), jarak 260 m, kualitas High |
| Ambient occlusion | Renderer Feature SSAO, radius 0,35, intensitas 0,9 |
| Cahaya volumetrik | `FullScreenPassRendererFeature` + ray march 32 langkah ke shadow map, noise 3D, fase Henyey-Greenstein |
| Pantulan planar | Kamera kedua di posisi cermin |
| Subsurface | Difus wrap berwarna + cahaya tembus dari belakang, untuk daun dan kain |
| Partikel | Debu cahaya, konfeti, asap ban (`rateOverDistance`) |
| Warna | ACES, bloom 0,45, white balance +6, SMH, vignette 0,18 |

## Pantulan planar tanpa membalik culling
Matriks cermin biasa membalik arah segitiga. Hindari dengan rotasi biasa:
1. Posisi kamera: `y' = 2h - y`.
2. `LookRotation(f dengan y dibalik, u dengan y dibalik)`.
3. `CalculateObliqueMatrix` pada bidang supaya benda di bawah lantai terpotong.
4. Di shader, baca tekstur dengan `uv.x = 1 - uv.x`.

Titik pada bidang harus jatuh tepat di `(1 - u, v)`; uji ini secara numerik sebelum masuk Unity.

## Pengaman shader
Sebelum memakai material, cek `ShaderUtil.ShaderHasError`. Kalau gagal, lewati efek itu dan tulis di laporan.

## Hasil ukur (AMD Radeon 610M, RAM 6 GB, 1080p)
| Mode | Rata-rata | 1% terendah |
|---|---|---|
| Ultra | 6,5 FPS | 3 FPS |
| Ringan (render scale 0,6; tanpa cermin, SSAO, volumetrik) | 43–45 FPS | 25–28 FPS |

## Rekaman 4K di laptop lemah
Pakai `Time.captureFramerate` supaya setiap frame ditunggu. Kamera merender ke RenderTexture 3840 x 2160, lalu `MediaEncoder` menulis H.264. Audio diambil lewat `AudioRenderer`.
