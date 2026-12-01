using UnityEngine;
using UnityEngine.InputSystem;

namespace BalanceBall
{
    public sealed class WhiteboxGame : MonoBehaviour
    {
        private const int CameraObstructionMask = (1 << WhiteboxLevel.GroundLayer) | (1 << WhiteboxLevel.WallLayer);
        private const float CameraOrbitDegreesPerSecond = 100f;
        private static readonly Vector3 CubeCameraOffset = new(0f, 1.28f, -5.12f);
        private static readonly Vector3 TetrahedronCameraOffset = new(0f, 0.64f, -3.84f);

        [SerializeField] private WhiteboxLevel level;

        private readonly LevelProgress progress = new();
        private PolyhedronMover mover;
        private Camera followCamera;
        private Vector3 cameraOffset;
        private float cameraHeading;
        private float orbitYaw;
        private bool inConverter;
        private bool inCheckpoint;
        private bool inGoal;
        private bool enteredPassage;
        private bool menu;
        private Vector3 previousFoot;
        private int roll;
        private int turn;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle button;
        private Font uiFont;

        private void Awake()
        {

            mover = level.CreatePlayer();
            followCamera = Camera.main;
            followCamera.clearFlags = level.gameplayTest && !level.IsPracticeCourse
                ? CameraClearFlags.SolidColor
                : CameraClearFlags.Skybox;
            followCamera.backgroundColor = new Color32(29, 41, 57, 255);
            followCamera.fieldOfView = 47f;
            followCamera.farClipPlane = 120;
            Physics.SyncTransforms();
            Restart();
        }

        private void Restart()
        {
            progress.Restart(level.start.position, level.start.eulerAngles.y);
            level.GetComponentInChildren<LevelProps>()?.Restore();
            level.ResetKeysAndDoors();
            level.trapCourse?.RestartCourse();
            SetMenu(false);
            roll = turn = 0;
            Respawn();
            if (!level.IsPracticeCourse)
                level.Refresh(false, false);
        }

        private void Respawn()
        {
            level.player.ConsumeRespawnRequest();
            level.trapCourse?.RestoreRecurringFloors();
            progress.Respawn();
            mover.Place(progress.Checkpoint, progress.CheckpointHeading, progress.CurrentForm);
            orbitYaw = 0f;
            previousFoot = mover.Foot;
            inConverter = level.converter && level.converter.Contains(mover.Foot);
            inCheckpoint = !level.IsPracticeCourse && level.checkpoint.Contains(mover.Foot);
            inGoal = false;
            enteredPassage = false;
            Follow(1);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.rKey.wasPressedThisFrame)
                Restart();
            if (keyboard.escapeKey.wasPressedThisFrame)
                SetMenu(!menu);
            if (menu || progress.Complete)
                return;

            roll = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            turn = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
            int orbit = Axis(keyboard.qKey.isPressed, keyboard.eKey.isPressed);
            orbitYaw = Mathf.Repeat(orbitYaw + orbit * CameraOrbitDegreesPerSecond * Time.deltaTime, 360f);
            if (keyboard.cKey.wasPressedThisFrame)
            {
                orbitYaw = 0f;
                cameraHeading = mover.Heading;
            }
            if (keyboard.fKey.wasPressedThisFrame)
                SwitchForm();
        }

        private void FixedUpdate()
        {
            if (!menu && !progress.Complete)
                Advance(roll, turn, Time.fixedDeltaTime);
        }

        private void SetMenu(bool open)
        {
            menu = open;
            Time.timeScale = open ? 0f : 1f;
        }

        private void OnDestroy()
        {
            if (menu)
                Time.timeScale = 1f;
        }

        private void SwitchForm()
        {
            if (!inConverter)
                return;
            progress.ToggleForm(level.formTest);
            if (level.formTest)
                progress.SaveCheckpoint(level.start.position, level.start.eulerAngles.y);
            mover.ChangeForm(progress.CurrentForm);
        }

        private void Advance(int roll, int turn, float delta)
        {
            Vector3 previous = previousFoot;
            previousFoot = mover.Foot;
            mover.Step(roll, turn, delta);
            if (level.player.ConsumeRespawnRequest() || mover.Foot.y < -5f)
            {
                Respawn();
                return;
            }
            if (level.formTest)
                inConverter = level.converter.Contains(mover.Foot);
            if (level.IsPracticeCourse)
                return;
            if (mover.Foot.y < -0.1f)
            {
                enteredPassage = false;
                return;
            }

            inConverter = level.converter.Contains(mover.Foot);
            if (inConverter)
                progress.UnlockTetrahedron();

            bool atCheckpoint = level.checkpoint.Contains(mover.Foot);
            if (atCheckpoint && !inCheckpoint)
            {
                progress.SaveCheckpoint(level.checkpoint.respawnPoint.position, mover.Heading);
                level.Refresh(progress.DoorOpen, true);
            }
            inCheckpoint = atCheckpoint;

            if (!progress.DoorOpen && level.plate.Contains(mover.Foot))
            {
                progress.PressPlate();
                if (progress.DoorOpen)
                    level.Refresh(true, progress.Checkpoint == level.checkpoint.respawnPoint.position);
            }

            TrackPassage(previous);

            bool atGoal = level.goal.Contains(mover.Foot);
            if (atGoal && !inGoal)
                progress.EnterGoal();
            inGoal = atGoal;
        }

        private void TrackPassage(Vector3 previous)
        {
            Vector3 point = mover.Foot;
            if (progress.CurrentForm != Form.Tetrahedron || !level.passageInterior.Contains(point))
            {
                enteredPassage = false;
                return;
            }
            if (level.passageEntry.Contains(point) && !level.passageEntry.Contains(previous))
            {
                enteredPassage = Vector3.Dot(point - previous, level.passageEntry.transform.forward) > 0f;
            }
            if (enteredPassage && level.passageExit.Contains(point))
            {
                progress.CrossPassage();
                enteredPassage = false;
            }
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void LateUpdate()
        {
            mover.UpdatePointer();
            Follow(1f - Mathf.Exp(-8 * Time.unscaledDeltaTime));
        }

        private void Follow(float blend)
        {
            Vector3 targetOffset = progress.CurrentForm switch
            {
                Form.Tetrahedron => TetrahedronCameraOffset,
                Form.Dodecahedron => CubeCameraOffset * 1.4f,
                Form.Icosahedron => CubeCameraOffset * 2.2f,
                _ => CubeCameraOffset
            };
            Vector3 cameraAnchor = mover.Center;
            cameraHeading = Mathf.LerpAngle(cameraHeading, mover.Heading, blend);
            cameraOffset = Vector3.Lerp(cameraOffset, targetOffset, blend);

            Quaternion facing = Quaternion.Euler(0, cameraHeading + orbitYaw, 0);
            Vector3 offset = facing * cameraOffset;
            // Pull the camera in when walls or the terrain obscure the player.
            Vector3 direction = offset.normalized;
            if (Physics.SphereCast(cameraAnchor, 0.18f, direction, out RaycastHit hit,
                offset.magnitude, CameraObstructionMask, QueryTriggerInteraction.Ignore))
                offset = direction * Mathf.Max(0f, hit.distance - 0.05f);

            Vector3 position = cameraAnchor + offset;
            followCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-direction));
        }

        private string Hint()
        {
            if (level.formTest)
                return inConverter ? "F  循环切换 · 出生方向为前，右转试爬坡" :
                    "前方直道 · 右方陡坡 · 后方横沟 · 左方窄口";
            if (level.trapTest)
                return "前方戳刺 · 右方塌陷 · 后方摆锤 · 左方重现方块";
            if (level.keyDoorTest)
                return level.player.HasKey ? "钥匙 1/1 · 碰门消耗钥匙，掉落会保留" :
                    "钥匙 0/1 · 翻滚碰到金色方块即可拾取";
            if (inConverter)
                return "F  切换形态 · 旁边的平台可以记录检查点";
            if (inCheckpoint)
                return "检查点已记录 · " + FormName();
            if (inGoal)
                return "终点需要开启机关门，并以正四面体通过窄口";
            if (!progress.DoorOpen)
                return "沿桥进入庭院，用正六面体压下左侧琥珀色机关";
            if (!progress.TetrahedronUnlocked)
                return "机关门已开启 · 前往青色转换装置";
            if (!progress.ClearedPassage)
                return "以正四面体对准窄口，再沿直线翻滚通过";
            return "窄口已通过 · 前往绿色终点";
        }

        private string FormName() => progress.CurrentForm switch
        {
            Form.Cube => "正六面体",
            Form.Tetrahedron => "正四面体",
            Form.Octahedron => "正八面体",
            Form.Dodecahedron => "正十二面体",
            Form.Icosahedron => "正二十面体",
            _ => string.Empty
        };

        private void OnGUI()
        {
            if (mover == null)
                return;
            if (title == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 22);
                title = new GUIStyle(GUI.skin.label) { font = uiFont, fontSize = 23, fontStyle = FontStyle.Bold };
                text = new GUIStyle(GUI.skin.label) { font = uiFont, fontSize = 17 };
                button = new GUIStyle(GUI.skin.button) { font = uiFont, fontSize = 17 };
            }

            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 800f, Screen.height / 530f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Color previousColor = GUI.color;
            GUI.color = new Color(0.09f, 0.14f, 0.20f, 0.94f);
            GUI.DrawTexture(new Rect(16, 16, 474, 105), Texture2D.whiteTexture);
            GUI.color = Color.white;
            string sceneTitle = level.formTest ? "形态测试场" : level.trapTest ? "陷阱测试场" :
                level.keyDoorTest ? "钥匙与门测试场" : level.gameplayTest ? "玩法测试场" : "L-001 首关白盒";
            GUI.Label(new Rect(30, 23, 450, 32), sceneTitle + "   /   " + FormName(), title);
            GUI.Label(new Rect(30, 57, 450, 27), Hint(), text);
            GUI.Label(new Rect(30, 86, 450, 26), "W/S 翻滚   A/D 转向   Q/E 环视   C 回正   F 变形   Esc 菜单", text);
            if (menu || progress.Complete)
            {
                Rect panel = new Rect((width - 328) / 2, (height - 184) / 2, 328, 184);
                GUI.color = new Color(0.09f, 0.14f, 0.20f, 0.98f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(panel.x + 24, panel.y + 19, 280, 38),
                    progress.Complete ? "关卡完成" : "游戏暂停", title);
                if (GUI.Button(new Rect(panel.x + 24, panel.y + 66, 280, 42), "重新开始  [R]", button))
                    Restart();
                if (GUI.Button(new Rect(panel.x + 24, panel.y + 119, 280, 42),
                    progress.Complete ? "退出游戏" : "继续游戏  [Esc]", button))
                {
                    if (progress.Complete)
                        Application.Quit();
                    else
                        SetMenu(false);
                }
            }
            GUI.color = previousColor;
            GUI.matrix = previous;
        }
    }
}
