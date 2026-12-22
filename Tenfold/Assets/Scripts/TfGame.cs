using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tenfold
{
    [Serializable] public class LevelDef
    {
        public int id; public int[] nums; public int target; public string ops;
        public bool intOnly, noNeg; public float difficulty; public int ways;
    }
    [Serializable] class LevelPack { public LevelDef[] levels; }

    // Self-bootstrapping: no scene wiring needed. Press Play in any scene.
    public class TfGame : MonoBehaviour
    {
        static bool booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { booted = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (booted) return;
            booted = true;
            new GameObject("Tenfold").AddComponent<TfGame>();
        }

        const int HintCost = 15;
        const float AnimLen = 0.42f;
        Color TileCol = new Color(0.22f, 0.72f, 0.78f, 1f);
        Color SelCol = new Color(1f, 0.80f, 0.30f, 1f);
        Color HintCol = new Color(0.45f, 0.70f, 1f, 1f);
        Color OpCol = new Color(0.55f, 0.50f, 0.85f, 1f);
        static readonly Color PanelCol = new Color(0.10f, 0.14f, 0.20f, 1f);

        LevelDef[] levels; LevelDef lv; Puzzle pz;
        List<Frac> tiles = new List<Frac>();
        readonly List<List<Frac>> hist = new List<List<Frac>>();
        int levelIdx, unlocked = 1, sel = -1, coins, hintsUsed, undos, lastStars, lastReward;
        char selOp = '\0';
        string state = "title", msg = "", testResult = "";
        float msgUntil;

        // merge animation
        bool animOn; float animT; Move animMove; List<Frac> animOld, animNew;
        // shake on illegal move
        float shakeT; int shakeA = -1, shakeB = -1;
        // hint highlight
        bool hintOn; Move hintMove; float hintUntil;

        Camera cam; SpriteRenderer bgSr; Texture2D whiteTex;
        readonly Dictionary<string, Sprite> spr = new Dictionary<string, Sprite>();
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        GUIStyle sLabel, sBtn, sBig, sCenter, sTile;

        // ---------- store data ----------
        class Item
        {
            public string cat, id, name; public int price;
            public Item(string c, string i, string n, int p) { cat = c; id = i; name = n; price = p; }
        }
        static readonly Item[] Items =
        {
            new Item("skin", "classic", "Classic", 0), new Item("skin", "flat", "Flat", 30),
            new Item("skin", "glass", "Glass", 40), new Item("skin", "neon", "Neon", 50),
            new Item("theme", "default", "Teal", 0), new Item("theme", "cb", "Colour-blind", 0),
            new Item("theme", "sunset", "Sunset", 30), new Item("theme", "pastel", "Pastel", 30),
            new Item("theme", "neon", "Neon", 40),
            new Item("bg", "teal", "Deep teal", 0), new Item("bg", "night", "Night", 30),
            new Item("bg", "dusk", "Dusk", 30), new Item("bg", "forest", "Forest", 40),
            new Item("bg", "chalk", "Chalkboard", 50),
            new Item("fx", "sparks", "Sparks", 0), new Item("fx", "none", "None", 0),
            new Item("fx", "confetti", "Confetti", 25), new Item("fx", "rings", "Rings", 25),
            new Item("snd", "soft", "Soft", 0), new Item("snd", "bell", "Bell", 25),
            new Item("snd", "retro", "Retro", 35),
        };
        static readonly string[] Cats = { "skin", "theme", "bg", "fx", "snd" };
        static readonly string[] CatNames = { "Skins", "Themes", "Backs", "FX", "Sound" };
        static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
        { { "skin", "classic" }, { "theme", "default" }, { "bg", "teal" }, { "fx", "sparks" }, { "snd", "soft" } };

        readonly HashSet<string> own = new HashSet<string>();
        readonly Dictionary<string, string> eq = new Dictionary<string, string>();
        string storeCat = "skin", storeBack = "menu";
        bool lightText;

        class Pt { public float x, y, vx, vy, g, life, max, w, h, rot, vr, r0, r1; public Color c; public bool ring; }
        readonly List<Pt> pts = new List<Pt>();

        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

        static void Palette(string id, out Color tile, out Color sel, out Color hint, out Color op)
        {
            switch (id)
            {
                case "cb": tile = Hex("0072B2"); sel = Hex("F0E442"); hint = Hex("56B4E9"); op = Hex("CC79A7"); break;
                case "sunset": tile = Hex("E8734A"); sel = Hex("FFD166"); hint = Hex("6EC6FF"); op = Hex("8D5A97"); break;
                case "pastel": tile = Hex("7FD1AE"); sel = Hex("FFE08A"); hint = Hex("8ECAE6"); op = Hex("B39DDB"); break;
                case "neon": tile = Hex("00E5A8"); sel = Hex("FFE600"); hint = Hex("4DC3FF"); op = Hex("FF4FD8"); break;
                default: tile = Hex("38B8C7"); sel = Hex("FFCC4D"); hint = Hex("73B3FF"); op = Hex("8C80D9"); break;
            }
        }

        void LoadStore()
        {
            foreach (var k in PlayerPrefs.GetString("tf_own", "").Split(','))
                if (k.Length > 0) own.Add(k);
            foreach (var c in Cats)
            {
                string v = PlayerPrefs.GetString("tf_eq_" + c, Defaults[c]);
                if (!Owned(c, v)) v = Defaults[c];
                eq[c] = v;
            }
            ApplyEquip();
        }

        Item Find(string cat, string id)
        {
            foreach (var it in Items) if (it.cat == cat && it.id == id) return it;
            return null;
        }

        bool Owned(string cat, string id)
        {
            var it = Find(cat, id);
            return it != null && (it.price == 0 || own.Contains(cat + ":" + id));
        }

        void ApplyEquip()
        {
            Palette(eq["theme"], out TileCol, out SelCol, out HintCol, out OpCol);
            lightText = eq["skin"] == "glass" || eq["skin"] == "neon";
            TfSfx.SetPack(eq["snd"]);
        }

        void Equip(string cat, string id)
        {
            eq[cat] = id;
            PlayerPrefs.SetString("tf_eq_" + cat, id);
            PlayerPrefs.Save();
            ApplyEquip();
        }

        void Buy(Item it)
        {
            if (coins < it.price) { Toast("Need " + (it.price - coins) + " more coins"); TfSfx.Play("bad"); return; }
            coins -= it.price;
            own.Add(it.cat + ":" + it.id);
            PlayerPrefs.SetString("tf_own", string.Join(",", new List<string>(own).ToArray()));
            PlayerPrefs.SetInt("tf_coins", coins);
            Equip(it.cat, it.id);
            TfSfx.Play("coin");
        }

        string SkinSpr(string kind, string skin) { return skin == "classic" ? kind : kind + "_" + skin; }
        string BgName(string id) { return id == "teal" ? "bg_play" : "bg_" + id; }

        // ---------- particles ----------
        Pt NewPt(float x, float y) { var p = new Pt { x = x, y = y }; pts.Add(p); return p; }

        Color FxColor()
        {
            Color[] cs = { TileCol, SelCol, HintCol, OpCol, Color.white };
            return cs[UnityEngine.Random.Range(0, cs.Length)];
        }

        void SpawnMerge(Vector2 c, float u)
        {
            string fx = eq["fx"];
            if (fx == "none") return;
            if (fx == "rings") { Ring(c, u * 1f, u * 5.5f, 0.55f, SelCol); return; }
            int n = fx == "confetti" ? 22 : 14;
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, sp = u * UnityEngine.Random.Range(4f, 10f);
                var p = NewPt(c.x, c.y);
                p.vx = Mathf.Cos(a) * sp; p.vy = Mathf.Sin(a) * sp - u * 2f;
                p.g = fx == "confetti" ? u * 14f : 0f;
                p.life = p.max = UnityEngine.Random.Range(0.45f, 0.8f);
                p.w = fx == "confetti" ? u * 0.45f : u * 0.3f; p.h = fx == "confetti" ? u * 0.8f : u * 0.3f;
                p.rot = UnityEngine.Random.value * 360f; p.vr = UnityEngine.Random.Range(-360f, 360f);
                p.c = fx == "confetti" ? FxColor() : SelCol;
            }
        }

        void SpawnWin(float W, float H, float u)
        {
            string fx = eq["fx"];
            if (fx == "none") return;
            if (fx == "rings")
            {
                for (int i = 0; i < 3; i++) Ring(new Vector2(W / 2f, H * 0.5f), u * 1f, u * (6f + 3f * i), 0.8f + 0.2f * i, i == 1 ? HintCol : SelCol);
                return;
            }
            int n = fx == "confetti" ? 90 : 36;
            for (int i = 0; i < n; i++)
            {
                var p = NewPt(UnityEngine.Random.value * W, fx == "confetti" ? -u : H * 0.5f);
                if (fx == "confetti") { p.vx = UnityEngine.Random.Range(-2f, 2f) * u; p.vy = UnityEngine.Random.Range(3f, 8f) * u; p.g = u * 6f; }
                else
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2f, sp = u * UnityEngine.Random.Range(5f, 12f);
                    p.x = W / 2f; p.vx = Mathf.Cos(a) * sp; p.vy = Mathf.Sin(a) * sp; p.g = 0f;
                }
                p.life = p.max = UnityEngine.Random.Range(1.1f, 1.9f);
                p.w = u * 0.45f; p.h = fx == "confetti" ? u * 0.85f : u * 0.45f;
                p.rot = UnityEngine.Random.value * 360f; p.vr = UnityEngine.Random.Range(-300f, 300f);
                p.c = fx == "confetti" ? FxColor() : SelCol;
            }
        }

        void Ring(Vector2 c, float r0, float r1, float life, Color col)
        {
            var p = NewPt(c.x, c.y);
            p.ring = true; p.r0 = r0; p.r1 = r1; p.life = p.max = life; p.c = col;
        }

        void UpdatePts()
        {
            float dt = Time.deltaTime;
            for (int i = pts.Count - 1; i >= 0; i--)
            {
                var p = pts[i];
                p.life -= dt;
                if (p.life <= 0f) { pts.RemoveAt(i); continue; }
                p.x += p.vx * dt; p.y += p.vy * dt; p.vy += p.g * dt; p.rot += p.vr * dt;
            }
        }

        void DrawPts()
        {
            if (pts.Count == 0) return;
            S("round_neon");
            foreach (var p in pts)
            {
                float a = Mathf.Clamp01(p.life / p.max);
                if (p.ring)
                {
                    float r = Mathf.Lerp(p.r0, p.r1, 1f - a);
                    var o = GUI.color; GUI.color = new Color(p.c.r, p.c.g, p.c.b, a);
                    GUI.DrawTexture(new Rect(p.x - r, p.y - r, 2f * r, 2f * r), tex["round_neon"]);
                    GUI.color = o;
                }
                else
                {
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(p.rot, new Vector2(p.x, p.y));
                    Fill(new Rect(p.x - p.w / 2f, p.y - p.h / 2f, p.w, p.h), new Color(p.c.r, p.c.g, p.c.b, Mathf.Min(1f, a * 1.6f)));
                    GUI.matrix = m;
                }
            }
        }

        // ---------- setup ----------
        void Awake()
        {
            var ta = Resources.Load<TextAsset>("levels_unity");
            levels = JsonUtility.FromJson<LevelPack>(ta.text).levels;
            coins = PlayerPrefs.GetInt("tf_coins", 20);
            unlocked = Mathf.Clamp(PlayerPrefs.GetInt("tf_unlocked", 1), 1, levels.Length);
            whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply();
            cam = Camera.main;
            if (cam == null) { var g = new GameObject("Main Camera"); cam = g.AddComponent<Camera>(); g.tag = "MainCamera"; }
            cam.orthographic = true; cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color32(0x0e, 0x1b, 0x26, 255);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(0, 0, -10);
            bgSr = new GameObject("Background").AddComponent<SpriteRenderer>(); bgSr.sortingOrder = -100;
            TfSfx.Init(gameObject);
            LoadStore();
            int p, t;
            testResult = TfTests.Run(out p, out t);
        }

        Sprite S(string n)
        {
            Sprite s;
            if (spr.TryGetValue(n, out s)) return s;
            var t = Resources.Load<Texture2D>("Sprites/" + n);
            t.filterMode = FilterMode.Bilinear;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
            spr[n] = s; tex[n] = t;
            return s;
        }

        void UpdateBg()
        {
            string n = BgName(eq["bg"]) + (cam.aspect > 1f ? "_wide" : "");
            var sp = S(n);
            if (bgSr.sprite != sp) bgSr.sprite = sp;
            float vh = cam.orthographicSize * 2f, vw = vh * cam.aspect;
            float sh = sp.rect.height / sp.rect.width;
            float sc = Mathf.Max(vw, vh / sh);
            bgSr.transform.localScale = new Vector3(sc, sc, 1f);
            bgSr.transform.position = Vector3.zero;
        }

        // ---------- game flow ----------
        void StartLevel(int i)
        {
            levelIdx = i; lv = levels[i];
            pz = new Puzzle(lv.nums, lv.target, lv.ops, lv.intOnly, lv.noNeg);
            tiles = pz.Start(); hist.Clear();
            sel = -1; selOp = '\0'; hintsUsed = 0; undos = 0; animOn = false; hintOn = false; msg = ""; shakeT = 0;
            state = "play";
        }

        void Toast(string m, float secs = 2.4f) { msg = m; msgUntil = Time.time + secs; }
        bool Busy() { return animOn; }

        void Update()
        {
            if (cam == null) return;
            UpdateBg();
            if (animOn)
            {
                animT += Time.deltaTime / AnimLen;
                if (animT >= 1f)
                {
                    animOn = false; tiles = animNew;
                    float W = Screen.width, H = Screen.height, u = Mathf.Min(H / 38f, W / 20f);
                    int ri = animMove.i - (animMove.j < animMove.i ? 1 : 0);
                    SpawnMerge(TileRect(ri, tiles.Count, W, H, u).center, u);
                    CheckEnd();
                }
            }
            UpdatePts();
            if (shakeT > 0f) shakeT = Mathf.Max(0f, shakeT - Time.deltaTime / 0.35f);
            if (hintOn && Time.time > hintUntil) hintOn = false;
        }

        void OnTile(int i)
        {
            if (Busy() || state != "play" || tiles.Count < 2) return;
            TfSfx.Play("tap");
            if (sel < 0) { sel = i; return; }
            if (selOp == '\0') { sel = (sel == i) ? -1 : i; return; }
            if (i == sel) { selOp = '\0'; return; }
            TryMerge(sel, i, selOp);
        }

        void OnOp(char op)
        {
            if (Busy() || state != "play" || tiles.Count < 2) return;
            if (sel < 0) { Toast("Pick a number first"); TfSfx.Play("bad"); return; }
            selOp = (selOp == op) ? '\0' : op;
            TfSfx.Play("op");
        }

        void TryMerge(int a, int b, char op)
        {
            Frac x = tiles[a], y = tiles[b], r;
            string why = null;
            if (op == '+') r = x + y;
            else if (op == '-') r = x - y;
            else if (op == '*') r = x * y;
            else if (y.IsZero) { r = x; why = "Can't divide by zero"; }
            else r = x / y;
            if (why == null && lv.noNeg && r.IsNeg) why = "No negative numbers on this level";
            if (why == null && lv.intOnly && !r.IsInt) why = "Whole numbers only on this level";
            if (why != null)
            {
                Toast(why); TfSfx.Play("bad"); shakeT = 1f; shakeA = a; shakeB = b; selOp = '\0';
                return;
            }
            hist.Add(new List<Frac>(tiles));
            animOld = tiles; animNew = Rules.Apply(tiles, a, b, r);
            animMove = new Move { i = a, j = b, op = op, r = r };
            animOn = true; animT = 0f; sel = -1; selOp = '\0'; hintOn = false;
            TfSfx.Play("merge");
        }

        void CheckEnd()
        {
            if (tiles.Count == 1)
            {
                if (tiles[0] == pz.target) Win();
                else { Toast("That makes " + Fmt(tiles[0]) + ", not " + lv.target + ". Undo and try another path.", 4f); TfSfx.Play("bad"); }
            }
            else if (Rules.Moves(tiles, lv.ops, lv.intOnly, lv.noNeg).Count == 0)
            {
                Toast("No legal move left. Undo.", 4f); TfSfx.Play("bad");
            }
        }

        void Win()
        {
            lastStars = hintsUsed > 0 ? 1 : (undos > 0 ? 2 : 3);
            int prev = PlayerPrefs.GetInt("tf_stars_" + levelIdx, 0);
            lastReward = prev == 0 ? 10 + 5 * lastStars : (lastStars > prev ? 5 * (lastStars - prev) : 2);
            coins += lastReward;
            if (lastStars > prev) PlayerPrefs.SetInt("tf_stars_" + levelIdx, lastStars);
            unlocked = Mathf.Max(unlocked, Mathf.Min(levels.Length, levelIdx + 2));
            PlayerPrefs.SetInt("tf_coins", coins); PlayerPrefs.SetInt("tf_unlocked", unlocked); PlayerPrefs.Save();
            state = "won"; TfSfx.Play("win");
            { float W = Screen.width, H = Screen.height; SpawnWin(W, H, Mathf.Min(H / 38f, W / 20f)); }
        }

        void Undo()
        {
            if (Busy() || hist.Count == 0) return;
            tiles = hist[hist.Count - 1]; hist.RemoveAt(hist.Count - 1);
            sel = -1; selOp = '\0'; hintOn = false; undos++; msg = "";
            TfSfx.Play("tap");
        }

        void RestartLevel()
        {
            if (Busy()) return;
            if (hist.Count > 0) undos++;
            tiles = pz.Start(); hist.Clear(); sel = -1; selOp = '\0'; hintOn = false; msg = "";
        }

        void UseHint()
        {
            if (Busy() || tiles.Count < 2) return;
            Move m;
            if (!pz.Hint(tiles, out m)) { Toast("Dead end from here. Press Undo.", 3.5f); TfSfx.Play("bad"); return; }
            if (coins < HintCost) { Toast("A hint costs " + HintCost + " coins"); TfSfx.Play("bad"); return; }
            coins -= HintCost; hintsUsed++;
            PlayerPrefs.SetInt("tf_coins", coins); PlayerPrefs.Save();
            hintMove = m; hintOn = true; hintUntil = Time.time + 4f; sel = -1; selOp = '\0';
            TfSfx.Play("coin");
        }

        // ---------- drawing helpers ----------
        static string Fmt(Frac f) { return f.ToString(); }

        static string OpGlyph(char op)
        {
            if (op == '+') return "+";
            if (op == '-') return "-";
            if (op == '*') return "\u00D7";
            return "\u00F7";
        }

        void Styles(float u)
        {
            int fs = Mathf.Max(14, Mathf.RoundToInt(u));
            if (sLabel == null)
            {
                sLabel = new GUIStyle(GUI.skin.label); sBtn = new GUIStyle(GUI.skin.button);
                sBig = new GUIStyle(GUI.skin.label); sCenter = new GUIStyle(GUI.skin.label); sTile = new GUIStyle(GUI.skin.label);
            }
            sLabel.fontSize = fs; sLabel.normal.textColor = Color.white; sLabel.alignment = TextAnchor.MiddleLeft;
            sCenter.fontSize = fs; sCenter.normal.textColor = Color.white; sCenter.alignment = TextAnchor.MiddleCenter; sCenter.wordWrap = true;
            sBtn.fontSize = fs; sBtn.fontStyle = FontStyle.Bold;
            sBig.fontSize = fs * 2; sBig.fontStyle = FontStyle.Bold; sBig.normal.textColor = Color.white; sBig.alignment = TextAnchor.MiddleCenter;
            sTile.fontStyle = FontStyle.Bold; sTile.alignment = TextAnchor.MiddleCenter;
        }

        void Dim(float a)
        {
            var c = GUI.color; GUI.color = new Color(0, 0, 0, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
            GUI.color = c;
        }

        void Fill(Rect r, Color c)
        {
            var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = o;
        }

        static Rect Scaled(Rect r, float s)
        {
            float w = r.width * s, h = r.height * s;
            return new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h);
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static Rect Lerp(Rect a, Rect b, float t)
        {
            return new Rect(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.width, b.width, t), Mathf.Lerp(a.height, b.height, t));
        }

        void DrawTile(Rect r, string text, Color tint, Color txt, float alpha)
        {
            string sn = SkinSpr("tile", eq["skin"]); S(sn);
            if (lightText) txt = Color.white;
            var o = GUI.color; GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(r, tex[sn], ScaleMode.StretchToFill);
            GUI.color = o;
            float k = text.Length <= 2 ? 0.52f : text.Length <= 4 ? 0.36f : 0.27f;
            sTile.fontSize = Mathf.Max(10, Mathf.RoundToInt(r.height * k));
            sTile.normal.textColor = new Color(0, 0, 0, 0.35f * alpha);
            GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), text, sTile);
            sTile.normal.textColor = new Color(txt.r, txt.g, txt.b, alpha);
            GUI.Label(r, text, sTile);
        }

        void DrawRound(Rect r, string text, Color tint, Color txt, float alpha)
        {
            string sn = SkinSpr("round", eq["skin"]); S(sn);
            if (lightText) txt = Color.white;
            var o = GUI.color; GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(r, tex[sn], ScaleMode.StretchToFill);
            GUI.color = o;
            sTile.fontSize = Mathf.Max(10, Mathf.RoundToInt(r.height * 0.55f));
            sTile.normal.textColor = new Color(txt.r, txt.g, txt.b, alpha);
            GUI.Label(r, text, sTile);
        }

        float TileSize(float W, float u) { return Mathf.Min(5.2f * u, (W - 2f * u - 1.5f * u) / 4f); }

        Rect TileRect(int idx, int count, float W, float H, float u)
        {
            float t = TileSize(W, u), g = 0.5f * u, total = count * t + (count - 1) * g;
            return new Rect((W - total) / 2f + idx * (t + g), H * 0.33f, t, t);
        }

        Rect OpRect(int k, float W, float H, float u)
        {
            float t = TileSize(W, u), b = Mathf.Min(3.9f * u, (W - 2f * u - 3f * u) / 4f), g = u;
            float total = 4 * b + 3 * g;
            return new Rect((W - total) / 2f + k * (b + g), H * 0.33f + t + 2.2f * u, b, b);
        }

        // ---------- UI ----------
        void OnGUI()
        {
            if (levels == null) return;
            float W = Screen.width, H = Screen.height, u = Mathf.Min(H / 38f, W / 20f);
            Styles(u);
            if (state == "title") { Dim(0.25f); DrawTitle(W, H, u); }
            else if (state == "menu") { Dim(0.4f); DrawMenu(W, H, u); }
            else if (state == "store") { Dim(0.5f); DrawStore(W, H, u); }
            else if (state == "won") { Dim(0.55f); DrawWon(W, H, u); }
            else DrawPlay(W, H, u);
            DrawPts();
        }

        void DrawStore(float W, float H, float u)
        {
            if (GUI.Button(new Rect(u, u * 0.8f, u * 6f, u * 2.4f), "Back", sBtn)) { state = storeBack; return; }
            GUI.Label(new Rect(W - u * 9f, u * 0.8f, u * 8f, u * 2.4f), "Coins: " + coins, sLabel);
            GUI.Label(new Rect(0, u * 3.4f, W, u * 3f), "Store", sBig);

            int tw = Mathf.RoundToInt(u * 0.8f), old = sBtn.fontSize;
            sBtn.fontSize = tw;
            float tabW = (W - u * 1f) / Cats.Length;
            for (int i = 0; i < Cats.Length; i++)
            {
                var r = new Rect(u * 0.5f + i * tabW + 2, u * 7f, tabW - 4, u * 2.2f);
                bool on = storeCat == Cats[i];
                var prev = GUI.backgroundColor; GUI.backgroundColor = on ? SelCol : Color.white;
                if (GUI.Button(r, CatNames[i], sBtn)) storeCat = Cats[i];
                GUI.backgroundColor = prev;
            }
            sBtn.fontSize = old;

            float y = u * 10f, rh = u * 4.4f;
            foreach (var it in Items)
            {
                if (it.cat != storeCat) continue;
                var row = new Rect(u * 0.8f, y, W - u * 1.6f, rh - u * 0.4f);
                Fill(row, PanelCol);
                var pv = new Rect(row.x + u * 0.4f, row.y + u * 0.4f, row.height - u * 0.8f, row.height - u * 0.8f);
                DrawPreview(it, pv);
                float bx = row.xMax - u * 6.4f;
                bool tryable = it.cat == "fx" || it.cat == "snd";
                float nameW = bx - pv.xMax - u * 0.4f - (tryable ? u * 3.8f : 0f);
                GUI.Label(new Rect(pv.xMax + u * 0.5f, row.y, nameW, row.height), it.name, sLabel);
                if (tryable && GUI.Button(new Rect(bx - u * 3.8f, row.y + u * 0.7f, u * 3.4f, row.height - u * 1.4f), "Try", sBtn))
                {
                    if (it.cat == "snd") TfSfx.Preview(it.id);
                    else PreviewFx(it.id, pv.center, u);
                }
                var br = new Rect(bx, row.y + u * 0.5f, u * 5.8f, row.height - u);
                bool owned = Owned(it.cat, it.id), eqd = eq[it.cat] == it.id;
                GUI.enabled = !eqd;
                string label = eqd ? "Equipped" : (owned ? "Equip" : "Buy " + it.price + "c");
                if (GUI.Button(br, label, sBtn)) { if (owned) { Equip(it.cat, it.id); TfSfx.Play("tap"); } else Buy(it); }
                GUI.enabled = true;
                y += rh;
            }
            if (Time.time < msgUntil) GUI.Label(new Rect(u, H - u * 4f, W - 2 * u, u * 3f), msg, sCenter);
        }

        void DrawPreview(Item it, Rect r)
        {
            if (it.cat == "skin")
            {
                string sn = SkinSpr("tile", it.id); S(sn);
                var o = GUI.color; GUI.color = TileCol; GUI.DrawTexture(r, tex[sn]); GUI.color = o;
            }
            else if (it.cat == "theme")
            {
                Color a, b, c, d; Palette(it.id, out a, out b, out c, out d);
                float h = r.height / 2f - 2f, w = r.width / 2f - 2f;
                Fill(new Rect(r.x, r.y, w, h), a); Fill(new Rect(r.x + w + 4, r.y, w, h), b);
                Fill(new Rect(r.x, r.y + h + 4, w, h), c); Fill(new Rect(r.x + w + 4, r.y + h + 4, w, h), d);
            }
            else if (it.cat == "bg")
            {
                string bn = BgName(it.id); S(bn);
                GUI.DrawTexture(r, tex[bn], ScaleMode.ScaleAndCrop);
            }
            else
            {
                sCenter.fontSize = Mathf.Max(12, Mathf.RoundToInt(r.height * 0.5f));
                GUI.Label(r, it.cat == "fx" ? "*" : "~", sCenter);
            }
        }

        void PreviewFx(string fx, Vector2 c, float u)
        {
            string keep = eq["fx"]; eq["fx"] = fx;
            SpawnMerge(c, u);
            eq["fx"] = keep;
        }

        void DrawTitle(float W, float H, float u)
        {
            GUI.Label(new Rect(0, H * 0.14f, W, u * 4), "Tenfold", sBig);
            GUI.Label(new Rect(u, H * 0.14f + u * 4, W - 2 * u, u * 3), "Use all four numbers to hit the target.", sCenter);
            // decorative sample tiles
            string[] demo = { "4", "7", "8", "8" };
            for (int i = 0; i < 4; i++) DrawTile(TileRect(i, 4, W, H, u), demo[i], TileCol, Color.white, 1f);
            if (GUI.Button(new Rect(W / 2 - u * 5, H * 0.58f, u * 10, u * 3), "Play", sBtn)) state = "menu";
            if (GUI.Button(new Rect(W / 2 - u * 5, H * 0.58f + u * 3.5f, u * 10, u * 3), "Store", sBtn)) { storeBack = "title"; state = "store"; }
            if (GUI.Button(new Rect(W / 2 - u * 5, H * 0.58f + u * 7f, u * 10, u * 3), TfSfx.On ? "Sound: On" : "Sound: Off", sBtn)) TfSfx.Toggle();
            GUI.Label(new Rect(u, H - u * 2.5f, W - u * 2, u * 2), testResult, sLabel);
        }

        void DrawMenu(float W, float H, float u)
        {
            float gap = u * 0.5f, bw = Mathf.Min(u * 6.5f, (W - u * 2 - 2 * gap) / 3f), bx = (W - (bw * 3 + 2 * gap)) / 2f;
            if (GUI.Button(new Rect(bx, u, bw, u * 2.2f), TfSfx.On ? "Sound: On" : "Sound: Off", sBtn)) TfSfx.Toggle();
            if (GUI.Button(new Rect(bx + bw + gap, u, bw, u * 2.2f), "Store", sBtn)) { storeBack = "menu"; state = "store"; }
            if (GUI.Button(new Rect(bx + 2 * (bw + gap), u, bw, u * 2.2f), "Title", sBtn)) state = "title";
            GUI.Label(new Rect(0, u * 3.6f, W, u * 3), "Choose a level", sBig);
            GUI.Label(new Rect(0, u * 6.4f, W, u * 2), "Coins: " + coins, sCenter);
            int cols = 5, n = levels.Length;
            float cell = Mathf.Min((W - u * 2) / cols, (H - u * 11) / ((n + cols - 1) / cols));
            float x0 = (W - cell * cols) / 2f, y0 = u * 8.6f;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % cols) * cell + 3, y0 + (i / cols) * cell + 3, cell - 6, cell - 6);
                bool open = i < unlocked;
                int stars = PlayerPrefs.GetInt("tf_stars_" + i, 0);
                GUI.enabled = open;
                string label = open ? (i + 1) + (stars > 0 ? "\n" + new string('*', stars) : "") : "?";
                if (GUI.Button(r, label, sBtn)) StartLevel(i);
                GUI.enabled = true;
            }
        }

        void DrawWon(float W, float H, float u)
        {
            float pw = Mathf.Min(W - u * 2, u * 16), ph = u * 15, px = (W - pw) / 2, py = H * 0.5f - ph / 2;
            Fill(new Rect(px, py, pw, ph), PanelCol);
            GUI.Label(new Rect(px, py + u * 0.8f, pw, u * 3), "Solved!", sBig);
            GUI.Label(new Rect(px, py + u * 4f, pw, u * 2.4f), new string('*', lastStars) + new string('-', 3 - lastStars), sCenter);
            GUI.Label(new Rect(px, py + u * 6.4f, pw, u * 2), "+" + lastReward + " coins", sCenter);
            bool last = levelIdx >= levels.Length - 1;
            if (!last && GUI.Button(new Rect(px + u, py + u * 9, pw - u * 2, u * 2.6f), "Next level", sBtn)) StartLevel(levelIdx + 1);
            if (GUI.Button(new Rect(px + u, py + u * (last ? 9f : 12f), pw - u * 2, u * 2.6f), "Levels", sBtn)) state = "menu";
        }

        void DrawPlay(float W, float H, float u)
        {
            // header
            GUI.Label(new Rect(u, u * 0.5f, W * 0.3f, u * 2), "Level " + lv.id, sLabel);
            GUI.Label(new Rect(W * 0.3f, u * 0.5f, W * 0.4f, u * 2), "Coins: " + coins, sCenter);
            if (GUI.Button(new Rect(W - u * 6, u * 0.5f, u * 5, u * 2.2f), "Menu", sBtn)) { state = "menu"; return; }

            // target + rules
            GUI.Label(new Rect(0, u * 3.2f, W, u * 2), "Make", sCenter);
            GUI.Label(new Rect(0, u * 5f, W, u * 4), lv.target.ToString(), sBig);
            string rules = "";
            if (lv.intOnly) rules += "Whole numbers only. ";
            if (lv.noNeg) rules += "No negatives. ";
            if (lv.ops.Length < 4) rules += "Operators: " + OpsText() + ".";
            if (rules.Length > 0) GUI.Label(new Rect(u, u * 9.4f, W - 2 * u, u * 3.2f), rules.Trim(), sCenter);

            // tiles
            int count = animOn ? animOld.Count : tiles.Count;
            if (animOn) DrawAnimatedTiles(W, H, u);
            else
            {
                for (int i = 0; i < tiles.Count; i++)
                {
                    var r = TileRect(i, tiles.Count, W, H, u);
                    if (shakeT > 0f && (i == shakeA || i == shakeB)) r.x += Mathf.Sin(shakeT * 40f) * u * 0.35f * shakeT;
                    bool isSel = i == sel;
                    bool isHint = hintOn && (i == hintMove.i || i == hintMove.j);
                    Color tint = isSel ? SelCol : (isHint ? HintCol : TileCol);
                    DrawTile(isSel ? Scaled(r, 1.07f) : r, Fmt(tiles[i]), tint, isSel ? new Color(0.15f, 0.1f, 0f) : Color.white, 1f);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) OnTile(i);
                }
            }

            // operators
            string ops = Rules.AllOps;
            for (int k = 0; k < 4; k++)
            {
                char op = ops[k];
                bool allowed = lv.ops.IndexOf(op) >= 0;
                var r = OpRect(k, W, H, u);
                bool isSel = selOp == op;
                bool isHint = hintOn && hintMove.op == op;
                Color tint = !allowed ? new Color(0.3f, 0.3f, 0.36f) : (isSel ? SelCol : (isHint ? HintCol : OpCol));
                DrawRound(isSel ? Scaled(r, 1.08f) : r, OpGlyph(op), tint, isSel ? new Color(0.15f, 0.1f, 0f) : Color.white, allowed ? 1f : 0.35f);
                if (allowed && GUI.Button(r, GUIContent.none, GUIStyle.none)) OnOp(op);
            }

            // message line
            string line = Time.time < msgUntil ? msg : (msg.Length > 0 && !animOn && tiles.Count == 1 ? msg : "");
            if (line == "" && levelIdx < 2) line = "Tap a number, an operator, then another number.";
            float lineY = OpRect(0, W, H, u).yMax + u * 1.4f;
            GUI.Label(new Rect(u, lineY, W - 2 * u, u * 4), line, sCenter);

            // bottom row
            float bwid = (W - u * 1.2f - u * 1.2f) / 3f, by = H - u * 4.8f;
            GUI.enabled = !animOn && hist.Count > 0;
            if (GUI.Button(new Rect(u * 0.6f, by, bwid, u * 3.6f), "Undo", sBtn)) Undo();
            GUI.enabled = !animOn && tiles.Count > 1;
            if (GUI.Button(new Rect(u * 0.6f + bwid + u * 0.6f, by, bwid, u * 3.6f), "Hint\n" + HintCost + "c", sBtn)) UseHint();
            GUI.enabled = !animOn && (hist.Count > 0);
            if (GUI.Button(new Rect(u * 0.6f + (bwid + u * 0.6f) * 2, by, bwid, u * 3.6f), "Reset", sBtn)) RestartLevel();
            GUI.enabled = true;
        }

        string OpsText()
        {
            var s = "";
            foreach (char c in lv.ops) s += (s.Length > 0 ? " " : "") + OpGlyph(c);
            return s;
        }

        void DrawAnimatedTiles(float W, float H, float u)
        {
            int oc = animOld.Count, nc = animNew.Count;
            int a = animMove.i, b = animMove.j;
            int resIdx = a - (b < a ? 1 : 0);
            Rect resRect = TileRect(resIdx, nc, W, H, u);
            float t = animT;
            for (int k = 0; k < oc; k++)
            {
                Rect old = TileRect(k, oc, W, H, u);
                if (k == a || k == b)
                {
                    Rect r = Lerp(old, resRect, Ease(t * 1.6f));
                    float al = 1f - Mathf.Clamp01((t - 0.4f) * 4f);
                    if (al > 0f) DrawTile(r, Fmt(animOld[k]), TileCol, Color.white, al);
                }
                else
                {
                    int ni = k - (b < k ? 1 : 0);
                    DrawTile(Lerp(old, TileRect(ni, nc, W, H, u), Ease(t)), Fmt(animOld[k]), TileCol, Color.white, 1f);
                }
            }
            if (t > 0.45f)
            {
                float p = Mathf.Clamp01((t - 0.45f) / 0.55f);
                float sc = 0.5f + 0.5f * p + 0.18f * Mathf.Sin(p * Mathf.PI);
                DrawTile(Scaled(resRect, sc), Fmt(animMove.r), SelCol, new Color(0.15f, 0.1f, 0f), 1f);
            }
        }
    }
}
