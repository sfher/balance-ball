using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBall.Editor
{
    public sealed class LevelCompilerWindow : EditorWindow
    {
        private const string Template = "Assets/Scenes/Templates/EmptyLevel.unity";
        private static readonly string[] Folders = { "Assets/Prefabs/LevelPieces", "Assets/Prefabs/Gameplay" };
        [SerializeField] private Vector3 cursor;
        [SerializeField] private float step = 1f;
        [SerializeField] private GameObject prefab;
        private Scene target;
        private bool placing;
        private Vector2 scroll;
        private GameObject[] catalog;
        private string[] labels;
        private string status;

        [MenuItem("Balance Ball/关卡编译器")]
        public static void Open() => GetWindow<LevelCompilerWindow>("关卡编译器");

        private void OnEnable()
        {
            target = SceneManager.GetActiveScene();
            SceneView.duringSceneGui += SceneGUI;
            EditorApplication.projectChanged += RefreshCatalog;
            Undo.undoRedoPerformed += Repaint;
            RefreshCatalog();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= SceneGUI;
            EditorApplication.projectChanged -= RefreshCatalog;
            Undo.undoRedoPerformed -= Repaint;
            SceneView.RepaintAll();
        }

        private void RefreshCatalog()
        {
            catalog = AssetDatabase.FindAssets("t:Prefab", Folders.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p => p).ToArray();
            labels = catalog.Select(p => (AssetDatabase.GetAssetPath(p).Contains("/LevelPieces/") ? "地形/" : "玩法/") + p.name).ToArray();
            if (!prefab) prefab = catalog.FirstOrDefault();
            Repaint();
        }

        private bool CanPlace => placing && target.IsValid() && target.isLoaded && target.path != Template &&
            prefab && !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null;

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null))
            {
                if (GUILayout.Button("从空白模板创建关卡…")) CreateLevel();
                if (GUILayout.Button("打开已有场景…"))
                {
                    string file = EditorUtility.OpenFilePanel("打开关卡", Application.dataPath, "unity");
                    string path = FileUtil.GetProjectRelativePath(file);
                    if (!string.IsNullOrEmpty(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        SelectScene(EditorSceneManager.OpenScene(path));
                }
                var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
                int selected = Array.IndexOf(scenes, target);
                int index = EditorGUILayout.Popup("目标场景", selected, scenes.Select(s => s.name + (s.isDirty ? " *" : "")).ToArray());
                if (index >= 0 && index != selected) SelectScene(scenes[index]);
                if (target.IsValid() && target.isLoaded && target.path != Template)
                {
                    EditorGUILayout.SelectableLabel(target.path, GUILayout.Height(19));
                    if (catalog.Length > 0)
                    {
                        int choice = EditorGUILayout.Popup("放置模板", Array.IndexOf(catalog, prefab), labels);
                        if (choice >= 0) prefab = catalog[choice];
                    }
                    cursor = EditorGUILayout.Vector3Field("放置光标（世界坐标）", cursor);
                    step = Mathf.Max(0.01f, EditorGUILayout.FloatField("移动步长", step));
                    placing = EditorGUILayout.Toggle("启用放置模式", placing);
                    EditorGUILayout.HelpBox("Scene 视图单击选点，WASD 水平移动，Q/E 下上移动，Enter 放置，Esc 退出。可拖动光标手柄。", MessageType.Info);
                    using (new EditorGUI.DisabledScope(!CanPlace))
                        if (GUILayout.Button("在光标处放置")) Place();
                    if (GUILayout.Button("选中出生点")) Selection.activeObject = FindLevel(target)?.start?.gameObject;
                    if (GUILayout.Button("检查关卡引用")) status = Validate(target);
                    if (GUILayout.Button("保存目标场景")) EditorSceneManager.SaveScene(target);
                }
                else EditorGUILayout.HelpBox("请选择工作场景或从模板创建副本。", MessageType.Info);
                if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            }
            EditorGUILayout.EndScrollView();
            if (GUI.changed) SceneView.RepaintAll();
        }

        private void CreateLevel()
        {
            string path = EditorUtility.SaveFilePanelInProject("创建关卡", "NewLevel", "unity", "选择新场景的位置", "Assets/Scenes");
            if (string.IsNullOrEmpty(path)) return;
            if (File.Exists(path)) { status = "目标文件已存在，请使用新文件名。"; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.CopyAsset(Template, path)) { status = "复制模板失败，请检查目标路径。"; return; }
            SelectScene(EditorSceneManager.OpenScene(path));
        }

        private void SelectScene(Scene scene)
        {
            target = scene;
            placing = false;
            status = null;
        }

        private void SceneGUI(SceneView view)
        {
            if (!CanPlace) return;
            Event e = Event.current;
            if (e.alt || e.control || e.command || e.shift || e.button == 1 || Tools.viewToolActive ||
                EditorGUIUtility.editingTextField) return;
            cursor = Handles.PositionHandle(cursor, Quaternion.identity);
            var bounds = new Bounds(Vector3.zero, Vector3.one * 0.2f);
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
            Handles.color = Color.cyan;
            Handles.DrawWireCube(cursor + bounds.center - prefab.transform.position, bounds.size);
            Handles.Label(cursor, prefab.name);
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(control);
            if (e.type == EventType.MouseDown && e.button == 0 && HandleUtility.nearestControl == control)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                var hits = Physics.RaycastAll(ray, Mathf.Infinity, ~0, QueryTriggerInteraction.Ignore);
                var hit = hits.Where(h => h.collider.gameObject.scene == target).OrderBy(h => h.distance).FirstOrDefault();
                if (hit.collider) cursor = hit.point;
                else if (new Plane(Vector3.up, cursor).Raycast(ray, out float t)) cursor = ray.GetPoint(t);
                e.Use();
            }
            if (e.type == EventType.KeyDown && focusedWindow == view && GUIUtility.hotControl == 0)
            {
                switch (e.keyCode)
                {
                    case KeyCode.W: cursor += Vector3.forward * step; break;
                    case KeyCode.S: cursor += Vector3.back * step; break;
                    case KeyCode.A: cursor += Vector3.left * step; break;
                    case KeyCode.D: cursor += Vector3.right * step; break;
                    case KeyCode.Q: cursor += Vector3.down * step; break;
                    case KeyCode.E: cursor += Vector3.up * step; break;
                    case KeyCode.Escape: placing = false; break;
                    case KeyCode.Return: Place(); break;
                    default: return;
                }
                e.Use();
            }
            if (GUI.changed || e.type == EventType.Used) { view.Repaint(); Repaint(); }
        }

        private static WhiteboxLevel FindLevel(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<WhiteboxLevel>(true)).FirstOrDefault();

        private void Place()
        {
            if (!CanPlace) return;
            var level = FindLevel(target);
            if (!level) { status = "目标场景缺少 WhiteboxLevel。"; return; }
            if (prefab.GetComponent<PolyhedronRig>() && level.player)
            { Selection.activeObject = level.player; status = "场景已有玩家，已选中该实例。"; return; }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target);
            Undo.RegisterCreatedObjectUndo(obj, "放置 " + prefab.name);
            bool trap = obj.GetComponentInChildren<SpikeTrap>() || obj.GetComponentInChildren<PendulumTrap>() ||
                obj.GetComponentInChildren<TrapFloor>() || obj.GetComponentInChildren<RecallBridge>();
            if (trap && !level.trapCourse)
            {
                var root = new GameObject("Traps");
                SceneManager.MoveGameObjectToScene(root, target);
                Undo.RegisterCreatedObjectUndo(root, "创建陷阱组");
                Undo.RecordObject(level, "关联陷阱组");
                level.trapCourse = Undo.AddComponent<TrapCourse>(root);
            }
            string groupName = AssetDatabase.GetAssetPath(prefab).Contains("/LevelPieces/") ? "Terrain" : "Gameplay";
            Transform parent = trap ? level.trapCourse.transform : target.GetRootGameObjects()
                .FirstOrDefault(root => root.name == groupName)?.transform;
            if (parent) Undo.SetTransformParent(obj.transform, parent, "放入关卡层级");
            Undo.RecordObject(obj.transform, "设置位置");
            obj.transform.position = cursor;
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            Undo.RecordObject(level, "关联关卡实例");
            Bind(level, obj);
            EditorUtility.SetDirty(level);
            EditorSceneManager.MarkSceneDirty(target);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = obj;
            status = "已放置 " + obj.name;
        }

        private static void Bind(WhiteboxLevel level, GameObject obj)
        {
            if (obj.TryGetComponent(out KeyPickup key))
                level.keys = (level.keys ?? Array.Empty<KeyPickup>()).Where(k => k).Append(key).ToArray();
            if (obj.TryGetComponent(out LockedDoor locked))
                level.lockedDoors = (level.lockedDoors ?? Array.Empty<LockedDoor>()).Where(d => d).Append(locked).ToArray();
            else if (!level.door && obj.TryGetComponent(out PermanentDoor door)) level.door = door;
            if (!level.player && obj.TryGetComponent(out PolyhedronRig player)) level.player = player;
            foreach (var zone in obj.GetComponentsInChildren<GameplayZone>())
            {
                switch (zone.name)
                {
                    case "PressurePlate" when !level.plate: level.plate = zone; break;
                    case "Checkpoint" when !level.checkpoint: level.checkpoint = zone; break;
                    case "Converter" when !level.converter: level.converter = zone; break;
                    case "Goal" when !level.goal: level.goal = zone; break;
                    case "Passage entry" when !level.passageEntry: level.passageEntry = zone; break;
                    case "Passage exit" when !level.passageExit: level.passageExit = zone; break;
                    case "Passage interior" when !level.passageInterior: level.passageInterior = zone; break;
                }
            }
        }

        private static string Validate(Scene scene)
        {
            var level = FindLevel(scene);
            if (!level) return "缺少 WhiteboxLevel";
            var issues = new List<string>();
            var refs = new SerializedObject(level);
            void Require(string field)
            {
                var component = refs.FindProperty(field).objectReferenceValue as Component;
                if (!component || component.gameObject.scene != scene) issues.Add("WhiteboxLevel / " + field);
            }
            foreach (var field in new[]{"start","player","headingIndicator"}) Require(field);
            if (level.formTest && (!level.converter || !level.player || !level.player.octahedron ||
                !level.player.dodecahedron || !level.player.icosahedron))
                issues.Add("形态测试场 / 转换装置与三种新增形态");
            if (!level.keyDoorTest && !level.trapTest && !level.formTest)
            {
                foreach (var field in new[]{"plate","converter","checkpoint","goal","door"}) Require(field);
                if (level.climbSeal || level.spanSeal || level.climbDoor || level.upperConverter)
                {
                    foreach (var field in new[]{"upperConverter","climbSeal","spanSeal","climbDoor"}) Require(field);
                    if (level.player && (!level.player.dodecahedron || !level.player.icosahedron))
                        issues.Add("高空遗迹 / 缺少正十二面体或正二十面体");
                }
                else
                    foreach (var field in new[]{"passageEntry","passageExit","passageInterior"}) Require(field);
            }
            var roots = scene.GetRootGameObjects();
            IEnumerable<T> Components<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true));
            if (!Components<Camera>().Any(c => c.CompareTag("MainCamera") && c.isActiveAndEnabled)) issues.Add("缺少启用的 MainCamera");
            if (!Components<WhiteboxGame>().Any(g => new SerializedObject(g).FindProperty("level").objectReferenceValue == level)) issues.Add("WhiteboxGame / level");
            foreach (var zone in Components<GameplayZone>())
                if (!zone.region || zone.region.gameObject.scene != scene || !zone.region.isTrigger) issues.Add(zone.name + " / region");
            if (level.checkpoint && !level.checkpoint.respawnPoint) issues.Add(level.checkpoint.name + " / respawnPoint");
            if (level.player && (!level.player.body || !level.player.cube || !level.player.tetrahedron))
                issues.Add(level.player.name + " / body、cube、tetrahedron");
            foreach (var panel in Components<PermanentDoor>())
                if (!panel.doorPanel || !panel.doorPanel.GetComponent<Collider>()) issues.Add(panel.name + " / doorPanel 或 Collider");
            if (level.keys != null && level.keys.Any(k => !k || k.gameObject.scene != scene)) issues.Add("WhiteboxLevel / keys 含无效引用");
            if (level.lockedDoors != null && level.lockedDoors.Any(d => !d || d.gameObject.scene != scene)) issues.Add("WhiteboxLevel / lockedDoors 含无效引用");
            foreach (var key in Components<KeyPickup>())
                if (level.keys == null || !level.keys.Contains(key)) issues.Add(key.name + " / keys");
            foreach (var door in Components<LockedDoor>())
                if (level.lockedDoors == null || !level.lockedDoors.Contains(door)) issues.Add(door.name + " / lockedDoors");
            foreach (var floor in Components<TrapFloor>())
                if (!level.trapCourse || !floor.transform.IsChildOf(level.trapCourse.transform)) issues.Add(floor.name + " / trapCourse");
            foreach (var bridge in Components<RecallBridge>())
                if (!level.trapCourse || !bridge.transform.IsChildOf(level.trapCourse.transform)) issues.Add(bridge.name + " / trapCourse");
            if (issues.Count > 0) Selection.activeObject = level;
            return issues.Count == 0 ? "关卡引用检查通过。" : string.Join("\n", issues);
        }
    }
}
