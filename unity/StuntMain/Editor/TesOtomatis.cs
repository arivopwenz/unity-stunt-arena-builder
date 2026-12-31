using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StuntCharacters;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

namespace StuntMain
{
    /// Menekan tombol sendiri di mode Play, memotret hasilnya, dan mencatat FPS ke folder Rekaman/Tes.
    static class TesOtomatis
    {
        static readonly string Dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman", "Tes");
        static IEnumerator jalan;
        static double tunggu;
        static Keyboard kb;
        static bool latarLama;
        static InputSettings.BackgroundBehavior bgLama;
        static InputSettings.EditorInputBehaviorInPlayMode edLama;

        static readonly List<float> dts = new List<float>();
        static int frameTerakhir;
        static float yawMaks, rollMaks, pitchMaks, yawLama;

        static bool profil, ragdoll, singkat; static int film;
        [MenuItem("Stunt Main/Tes Tombol", false, 40)] static void Tombol() { profil = false; ragdoll = false; Mulai(); }
        [MenuItem("Stunt Main/Tes FPS", false, 41)] static void Fps() { profil = true; Mulai(); }
        [MenuItem("Stunt Main/Tes Ragdoll", false, 43)] static void Rag() { profil = false; ragdoll = true; singkat = false; Mulai(); }
        [MenuItem("Stunt Main/Tes Barisan", false, 44)] static void Bar() { profil = false; ragdoll = true; singkat = true; Mulai(); }

        [MenuItem("Stunt Main/Tes Film", false, 45)] static void Fil() { film = 1; Mulai(); }
        [MenuItem("Stunt Main/Tes Kepala", false, 46)] static void Kep() { film = 2; Mulai(); }

        static void Mulai()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, "log.txt"), "");
            EditorApplication.playModeStateChanged -= Status;
            EditorApplication.playModeStateChanged += Status;
            EditorApplication.EnterPlaymode();
        }

        static void Status(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                latarLama = Application.runInBackground; Application.runInBackground = true;
                bgLama = InputSystem.settings.backgroundBehavior; edLama = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                kb = InputSystem.AddDevice<Keyboard>("KeyboardTes");
                Application.logMessageReceived += Log;
                Application.onBeforeRender += Frame;
                int fl = film; film = 0; jalan = fl == 1 ? TesFilm() : fl == 2 ? TesKepala() : profil ? Profil() : ragdoll ? TesRagdoll() : Skenario(); tunggu = 0;
                EditorApplication.update += Langkah;
            }
            else if (s == PlayModeStateChange.ExitingPlayMode) Bersih();
        }

        static void Bersih()
        {
            EditorApplication.playModeStateChanged -= Status;
            EditorApplication.update -= Langkah;
            Application.logMessageReceived -= Log;
            Application.onBeforeRender -= Frame;
            if (kb != null) { InputSystem.RemoveDevice(kb); kb = null; }
            InputSystem.settings.backgroundBehavior = bgLama; InputSystem.settings.editorInputBehaviorInPlayMode = edLama;
            Application.runInBackground = latarLama;
        }

        static void Tulis(string s) { File.AppendAllText(Path.Combine(Dir, "log.txt"), Time.time.ToString("F1") + " " + s + "\n"); }
        static void Log(string m, string st, LogType t) { if (t != LogType.Log && t != LogType.Warning) Tulis(t + ": " + m + " @ " + st.Split('\n')[0]); }

        static void Langkah()
        {
            if (!EditorApplication.isPlaying) return;
            if (Time.realtimeSinceStartupAsDouble < tunggu) return;
            try
            {
                if (!jalan.MoveNext()) { Tulis("SELESAI"); EditorApplication.update -= Langkah; EditorApplication.ExitPlaymode(); return; }
                tunggu = Time.realtimeSinceStartupAsDouble + (float)jalan.Current;
            }
            catch (System.Exception e) { Tulis("GAGAL " + e); EditorApplication.update -= Langkah; EditorApplication.ExitPlaymode(); }
        }

        static void Frame()
        {
            if (Time.frameCount == frameTerakhir) return;
            frameTerakhir = Time.frameCount;
            dts.Add(Time.unscaledDeltaTime);
            Camera c = Camera.main; if (c == null) return;
            Vector3 e = c.transform.eulerAngles;
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            yawMaks = Mathf.Max(yawMaks, Mathf.Abs(Mathf.DeltaAngle(yawLama, e.y)) / dt);
            rollMaks = Mathf.Max(rollMaks, Mathf.Abs(Mathf.DeltaAngle(0f, e.z)));
            pitchMaks = Mathf.Max(pitchMaks, Mathf.Abs(Mathf.DeltaAngle(0f, e.x)));
            yawLama = e.y;
        }

        static void Nol() { dts.Clear(); yawLama = Camera.main.transform.eulerAngles.y; yawMaks = rollMaks = pitchMaks = 0f; }
        static void Ukur(string nama)
        {
            if (dts.Count < 5) { Tulis(nama + " frame terlalu sedikit " + dts.Count); return; }
            List<float> u = dts.Skip(1).OrderByDescending(x => x).ToList();
            int n = Mathf.Max(1, u.Count / 100);
            UniversalRenderPipelineAsset a = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Tulis("FPS " + nama + " rata2 " + (1f / u.Average()).ToString("F1") + " | 1% " + (1f / u.Take(n).Average()).ToString("F1") + " | median " + (1f / u[u.Count / 2]).ToString("F1") + " | skala " + a.renderScale.ToString("F2") + " " + a.name + " " + Screen.width + "x" + Screen.height
                + " | kamera: putar maks " + yawMaks.ToString("F0") + "/s, miring " + rollMaks.ToString("F1") + ", tunduk maks " + pitchMaks.ToString("F0"));
        }

        static void Tekan(params Key[] k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); }
        static void Foto(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png")); }

        static IEnumerator Skenario()
        {
            Camera cam = Camera.main;
            GantiKarakter g = cam.GetComponent<GantiKarakter>();
            NyawaPemain ny = cam.GetComponent<NyawaPemain>();
            KameraStunt ks = cam.GetComponent<KameraStunt>();
            Tulis("komponen " + (g != null) + (ny != null) + (ks != null) + " pose=" + g.karakter.Count(k => k.GetComponent<PoseLompat>() != null) + "/" + g.karakter.Length);
            yield return 6f;
            Nol(); yield return 8f; Ukur("berdiri di start"); Foto("01_start"); yield return 0.6f;

            Key[] angka = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
            foreach (int i in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 })
            {
                Tekan(angka[i]); yield return 0.15f; Tekan(); yield return 0.9f;
                float y0 = g.Pemain.transform.position.y;
                Tekan(Key.Space); yield return 0.12f; Tekan(); yield return 0.24f;
                Tulis("tombol " + angka[i] + " -> " + g.Pemain.name + " | lompat udara=" + g.Pemain.DiUdara + " naik " + (g.Pemain.transform.position.y - y0).ToString("F2") + " m");
                Foto("02_lompat_" + g.Pemain.name); yield return 1.2f;
                Tulis("   mendarat=" + !g.Pemain.DiUdara + " selisih " + (g.Pemain.transform.position.y - y0).ToString("F2"));
            }
            for (int i = 0; i < 4; i++)
            {
                Tekan(Key.P); yield return 0.15f; Tekan(); yield return 1.4f;
                Tulis("P -> " + g.Pemain.GetComponent<CharacterMotion>().motion); Foto("03_joget_" + i); yield return 0.4f;
            }
            Nol(); Tekan(Key.W, Key.LeftShift); yield return 2.5f; Ukur("lari"); Foto("04_lari"); yield return 0.3f; Tekan(); yield return 0.5f;
            Tekan(Key.R); yield return 0.15f; Tekan(); yield return 0.8f;

            Tekan(Key.E); yield return 0.15f; Tekan();
            float t = 0f; while (!g.Pemain.OnBike && t < 15f) { t += 0.3f; yield return 0.3f; }
            Tulis("naik motor=" + g.Pemain.OnBike);
            Nol(); Tekan(Key.W);
            for (int i = 0; i < 90; i++) { yield return 0.2f; if (i % 2 == 0) Tulis("motor " + g.Pemain.bike.transform.position + " laju " + g.Pemain.bike.Speed.ToString("F0") + " skala " + ks.GetComponent<Penjaga60>().Skala.ToString("F2") + " tanah=" + g.Pemain.bike.DiTanah); if (i == 34) Foto("05_motor"); }
            Ukur("naik motor 18 detik");
            Tekan(Key.R, Key.W); yield return 0.15f; Tekan(Key.W); yield return 4f;
            Tekan(Key.Digit2, Key.W); yield return 0.15f; Tekan(Key.W); yield return 0.8f;
            Tulis("ganti saat naik -> " + g.Pemain.name + " diMotor=" + g.Pemain.OnBike + " laju " + g.Pemain.bike.Speed.ToString("F0")); Foto("06_ganti_motor"); yield return 0.3f;
            Tekan(Key.R); yield return 0.15f; Tekan(Key.W); yield return 0.5f;
            Tekan(Key.Comma, Key.W); yield return 0.15f; Tekan(Key.W); yield return 3f;
            Tulis("drone=" + ks.Drone + " jarak " + Vector3.Distance(cam.transform.position, g.Pemain.transform.position).ToString("F0")); Nol();
            for (int i = 0; i < 4; i++) { yield return 3f; Vector3 vp = cam.WorldToViewportPoint(g.Pemain.transform.position); Tulis("   posisi karakter di gambar drone " + vp.ToString("F2") + " laju " + g.Pemain.bike.Kecepatan.magnitude.ToString("F0")); Foto("07_drone_" + i); }
            Ukur("drone 12 detik");
            Tekan(Key.Comma); yield return 0.15f; Tekan(); yield return 3f; Tulis("drone mati=" + !ks.Drone);

            // jatuh naik motor
            Tekan(Key.R); yield return 0.15f; Tekan(); yield return 1f;
            if (!g.Pemain.OnBike) { Tekan(Key.E); yield return 0.15f; Tekan(); for (float w = 0f; !g.Pemain.OnBike && w < 15f; w += 0.3f) yield return 0.3f; }
            StuntBike b = g.Pemain.bike; Vector3 p0 = b.transform.position;
            b.Pindah(p0 + new Vector3(60f, 0f, 0f), b.transform.rotation, Vector3.zero);
            foreach (object o in Jatuh(g, ny, "motor")) yield return (float)o;

            // jatuh jalan kaki
            Tekan(Key.Digit1); yield return 0.15f; Tekan(); yield return 1f;
            if (g.Pemain.OnBike) { Tekan(Key.E); yield return 0.15f; Tekan(); yield return 5f; }
            Tulis("jalan kaki=" + !g.Pemain.OnBike + " sibuk=" + g.Pemain.Busy);
            g.Pemain.transform.position += new Vector3(60f, 0f, 0f);
            foreach (object o in Jatuh(g, ny, "kaki")) yield return (float)o;
            yield return 1f; Foto("09_hidup_lagi"); yield return 1f;

            // kamera bebas
            KameraBebas kb2 = cam.GetComponent<KameraBebas>();
            Tekan(Key.F); yield return 0.15f; Tekan(); yield return 0.3f;
            Tulis("F: bebas=" + kb2.Aktif + " karakter tampil=" + kb2.KarakterTampil + " objek aktif=" + g.Pemain.gameObject.activeSelf + "/" + g.Pemain.bike.gameObject.activeSelf);
            Vector3 q0 = cam.transform.position; Foto("10_bebas"); yield return 0.3f;
            Tekan(Key.W, Key.E, Key.LeftShift); yield return 2f; Tekan(); yield return 1.5f;
            Vector3 q1 = cam.transform.position; yield return 0.5f;
            Tulis("terbang " + Vector3.Distance(q0, q1).ToString("F0") + " m, setelah dilepas bergeser " + Vector3.Distance(q1, cam.transform.position).ToString("F3") + " m"); Foto("10_bebas_terbang"); yield return 0.3f;
            Nol();
            for (int i = 0; i < kb2.JumlahStage; i++)
            {
                Tekan(Key.RightBracket); yield return 0.12f; Tekan(); yield return 0.5f;
                Transform st = kb2.kameraStage.GetChild(i);
                if (kb2.Stage != i || Vector3.Distance(cam.transform.position, st.position) > 0.01f) Tulis("SALAH stage " + i + " -> " + kb2.Stage);
                if (i == 3 || i == 14) { Foto("11_stage_" + (i + 1)); yield return 0.3f; }
            }
            Ukur("keliling kamera stage");
            Tekan(Key.Digit1); yield return 0.12f; Tekan(); yield return 0.3f;
            Tekan(Key.H); yield return 0.15f; Tekan(); yield return 0.5f;
            Vector3 c0 = cam.transform.position, o0 = g.Pemain.transform.position;
            Tekan(Key.W); yield return 1.5f; Tekan(); yield return 0.2f;
            Tulis("H: tampil=" + kb2.KarakterTampil + " stage=" + kb2.Stage + " kamera geser " + Vector3.Distance(c0, cam.transform.position).ToString("F2") + " karakter jalan " + Vector3.Distance(o0, g.Pemain.transform.position).ToString("F1")); Foto("12_stage_karakter"); yield return 0.3f;
            Tekan(Key.F); yield return 0.15f; Tekan(); yield return 0.6f;
            Tulis("F lagi: bebas=" + kb2.Aktif + " ikut=" + ks.enabled + " aktif=" + g.Pemain.gameObject.activeSelf + " ganti=" + g.enabled); Foto("13_kembali"); yield return 0.5f;
        }

        static Transform Cari(Ragdoll r, string n) { return r.tulang.First(t => t.name == n); }
        static IEnumerator TesRagdoll()
        {
            Camera cam = Camera.main;
            GantiKarakter g = cam.GetComponent<GantiKarakter>();
            NyawaPemain ny = cam.GetComponent<NyawaPemain>();
            BarisanNPC bar = Object.FindAnyObjectByType<BarisanNPC>();
            NPC[] npc = bar.GetComponentsInChildren<NPC>(true);
            Tulis("npc " + npc.Length + " ragdoll karakter " + g.karakter.Count(k => k.GetComponent<Ragdoll>() != null) + "/" + g.karakter.Length);
            yield return 4f;
            foreach (int i in singkat ? new int[0] : new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 })
            {
                g.KeStart(); if (i != g.aktif) g.Ganti(i); yield return 0.6f;
                BikeRider p = g.Pemain; Ragdoll r = p.Tubuh;
                Tekan(Key.G); yield return 0.12f; Tekan();
                float lutMin = 999f, lutMaks = -999f, sikMin = 999f, sikMaks = -999f, regang = 0f; bool aktif = r.Aktif;
                float pj = Vector3.Distance(Cari(r, "LeftUpLeg").position, Cari(r, "LeftLeg").position);
                for (int n = 0; n < 60 && r.Aktif; n++)
                {
                    foreach (string s in new[] { "Left", "Right" })
                    {
                        Transform u = Cari(r, s + "UpLeg"), l = Cari(r, s + "Leg"), f = Cari(r, s + "Foot"), a = Cari(r, s + "Arm"), e = Cari(r, s + "ForeArm"), h = Cari(r, s + "Hand");
                        int iu = System.Array.IndexOf(r.tulang, u); Quaternion q = u.rotation * Quaternion.Inverse(r.rotRest[iu]);
                        float x = Vector3.SignedAngle(l.position - u.position, f.position - l.position, q * Vector3.right);
                        lutMin = Mathf.Min(lutMin, x); lutMaks = Mathf.Max(lutMaks, x);
                        int ia = System.Array.IndexOf(r.tulang, a); Quaternion qa = a.rotation * Quaternion.Inverse(r.rotRest[ia]);
                        float y = Vector3.Dot((h.position - e.position).normalized, qa * Vector3.forward);
                        sikMin = Mathf.Min(sikMin, y); sikMaks = Mathf.Max(sikMaks, y);
                        regang = Mathf.Max(regang, Mathf.Abs(Vector3.Distance(u.position, l.position) / pj - 1f));
                    }
                    if (n == 14) Foto("20_ragdoll_" + p.name);
                    yield return 0.06f;
                }
                float t = 0f; bool ft = false; while (p.Jatuh && t < 12f) { t += 0.1f; if (r.Bangkit && !ft) { ft = true; yield return 0.62f; Foto("21_bangun_" + p.name); } yield return 0.1f; }
                Tulis(p.name + ": aktif=" + aktif + " lutut " + lutMin.ToString("F0") + ".." + lutMaks.ToString("F0") + " siku depan " + sikMin.ToString("F2") + ".." + sikMaks.ToString("F2") + " regang " + regang.ToString("F3") + " berdiri=" + !p.Jatuh + " y " + p.transform.position.y.ToString("F2") + " kunci=" + p.Dikunci);
            }
            g.Ganti(0); yield return 0.5f;
            // kena penyapu
            g.KeStart(); g.Pemain.transform.position = new Vector3(0f, 150.05f, 20f); float tt = 0f;
            while (!g.Pemain.Jatuh && tt < 9f) { tt += 0.1f; yield return 0.1f; }
            Tulis("penyapu: jatuh=" + g.Pemain.Jatuh + " setelah " + tt.ToString("F1") + " d, laju " + g.Pemain.Tubuh.Kecepatan); yield return 0.35f; Foto("22_penyapu"); yield return 3f;
            float tn = 0f; while ((g.Pemain.Jatuh || ny.Mati) && tn < 15f) { tn += 0.2f; yield return 0.2f; }
            Tulis("   sesudahnya " + g.Pemain.transform.position + " mati=" + ny.Mati);
            // bowling karakter2 lalu karakter7
            foreach (object o in Bowling(g, bar, new Vector3(0f, 92.05f, 286f), 0f, "runway", 3.4f)) yield return (float)o;
            foreach (object o in Bowling(g, bar, new Vector3(-105f, 8.05f, 230f), 180f, "dermaga", 4f)) yield return (float)o;
            foreach (object o in Bowling(g, bar, new Vector3(-105f, 4.05f, 20f), 180f, "finish", 3f)) yield return (float)o;
            if (singkat) yield break;
            // tabrak tembok warna
            g.KeStart(); yield return 0.3f; Naik(g); yield return 0.4f;
            g.Pemain.bike.Pindah(new Vector3(0f, 150.05f, 117f), Quaternion.Euler(0f, -90f, 0f), new Vector3(-26f, 0f, 0f)); Tekan(Key.W);
            tt = 0f; while (!g.Pemain.Jatuh && tt < 4f) { tt += 0.05f; yield return 0.05f; }
            Tekan(); Tulis("tembok: terlempar=" + g.Pemain.Jatuh + " motor rebah=" + g.Pemain.bike.Rebahan); yield return 0.3f; Foto("24_tembok"); yield return 1f; Foto("24_tembok_b");
            tn = 0f; while ((g.Pemain.Jatuh || ny.Mati) && tn < 15f) { tn += 0.2f; yield return 0.2f; }
            yield return 0.5f; Tulis("   bangun di " + g.Pemain.transform.position + " motor " + g.Pemain.bike.transform.position + " tegak " + g.Pemain.bike.transform.up.y.ToString("F2") + " kunci=" + g.Pemain.Dikunci); Foto("24_tembok_bangun");
            // laut
            g.KeStart(); yield return 0.3f; g.Pemain.transform.position += new Vector3(60f, -120f, 0f);
            tt = 0f; while (!ny.Mati && tt < 6f) { tt += 0.1f; yield return 0.1f; }
            Tulis("laut: mati=" + ny.Mati + " ragdoll=" + g.Pemain.Tubuh.Aktif); yield return 0.9f; Foto("25_laut");
            tt = 0f; while (ny.Mati && tt < 6f) { tt += 0.1f; yield return 0.1f; }
            yield return 0.3f; Tulis("   hidup di " + g.Pemain.transform.position + " jatuh=" + g.Pemain.Jatuh + " kunci=" + g.Pemain.Dikunci);
            tt = 0f; while (npc.Any(x => x.Sekarang != NPC.Keadaan.Baris) && tt < 60f) { tt += 0.5f; yield return 0.5f; }
            Tulis("semua NPC kembali berbaris=" + npc.All(x => x.Sekarang == NPC.Keadaan.Baris) + " setelah " + tt + " d");
        }

        static void Naik(GantiKarakter g) { g.Pemain.NaikLangsung(); }

        static string Sisi(NPC n)
        {
            SkinnedMeshRenderer s = n.dekat.GetComponentInChildren<SkinnedMeshRenderer>(true); Mesh m = new Mesh(); s.BakeMesh(m);
            Vector3[] v = m.vertices; int[] t = m.triangles; float x = 0f;
            for (int i = 0; i < t.Length; i += 3) x = Mathf.Max(x, (v[t[i]] - v[t[i + 1]]).magnitude, (v[t[i + 1]] - v[t[i + 2]]).magnitude);
            return x.ToString("F2") + " m";
        }

        static IEnumerable Bowling(GantiKarakter g, BarisanNPC bar, Vector3 dari, float yaw, string nama, float lama)
        {
            g.KeStart(); yield return 0.2f; Naik(g);
            g.Pemain.bike.Pindah(dari, Quaternion.Euler(0f, yaw, 0f), Vector3.zero); Camera.main.GetComponent<KameraStunt>().Langsung();
            yield return 2.5f; Foto("23_" + nama + "_a"); yield return 0.3f;
            Tekan(Key.W); Nol();
            NPC c0 = bar.GetComponentsInChildren<NPC>(true).OrderBy(x => (x.transform.position - dari).sqrMagnitude).First();
            Tulis("   terdekat " + c0.name + " " + c0.transform.position + " kolider " + c0.badan.enabled + " trigger " + c0.badan.isTrigger + " aktif " + c0.gameObject.activeInHierarchy + " bounds " + c0.badan.bounds + " keadaan " + c0.Sekarang + " lapis motor " + g.Pemain.bike.gameObject.layer + " npc " + c0.gameObject.layer + " abaikan " + Physics.GetIgnoreLayerCollision(0, 11) + " kontak " + Physics.OverlapSphere(c0.transform.position + Vector3.up, 1f, ~0, QueryTriggerInteraction.Collide).Count(k => k == c0.badan));
            float t = 0f; int foto = 0, maks = 0; float lajuKena = 0f, tKena = 0f;
            while (t < lama)
            {
                t += 0.05f; yield return 0.05f;
                int j = bar.Jatuh; if (j > maks) { maks = j; if (tKena == 0f) { tKena = t; lajuKena = g.Pemain.bike.Kecepatan.magnitude; } }
                if (tKena > 0f && foto == 0 && t > tKena + 0.25f) { foto = 1; Foto("23_" + nama + "_b"); }
                if (tKena > 0f && foto == 1 && t > tKena + 0.75f) { foto = 2; Foto("23_" + nama + "_c"); }
            }
            Tekan();
            NPC[] sm = bar.GetComponentsInChildren<NPC>(true);
            NPC jt = sm.FirstOrDefault(x => x.Sekarang == NPC.Keadaan.Jatuh), dr = sm.FirstOrDefault(x => x.Sekarang == NPC.Keadaan.Baris && x.TampilDekat);
            if (jt != null) Tulis("   sisi segitiga terpanjang: jatuh " + Sisi(jt) + (dr != null ? ", berdiri " + Sisi(dr) : ""));
            if (jt != null)
            {
                KameraStunt kk = Camera.main.GetComponent<KameraStunt>(); kk.enabled = false;
                Vector3 tg = sm.Where(x => x.Sekarang == NPC.Keadaan.Jatuh).Aggregate(Vector3.zero, (q, x) => q + x.ragdoll.Pinggul.position) / Mathf.Max(1, sm.Count(x => x.Sekarang == NPC.Keadaan.Jatuh));
                Camera.main.transform.position = tg + Quaternion.Euler(0f, yaw + 40f, 0f) * new Vector3(0f, 5f, -11f); Camera.main.transform.LookAt(tg); yield return 0.25f; Foto("23_" + nama + "_d"); yield return 0.3f; kk.enabled = true;
            }
            Tulis(nama + ": NPC jatuh " + maks + ", laju saat kena " + lajuKena.ToString("F0") + ", sekarang " + g.Pemain.bike.transform.position + " laju " + g.Pemain.bike.Kecepatan.magnitude.ToString("F0") + " diMotor=" + g.Pemain.OnBike);
            Ukur(nama);
            Tekan(Key.S); yield return 1.5f; Tekan(); 
        }

        static IEnumerator TesFilm()
        {
            Camera cam = Camera.main; FilmPembuka f = cam.GetComponent<FilmPembuka>(); GantiKarakter g = cam.GetComponent<GantiKarakter>();
            yield return 4f;
            Tekan(Key.O); yield return 0.15f; Tekan(); yield return 0.2f;
            Tulis("film aktif=" + f.Aktif + " shot " + f.Jumlah);
            Nol(); int ke = -1; float mulai = Time.time; int sub = 0;
            while (f.Aktif && Time.time - mulai < 300f)
            {
                if (f.Ke != ke) { ke = f.Ke; sub = 0; Tulis("shot " + ke + " " + f.Nama); }
                if (ke == 0) { if (f.Maju > (sub + 0.5f) / 9f && sub < 9) { Foto("30_00_" + sub); sub++; } }
                else if (f.Nama.StartsWith("Roar")) { if (sub == 0 && f.Maju > 0.12f) { sub = 1; Foto("30_" + ke.ToString("00") + "_a"); } else if (sub == 1 && f.Maju > 0.45f) { sub = 2; Foto("30_" + ke.ToString("00") + "_b"); } }
                else if (sub == 0 && f.Maju > (f.Nama.StartsWith("Barisan") ? 0.4f : f.Nama.Contains("semua") ? 0.62f : 0.5f)) { sub = 1; Foto("30_" + ke.ToString("00")); }
                yield return 0.05f;
            }
            Tulis("film selesai setelah " + (Time.time - mulai).ToString("F0") + " d"); Ukur("film");
            yield return 1.2f; Foto("31_sesudah");
            Tulis("sesudah: ikut=" + cam.GetComponent<KameraStunt>().enabled + " ganti=" + g.enabled + " pemain " + g.Pemain.name + " " + g.Pemain.transform.position + " aktif " + g.karakter.Count(k => k.gameObject.activeSelf) + " kendali " + g.Pemain.playerControlled);
            Vector3 a = g.Pemain.transform.position; Tekan(Key.W); yield return 1.5f; Tekan(); Tulis("jalan " + Vector3.Distance(a, g.Pemain.transform.position).ToString("F1")); yield return 4f;
            Tekan(Key.O); yield return 0.15f; Tekan(); yield return 2f; Tekan(Key.Space); yield return 0.15f; Tekan(); yield return 0.5f; Tulis("lewati: aktif=" + f.Aktif + " pemain " + g.Pemain.transform.position);
        }

        static IEnumerator TesKepala()
        {
            Camera cam = Camera.main; GantiKarakter g = cam.GetComponent<GantiKarakter>(); KameraBebas kb2 = cam.GetComponent<KameraBebas>(); KameraStunt ks = cam.GetComponent<KameraStunt>();
            yield return 4f;
            Vector4[] v = { new Vector4(0, 150.05f, -12, 0), new Vector4(0, 150.05f, 125, 0), new Vector4(0, 92.05f, 282, 0), new Vector4(0, 92.05f, 380, 0), new Vector4(0, 92.05f, 432, 0), new Vector4(12, 82.05f, 608, 0), new Vector4(-105, 82.05f, 545, 180), new Vector4(-105, 8.05f, 228, 180), new Vector4(-105, 8.05f, 160, 180), new Vector4(-105, 4.05f, 18, 180) };
            for (int i = 0; i < v.Length; i++)
            {
                if (!g.Pemain.OnBike) g.Pemain.NaikLangsung();
                g.Pemain.bike.Pindah(new Vector3(v[i].x, v[i].y, v[i].z), Quaternion.Euler(0f, v[i].w, 0f), Vector3.zero); ks.Langsung(); yield return 2.2f; Foto("32_pandang_" + i.ToString("00")); yield return 0.3f;
            }
            g.KeStart(); yield return 0.5f;
            g.Ganti(6); yield return 0.3f; if (g.Pemain.OnBike) { Tekan(Key.E); yield return 0.15f; Tekan(); yield return 5f; }
            yield return 1.5f; Foto("33_karakter7_idle"); yield return 0.3f;
            // pahlawan datang ke barisan karakter7 lalu menyeruduk
            g.Ganti(0); yield return 0.3f; g.Pemain.NaikLangsung();
            g.Pemain.bike.Pindah(new Vector3(0f, 92.05f, 379f), Quaternion.identity, Vector3.zero); ks.Langsung(); yield return 1.4f; Foto("33_karakter7_roar"); yield return 0.3f;
            BarisanNPC bar = Object.FindAnyObjectByType<BarisanNPC>(); NPC[] n = bar.GetComponentsInChildren<NPC>(true);
            Tulis("roar npc " + n.Count(x => x.pose != null && x.pose.SedangRoar)); yield return 2f;
            Tekan(Key.W); int maks = 0; for (int i = 0; i < 60; i++) { yield return 0.05f; maks = Mathf.Max(maks, bar.Jatuh); if (i == 36) Foto("33_karakter7_serudug"); }
            Tekan(); Tulis("karakter7 jatuh " + maks); yield return 0.5f;
            for (int i = 0; i < kb2.JumlahStage; i++) { kb2.KeStage(i); yield return 0.7f; Foto("34_stage_" + (i + 1).ToString("00")); yield return 0.25f; }
        }

        static IEnumerator Profil()
        {
            Camera cam = Camera.main;
            Penjaga60 pj = cam.GetComponent<Penjaga60>();
            KameraBebas kb2 = cam.GetComponent<KameraBebas>();
            yield return 5f;
            UniversalRenderPipelineAsset u = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            pj.enabled = false; float skala0 = u.renderScale; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData();
            Light surya = Object.FindAnyObjectByType<Light>();
            Dictionary<string, GameObject> root = new Dictionary<string, GameObject>();
            foreach (GameObject o in cam.gameObject.scene.GetRootGameObjects()) foreach (Transform t in o.GetComponentsInChildren<Transform>()) if (!root.ContainsKey(t.name)) root[t.name] = t.gameObject;
            Tulis("anak akar: " + string.Join(", ", cam.gameObject.scene.GetRootGameObjects().Where(o => o.activeSelf).Select(o => o.name + ":" + o.GetComponentsInChildren<Renderer>().Length).ToArray()));
            foreach (int stage in new[] { -1, 3, 8 })
            {
                if (stage >= 0) kb2.KeStage(stage);
                yield return 1.5f;
                foreach (float s in new[] { 1f, 0.7f, 0.5f, 0.25f }) { u.renderScale = s; yield return 0.5f; Nol(); yield return 2f; Ukur("stage " + stage + " skala " + s); }
                u.renderScale = 0.7f; yield return 0.5f;
                System.Action<bool>[] aksi =
                {
                    b => d.renderPostProcessing = !b,
                    b => d.renderShadows = !b,
                    b => { if (root.ContainsKey("Water")) root["Water"].SetActive(!b); },
                    b => { if (root.ContainsKey("World")) root["World"].SetActive(!b); },
                    b => { if (root.ContainsKey("World_Palms")) root["World_Palms"].SetActive(!b); },
                    b => u.supportsHDR = !b,
                    b => cam.clearFlags = b ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox,
                    b => { foreach (ParticleSystem p in Resources.FindObjectsOfTypeAll<ParticleSystem>()) if (p.gameObject.scene.IsValid()) p.GetComponent<ParticleSystemRenderer>().enabled = !b; },
                    b => cam.cullingMask = b ? 0 : ~0,
                };
                string[] nama = { "tanpa post", "tanpa bayangan", "tanpa air", "tanpa terrain+hutan", "tanpa palem", "tanpa HDR", "tanpa langit", "tanpa partikel", "kosong" };
                for (int i = 0; i < aksi.Length; i++) { aksi[i](true); yield return 0.4f; Nol(); yield return 1.6f; Ukur("stage " + stage + " " + nama[i]); aksi[i](false); yield return 0.2f; }
            }
            u.renderScale = skala0;
        }

        static IEnumerable Jatuh(GantiKarakter g, NyawaPemain ny, string nama)
        {
            System.Reflection.FieldInfo f = typeof(NyawaPemain).GetField("sudahTeriak", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            bool teriak = false, mati = false; float t = 0f; int foto = 0;
            while (t < 14f)
            {
                t += 0.1f; yield return 0.1f;
                if (!teriak && (bool)f.GetValue(ny)) { teriak = true; Tulis(nama + ": TERIAK t=" + t.ToString("F1") + " y=" + g.Pemain.transform.position.y.ToString("F0")); }
                if (foto == 0 && t > 1.6f) { foto = 1; Foto("08_jatuh_" + nama); }
                if (!mati && ny.Mati) { mati = true; Tulis(nama + ": MATI t=" + t.ToString("F1")); yield return 0.9f; Foto("08_mati_" + nama); }
                if (mati && !ny.Mati) { Tulis(nama + ": HIDUP LAGI di " + g.Pemain.transform.position + " diMotor=" + g.Pemain.OnBike); yield break; }
            }
            Tulis(nama + ": TIDAK LENGKAP teriak=" + teriak + " mati=" + mati + " pos " + g.Pemain.transform.position);
        }
    }
}
