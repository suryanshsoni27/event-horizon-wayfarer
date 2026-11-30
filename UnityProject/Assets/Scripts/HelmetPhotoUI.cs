using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class HelmetPhotoUI : MonoBehaviour
{
    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern void hp_activate_player();

    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern int hp_begin_pick();

    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern int hp_pick_status();

    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr hp_pick_path();

    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern void hp_clear_result();

    [DllImport("helmetphoto", CallingConvention = CallingConvention.Cdecl)]
    static extern int hp_image_info(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        out int width,
        out int height
    );

    class Profile
    {
        public string path,
            name;
        public float zoom = 1,
            panX = .5f,
            panY = .5f;
        public int turns,
            width,
            height;
    }

    List<Profile> roster = new List<Profile>();
    Dictionary<Profile, Texture2D> textures = new Dictionary<Profile, Texture2D>();
    Dictionary<Transform, Material> companionMaterials = new Dictionary<Transform, Material>();
    int selected;
    bool adding,
        namingFocus,
        clearFocus;
    static HelmetPhotoUI current;
    Transform astronaut,
        face;
    GameObject gleam;
    Material faceMaterial;
    Camera previewCam;
    RenderTexture preview;
    bool ready,
        qa,
        pickerOpen,
        managerOpen,
        previewOpen = true;
    string message =
        "Local photos become visor portraits. No reconstructed 3D likeness or uploads.";
    Vector2 scroll;
    GUIStyle label,
        small,
        title,
        button;

    public void AddLocalTestProfile(string path, bool showManager = false)
    {
        adding = true;
        Load(path);
        managerOpen = showManager && AutomatedPlayback;
    }

    public bool AutomatedPlayback { get; private set; }
    public int CachedCount
    {
        get { return textures.Count; }
    }
    public int RosterCount
    {
        get { return roster.Count; }
    }
    public string SelectedName
    {
        get { return roster.Count == 0 ? "EXPLORER" : roster[selected].name; }
    }
    public static bool BlocksControls
    {
        get { return current != null && (current.pickerOpen || current.managerOpen); }
    }
    public static bool PointerOverUI
    {
        get
        {
            if (current == null)
                return false;
            Vector2 p = new Vector2(
                Input.mousePosition.x / Screen.width * 1600,
                1000 - Input.mousePosition.y / Screen.height * 1000
            );
            return BlocksControls
                || new Rect(42, 95, 310, 75).Contains(p)
                || (current.previewOpen && new Rect(1255, 175, 300, 420).Contains(p));
        }
    }

    public void Initialize(Transform root)
    {
        current = this;
        astronaut = root;
        var args = Environment.GetCommandLineArgs();
        qa = Array.IndexOf(args, "--photo-qa") >= 0;
        AutomatedPlayback = Array.Exists(
            args,
            a =>
                a == "--game-qa"
                || a == "--planet-qa"
                || a == "--expanse-qa"
                || a == "--expanse-record"
                || a == "--expanse-capture"
                || a == "--expanse-combat"
                || a == "--game-record"
                || a == "--planet-record"
                || a == "--approach-record"
                || a == "--surface-qa"
                || a == "--surface-record"
                || a == "--cosmos-qa"
                || a == "--cosmos-record"
                || a == "--controller-qa"
                || a == "--rover-record"
                || a == "--civilization-qa"
                || a == "--civilization-record"
                || a == "--voyager-qa"
                || a == "--voyager-benchmark"
                || a == "--voyager-record"
        );
        face = MakeFace(root);
        faceMaterial = face.GetComponent<Renderer>().sharedMaterial;
        var g = root.Find("Visor gleam");
        if (g != null)
            gleam = g.gameObject;
        preview = new RenderTexture(640, 768, 24);
        preview.Create();
        previewCam = new GameObject("Crew portrait preview / runtime only").AddComponent<Camera>();
        previewCam.cullingMask = 1 << 29;
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = new Color(.025f, .04f, .06f);
        previewCam.fieldOfView = 36;
        previewCam.nearClipPlane = .03f;
        previewCam.farClipPlane = 8;
        previewCam.targetTexture = preview;
        previewCam.enabled = false;
        previewCam
            .gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()
            .renderPostProcessing = false;
        ready = true;
        if (!Application.isEditor && !AutomatedPlayback)
            hp_activate_player();
    }

    Transform MakeFace(Transform root)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Runtime-only helmet photo";
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(root, false);
        q.transform.localPosition = new Vector3(0, .57f, -.333f);
        q.transform.localScale = new Vector3(.455f, .365f, 1);
        q.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Orbit/HelmetPhoto"));
        q.SetActive(false);
        return q.transform;
    }

    public void AttachCrewAvatar(Transform root)
    {
        if (gleam != null)
            gleam.SetActive(true);
        foreach (var t in astronaut.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 0;
        astronaut = root;
        face.SetParent(root, false);
        face.localPosition = new Vector3(0, .57f, -.333f);
        face.localScale = new Vector3(.455f, .365f, 1);
        var g = root.Find("Visor gleam");
        gleam = g != null ? g.gameObject : null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 29;
        ApplySelection();
    }

    Profile Active
    {
        get
        {
            return roster.Count == 0 ? null : roster[Mathf.Clamp(selected, 0, roster.Count - 1)];
        }
    }

    void BeginPick(bool add)
    {
        if (pickerOpen)
            return;
        adding = add || roster.Count == 0;
        managerOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        try
        {
            pickerOpen = hp_begin_pick() == 1;
            if (!pickerOpen)
                message = "Could not open the macOS chooser.";
        }
        catch (Exception)
        {
            message = "Local chooser requires macOS player or macOS Unity Editor.";
        }
    }

    Texture2D Decode(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
            throw new Exception("Choose PNG, JPG or JPEG.");
        var info = new FileInfo(path);
        if (!info.Exists || info.Length == 0 || info.Length > 20 * 1024 * 1024)
            throw new Exception("Choose a readable image under 20 MB.");
        int w,
            h,
            valid = hp_image_info(path, out w, out h);
        if (valid == -2)
            throw new Exception("Image limit: 8192 per side, 24 megapixels.");
        if (valid != 1)
            throw new Exception("That file is not a readable PNG or JPEG.");
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path), true))
                throw new Exception("Image decoding failed.");
            if (Mathf.Max(tex.width, tex.height) > 2048)
            {
                float ratio = 2048f / Mathf.Max(tex.width, tex.height);
                int tw = Mathf.Max(1, Mathf.RoundToInt(tex.width * ratio)),
                    th = Mathf.Max(1, Mathf.RoundToInt(tex.height * ratio));
                var rt = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32);
                var old = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var down = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                down.ReadPixels(new Rect(0, 0, tw, th), 0, 0);
                down.Apply(false, true);
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(tex);
                tex = down;
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }
        catch
        {
            Destroy(tex);
            throw;
        }
    }

    Texture2D Texture(Profile p)
    {
        if (p == null)
            return null;
        Texture2D t;
        if (textures.TryGetValue(p, out t))
            return t;
        try
        {
            t = Decode(p.path);
            textures[p] = t;
            return t;
        }
        catch
        {
            message = "A roster image is no longer readable. Choose a replacement.";
            return null;
        }
    }

    void TrimTextures()
    {
        var keep = new HashSet<Profile>();
        for (int i = 0; i < Mathf.Min(4, roster.Count); i++)
            keep.Add(roster[(selected + i) % roster.Count]);
        var remove = new List<Profile>();
        foreach (var kv in textures)
            if (!keep.Contains(kv.Key))
            {
                Destroy(kv.Value);
                remove.Add(kv.Key);
            }
        foreach (var p in remove)
            textures.Remove(p);
    }

    void Load(string path)
    {
        try
        {
            var tex = Decode(path);
            Profile p;
            if (adding || Active == null)
            {
                p = new Profile { name = "CREW " + (roster.Count + 1).ToString("D2"), path = path };
                roster.Add(p);
                selected = roster.Count - 1;
            }
            else
            {
                p = Active;
                Texture2D old;
                if (textures.TryGetValue(p, out old))
                {
                    Destroy(old);
                    textures.Remove(p);
                }
                p.path = path;
                p.zoom = 1;
                p.panX = p.panY = .5f;
                p.turns = 0;
            }
            p.width = tex.width;
            p.height = tex.height;
            textures[p] = tex;
            ApplySelection();
            message = "Photo loaded locally. Crop the actual helmet preview. Enter finishes.";
            previewOpen = true;
            Evidence("selected");
        }
        catch (Exception e)
        {
            message =
                e is IOException || e is UnauthorizedAccessException
                    ? "Could not read that file. Existing crew is unchanged."
                    : e.Message;
            Evidence("error");
        }
    }

    void SetMaterial(Material material, Profile p, Texture2D tex)
    {
        if (p == null || tex == null)
            return;
        float aspect = p.turns % 2 == 0
                ? (float)tex.width / tex.height
                : (float)tex.height / tex.width,
            target = .455f / .365f,
            w = aspect > target ? target / aspect : 1,
            h = aspect > target ? 1 : aspect / target;
        w /= p.zoom;
        h /= p.zoom;
        material.SetTexture("_MainTex", tex);
        material.SetVector("_Crop", new Vector4((1 - w) * p.panX, (1 - h) * p.panY, w, h));
        material.SetFloat("_Turns", p.turns);
    }

    void ApplySelection()
    {
        if (face == null)
            return;
        TrimTextures();
        var p = Active;
        var t = Texture(p);
        face.gameObject.SetActive(t != null);
        if (gleam != null)
            gleam.SetActive(t == null);
        if (t != null)
            SetMaterial(faceMaterial, p, t);
        else
            faceMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
    }

    public void BindCompanion(Transform root, int offset)
    {
        if (roster.Count <= offset)
        {
            var emptyFace = root.Find("Runtime-only helmet photo");
            if (emptyFace != null)
                emptyFace.gameObject.SetActive(false);
            var emptyVisor = root.Find("Visor gleam");
            if (emptyVisor != null)
                emptyVisor.gameObject.SetActive(true);
            root.name = "Surface crew companion " + offset;
            Material emptyMaterial;
            if (companionMaterials.TryGetValue(root, out emptyMaterial))
                emptyMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
            return;
        }
        var p = roster[(selected + offset) % roster.Count];
        root.name = p.name;
        var tex = Texture(p);
        var patch = root.Find("Runtime-only helmet photo");
        if (patch == null)
            patch = MakeFace(root);
        Material mat;
        if (!companionMaterials.TryGetValue(root, out mat))
        {
            mat = new Material(Shader.Find("Orbit/HelmetPhoto"));
            companionMaterials[root] = mat;
            patch.GetComponent<Renderer>().sharedMaterial = mat;
        }
        patch.gameObject.SetActive(tex != null);
        var g = root.Find("Visor gleam");
        if (g != null)
            g.gameObject.SetActive(tex == null);
        if (tex != null)
            SetMaterial(mat, p, tex);
    }

    void Remove()
    {
        if (Active == null)
            return;
        var p = Active;
        Texture2D old;
        if (textures.TryGetValue(p, out old))
        {
            Destroy(old);
            textures.Remove(p);
        }
        roster.RemoveAt(selected);
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, roster.Count - 1));
        ApplySelection();
        message = "Profile removed from memory. Other roster entries are retained.";
        Evidence("removed");
    }

    void Update()
    {
        if (!ready || AutomatedPlayback)
            return;
        if (pickerOpen)
        {
            int s = hp_pick_status();
            if (s == 2)
            {
                string path = Marshal.PtrToStringUTF8(hp_pick_path());
                hp_clear_result();
                pickerOpen = false;
                Load(path);
                Input.ResetInputAxes();
            }
            else if (s == 3)
            {
                hp_clear_result();
                pickerOpen = false;
                message = "Selection cancelled; roster and crops unchanged.";
                Evidence("cancel");
                Input.ResetInputAxes();
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.H) && !managerOpen)
        {
            managerOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (roster.Count == 0)
                BeginPick(true);
        }
        if (!managerOpen)
            return;
        bool naming = namingFocus;
        if (!naming)
        {
            if (Input.GetKeyDown(KeyCode.N))
                BeginPick(true);
            if (Input.GetKeyDown(KeyCode.C))
                BeginPick(false);
            if (
                roster.Count > 0
                && (Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.PageUp))
            )
            {
                selected =
                    (selected + (Input.GetKeyDown(KeyCode.PageDown) ? 1 : roster.Count - 1))
                    % roster.Count;
                scroll.y = selected * 45;
                ApplySelection();
                Evidence("selection");
            }
            for (int i = 0; i < Mathf.Min(9, roster.Count); i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                {
                    selected = i;
                    ApplySelection();
                    Evidence("selection");
                }
            var p = Active;
            if (p != null)
            {
                if (Input.GetKeyDown(KeyCode.Z))
                    p.zoom = Mathf.Min(3, p.zoom + .2f);
                if (Input.GetKeyDown(KeyCode.X))
                    p.zoom = Mathf.Max(1, p.zoom - .2f);
                if (Input.GetKeyDown(KeyCode.T))
                {
                    p.turns = (p.turns + 1) % 4;
                    Evidence("rotated");
                }
                if (Input.GetKeyDown(KeyCode.Alpha0))
                {
                    p.zoom = 1;
                    p.panX = p.panY = .5f;
                    p.turns = 0;
                    Evidence("crop-reset");
                }
                if (Input.GetKeyDown(KeyCode.LeftArrow))
                    p.panX = Mathf.Max(0, p.panX - .05f);
                if (Input.GetKeyDown(KeyCode.RightArrow))
                    p.panX = Mathf.Min(1, p.panX + .05f);
                if (Input.GetKeyDown(KeyCode.UpArrow))
                    p.panY = Mathf.Min(1, p.panY + .05f);
                if (Input.GetKeyDown(KeyCode.DownArrow))
                    p.panY = Mathf.Max(0, p.panY - .05f);
                if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete))
                    Remove();
                ApplySelection();
            }
        }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
        {
            managerOpen = false;
            clearFocus = true;
            Input.ResetInputAxes();
            Evidence("applied");
        }
    }

    void LateUpdate()
    {
        if (!ready)
            return;
        previewCam.enabled = managerOpen || (previewOpen && roster.Count > 0);
        previewCam.transform.position = astronaut.TransformPoint(new Vector3(0, .57f, -1.55f));
        previewCam.transform.LookAt(
            astronaut.TransformPoint(new Vector3(0, .49f, 0)),
            astronaut.up
        );
    }

    void Styles()
    {
        if (label != null)
            return;
        label = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            wordWrap = true,
            normal = { textColor = new Color(.84f, .91f, .95f) },
        };
        small = new GUIStyle(label) { fontSize = 13 };
        title = new GUIStyle(label) { fontSize = 28, fontStyle = FontStyle.Bold };
        button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
    }

    void Panel(Rect r)
    {
        GUI.color = new Color(.022f, .035f, .05f, .98f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    bool Button(Rect r, string text)
    {
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && !AutomatedPlayback;
        bool clicked = GUI.Button(r, text, button);
        GUI.enabled = enabled;
        return clicked;
    }

    void Text(Rect r, string s, GUIStyle style = null)
    {
        GUI.Label(r, s, style ?? label);
    }

    void OnGUI()
    {
        if (!ready)
            return;
        var game = GetComponent<DefenseGame>();
        if (game != null && game.CivilUIOpen)
            return;
        Styles();
        if (clearFocus)
        {
            GUI.FocusControl(null);
            clearFocus = false;
        }
        GUI.depth = -30;
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(Screen.width / 1600f, Screen.height / 1000f, 1)
        );
        if (!managerOpen)
        {
            if (game != null && game.VoyagerActive)
                return;
            if (Button(new Rect(42, 96, 245, 32), "H  /  CREW PORTRAITS  (" + roster.Count + ")"))
            {
                managerOpen = true;
                if (roster.Count == 0)
                    BeginPick(true);
            }
            if (previewOpen && roster.Count > 0)
            {
                Panel(new Rect(1300, 180, 255, 358));
                Text(new Rect(1313, 192, 228, 27), SelectedName, small);
                GUI.DrawTexture(
                    new Rect(1315, 226, 225, 270),
                    preview,
                    ScaleMode.ScaleToFit,
                    false
                );
                if (Button(new Rect(1315, 500, 225, 27), "Hide crew preview"))
                    previewOpen = false;
            }
            return;
        }
        Panel(new Rect(140, 155, 1320, 640));
        Text(new Rect(168, 175, 1000, 40), "CREW / LOCAL PORTRAITS", title);
        Text(new Rect(168, 221, 1190, 42), message, small);
        Rect list = new Rect(168, 275, 275, 410);
        scroll = GUI.BeginScrollView(
            list,
            scroll,
            new Rect(0, 0, 250, Mathf.Max(410, roster.Count * 45))
        );
        int start = Mathf.Max(0, (int)(scroll.y / 45)),
            end = Mathf.Min(roster.Count, start + 11);
        for (int i = start; i < end; i++)
        {
            if (
                Button(
                    new Rect(0, i * 45, 247, 39),
                    (i == selected ? "● " : "") + (i + 1) + "  " + roster[i].name
                )
            )
            {
                selected = i;
                ApplySelection();
                Evidence("selection");
            }
        }
        GUI.EndScrollView();
        GUI.DrawTexture(new Rect(470, 275, 345, 414), preview, ScaleMode.ScaleToFit, false);
        var p = Active;
        GUI.enabled = !pickerOpen;
        if (Button(new Rect(168, 705, 275, 40), "N / Add another crew photo"))
            BeginPick(true);
        if (p != null)
        {
            GUI.SetNextControlName("CrewName");
            p.name = GUI.TextField(new Rect(850, 280, 565, 32), p.name, 24);
            namingFocus = GUI.GetNameOfFocusedControl() == "CrewName";
            Text(new Rect(850, 329, 550, 30), "Zoom / crop");
            p.zoom = GUI.HorizontalSlider(new Rect(850, 365, 550, 25), p.zoom, 1, 3);
            Text(new Rect(850, 401, 550, 30), "Horizontal crop");
            p.panX = GUI.HorizontalSlider(new Rect(850, 437, 550, 25), p.panX, 0, 1);
            Text(new Rect(850, 473, 550, 30), "Vertical crop");
            p.panY = GUI.HorizontalSlider(new Rect(850, 509, 550, 25), p.panY, 0, 1);
            if (Button(new Rect(850, 553, 170, 40), "T / Rotate 90°"))
            {
                p.turns = (p.turns + 1) % 4;
                Evidence("rotated");
            }
            if (Button(new Rect(1038, 553, 170, 40), "C / Replace photo"))
                BeginPick(false);
            if (Button(new Rect(1226, 553, 175, 40), "Delete / Remove"))
                Remove();
            ApplySelection();
        }
        Text(
            new Rect(850, 615, 560, 68),
            "Extensible session roster • 4 crew active at a time\nOnly 4 image textures cached (2048px max); other images reload from their local files.",
            small
        );
        if (Button(new Rect(850, 705, 550, 40), "ENTER / Done — return to game"))
        {
            managerOpen = false;
            Input.ResetInputAxes();
            Evidence("applied");
        }
        Text(
            new Rect(168, 758, 1250, 25),
            "Z/X zoom • arrows crop • T rotate • 0 reset • 1–9 select • photos are visor textures, not reconstructed 3D faces • nothing uploaded/saved",
            small
        );
        GUI.enabled = true;
    }

    void Evidence(string step)
    {
        if (qa)
        {
            Debug.Log("CREW_QA " + step + " count=" + roster.Count + " selected=" + selected);
            StartCoroutine(Shot(step));
        }
    }

    IEnumerator Shot(string step)
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        string dir = Environment.GetEnvironmentVariable("BH_EVIDENCE");
        if (string.IsNullOrEmpty(dir))
            yield break;
        Directory.CreateDirectory(dir);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "crew-" + step + ".png"));
        File.WriteAllText(
            Path.Combine(dir, "crew-" + step + ".json"),
            "{\"event\":\""
                + step
                + "\",\"rosterCount\":"
                + roster.Count
                + ",\"selected\":"
                + selected
                + ",\"cachedTextures\":"
                + textures.Count
                + ",\"runtimeOnly\":true}"
        );
    }

    public Dictionary<string, bool> CheckLocalRoster(string fixtures)
    {
        var checks = new Dictionary<string, bool>();
        var first = roster[0];
        var second = roster[1];
        selected = 0;
        first.zoom = 1.8f;
        first.panX = .2f;
        first.turns = 1;
        ApplySelection();
        var crop = faceMaterial.GetVector("_Crop");
        checks["crop_updates_actual_visor_material"] =
            crop.z < .8f && faceMaterial.GetFloat("_Turns") == 1;
        selected = 1;
        ApplySelection();
        checks["selection_has_independent_crop"] =
            Active == second && second.zoom == 1 && faceMaterial.GetFloat("_Turns") == 0;
        selected = 0;
        ApplySelection();
        checks["reselection_preserves_crop"] = faceMaterial.GetVector("_Crop") == crop;
        int count = roster.Count;
        string path = first.path;
        var texture = faceMaterial.GetTexture("_MainTex");
        adding = false;
        Load(Path.Combine(fixtures, "corrupt.png"));
        checks["corrupt_replacement_preserves_profile"] =
            roster.Count == count
            && Active == first
            && first.path == path
            && faceMaterial.GetTexture("_MainTex") == texture;
        selected = roster.Count - 1;
        Remove();
        checks["remove_keeps_other_profiles"] = roster.Count == count - 1 && roster.Contains(first);
        bool bounded = true;
        for (int i = 0; i < roster.Count; i++)
        {
            selected = i;
            ApplySelection();
            bounded &= textures.Count <= 4;
        }
        checks["roster_selection_eviction_stays_bounded"] = bounded;
        adding = true;
        Load(Path.Combine(fixtures, "large-valid.png"));
        var large = Texture(Active);
        checks["large_valid_photo_downsamples"] =
            large != null && Mathf.Max(large.width, large.height) == 2048;
        Remove();
        selected = 0;
        ApplySelection();
        return checks;
    }

    void OnDestroy()
    {
        foreach (var t in textures.Values)
            Destroy(t);
        foreach (var m in companionMaterials.Values)
            Destroy(m);
        if (faceMaterial != null)
            Destroy(faceMaterial);
        if (previewCam != null)
            Destroy(previewCam.gameObject);
        if (preview != null)
        {
            preview.Release();
            Destroy(preview);
        }
        if (current == this)
            current = null;
    }
}
