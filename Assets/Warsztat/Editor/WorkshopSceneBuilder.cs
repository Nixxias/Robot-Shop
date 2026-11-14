using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Game;
using Warsztat.Interaction;
using Warsztat.Machine;
using Warsztat.Player;
using Warsztat.Robot;

namespace Warsztat.EditorTools
{
    /// <summary>
    /// Menu: Warsztat → Zbuduj scenę warsztatu.
    /// Tworzy kompletną scenę gry „Zlecenie dla warsztatu R-1” z prymitywów i tekstur proceduralnych,
    /// podpina wszystkie skrypty i zapisuje ją jako Assets/Warsztat/Scenes/Warsztat.unity.
    ///
    /// Układ (metry, gracz startuje w (0,0,-0.8) patrząc w +Z):
    ///   ściana N (z=+3): regał, szyld, tablica zadań, maszyna, rury
    ///   ściana E (x=+3): taśmociąg z pojemnikiem, skrzynka elektryczna, włączniki, zegar
    ///   ściana W (x=-3): okno, perforowana tablica z narzędziami, skrzynki
    ///   środek: stół z szufladą i koszykiem, za stołem stacja robota
    /// </summary>
    public static class WorkshopSceneBuilder
    {
        const string RootDir = "Assets/Warsztat";
        const string MatDir = RootDir + "/Materials";
        const string TexDir = RootDir + "/Textures";
        const string PrefabDir = RootDir + "/Prefabs";
        const string SceneDir = RootDir + "/Scenes";
        const string ScenePath = SceneDir + "/Warsztat.unity";

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        // obiekty potrzebne do połączeń między systemami
        static readonly List<Light> GroupLights = new List<Light>();
        static readonly List<Renderer> GroupBulbs = new List<Renderer>();
        static WallSwitch _lightSwitch, _fanSwitch;
        static RadioController _radio;
        static ItemTray _tray;
        static FuseBox _fuseBox;
        static MachineButton _button;
        static readonly List<WanderPoint> Wander = new List<WanderPoint>();

        [MenuItem("Warsztat/Zbuduj scenę warsztatu", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Warsztat VR",
                    "Brakuje zasobów TextMeshPro.\n\nWybierz: Window → TextMeshPro → Import TMP Essential Resources, " +
                    "a potem uruchom ponownie: Warsztat → Zbuduj scenę warsztatu.", "OK");
                return;
            }

            GroupLights.Clear(); GroupBulbs.Clear(); Wander.Clear();
            _lightSwitch = _fanSwitch = null; _radio = null; _tray = null; _fuseBox = null; _button = null;

            foreach (var d in new[] { RootDir, MatDir, TexDir, PrefabDir, SceneDir }) EnsureFolder(d);
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var productPrefab = BuildProductPrefab();
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.29f, 0.27f);

            var world = new GameObject("Warsztat").transform;
            BuildRoom(world);
            BuildWindowAndPegboard(world);
            BuildCeiling(world);
            BuildTable(world);
            BuildShelves(world);
            BuildCrates(world);
            BuildDecor(world);
            var machine = BuildMachine(world, productPrefab);
            BuildConveyor(world, machine);
            BuildEastWall(world);
            var lights = BuildLightGroup(world);
            var robot = BuildRobot(world, machine, lights);
            BuildGame(world, robot, machine, lights);
            BuildPlayers();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Selection.activeGameObject = robot.gameObject;
            Debug.Log("[Warsztat] Scena zbudowana i zapisana: " + ScenePath + ". Naciśnij Play.");
        }

        // ───────────────────────── materiały ─────────────────────────

        static void CreateMaterials()
        {
            Mats.Clear();
            var concrete = TextureFactory.Concrete(TexDir);
            var brick = TextureFactory.Brick(TexDir);
            var wood = TextureFactory.Wood(TexDir);
            var peg = TextureFactory.Pegboard(TexDir);
            var belt = TextureFactory.Belt(TexDir);
            var hazard = TextureFactory.Hazard(TexDir);
            var sky = TextureFactory.Sky(TexDir);
            var metal = TextureFactory.Metal(TexDir);

            Mat("Podloga", Color.white, 0.25f, 0f, false, concrete, new Vector2(6, 6));
            Mat("Sciana", Color.white, 0.1f, 0f, false, brick, new Vector2(6, 3));
            Mat("Sufit", new Color(0.82f, 0.80f, 0.76f), 0.1f);
            Mat("Drewno", Color.white, 0.3f, 0f, false, wood, Vector2.one);
            Mat("DrewnoJasne", new Color(1.15f, 1.1f, 1.05f), 0.25f, 0f, false, wood, new Vector2(0.5f, 0.5f));
            Mat("DrewnoCiemne", new Color(0.55f, 0.5f, 0.45f), 0.3f, 0f, false, wood, Vector2.one);
            Mat("Perforowana", Color.white, 0.15f, 0f, false, peg, new Vector2(3, 2));
            Mat("Tasma", Color.white, 0.3f, 0f, false, belt, new Vector2(1, 4));
            Mat("Ostrzezenie", Color.white, 0.3f, 0f, false, hazard, new Vector2(4, 3));
            Mat("Niebo", Color.white, 0f, 0f, true, sky, Vector2.one);
            Mat("Metal", Color.white, 0.65f, 0.8f, false, metal, Vector2.one);
            Mat("MetalCiemny", new Color(0.22f, 0.23f, 0.25f), 0.5f, 0.7f);
            Mat("Maszyna", new Color(0.18f, 0.48f, 0.45f), 0.45f, 0.3f);
            Mat("Czerwony", new Color(0.85f, 0.12f, 0.10f), 0.5f);
            Mat("Zolty", new Color(0.95f, 0.75f, 0.15f), 0.4f);
            Mat("Niebieski", new Color(0.15f, 0.35f, 0.80f), 0.4f);
            Mat("Koszyk", new Color(0.15f, 0.55f, 1.00f), 0.4f, 0f, true);
            Mat("Zielony", new Color(0.20f, 0.55f, 0.25f), 0.4f);
            Mat("Bialy", new Color(0.92f, 0.92f, 0.92f), 0.3f);
            Mat("Czarny", new Color(0.05f, 0.05f, 0.06f), 0.3f);
            Mat("Plama", new Color(0.10f, 0.10f, 0.11f), 0.8f);
            Mat("Robot", new Color(0.78f, 0.82f, 0.88f), 0.6f, 0.6f);
            Mat("RobotCiemny", new Color(0.20f, 0.22f, 0.26f), 0.5f, 0.5f);
            Mat("RobotOczy", new Color(0.20f, 0.90f, 1.00f), 0.8f, 0f, true);
            Mat("RobotAkcent", new Color(1.00f, 0.55f, 0.10f), 0.6f, 0f, true);
            Mat("Stacja", new Color(0.10f, 0.80f, 1.00f), 0.5f, 0f, true);
            Mat("Lampka", new Color(0.85f, 0.10f, 0.10f), 0.8f, 0f, true);
            Mat("Zarowka", new Color(1.00f, 0.92f, 0.70f), 0.5f, 0f, true);
            Mat("Znacznik", GameColor.GoalMarker.ToUnityColor(), 0.5f, 0f, true);
            Mat("Tablica", new Color(0.08f, 0.12f, 0.10f), 0.2f);
            Mat("Dymek", new Color(0.97f, 0.97f, 0.95f), 0.1f);
            AssetDatabase.SaveAssets();
        }

        static Material Mat(string name, Color c, float smoothness, float metallic = 0f, bool emissive = false,
                            Texture2D tex = null, Vector2? tiling = null)
        {
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");

            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = shader;

            m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = tiling ?? Vector2.one;
            }
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", tex != null ? Color.white * 0.9f : c * 1.5f);
                if (tex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        static Material M(string name) => Mats[name];

        // ───────────────────────── pomocnicze ─────────────────────────

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                               string mat, Vector3? euler = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = M(mat);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Deco(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                               string mat, Vector3? euler = null) => Prim(type, name, parent, pos, scale, mat, euler, false);

        /// <summary>Zamienia collider walca (kapsułę) na prostopadłościan dopasowany do kształtu.</summary>
        static void Boxify(GameObject go)
        {
            var old = go.GetComponent<Collider>();
            if (old != null) Object.DestroyImmediate(old);
            go.AddComponent<BoxCollider>();
        }

        static Transform Empty(string name, Transform parent, Vector3 pos, Vector3? euler = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            return t;
        }

        static GrabbableItem MakeGrabbable(GameObject go, string displayName, float mass, bool requestable = false)
        {
            var item = go.AddComponent<GrabbableItem>(); // dodaje też Rigidbody i XRGrabInteractable
            item.displayName = displayName;
            item.robotCanRequest = requestable;
            go.GetComponent<Rigidbody>().mass = mass;
            go.AddComponent<HoverHighlight>();
            return item;
        }

        static void SetPropMesh(GameObject go, WorkshopPropMesh.Shape shape, string material)
        {
            go.AddComponent<WorkshopPropMesh>().SetShape(shape);
            go.GetComponent<MeshRenderer>().sharedMaterial = M(material);
        }

        static void AddBox(GameObject go, Vector3 size, Vector3 center = default)
        {
            var collider = go.AddComponent<BoxCollider>();
            collider.size = size;
            collider.center = center;
        }

        static TextMeshPro Label(string text, Transform parent, Vector3 pos, float size, Color color,
                                 Vector3? euler = null, float width = 0.6f)
        {
            var go = new GameObject("Napis " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(width, size * 0.2f + 0.05f);
            return tmp;
        }

        static Light AddLight(string name, Transform parent, Vector3 pos, LightType type, float intensity, float range,
                              Color color, Vector3? euler = null, bool shadows = false, float spotAngle = 60f)
        {
            var l = Empty(name, parent, pos, euler).gameObject.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.range = range;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (type == LightType.Spot) l.spotAngle = spotAngle;
            return l;
        }

        // ───────────────────────── pomieszczenie ─────────────────────────

        static void BuildRoom(Transform world)
        {
            var room = Empty("Pomieszczenie", world, Vector3.zero);
            Prim(PrimitiveType.Cube, "Podłoga", room, new Vector3(0, -0.05f, 0), new Vector3(6, 0.1f, 6), "Podloga");
            Prim(PrimitiveType.Cube, "Sufit", room, new Vector3(0, 3.05f, 0), new Vector3(6, 0.1f, 6), "Sufit");
            Prim(PrimitiveType.Cube, "Ściana N", room, new Vector3(0, 1.5f, 3.05f), new Vector3(6.2f, 3, 0.1f), "Sciana");
            Prim(PrimitiveType.Cube, "Ściana S", room, new Vector3(0, 1.5f, -3.05f), new Vector3(6.2f, 3, 0.1f), "Sciana");
            Prim(PrimitiveType.Cube, "Ściana E", room, new Vector3(3.05f, 1.5f, 0), new Vector3(0.1f, 3, 6.2f), "Sciana");
            Prim(PrimitiveType.Cube, "Ściana W", room, new Vector3(-3.05f, 1.5f, 0), new Vector3(0.1f, 3, 6.2f), "Sciana");

            // listwy przypodłogowe
            Deco(PrimitiveType.Cube, "Listwa N", room, new Vector3(0, 0.06f, 2.99f), new Vector3(6, 0.12f, 0.02f), "DrewnoCiemne");
            Deco(PrimitiveType.Cube, "Listwa S", room, new Vector3(0, 0.06f, -2.99f), new Vector3(6, 0.12f, 0.02f), "DrewnoCiemne");
            Deco(PrimitiveType.Cube, "Listwa E", room, new Vector3(2.99f, 0.06f, 0), new Vector3(0.02f, 0.12f, 6), "DrewnoCiemne");
            Deco(PrimitiveType.Cube, "Listwa W", room, new Vector3(-2.99f, 0.06f, 0), new Vector3(0.02f, 0.12f, 6), "DrewnoCiemne");

            // drzwi (dekoracja) na ścianie S
            var door = Empty("Drzwi", room, new Vector3(-1.6f, 0, -2.99f));
            Deco(PrimitiveType.Cube, "Skrzydło", door, new Vector3(0, 1.05f, 0.005f), new Vector3(0.9f, 2.1f, 0.03f), "DrewnoCiemne");
            Deco(PrimitiveType.Sphere, "Klamka", door, new Vector3(0.33f, 1.0f, 0.03f), Vector3.one * 0.05f, "Metal");
            Label("WYJŚCIE", door, new Vector3(0, 2.25f, 0.03f), 1.2f, new Color(0.3f, 1f, 0.4f), new Vector3(0, 180, 0));
        }

        static void BuildWindowAndPegboard(Transform world)
        {
            // okno na ścianie W, zwrócone do środka (+X)
            var win = Empty("Okno", world, new Vector3(-2.99f, 1.6f, 1.6f), new Vector3(0, -90, 0));
            Deco(PrimitiveType.Quad, "Widok", win, new Vector3(0, 0, 0.005f), new Vector3(1.1f, 0.85f, 1), "Niebo");
            Deco(PrimitiveType.Cube, "Rama G", win, new Vector3(0, 0.45f, -0.02f), new Vector3(1.22f, 0.06f, 0.06f), "Bialy");
            Deco(PrimitiveType.Cube, "Rama D", win, new Vector3(0, -0.45f, -0.02f), new Vector3(1.22f, 0.06f, 0.06f), "Bialy");
            Deco(PrimitiveType.Cube, "Rama L", win, new Vector3(-0.58f, 0, -0.02f), new Vector3(0.06f, 0.9f, 0.06f), "Bialy");
            Deco(PrimitiveType.Cube, "Rama P", win, new Vector3(0.58f, 0, -0.02f), new Vector3(0.06f, 0.9f, 0.06f), "Bialy");
            Deco(PrimitiveType.Cube, "Szprosa pion", win, new Vector3(0, 0, -0.015f), new Vector3(0.03f, 0.85f, 0.03f), "Bialy");
            Deco(PrimitiveType.Cube, "Szprosa poziom", win, new Vector3(0, 0, -0.015f), new Vector3(1.1f, 0.03f, 0.03f), "Bialy");
            Deco(PrimitiveType.Cube, "Parapet", win, new Vector3(0, -0.49f, -0.08f), new Vector3(1.3f, 0.04f, 0.16f), "Bialy");
            Deco(PrimitiveType.Cylinder, "Doniczka", win, new Vector3(0.35f, -0.41f, -0.08f), new Vector3(0.1f, 0.06f, 0.1f), "Czerwony");
            Deco(PrimitiveType.Sphere, "Roślina", win, new Vector3(0.35f, -0.3f, -0.08f), new Vector3(0.16f, 0.14f, 0.16f), "Zielony");
            AddLight("Światło z okna", world, new Vector3(-2.7f, 2.3f, 1.6f), LightType.Spot, 1.4f, 6f,
                     new Color(0.75f, 0.85f, 1f), new Vector3(40, 90, 0), true, 70f);

            // perforowana tablica z narzędziami na ścianie W
            var peg = Empty("Tablica narzędziowa", world, new Vector3(-2.985f, 1.45f, -0.6f), new Vector3(0, -90, 0));
            Deco(PrimitiveType.Cube, "Płyta", peg, Vector3.zero, new Vector3(1.4f, 0.9f, 0.02f), "Perforowana");
            Deco(PrimitiveType.Cube, "Piła – brzeszczot", peg, new Vector3(-0.45f, 0.15f, -0.02f), new Vector3(0.38f, 0.1f, 0.005f), "Metal");
            Deco(PrimitiveType.Cube, "Piła – rączka", peg, new Vector3(-0.22f, 0.15f, -0.025f), new Vector3(0.1f, 0.12f, 0.02f), "Czerwony");
            Deco(PrimitiveType.Cube, "Klucz duży", peg, new Vector3(0.05f, 0.1f, -0.02f), new Vector3(0.03f, 0.3f, 0.01f), "Metal");
            Deco(PrimitiveType.Cube, "Klucz średni", peg, new Vector3(0.12f, 0.12f, -0.02f), new Vector3(0.025f, 0.25f, 0.01f), "Metal");
            Deco(PrimitiveType.Cube, "Klucz mały", peg, new Vector3(0.18f, 0.14f, -0.02f), new Vector3(0.02f, 0.2f, 0.01f), "Metal");
            Deco(PrimitiveType.Cube, "Kombinerki A", peg, new Vector3(0.36f, 0.1f, -0.02f), new Vector3(0.025f, 0.24f, 0.01f), "Niebieski", new Vector3(0, 0, 10));
            Deco(PrimitiveType.Cube, "Kombinerki B", peg, new Vector3(0.40f, 0.1f, -0.02f), new Vector3(0.025f, 0.24f, 0.01f), "Niebieski", new Vector3(0, 0, -10));
            for (int i = 0; i < 4; i++)
                Deco(PrimitiveType.Cylinder, "Śrubokręt na tablicy", peg, new Vector3(-0.5f + i * 0.08f, -0.22f, -0.025f),
                     new Vector3(0.025f, 0.08f, 0.025f), i % 2 == 0 ? "Zolty" : "Czerwony");
            Deco(PrimitiveType.Cylinder, "Taśma miernicza", peg, new Vector3(0.1f, -0.25f, -0.03f), new Vector3(0.09f, 0.02f, 0.09f), "Zolty", new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cube, "Poziomica", peg, new Vector3(0.4f, -0.25f, -0.02f), new Vector3(0.35f, 0.04f, 0.02f), "Zolty");
        }

        static void BuildCeiling(Transform world)
        {
            var c = Empty("Instalacje sufitowe", world, Vector3.zero);
            Deco(PrimitiveType.Cylinder, "Rura 1", c, new Vector3(0, 2.8f, 2.86f), new Vector3(0.08f, 3f, 0.08f), "Metal", new Vector3(0, 0, 90));
            Deco(PrimitiveType.Cylinder, "Rura 2", c, new Vector3(0, 2.9f, 2.72f), new Vector3(0.05f, 3f, 0.05f), "Czerwony", new Vector3(0, 0, 90));
            Deco(PrimitiveType.Cylinder, "Rura pionowa", c, new Vector3(2.86f, 1.4f, 2.86f), new Vector3(0.08f, 1.4f, 0.08f), "Metal");
            Deco(PrimitiveType.Sphere, "Kolano", c, new Vector3(2.86f, 2.8f, 2.86f), Vector3.one * 0.1f, "Metal");
            Deco(PrimitiveType.Cube, "Zawór", c, new Vector3(2.86f, 1.2f, 2.8f), new Vector3(0.12f, 0.06f, 0.06f), "Czerwony");
            for (int i = 0; i < 5; i++)
                Deco(PrimitiveType.Cube, "Uchwyt rury", c, new Vector3(-2.4f + i * 1.2f, 2.95f, 2.8f), new Vector3(0.03f, 0.12f, 0.2f), "MetalCiemny");

            Pendant(c, "Lampa nad stołem", new Vector3(-0.2f, 0, 0.9f), 2.2f, true, LightType.Spot, 2.2f);
            Pendant(c, "Lampa nad maszyną", new Vector3(1.6f, 0, 1.9f), 1.8f, false, LightType.Spot, 1.8f);
            Pendant(c, "Lampa główna", new Vector3(0.4f, 0, -0.6f), 2.3f, false, LightType.Point, 1.3f);

            // wentylator sufitowy
            var fan = Empty("Wentylator", c, new Vector3(-1.2f, 0, -1.2f));
            Deco(PrimitiveType.Cylinder, "Pręt", fan, new Vector3(0, 2.88f, 0), new Vector3(0.03f, 0.12f, 0.03f), "MetalCiemny");
            Deco(PrimitiveType.Cylinder, "Silnik", fan, new Vector3(0, 2.73f, 0), new Vector3(0.18f, 0.05f, 0.18f), "MetalCiemny");
            var rotor = Empty("Wirnik", fan, new Vector3(0, 2.69f, 0));
            for (int i = 0; i < 4; i++)
            {
                var arm = Empty("Ramię " + (i + 1), rotor, Vector3.zero, new Vector3(0, i * 90f, 0));
                Deco(PrimitiveType.Cube, "Łopata", arm, new Vector3(0.32f, 0, 0), new Vector3(0.5f, 0.01f, 0.12f), "Drewno", new Vector3(8, 0, 0));
            }
            var fc = fan.gameObject.AddComponent<FanController>();
            fc.rotor = rotor;
            _fanController = fc;
        }

        static FanController _fanController;

        static void Pendant(Transform parent, string name, Vector3 xz, float bulbY, bool shadows, LightType type, float intensity)
        {
            var p = Empty(name, parent, xz);
            float cordLen = 3f - bulbY - 0.1f;
            Deco(PrimitiveType.Cylinder, "Przewód", p, new Vector3(0, 3f - cordLen / 2f, 0), new Vector3(0.01f, cordLen / 2f, 0.01f), "Czarny");
            Deco(PrimitiveType.Cylinder, "Klosz", p, new Vector3(0, bulbY + 0.07f, 0), new Vector3(0.35f, 0.05f, 0.35f), "MetalCiemny");
            var bulb = Deco(PrimitiveType.Sphere, "Żarówka", p, new Vector3(0, bulbY, 0), Vector3.one * 0.1f, "Zarowka");
            GroupBulbs.Add(bulb.GetComponent<Renderer>());
            var l = type == LightType.Spot
                ? AddLight("Światło", p, new Vector3(0, bulbY - 0.02f, 0), LightType.Spot, intensity, 4.5f, new Color(1f, 0.92f, 0.78f), new Vector3(90, 0, 0), shadows, 85f)
                : AddLight("Światło", p, new Vector3(0, bulbY - 0.02f, 0), LightType.Point, intensity, 7f, new Color(1f, 0.94f, 0.82f), null, shadows);
            GroupLights.Add(l);
        }

        // ───────────────────────── stół, szuflada, koszyk, narzędzia ─────────────────────────

        static void BuildTable(Transform world)
        {
            var table = Empty("Stół roboczy", world, new Vector3(-0.2f, 0, 0.9f));
            Prim(PrimitiveType.Cube, "Blat", table, new Vector3(0, 0.82f, 0), new Vector3(1.6f, 0.06f, 0.8f), "Drewno");
            foreach (var p in new[] { new Vector2(-0.74f, -0.34f), new Vector2(0.74f, -0.34f), new Vector2(-0.74f, 0.34f), new Vector2(0.74f, 0.34f) })
                Prim(PrimitiveType.Cube, "Noga", table, new Vector3(p.x, 0.4f, p.y), new Vector3(0.06f, 0.8f, 0.06f), "MetalCiemny");
            Prim(PrimitiveType.Cube, "Półka dolna", table, new Vector3(-0.35f, 0.15f, 0), new Vector3(0.75f, 0.03f, 0.7f), "DrewnoCiemne");
            Prim(PrimitiveType.Cube, "Imadło", table, new Vector3(-0.72f, 0.9f, -0.3f), new Vector3(0.1f, 0.1f, 0.12f), "Niebieski");

            // szafka z szufladą (prawa strona stołu)
            var cab = Empty("Szafka", table, new Vector3(0.3f, 0, 0));
            Prim(PrimitiveType.Cube, "Bok L", cab, new Vector3(-0.255f, 0.675f, 0), new Vector3(0.02f, 0.23f, 0.76f), "DrewnoCiemne");
            Prim(PrimitiveType.Cube, "Bok P", cab, new Vector3(0.255f, 0.675f, 0), new Vector3(0.02f, 0.23f, 0.76f), "DrewnoCiemne");
            Prim(PrimitiveType.Cube, "Dno", cab, new Vector3(0, 0.565f, 0), new Vector3(0.53f, 0.01f, 0.76f), "DrewnoCiemne");
            Prim(PrimitiveType.Cube, "Tył", cab, new Vector3(0, 0.675f, 0.375f), new Vector3(0.53f, 0.23f, 0.01f), "DrewnoCiemne");

            var drawer = Empty("Szuflada", table, new Vector3(0.3f, 0.64f, 0));
            Prim(PrimitiveType.Cube, "Dno szuflady", drawer, new Vector3(0, -0.05f, 0), new Vector3(0.44f, 0.01f, 0.7f), "DrewnoJasne");
            Prim(PrimitiveType.Cube, "Ścianka L", drawer, new Vector3(-0.215f, 0, 0), new Vector3(0.01f, 0.1f, 0.7f), "DrewnoJasne");
            Prim(PrimitiveType.Cube, "Ścianka P", drawer, new Vector3(0.215f, 0, 0), new Vector3(0.01f, 0.1f, 0.7f), "DrewnoJasne");
            Prim(PrimitiveType.Cube, "Ścianka tył", drawer, new Vector3(0, 0, 0.345f), new Vector3(0.44f, 0.1f, 0.01f), "DrewnoJasne");
            Prim(PrimitiveType.Cube, "Front", drawer, new Vector3(0, 0, -0.36f), new Vector3(0.48f, 0.15f, 0.02f), "DrewnoCiemne");
            Prim(PrimitiveType.Cube, "Uchwyt", drawer, new Vector3(0, 0, -0.385f), new Vector3(0.16f, 0.025f, 0.03f), "Metal");
            drawer.gameObject.AddComponent<Drawer>(); // dodaje XRSimpleInteractable i Rigidbody
            drawer.gameObject.AddComponent<HoverHighlight>();
            Label("SZUFLADA", drawer, new Vector3(0, 0.045f, -0.372f), 0.28f, Color.white);

            // koszyk dla robota
            var tray = Empty("Koszyk dla robota", world, new Vector3(-0.75f, 0.85f, 1.12f));
            Prim(PrimitiveType.Cube, "Dno", tray, new Vector3(0, 0.005f, 0), new Vector3(0.3f, 0.01f, 0.3f), "Koszyk");
            Prim(PrimitiveType.Cube, "Brzeg P", tray, new Vector3(0, 0.03f, -0.145f), new Vector3(0.3f, 0.05f, 0.01f), "Koszyk");
            Prim(PrimitiveType.Cube, "Brzeg T", tray, new Vector3(0, 0.03f, 0.145f), new Vector3(0.3f, 0.05f, 0.01f), "Koszyk");
            Prim(PrimitiveType.Cube, "Brzeg L", tray, new Vector3(-0.145f, 0.03f, 0), new Vector3(0.01f, 0.05f, 0.3f), "Koszyk");
            Prim(PrimitiveType.Cube, "Brzeg R", tray, new Vector3(0.145f, 0.03f, 0), new Vector3(0.01f, 0.05f, 0.3f), "Koszyk");
            _tray = tray.gameObject.AddComponent<ItemTray>();
            Label("KOSZYK DLA R-1", tray, new Vector3(0, 0.07f, -0.16f), 0.3f, new Color(0.5f, 0.85f, 1f));

            var items = Empty("Narzędzia i części", world, Vector3.zero);

            var wrench = Empty("Klucz", items, new Vector3(-0.45f, 0.863f, 0.75f)).gameObject;
            SetPropMesh(wrench, WorkshopPropMesh.Shape.Wrench, "Metal");
            AddBox(wrench, new Vector3(0.225f, 0.02f, 0.032f), new Vector3(-0.0075f, 0f, 0f));
            AddBox(wrench, new Vector3(0.052f, 0.02f, 0.019f), new Vector3(0.119f, 0f, -0.025f));
            AddBox(wrench, new Vector3(0.052f, 0.02f, 0.019f), new Vector3(0.119f, 0f, 0.025f));
            MakeGrabbable(wrench, "Klucz", 0.4f, true);

            var hammer = Empty("Młotek", items, new Vector3(-0.1f, 0.876f, 0.68f)).gameObject;
            Prim(PrimitiveType.Cylinder, "Trzonek", hammer.transform, Vector3.zero, new Vector3(0.025f, 0.12f, 0.025f), "DrewnoJasne", new Vector3(0, 0, 90));
            Prim(PrimitiveType.Cube, "Obuch", hammer.transform, new Vector3(0.12f, 0, 0), new Vector3(0.05f, 0.05f, 0.12f), "MetalCiemny");
            MakeGrabbable(hammer, "Młotek", 0.8f, true);

            var driver = Empty("Śrubokręt", items, new Vector3(0.25f, 0.866f, 0.72f)).gameObject;
            Prim(PrimitiveType.Cylinder, "Rękojeść", driver.transform, Vector3.zero, new Vector3(0.03f, 0.05f, 0.03f), "Zolty", new Vector3(0, 0, 90));
            Prim(PrimitiveType.Cylinder, "Grot", driver.transform, new Vector3(0.12f, 0, 0), new Vector3(0.008f, 0.07f, 0.008f), "Metal", new Vector3(0, 0, 90));
            MakeGrabbable(driver, "Śrubokręt", 0.2f);

            for (int i = 0; i < 3; i++)
            {
                var bolt = Prim(PrimitiveType.Cylinder, "Śrubka " + (i + 1), items,
                    new Vector3(0.3f + 0.06f * i, 0.876f, 1.05f), new Vector3(0.012f, 0.025f, 0.012f), "Metal");
                Deco(PrimitiveType.Cylinder, "Łeb", bolt.transform, new Vector3(0, 1f, 0), new Vector3(2f, 0.15f, 2f), "Metal");
                MakeGrabbable(bolt, "Śrubka", 0.02f, true);
            }
            for (int i = 0; i < 2; i++)
            {
                var nut = Empty("Nakrętka " + (i + 1), items,
                    new Vector3(0.5f + 0.05f * i, 0.858f, 1.15f)).gameObject;
                SetPropMesh(nut, WorkshopPropMesh.Shape.Nut, "MetalCiemny");
                AddBox(nut, new Vector3(0.03f, 0.012f, 0.026f));
                MakeGrabbable(nut, "Nakrętka", 0.015f);
            }

            var gear = Empty("Zębatka", items, new Vector3(-0.25f, 0.862f, 1.1f));
            Deco(PrimitiveType.Cylinder, "Tarcza", gear, Vector3.zero, new Vector3(0.09f, 0.01f, 0.09f), "Zolty");
            Deco(PrimitiveType.Cylinder, "Piasta", gear, Vector3.up * 0.009f, new Vector3(0.033f, 0.004f, 0.033f), "MetalCiemny");
            const int toothCount = 10;
            for (int i = 0; i < toothCount; i++)
            {
                float angle = i * 360f / toothCount;
                Vector3 position = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 0.049f;
                Deco(PrimitiveType.Cube, "Ząb", gear, position, new Vector3(0.017f, 0.018f, 0.024f),
                    "Zolty", new Vector3(0f, angle, 0f));
            }
            gear.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.12f, 0.02f, 0.12f);
            MakeGrabbable(gear.gameObject, "Zębatka", 0.3f, true);

            var battery = Prim(PrimitiveType.Cube, "Bateria", items, new Vector3(0.05f, 0.896f, 1.12f), new Vector3(0.05f, 0.09f, 0.05f), "Niebieski");
            Deco(PrimitiveType.Cylinder, "Biegun", battery.transform, new Vector3(0, 0.55f, 0), new Vector3(0.3f, 0.06f, 0.3f), "Metal");
            MakeGrabbable(battery, "Bateria", 0.15f, true);

            // w szufladzie: bezpiecznik (potrzebny przy awarii) i taśma izolacyjna
            var fuse = Prim(PrimitiveType.Cylinder, "Bezpiecznik", items, new Vector3(0.02f, 0.627f, 0.72f), new Vector3(0.03f, 0.03f, 0.03f), "Bialy");
            Deco(PrimitiveType.Cylinder, "Styk G", fuse.transform, new Vector3(0, 0.9f, 0), new Vector3(1.05f, 0.15f, 1.05f), "Metal");
            Deco(PrimitiveType.Cylinder, "Styk D", fuse.transform, new Vector3(0, -0.9f, 0), new Vector3(1.05f, 0.15f, 1.05f), "Metal");
            Boxify(fuse);
            MakeGrabbable(fuse, "Bezpiecznik", 0.05f);

            var tape = Empty("Taśma izolacyjna", items, new Vector3(0.2f, 0.608f, 0.72f)).gameObject;
            SetPropMesh(tape, WorkshopPropMesh.Shape.Tape, "Czarny");
            var core = Empty("Kartonowa tuleja", tape.transform, Vector3.zero).gameObject;
            SetPropMesh(core, WorkshopPropMesh.Shape.TapeCore, "Bialy");
            AddBox(tape, new Vector3(0.068f, 0.025f, 0.068f));
            MakeGrabbable(tape, "Taśma izolacyjna", 0.05f, true);
        }

        static void BuildShelves(Transform world)
        {
            var shelf = Empty("Regał", world, new Vector3(-1.3f, 0, 2.75f));
            Prim(PrimitiveType.Cube, "Bok L", shelf, new Vector3(-0.8f, 0.9f, 0), new Vector3(0.04f, 1.8f, 0.4f), "Metal");
            Prim(PrimitiveType.Cube, "Bok P", shelf, new Vector3(0.8f, 0.9f, 0), new Vector3(0.04f, 1.8f, 0.4f), "Metal");
            foreach (float y in new[] { 0.4f, 0.9f, 1.4f })
                Prim(PrimitiveType.Cube, "Półka", shelf, new Vector3(0, y, 0), new Vector3(1.6f, 0.03f, 0.4f), "MetalCiemny");

            var items = Empty("Rzeczy na regale", world, Vector3.zero);
            string[] boxMats = { "Czerwony", "Niebieski", "Zolty" };
            for (int i = 0; i < 3; i++)
            {
                var box = Prim(PrimitiveType.Cube, "Pudełko z częściami " + (i + 1), items,
                    new Vector3(-1.8f + 0.5f * i, 0.985f, 2.72f), Vector3.one * 0.14f, boxMats[i]);
                MakeGrabbable(box, "Pudełko z częściami", 0.5f);
            }
            for (int i = 0; i < 2; i++)
            {
                var can = Prim(PrimitiveType.Cylinder, "Puszka z olejem " + (i + 1), items,
                    new Vector3(-1.85f + 0.5f * i, 1.475f, 2.72f), new Vector3(0.08f, 0.06f, 0.08f), "Czerwony");
                Boxify(can);
                Deco(PrimitiveType.Cylinder, "Górny rant", can.transform, Vector3.up * 0.96f,
                    new Vector3(1.04f, 0.04f, 1.04f), "Metal");
                Deco(PrimitiveType.Cylinder, "Dolny rant", can.transform, Vector3.down * 0.96f,
                    new Vector3(1.04f, 0.04f, 1.04f), "Metal");
                Deco(PrimitiveType.Cylinder, "Korek", can.transform, new Vector3(0.16f, 1.08f, 0f),
                    new Vector3(0.30f, 0.08f, 0.30f), "Czarny");
                Deco(PrimitiveType.Cylinder, "Biała etykieta", can.transform, Vector3.zero,
                    new Vector3(1.015f, 0.52f, 1.015f), "Bialy");
                for (int side = 0; side < 2; side++)
                {
                    float angle = side * 180f;
                    Vector3 position = Quaternion.Euler(0f, angle, 0f) * Vector3.back * 0.512f;
                    Label("OLEJ", can.transform, position, 3.7f, Color.black,
                        new Vector3(0f, angle, 0f), 1.1f);
                }
                MakeGrabbable(can, "Puszka z olejem", 0.35f, true);
            }
            var motor = Prim(PrimitiveType.Cube, "Silniczek", items, new Vector3(-1.0f, 0.465f, 2.72f), new Vector3(0.12f, 0.1f, 0.1f), "MetalCiemny");
            Deco(PrimitiveType.Cylinder, "Wałek", motor.transform, new Vector3(0.6f, 0, 0), new Vector3(0.15f, 0.25f, 0.15f), "Metal", new Vector3(0, 0, 90));
            MakeGrabbable(motor, "Silniczek", 0.7f, true);

            // radio
            var radio = Empty("Radio", world, new Vector3(-0.75f, 1.505f, 2.72f));
            var col = radio.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.3f, 0.18f, 0.12f);
            Deco(PrimitiveType.Cube, "Obudowa", radio, Vector3.zero, new Vector3(0.3f, 0.18f, 0.12f), "DrewnoJasne");
            var speaker = Deco(PrimitiveType.Cylinder, "Głośnik", radio, new Vector3(-0.06f, 0, -0.062f), new Vector3(0.11f, 0.01f, 0.11f), "Czarny", new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cylinder, "Gałka 1", radio, new Vector3(0.07f, -0.03f, -0.065f), new Vector3(0.035f, 0.01f, 0.035f), "Metal", new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cylinder, "Gałka 2", radio, new Vector3(0.11f, -0.03f, -0.065f), new Vector3(0.035f, 0.01f, 0.035f), "Metal", new Vector3(90, 0, 0));
            var ind = Deco(PrimitiveType.Sphere, "Dioda", radio, new Vector3(0.09f, 0.05f, -0.062f), Vector3.one * 0.02f, "Lampka");
            Deco(PrimitiveType.Cylinder, "Antena", radio, new Vector3(0.1f, 0.2f, 0.03f), new Vector3(0.006f, 0.12f, 0.006f), "Metal", new Vector3(0, 0, -20));
            _radio = radio.gameObject.AddComponent<RadioController>(); // dodaje XRSimpleInteractable
            _radio.speaker = speaker.transform;
            _radio.indicator = ind.GetComponent<Renderer>();
            radio.gameObject.AddComponent<HoverHighlight>();
            Label("RADIO", radio, new Vector3(0, 0.12f, -0.06f), 0.3f, Color.white);

            // szyld nad regałem
            Deco(PrimitiveType.Cube, "Szyld", world, new Vector3(-1.3f, 2.3f, 2.975f), new Vector3(1.5f, 0.32f, 0.03f), "DrewnoCiemne");
            Label("WARSZTAT R-1", world, new Vector3(-1.3f, 2.3f, 2.955f), 2.4f, new Color(1f, 0.6f, 0.15f), null, 1.45f);
        }

        static void BuildCrates(Transform world)
        {
            var crates = Empty("Skrzynki", world, Vector3.zero);
            Vector3[] pos = { new Vector3(-2.2f, 0, -0.3f), new Vector3(-2.2f, 0, 0.35f), new Vector3(-1.5f, 0, -1.1f) };
            for (int i = 0; i < pos.Length; i++)
            {
                var crate = Prim(PrimitiveType.Cube, "Skrzynka " + (i + 1), crates, pos[i] + Vector3.up * 0.25f,
                    Vector3.one * 0.5f, "DrewnoJasne", new Vector3(0, i * 17f, 0));
                Deco(PrimitiveType.Cube, "Listwa", crate.transform, new Vector3(0, 0.2f, 0), new Vector3(1.02f, 0.12f, 1.02f), "Drewno");
                Deco(PrimitiveType.Cube, "Listwa", crate.transform, new Vector3(0, -0.2f, 0), new Vector3(1.02f, 0.12f, 1.02f), "Drewno");
                MakeGrabbable(crate, "Skrzynka (przesuwanie)", 12f);
                crate.AddComponent<PushableCrate>();
            }
        }

        static void BuildDecor(Transform world)
        {
            var d = Empty("Dekoracje", world, Vector3.zero);

            // beczki w rogu SE
            Vector3[] barrels = { new Vector3(2.55f, 0, -2.5f), new Vector3(2.0f, 0, -2.6f), new Vector3(2.55f, 0, -1.9f) };
            string[] bmats = { "Niebieski", "Czerwony", "Niebieski" };
            for (int i = 0; i < barrels.Length; i++)
            {
                var b = Prim(PrimitiveType.Cylinder, "Beczka " + (i + 1), d, barrels[i] + Vector3.up * 0.45f, new Vector3(0.5f, 0.45f, 0.5f), bmats[i]);
                Deco(PrimitiveType.Cylinder, "Obręcz", b.transform, new Vector3(0, 0.6f, 0), new Vector3(1.03f, 0.03f, 1.03f), "MetalCiemny");
                Deco(PrimitiveType.Cylinder, "Obręcz", b.transform, new Vector3(0, -0.6f, 0), new Vector3(1.03f, 0.03f, 1.03f), "MetalCiemny");
            }
            Deco(PrimitiveType.Cylinder, "Plama oleju", d, new Vector3(2.1f, 0.002f, -2.0f), new Vector3(0.9f, 0.001f, 0.6f), "Plama");

            // wózek narzędziowy
            var cart = Empty("Wózek narzędziowy", d, new Vector3(-0.15f, 0, 2.6f));
            Prim(PrimitiveType.Cube, "Korpus", cart, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.7f, 0.4f), "Czerwony");
            for (int i = 0; i < 4; i++)
                Deco(PrimitiveType.Cube, "Linia szuflady", cart, new Vector3(0, 0.25f + i * 0.15f, -0.202f), new Vector3(0.56f, 0.01f, 0.005f), "Czarny");
            for (int i = 0; i < 4; i++)
                Deco(PrimitiveType.Cube, "Uchwyt", cart, new Vector3(0, 0.32f + i * 0.15f, -0.21f), new Vector3(0.18f, 0.015f, 0.015f), "Metal");
            foreach (var w in new[] { new Vector2(-0.25f, -0.15f), new Vector2(0.25f, -0.15f), new Vector2(-0.25f, 0.15f), new Vector2(0.25f, 0.15f) })
                Deco(PrimitiveType.Sphere, "Kółko", cart, new Vector3(w.x, 0.05f, w.y), Vector3.one * 0.1f, "Czarny");

            // pasy ostrzegawcze przy maszynie
            Deco(PrimitiveType.Cube, "Strefa maszyny", d, new Vector3(1.6f, 0.002f, 2.35f), new Vector3(1.4f, 0.004f, 1.0f), "Ostrzezenie");

            // kabel na podłodze (dekoracja)
            for (int i = 0; i < 6; i++)
                Deco(PrimitiveType.Cylinder, "Kabel", d, new Vector3(2.25f, 0.012f, 2.0f - i * 0.25f), new Vector3(0.02f, 0.13f, 0.02f), "Czarny",
                     new Vector3(90, i % 2 == 0 ? 8 : -8, 0));
        }

        // ───────────────────────── maszyna i taśmociąg ─────────────────────────

        static GameObject BuildProductPrefab()
        {
            var root = new GameObject("Mechanizm");
            Prim(PrimitiveType.Cube, "Podstawa", root.transform, Vector3.zero, new Vector3(0.12f, 0.05f, 0.12f), "Metal");
            var g = Prim(PrimitiveType.Cylinder, "Koło", root.transform, new Vector3(0, 0.032f, 0), new Vector3(0.1f, 0.008f, 0.1f), "Zolty");
            Boxify(g);
            Deco(PrimitiveType.Cylinder, "Oś", root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.02f, 0.02f, 0.02f), "Czarny");
            MakeGrabbable(root, "Mechanizm", 0.3f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Mechanizm.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static MachineController BuildMachine(Transform world, GameObject productPrefab)
        {
            var root = Empty("Maszyna", world, new Vector3(1.6f, 0, 2.4f));
            var body = Prim(PrimitiveType.Cube, "Korpus", root, new Vector3(0, 0.55f, 0), new Vector3(0.9f, 1.1f, 0.6f), "Maszyna");
            Prim(PrimitiveType.Cube, "Podstawa", root, new Vector3(0, 0.04f, 0), new Vector3(1.0f, 0.08f, 0.7f), "MetalCiemny");
            Deco(PrimitiveType.Cylinder, "Komin", root, new Vector3(-0.25f, 1.25f, 0.1f), new Vector3(0.12f, 0.15f, 0.12f), "MetalCiemny");
            Deco(PrimitiveType.Cube, "Panel", root, new Vector3(0.12f, 0.44f, -0.305f), new Vector3(0.56f, 0.23f, 0.01f), "MetalCiemny");
            Deco(PrimitiveType.Cube, "Wylot", root, new Vector3(0.7f, 0.95f, -0.15f), new Vector3(0.45f, 0.12f, 0.2f), "Metal");
            Deco(PrimitiveType.Cube, "Tabliczka", root, new Vector3(-0.2f, 0.25f, -0.305f), new Vector3(0.4f, 0.12f, 0.01f), "Zolty");
            Label("MECHANIZMATOR 3000", root, new Vector3(-0.2f, 0.25f, -0.312f), 0.3f, Color.black, null, 0.4f);

            var machine = root.gameObject.AddComponent<MachineController>();
            machine.shakeTarget = body.transform;
            machine.productPrefab = productPrefab;
            machine.productSpawn = Empty("Wyjście produktu", root, new Vector3(1.0f, 0.95f, -0.15f));

            var gears = new List<Transform>();
            var g1 = Empty("Zębatka duża", root, new Vector3(-0.2f, 0.8f, -0.33f), new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cylinder, "Tarcza", g1, Vector3.zero, new Vector3(0.3f, 0.02f, 0.3f), "Zolty");
            Deco(PrimitiveType.Cube, "Szprycha", g1, new Vector3(0, -0.025f, 0), new Vector3(0.28f, 0.01f, 0.04f), "MetalCiemny");
            Deco(PrimitiveType.Cube, "Szprycha", g1, new Vector3(0, -0.025f, 0), new Vector3(0.04f, 0.01f, 0.28f), "MetalCiemny");
            gears.Add(g1);
            var g2 = Empty("Zębatka mała", root, new Vector3(0.06f, 0.97f, -0.33f), new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cylinder, "Tarcza", g2, Vector3.zero, new Vector3(0.2f, 0.02f, 0.2f), "Metal");
            Deco(PrimitiveType.Cube, "Szprycha", g2, new Vector3(0, -0.025f, 0), new Vector3(0.18f, 0.01f, 0.03f), "MetalCiemny");
            gears.Add(g2);
            machine.rotatingParts = gears.ToArray();

            var lamp = Deco(PrimitiveType.Sphere, "Lampka", root, new Vector3(0.3f, 1.14f, -0.15f), Vector3.one * 0.08f, "Lampka");
            var light = AddLight("Światło lampki", lamp.transform, Vector3.zero, LightType.Point, 1.5f, 1.2f, Color.red);
            machine.statusLamp = lamp.GetComponent<Renderer>();
            machine.statusLight = light;
            machine.lookPoint = Empty("Punkt patrzenia", root, new Vector3(0, 0.8f, -0.3f));

            Deco(PrimitiveType.Cylinder, "Podstawa przycisku", root, new Vector3(0.25f, 0.45f, -0.315f), new Vector3(0.14f, 0.01f, 0.14f), "Bialy", new Vector3(90, 0, 0));
            var cap = Prim(PrimitiveType.Cylinder, "Przycisk START-STOP", root, new Vector3(0.25f, 0.45f, -0.335f), new Vector3(0.09f, 0.015f, 0.09f), "Czerwony", new Vector3(90, 0, 0));
            Boxify(cap);
            _button = cap.AddComponent<MachineButton>(); // dodaje XRSimpleInteractable
            _button.machine = machine;
            _button.pressDirectionLocal = Vector3.forward;
            cap.AddComponent<HoverHighlight>();
            Label("START / STOP", root, new Vector3(0.25f, 0.36f, -0.315f), 0.35f, Color.white);

            var dialRoot = Empty("Pokrętło mocy", root, new Vector3(0f, 0.45f, -0.31f), new Vector3(-90, 0, 0));
            var knob = Prim(PrimitiveType.Cylinder, "Gałka", dialRoot, new Vector3(0, 0.03f, 0), new Vector3(0.1f, 0.03f, 0.1f), "MetalCiemny");
            Boxify(knob);
            Deco(PrimitiveType.Cube, "Wskaźnik", dialRoot, new Vector3(0, 0.062f, 0.025f), new Vector3(0.012f, 0.006f, 0.05f), "Bialy");
            var dial = dialRoot.gameObject.AddComponent<MachineDial>(); // dodaje XRSimpleInteractable
            dial.machine = machine;
            dialRoot.gameObject.AddComponent<HoverHighlight>();
            Label("MOC (szybkość)", root, new Vector3(0f, 0.36f, -0.315f), 0.3f, Color.white);

            return machine;
        }

        static void BuildConveyor(Transform world, MachineController machine)
        {
            var conv = Empty("Taśmociąg", world, new Vector3(2.6f, 0, 1.55f));
            var belt = Prim(PrimitiveType.Cube, "Taśma", conv, new Vector3(0, 0.7f, 0), new Vector3(0.4f, 0.04f, 1.8f), "Tasma");
            var cb = belt.AddComponent<ConveyorBelt>();
            cb.directionLocal = Vector3.back;
            cb.beltRenderer = belt.GetComponent<Renderer>();
            cb.machine = machine;
            Prim(PrimitiveType.Cube, "Barierka L", conv, new Vector3(-0.215f, 0.74f, 0), new Vector3(0.03f, 0.08f, 1.8f), "Zolty");
            Prim(PrimitiveType.Cube, "Barierka P", conv, new Vector3(0.215f, 0.74f, 0), new Vector3(0.03f, 0.08f, 1.8f), "Zolty");
            foreach (var p in new[] { new Vector2(-0.17f, 0.8f), new Vector2(0.17f, 0.8f), new Vector2(-0.17f, -0.8f), new Vector2(0.17f, -0.8f) })
                Prim(PrimitiveType.Cube, "Noga", conv, new Vector3(p.x, 0.34f, p.y), new Vector3(0.04f, 0.68f, 0.04f), "MetalCiemny");
            Deco(PrimitiveType.Cylinder, "Wałek przód", conv, new Vector3(0, 0.7f, -0.9f), new Vector3(0.06f, 0.2f, 0.06f), "Metal", new Vector3(0, 0, 90));
            Deco(PrimitiveType.Cylinder, "Wałek tył", conv, new Vector3(0, 0.7f, 0.9f), new Vector3(0.06f, 0.2f, 0.06f), "Metal", new Vector3(0, 0, 90));

            var bin = Empty("Pojemnik na gotowe", world, new Vector3(2.6f, 0, 0.42f));
            Prim(PrimitiveType.Cube, "Dno", bin, new Vector3(0, 0.01f, 0), new Vector3(0.5f, 0.02f, 0.5f), "Zolty");
            Prim(PrimitiveType.Cube, "Ścianka 1", bin, new Vector3(0, 0.225f, 0.24f), new Vector3(0.5f, 0.45f, 0.02f), "Zolty");
            Prim(PrimitiveType.Cube, "Ścianka 2", bin, new Vector3(0, 0.225f, -0.24f), new Vector3(0.5f, 0.45f, 0.02f), "Zolty");
            Prim(PrimitiveType.Cube, "Ścianka 3", bin, new Vector3(0.24f, 0.225f, 0), new Vector3(0.02f, 0.45f, 0.5f), "Zolty");
            Prim(PrimitiveType.Cube, "Ścianka 4", bin, new Vector3(-0.24f, 0.225f, 0), new Vector3(0.02f, 0.45f, 0.5f), "Zolty");
            Label("GOTOWE", bin, new Vector3(-0.255f, 0.3f, 0), 0.6f, Color.black, new Vector3(0, 90, 0));
        }

        // ───────────────────────── ściana wschodnia: skrzynka, włączniki, zegar ─────────────────────────

        static void BuildEastWall(Transform world)
        {
            // skrzynka elektryczna (zwrócona do środka: obrót 90° => przód w stronę -X)
            var fb = Empty("Skrzynka elektryczna", world, new Vector3(2.985f, 1.45f, -0.15f), new Vector3(0, 90, 0));
            Prim(PrimitiveType.Cube, "Obudowa", fb, new Vector3(0, 0, -0.06f), new Vector3(0.4f, 0.5f, 0.12f), "Metal");
            var hinge = Empty("Zawias drzwiczek", fb, new Vector3(-0.2f, 0, -0.125f));
            Deco(PrimitiveType.Cube, "Drzwiczki", hinge, new Vector3(0.2f, 0, 0), new Vector3(0.4f, 0.5f, 0.015f), "MetalCiemny");
            Deco(PrimitiveType.Cube, "Znak", hinge, new Vector3(0.2f, 0.12f, -0.009f), new Vector3(0.12f, 0.12f, 0.002f), "Zolty", new Vector3(0, 0, 45));
            var ind = Deco(PrimitiveType.Sphere, "Kontrolka", fb, new Vector3(0.14f, 0.3f, -0.08f), Vector3.one * 0.04f, "Lampka");
            Label("PRĄD", fb, new Vector3(-0.02f, 0.31f, -0.08f), 0.4f, Color.white);
            _fuseBox = fb.gameObject.AddComponent<FuseBox>();
            _fuseBox.door = hinge;
            _fuseBox.indicator = ind.GetComponent<Renderer>();
            _fuseBox.fuseSlot = Empty("Gniazdo bezpiecznika", fb, new Vector3(0, -0.05f, -0.1f), new Vector3(90, 0, 0));
            _fuseBox.robotStandPoint = Empty("Stanowisko robota przy skrzynce", world, new Vector3(2.55f, 0, -0.15f));

            // panel włączników
            var panel = Empty("Włączniki", world, new Vector3(2.985f, 1.25f, -0.9f), new Vector3(0, 90, 0));
            Deco(PrimitiveType.Cube, "Płytka", panel, new Vector3(0, 0, -0.01f), new Vector3(0.34f, 0.18f, 0.02f), "Bialy");
            _lightSwitch = MakeSwitch(panel, "Włącznik światła", "ŚWIATŁO", -0.08f, true);
            _fanSwitch = MakeSwitch(panel, "Włącznik wentylatora", "WENTYLATOR", 0.08f, false);
            if (_fanController != null) _fanController.wallSwitch = _fanSwitch;

            // zegar
            var clock = Empty("Zegar", world, new Vector3(2.985f, 2.15f, -0.9f), new Vector3(0, 90, 0));
            Deco(PrimitiveType.Cylinder, "Obręcz", clock, new Vector3(0, 0, 0.004f), new Vector3(0.46f, 0.008f, 0.46f), "Czarny", new Vector3(90, 0, 0));
            Deco(PrimitiveType.Cylinder, "Tarcza", clock, new Vector3(0, 0, -0.004f), new Vector3(0.42f, 0.006f, 0.42f), "Bialy", new Vector3(90, 0, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Deco(PrimitiveType.Cube, "Kreska", clock, new Vector3(Mathf.Sin(a) * 0.18f, Mathf.Cos(a) * 0.18f, -0.012f),
                     new Vector3(0.012f, i % 3 == 0 ? 0.04f : 0.025f, 0.004f), "Czarny", new Vector3(0, 0, -i * 30f));
            }
            var wc = clock.gameObject.AddComponent<WallClock>();
            wc.hourHand = ClockHand(clock, "Wskazówka godzinowa", 0.11f, 0.018f, -0.016f, "Czarny");
            wc.minuteHand = ClockHand(clock, "Wskazówka minutowa", 0.16f, 0.012f, -0.02f, "Czarny");
            wc.secondHand = ClockHand(clock, "Wskazówka sekundowa", 0.17f, 0.005f, -0.024f, "Czerwony");
            Deco(PrimitiveType.Sphere, "Oś", clock, new Vector3(0, 0, -0.026f), Vector3.one * 0.02f, "Czarny");
        }

        static WallSwitch MakeSwitch(Transform panel, string name, string label, float x, bool on)
        {
            var root = Empty(name, panel, new Vector3(x, 0, -0.025f));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.12f, 0.14f, 0.05f);
            Deco(PrimitiveType.Cube, "Ramka", root, new Vector3(0, 0, 0.005f), new Vector3(0.07f, 0.1f, 0.01f), "Bialy");
            var lever = Empty("Dźwignia", root, Vector3.zero);
            Deco(PrimitiveType.Cube, "Klawisz", lever, new Vector3(0, 0.015f, -0.012f), new Vector3(0.03f, 0.05f, 0.02f), on ? "Zolty" : "Niebieski");
            var sw = root.gameObject.AddComponent<WallSwitch>(); // dodaje XRSimpleInteractable
            sw.label = label;
            sw.isOn = on;
            sw.lever = lever;
            root.gameObject.AddComponent<HoverHighlight>();
            Label(label, panel, new Vector3(x, 0.12f, -0.02f), 0.3f, Color.white, null, 0.2f);
            return sw;
        }

        static Transform ClockHand(Transform clock, string name, float length, float width, float z, string mat)
        {
            var pivot = Empty(name, clock, new Vector3(0, 0, z));
            Deco(PrimitiveType.Cube, "Wskazówka", pivot, new Vector3(0, length * 0.4f, 0), new Vector3(width, length, 0.004f), mat);
            return pivot;
        }

        static LightGroup BuildLightGroup(Transform world)
        {
            var lg = world.gameObject.AddComponent<LightGroup>();
            lg.wallSwitch = _lightSwitch;
            lg.lights = GroupLights.ToArray();
            lg.bulbs = GroupBulbs.ToArray();
            return lg;
        }

        // ───────────────────────── robot ─────────────────────────

        static RobotController BuildRobot(Transform world, MachineController machine, LightGroup lights)
        {
            // stacja robota (świecąca płyta)
            Deco(PrimitiveType.Cylinder, "Stacja robota", world, new Vector3(-0.75f, 0.003f, 1.75f), new Vector3(0.6f, 0.003f, 0.6f), "Stacja");

            var root = Empty("Robot R-1", world, new Vector3(-0.75f, 0, 1.75f), new Vector3(0, 180, 0));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.5f, 0);
            col.size = new Vector3(0.45f, 1.0f, 0.35f);
            var rb = root.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            root.gameObject.AddComponent<XRSimpleInteractable>(); // "zaczepienie" robota dłonią

            var legL = Empty("Noga L (pivot)", root, new Vector3(-0.09f, 0.32f, 0));
            Deco(PrimitiveType.Cube, "Udo", legL, new Vector3(0, -0.15f, 0), new Vector3(0.08f, 0.3f, 0.1f), "RobotCiemny");
            Deco(PrimitiveType.Cube, "Stopa", legL, new Vector3(0, -0.3f, 0.02f), new Vector3(0.1f, 0.04f, 0.15f), "Robot");
            var legR = Empty("Noga P (pivot)", root, new Vector3(0.09f, 0.32f, 0));
            Deco(PrimitiveType.Cube, "Udo", legR, new Vector3(0, -0.15f, 0), new Vector3(0.08f, 0.3f, 0.1f), "RobotCiemny");
            Deco(PrimitiveType.Cube, "Stopa", legR, new Vector3(0, -0.3f, 0.02f), new Vector3(0.1f, 0.04f, 0.15f), "Robot");

            var body = Empty("Tułów (pivot)", root, new Vector3(0, 0.32f, 0));
            Deco(PrimitiveType.Cube, "Korpus", body, new Vector3(0, 0.18f, 0), new Vector3(0.3f, 0.3f, 0.22f), "Robot");
            Deco(PrimitiveType.Cube, "Panel na piersi", body, new Vector3(0, 0.2f, 0.111f), new Vector3(0.12f, 0.08f, 0.01f), "RobotOczy");
            Label("R-1", body, new Vector3(0, 0.09f, 0.115f), 0.5f, new Color(1f, 0.55f, 0.1f), new Vector3(0, 180, 0), 0.2f);

            var armL = Empty("Ręka L (pivot)", body, new Vector3(-0.18f, 0.3f, 0));
            Deco(PrimitiveType.Cube, "Ramię", armL, new Vector3(0, -0.12f, 0), new Vector3(0.06f, 0.24f, 0.06f), "RobotCiemny");
            Deco(PrimitiveType.Sphere, "Dłoń", armL, new Vector3(0, -0.26f, 0), Vector3.one * 0.07f, "Robot");
            var armR = Empty("Ręka P (pivot)", body, new Vector3(0.18f, 0.3f, 0));
            Deco(PrimitiveType.Cube, "Ramię", armR, new Vector3(0, -0.12f, 0), new Vector3(0.06f, 0.24f, 0.06f), "RobotCiemny");
            Deco(PrimitiveType.Sphere, "Dłoń", armR, new Vector3(0, -0.26f, 0), Vector3.one * 0.07f, "Robot");
            var holder = Empty("Chwytak", armR, new Vector3(0, -0.3f, 0.03f));

            var head = Empty("Głowa (pivot)", body, new Vector3(0, 0.34f, 0));
            Deco(PrimitiveType.Cylinder, "Szyja", head, new Vector3(0, 0.02f, 0), new Vector3(0.06f, 0.03f, 0.06f), "RobotCiemny");
            Deco(PrimitiveType.Cube, "Czaszka", head, new Vector3(0, 0.13f, 0), new Vector3(0.26f, 0.18f, 0.2f), "Robot");
            var eyeL = Deco(PrimitiveType.Sphere, "Oko L", head, new Vector3(-0.06f, 0.14f, 0.1f), Vector3.one * 0.05f, "RobotOczy");
            var eyeR = Deco(PrimitiveType.Sphere, "Oko P", head, new Vector3(0.06f, 0.14f, 0.1f), Vector3.one * 0.05f, "RobotOczy");
            var antenna = Empty("Antena (pivot)", head, new Vector3(0, 0.22f, 0));
            Deco(PrimitiveType.Cylinder, "Pręt", antenna, new Vector3(0, 0.05f, 0), new Vector3(0.01f, 0.05f, 0.01f), "RobotCiemny");
            Deco(PrimitiveType.Sphere, "Kulka", antenna, new Vector3(0, 0.11f, 0), Vector3.one * 0.035f, "RobotAkcent");
            var flashlight = AddLight("Latarka", head, new Vector3(0, 0.14f, 0.12f), LightType.Spot, 3f, 6f,
                                      new Color(0.85f, 0.95f, 1f), new Vector3(10, 0, 0), false, 55f);

            // dymek z tekstem
            var bubble = Empty("Dymek", root, new Vector3(0, 1.42f, 0));
            var bg = Deco(PrimitiveType.Quad, "Tło dymka", bubble, new Vector3(0, 0, 0.005f), new Vector3(0.9f, 0.3f, 1), "Dymek");
            var textGo = new GameObject("Tekst dymka");
            textGo.transform.SetParent(bubble, false);
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.fontSize = 0.42f;
            tmp.color = new Color(0.1f, 0.1f, 0.12f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.9f, 0.5f);
            tmp.text = "...";
            var speech = root.gameObject.AddComponent<RobotSpeech>();
            speech.bubble = bubble;
            speech.text = tmp;
            speech.background = bg.transform;

            var look = head.gameObject.AddComponent<RobotHeadLook>();

            var controller = root.gameObject.AddComponent<RobotController>();
            controller.machine = machine;
            controller.headLook = look;
            controller.speech = speech;
            controller.tray = _tray;
            controller.trayPoint = Empty("Punkt przy koszyku", world, new Vector3(-0.75f, 0, 1.52f));
            controller.hand = holder;
            controller.flashlight = flashlight;
            controller.lights = lights;
            controller.radio = _radio;
            controller.fuseBox = _fuseBox;
            controller.workPoint = Empty("Punkt pracy robota", machine.transform, new Vector3(0, 0, -0.7f));
            var route = Empty("Trasa do skrzynki", world, Vector3.zero);
            controller.fuseRoute = new[]
            {
                Empty("Punkt 1", route, new Vector3(0.9f, 0, 1.6f)),
                Empty("Punkt 2", route, new Vector3(2.05f, 0, 0.9f)),
                Empty("Punkt 3", route, new Vector3(2.05f, 0, -0.15f)),
            };
            controller.wanderPoints = BuildWanderPoints(world);

            var anim = root.gameObject.AddComponent<RobotProceduralAnimator>();
            anim.robot = controller;
            anim.body = body;
            anim.leftArm = armL; anim.rightArm = armR;
            anim.leftLeg = legL; anim.rightLeg = legR;
            anim.antenna = antenna;
            anim.eyes = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };

            return controller;
        }

        static WanderPoint[] BuildWanderPoints(Transform world)
        {
            var parent = Empty("Punkty spacerów robota", world, Vector3.zero);
            WanderPoint P(string name, Vector3 pos, Vector3 lookAt, string label, string comment)
            {
                var t = Empty(name, parent, pos);
                var wp = t.gameObject.AddComponent<WanderPoint>();
                wp.label = label;
                wp.comment = comment;
                wp.lookAt = Empty("Cel spojrzenia", t, Vector3.zero);
                wp.lookAt.position = lookAt;
                return wp;
            }
            return new[]
            {
                P("Spacer – regał", new Vector3(-1.3f, 0, 2.05f), new Vector3(-1.3f, 1.1f, 2.75f), "regał", "Hmm, na tym regale przydałoby się posprzątać."),
                P("Spacer – okno", new Vector3(-2.25f, 0, 1.6f), new Vector3(-3f, 1.6f, 1.6f), "okno", "Ładna dziś pogoda za oknem."),
                P("Spacer – skrzynki", new Vector3(-2.2f, 0, 1.0f), new Vector3(-2.2f, 0.3f, 0.35f), "skrzynki", "Ciekawe, co jest w tych skrzynkach..."),
                P("Spacer – tablica", new Vector3(0.3f, 0, 2.0f), new Vector3(0.3f, 1.65f, 2.95f), "tablicę zadań", "Sprawdzam tablicę zadań. Jest godzina {czas}."),
                P("Spacer – taśmociąg", new Vector3(2.05f, 0, 1.4f), new Vector3(2.6f, 0.75f, 1.4f), "taśmociąg", "Taśmociąg działa bez zarzutu."),
            };
        }

        // ───────────────────────── gra: tablica zadań, znacznik, menedżer ─────────────────────────

        static void BuildGame(Transform world, RobotController robot, MachineController machine, LightGroup lights)
        {
            var board = Empty("Tablica zadań", world, new Vector3(0.3f, 1.68f, 2.975f));
            Deco(PrimitiveType.Cube, "Rama", board, Vector3.zero, new Vector3(1.32f, 1.02f, 0.03f), "DrewnoCiemne");
            Deco(PrimitiveType.Cube, "Tło", board, new Vector3(0, 0, -0.016f), new Vector3(1.24f, 0.94f, 0.005f), "Tablica");
            var textGo = new GameObject("Tekst tablicy");
            textGo.transform.SetParent(board, false);
            textGo.transform.localPosition = new Vector3(0, 0, -0.022f);
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(1.16f, 0.88f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.2f;
            tmp.fontSizeMax = 0.6f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.text = "ZLECENIE";

            var markerRoot = new GameObject("Znacznik celu");
            markerRoot.transform.SetParent(world, false);
            var visual = Empty("Strzałka", markerRoot.transform, Vector3.zero);
            SetPropMesh(visual.gameObject, WorkshopPropMesh.Shape.Arrow, "Znacznik");
            visual.gameObject.SetActive(false);
            var marker = markerRoot.AddComponent<ObjectiveMarker>();
            marker.visual = visual;

            var gm = new GameObject("Gra (GameManager)").AddComponent<GameManager>();
            gm.robot = robot;
            gm.machine = machine;
            gm.machineButton = _button;
            gm.lights = lights;
            gm.fuseBox = _fuseBox;
            gm.tray = _tray;
            gm.marker = marker;

            var gb = board.gameObject.AddComponent<GameBoard>();
            gb.game = gm;
            gb.robot = robot;
            gb.machine = machine;
            gb.text = tmp;
        }

        // ───────────────────────── gracz ─────────────────────────

        static void BuildPlayers()
        {
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            var desktop = new GameObject("Gracz (Desktop)");
            desktop.transform.position = new Vector3(0, 0, -0.8f);
            var camGo = new GameObject("Kamera");
            camGo.transform.SetParent(desktop.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            desktop.AddComponent<DesktopPlayerController>();

            GameObject xr = null;
            string guid = AssetDatabase.FindAssets("XR Origin (XR Rig) t:Prefab").FirstOrDefault();
            if (!string.IsNullOrEmpty(guid))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                xr = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                xr.transform.position = new Vector3(0, 0, -0.8f);
            }
            else
            {
                Debug.LogWarning("[Warsztat] Nie znaleziono prefabu „XR Origin (XR Rig)”. Zaimportuj: Package Manager → " +
                                 "XR Interaction Toolkit → Samples → Starter Assets i zbuduj scenę ponownie. " +
                                 "Na razie działa tryb Desktop.");
            }

            var selector = new GameObject("Tryb gracza").AddComponent<PlayerModeSelector>();
            selector.desktopRig = desktop;
            selector.xrRig = xr;
        }

        // ───────────────────────── projekt ─────────────────────────

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
