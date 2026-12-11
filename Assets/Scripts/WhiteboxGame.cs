using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BalanceBall
{
    public sealed class WhiteboxGame : MonoBehaviour
    {
        private const float CameraOrbitDegreesPerSecond = 100f;
        private const int CameraObstructionMask = (1 << WhiteboxLevel.GroundLayer) | (1 << WhiteboxLevel.WallLayer);
        private static readonly Vector3 CubeCameraOffset = new(0f, 1.28f, -5.12f);
        private static readonly Vector3 TetrahedronCameraOffset = new(0f, 0.64f, -3.84f);

        [SerializeField] private WhiteboxLevel level;

        private readonly LevelProgress progress = new();
        private PolyhedronMover mover;
        private Camera followCamera;
        private Vector3 cameraOffset;
        private float cameraHeading;
        private float orbitYaw;
        private float descentFraming;
        private bool inConverter;
        private GameplayZone occupiedCheckpoint;
        private GameplayZone activeCheckpoint;
        private bool inGoal;
        private bool enteredPassage;
        private bool menu;
        private Vector3 previousFoot;
        private int roll;
        private int turn;
        private bool launchRequested;
        private const float DefaultLaunchElevation = 45f;
        private const float LaunchElevationDegreesPerSecond = 60f;
        private float launchElevation;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle button;
        private Font uiFont;

        private void Awake()
        {

            mover = level.CreatePlayer();
            if (level.IsFootballTrial && level.headingIndicator)
                level.headingIndicator.gameObject.SetActive(false);
            followCamera = Camera.main;
            followCamera.clearFlags = level.gameplayTest && !level.IsPracticeCourse
                ? CameraClearFlags.SolidColor
                : CameraClearFlags.Skybox;
            followCamera.backgroundColor = new Color32(29, 41, 57, 255);
            followCamera.fieldOfView = 47f;
            followCamera.farClipPlane = level.spiralRuins ? 320f : 120f;
            Physics.SyncTransforms();
            Restart();
        }

        private void Restart()
        {
            progress.Restart(level.start.position, level.start.eulerAngles.y,
                level.IsFootballTrial ? Form.Football : Form.Cube);
            activeCheckpoint = null;
            launchElevation = DefaultLaunchElevation;
            level.GetComponentInChildren<LevelProps>()?.Restore();
            level.ResetKeysAndDoors();
            level.spiralRuins?.Restart();
            level.trapCourse?.RestartCourse();
            if (level.HasFormTrials)
                level.climbDoor.SetOpen(false);
            SetMenu(false);
            roll = turn = 0;
            Respawn();
            if (!level.IsPracticeCourse && !level.spiralRuins)
                level.Refresh(false, null);
            else if (level.SupportsFootball)
                level.RefreshCheckpoints(null);
        }

        private void Respawn()
        {
            level.player.ConsumeRespawnRequest();
            level.trapCourse?.RestoreRecurringFloors();
            level.spiralRuins?.ResetAttempt(progress.Checkpoint);
            progress.Respawn();
            mover.Place(progress.Checkpoint, progress.CheckpointHeading, progress.CurrentForm);
            orbitYaw = 0f;
            previousFoot = mover.Foot;
            inConverter = AtConverter();
            launchRequested = false;
            occupiedCheckpoint = !level.IsPracticeCourse || level.IsFootballTrial ? level.CheckpointAt(mover.Foot) : null;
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
            int qe = Axis(keyboard.qKey.isPressed, keyboard.eKey.isPressed);
            if (level.IsFootballTrial || level.spiralRuins && progress.CurrentForm == Form.Football)
                launchElevation = Mathf.Clamp(launchElevation - qe * LaunchElevationDegreesPerSecond * Time.deltaTime, 0f, 90f);
            else
                orbitYaw = Mathf.Repeat(orbitYaw + qe * CameraOrbitDegreesPerSecond * Time.deltaTime, 360f);
            if (keyboard.cKey.wasPressedThisFrame)
            {
                orbitYaw = 0f;
                cameraHeading = mover.Heading;
            }
            if (keyboard.fKey.wasPressedThisFrame)
                SwitchForm();
            if (level.SupportsFootball && keyboard.spaceKey.wasPressedThisFrame)
                launchRequested = true;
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
            if (level.spiralRuins)
            {
                GameplayZone zone = level.spiralRuins.ConverterAt(mover.Foot);
                if (!zone || !mover.IsSettled)
                    return;
                Form target = level.spiralRuins.TargetForm(zone);
                if (target == progress.CurrentForm)
                    return;
                progress.SelectForm(target);
            }
            else if (level.IsFootballTrial)
                progress.ToggleWireForm();
            else
                progress.ToggleForm(level.formTest, level.HasFormTrials);
            if (level.formTest)
                progress.SaveCheckpoint(level.start.position, level.start.eulerAngles.y);
            mover.ChangeForm(progress.CurrentForm);
        }

        private void Advance(int roll, int turn, float delta)
        {
            Vector3 previous = previousFoot;
            previousFoot = mover.Foot;
            if (level.spiralRuins && level.spiralRuins.IsDescending)
            {
                mover.Step(0, 0, delta);
                level.spiralRuins.GuideDescent(level.player.body, mover.Foot);
            }
            else
                mover.Step(roll, turn, delta);
            if (launchRequested)
            {
                launchRequested = false;
                mover.LaunchFootball(launchElevation);
            }
            if (level.player.ConsumeRespawnRequest() || (level.spiralRuins ?
                    level.spiralRuins.Fell(mover.Foot, progress.Checkpoint) : mover.Foot.y < -5f))
            {
                Respawn();
                return;
            }
            if (level.spiralRuins)
            {
                bool settled = mover.IsSettled;
                inConverter = settled && AtConverter();
                if (settled)
                    UpdateCheckpoint(level.CheckpointAt(mover.Foot));
                if (level.spiralRuins.Advance(progress.CurrentForm, previous, mover.Foot, settled,
                    level.goal.Contains(mover.Foot)))
                    progress.FinishPractice();
                return;
            }
            if (level.formTest)
                inConverter = level.converter.Contains(mover.Foot);
            if (level.IsFootballTrial)
            {
                inConverter = AtConverter() && mover.IsSettled;
                if (!mover.IsSettled)
                    return;
                UpdateCheckpoint(level.CheckpointAt(mover.Foot));
                if (level.goal.Contains(mover.Foot))
                    progress.FinishPractice();
                return;
            }
            if (level.IsPracticeCourse)
                return;
            if (mover.Foot.y < -0.1f)
            {
                enteredPassage = false;
                return;
            }

            inConverter = AtConverter();
            if (inConverter && !level.HasFormTrials)
                progress.UnlockTetrahedron();

            UpdateCheckpoint(level.CheckpointAt(mover.Foot));

            if (!progress.DoorOpen && level.plate.Contains(mover.Foot))
            {
                progress.PressPlate();
                if (progress.DoorOpen)
                    level.Refresh(true, activeCheckpoint);
            }

            if (level.HasFormTrials)
            {
                if (!progress.ClimbSealed && level.climbSeal.Contains(mover.Foot))
                {
                    progress.RecordClimb();
                    if (progress.ClimbSealed)
                        level.climbDoor.SetOpen(true);
                }
                if (level.spanSeal.Contains(mover.Foot))
                    progress.RecordSpan();
            }
            else
                TrackPassage(previous);

            bool atGoal = level.goal.Contains(mover.Foot);
            if (atGoal && !inGoal)
                progress.EnterGoal(level.HasFormTrials);
            inGoal = atGoal;
        }

        private void UpdateCheckpoint(GameplayZone atCheckpoint)
        {
            if (atCheckpoint && atCheckpoint != occupiedCheckpoint)
            {
                progress.SaveCheckpoint(atCheckpoint.respawnPoint.position, mover.Heading);
                activeCheckpoint = atCheckpoint;
                level.RefreshCheckpoints(activeCheckpoint);
            }
            occupiedCheckpoint = atCheckpoint;
        }

        private bool AtConverter() => (level.spiralRuins && level.spiralRuins.ConverterAt(mover.Foot)) ||
            (level.converter && level.converter.Contains(mover.Foot)) ||
            (level.upperConverter && level.upperConverter.Contains(mover.Foot));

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
            if (level.SupportsFootball)
            {
                bool ready = mover.CanLaunch && !progress.Complete;
                level.launchArrow.gameObject.SetActive(ready);
                if (ready)
                {
                    Quaternion aim = mover.LaunchRotation(launchElevation);
                    level.launchArrow.SetPositionAndRotation(mover.Center + aim * Vector3.forward * 0.85f, aim);
                }
            }
            if (!level.IsFootballTrial)
            {
                bool showPointer = !level.spiralRuins || progress.CurrentForm != Form.Football;
                if (showPointer)
                    mover.UpdatePointer();
                else if (level.headingIndicator)
                    level.headingIndicator.gameObject.SetActive(false);
            }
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
            Transform descent = level.returnDescent;
            float framingTarget = descent && (progress.ClearedPassage || progress.SpanSealed)
                ? Mathf.InverseLerp(6f, 3f, Vector3.Distance(mover.Foot, descent.position))
                : 0f;
            descentFraming = Mathf.Lerp(descentFraming, framingTarget, blend);

            Quaternion facing = Quaternion.Euler(0, cameraHeading + orbitYaw, 0);
            float orbitAngle = Mathf.Abs(Mathf.DeltaAngle(0f, orbitYaw));
            float viewAssist = descentFraming * (1f - Mathf.InverseLerp(0f, 25f, orbitAngle));
            Vector3 offset = facing * cameraOffset + Vector3.up * (1.65f * viewAssist);
            // Pull the camera in when walls or the terrain obscure the player.
            Vector3 direction = offset.normalized;
            if (Physics.SphereCast(cameraAnchor, 0.18f, direction, out RaycastHit hit,
                offset.magnitude, CameraObstructionMask, QueryTriggerInteraction.Ignore))
                offset = direction * Mathf.Max(0f, hit.distance - 0.05f);

            Vector3 position = cameraAnchor + offset;
            Vector3 lookDirection = -direction;
            if (descent && viewAssist > 0f)
            {
                Vector3 lookAt = Vector3.Lerp(cameraAnchor, descent.position + descent.forward * 1.5f, viewAssist * 0.65f);
                lookDirection = lookAt - position;
            }
            followCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookDirection));
        }

        private string Hint()
        {
            if (level.spiralRuins)
            {
                string key = $"钥匙 {(level.player.HasKey ? 1 : 0)}/1 · 遗物 {level.spiralRuins.RelicsCollected}/{level.spiralRuins.RelicCount}";
                if (level.spiralRuins.IsDescending)
                    return "沿滑梯自动下行 · " + key;
                if (mover.CanLaunch && level.spiralRuins.AtMazeJump(mover.Foot))
                    return $"仰角 {launchElevation:0}° · 对准对岸草皮，试试低角度发射";
                GameplayZone zone = level.spiralRuins.ConverterAt(mover.Foot);
                if (inConverter && zone && progress.CurrentForm != level.spiralRuins.TargetForm(zone))
                    return $"F 切换为{zone.name} · {key}";
                return progress.CurrentForm == Form.Football ?
                    $"仰角 {launchElevation:0}° · 草皮上空格发射 · {key}" : key;
            }
            if (level.IsFootballTrial)
            {
                if (level.converter)
                {
                    if (inConverter) return "F 切换足球 / 正二十面体 · 大形态可从双丝中间滚过";
                    if (mover.CanLaunch) return $"仰角 {launchElevation:0}° · 仅草皮可发射 · 试试飞到石台";
                    return "石台与钢丝仅可滚动 · 左侧单丝，右侧双丝";
                }
                if (!mover.CanLaunch)
                    return $"仰角 {launchElevation:0}° · 落地后可再次发射";
                string target = activeCheckpoint == level.checkpoint ? "朝北越过高墙 · 约 75°" :
                    activeCheckpoint ? "朝东钻过低梁 · 约 15°" : "朝北跨过长沟 · 约 45°";
                return $"仰角 {launchElevation:0}° · {target}";
            }
            if (level.formTest)
                return inConverter ? "F  循环切换 · 出生方向为前，右转试爬坡" :
                    "前方直道 · 右方陡坡 · 后方横沟 · 左方窄口";
            if (level.trapTest)
                return "前方戳刺 · 右方塌陷 · 后方摆锤 · 左方重现方块";
            if (level.keyDoorTest)
                return level.player.HasKey ? "钥匙 1/1 · 碰门消耗钥匙，掉落会保留" :
                    "钥匙 0/1 · 翻滚碰到金色方块即可拾取";
            if (level.HasFormTrials)
            {
                if (inConverter) return "F 切换 · 正六面体 → 正十二面体 → 正二十面体";
                if (!progress.DoorOpen) return "用正六面体踩下琥珀色踏板 · 地刺缩回时通行";
                if (!progress.ClimbSealed) return "在青色装置换成正十二面体 · 爬坡启动峰顶机关";
                if (!progress.SpanSealed) return "通过摆锤后换成正二十面体 · 跨过两道横沟";
                return descentFraming > 0.25f ? "沿绿色标记下坡 · 前往终点" : "两道横沟已通过 · 在平台右转走下坡";
            }
            if (inConverter)
                return "F  切换形态 · 旁边的平台可以记录检查点";
            if (occupiedCheckpoint)
                return "检查点已记录 · " + FormName();
            if (inGoal)
                return "终点需要开启机关门，并以正四面体通过窄口";
            if (!progress.DoorOpen)
                return "进入庭院，用正六面体压下琥珀色机关";
            if (!progress.TetrahedronUnlocked)
                return "机关门已开启 · 前往青色转换装置";
            if (!progress.ClearedPassage)
                return "以正四面体对准窄口，再沿直线翻滚通过";
            if (level.returnDescent && descentFraming > 0.25f)
                return Vector3.Dot(mover.Foot - level.returnDescent.position, level.returnDescent.forward) < 0f
                    ? "出窄口后左转 · 沿绿色标记下坡"
                    : "沿绿色标记下坡 · 前往终点";
            return "窄口已通过 · 前往绿色终点";
        }

        private string FormName() => progress.CurrentForm switch
        {
            Form.Cube => "正六面体",
            Form.Tetrahedron => "正四面体",
            Form.Octahedron => "正八面体",
            Form.Dodecahedron => "正十二面体",
            Form.Icosahedron => "正二十面体",
            Form.Football => "足球",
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
            string sceneTitle = level.spiralRuins ? "L-003 螺旋遗迹" : level.IsFootballTrial ? (level.converter ? "草皮与钢丝实验场" : "足球发射实验场") :
                level.HasFormTrials ? "L-002 高空遗迹" : level.formTest ? "形态测试场" : level.trapTest ? "陷阱测试场" :
                level.keyDoorTest ? "钥匙与门测试场" : level.gameplayTest ? "玩法测试场" : "L-001 首关白盒";
            GUI.Label(new Rect(30, 23, 450, 32), sceneTitle + "   /   " + FormName(), title);
            GUI.Label(new Rect(30, 57, 450, 27), Hint(), text);
            GUI.Label(new Rect(30, 86, 450, 26), level.spiralRuins ? "W/S 翻滚   A/D 转向   F 变形   Q/E 仰角   空格发射" :
                level.IsFootballTrial ? "W/S 翻滚   A/D 瞄准   Q 降 E 升   空格发射   R 重开" :
                "W/S 翻滚   A/D 转向   Q/E 环视   C 回正   F 变形   Esc 菜单", text);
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
                int sceneIndex = SceneManager.GetActiveScene().buildIndex;
                bool hasNext = sceneIndex >= 0 && sceneIndex + 1 < SceneManager.sceneCountInBuildSettings;
                if (GUI.Button(new Rect(panel.x + 24, panel.y + 119, 280, 42),
                    progress.Complete ? (hasNext ? "下一关" : "退出游戏") : "继续游戏  [Esc]", button))
                {
                    if (progress.Complete && hasNext)
                        SceneManager.LoadScene(sceneIndex + 1);
                    else if (progress.Complete)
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
