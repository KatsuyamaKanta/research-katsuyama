using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Text;
using System.Runtime.InteropServices;
using System;

public class CustomHapticEditor
{
    //DllImports
    [DllImport("HapticsDirect")] public static extern void getVersionString(StringBuilder dest, int len);  //!< OpenHaptics のバージョン文字列を返します。
    // Setup Functions
    [DllImport("HapticsDirect")] public static extern int initDevice(string deviceName);  //!< ハプティックデバイスに接続し、初期化する。
    [DllImport("HapticsDirect")] public static extern void getDeviceSN(string configName, StringBuilder dest, int len);   //!< デバイスのシリアル番号を取得
    [DllImport("HapticsDirect")] public static extern void getDeviceModel(string configName, StringBuilder dest, int len);	//!< デバイスのモデル名を取得
    [DllImport("HapticsDirect")] public static extern void getDeviceMaxValues(string configName, ref double max_stiffness, ref double max_damping, ref double max_force);
    [DllImport("HapticsDirect")] public static extern void startSchedulers(); //!< Open Hapticスケジューラを起動し、必要な内部コールバックを割り当てる。
    // Device Information
    [DllImport("HapticsDirect")] public static extern void getWorkspaceArea(string configName, double[] usable6, double[] max6); //!< デバイスの物理的な制限によって作成された境界を取得します。
    // Updates
    [DllImport("HapticsDirect")] public static extern void getPosition(string configName, double[] position3); //!< デバイスの現在位置をmm単位で取得する。左が+x、上が+y、ユーザー方向が+z。(ユニティCSys)
    [DllImport("HapticsDirect")] public static extern void getVelocity(string configName, double[] velocity3); //!< デバイスの現在の速度を mm/s 単位で取得します。注意：この値は高周波のジッタを減らすために平滑化されます。(ユニティCSys)
    [DllImport("HapticsDirect")] public static extern void getTransform(string configName, double[] matrix16); //!< デバイス・エンデフェクタの列長変換を取得します。(ユニティCSys)
    [DllImport("HapticsDirect")] public static extern void getButtons(string configName, int[] buttons4, int[] last_buttons4, ref int inkwell); //!< ボタンと最後のボタンの状態を取得し、インクウェルスイッチがある場合は、それがアクティブかどうかを取得する。
    [DllImport("HapticsDirect")] public static extern void getCurrentForce(string configName, double[] currentforce3);  //!< デバイスの現在の力を N 単位で取得します。(ユニティCSys)
    [DllImport("HapticsDirect")] public static extern void getJointAngles(string configName, double[] jointAngles, double[] gimbalAngles); //!< デバイスの関節角度をradで取得します。これらはデバイスのベースフレームに対するアーマチュアの運動学を計算するために使用されるジョイント角度です。
    //Touch デバイスの場合： Turret Left +, Thigh Up +, Shin Up + デバイスのジンバルの角度をrad単位で取得します： タッチデバイスの場合：ニュートラルポジションから 右が+、上が-、CWが+。
    [DllImport("HapticsDirect")] public static extern void getCurrentFrictionForce(string configName, double[] frictionForce);
    [DllImport("HapticsDirect")] public static extern void getGlobalForces(string configName, double[] vibrationForce, double[] constantForce, double[] springForce);
    [DllImport("HapticsDirect")] public static extern void getLocalForces(string configName, double[] stiffnessForce, double[] viscosityForce, double[] dynamicFrictionForce, double[] staticFrictionForce, double[] constantForce, double[] springForce);
    // Force output
    [DllImport("HapticsDirect")] public static extern void setForce(string configName, double[] lateral3, double[] torque3); //!< ハプティックデバイスに追加の力を加えます。スクリプト化された力のために使用できますが、ほとんどの場合、エフェクトを使用することが望ましいです。
    [DllImport("HapticsDirect")] public static extern void setAnchorPosition(string configName, double[] position3); //!< 仮想スタイラスのアンカー位置を設定する（Unity CSys）
    [DllImport("HapticsDirect")]
    public static extern void addContactPointInfo(string configName, double[] Location, double[] Normal, float MatStiffness, float MatDamping, double[] MatForce,
    float MatViscosity, float MatFrictionStatic, float MatFrictionDynamic, double[] MatConstForceDir, float MatConstForceMag, double[] MatSpringDir, float MatSpringMag, float MatPopThroughRel, float MatPopThroughAbs,
    double MatMass, double RigBSpeed, double[] RigBVelocity, double[] RigBAngularVelocity, double RigBMass, double[] ColImpulse, double PhxDeltaTime, double ImpulseDepth); //!< コンタクトポイント・リストに衝突コンタクトポイント情報を追加する。
    [DllImport("HapticsDirect")] public static extern void updateContactPointInfo(string configName); //!< コンタクトポイント情報リストの更新
    [DllImport("HapticsDirect")] public static extern void resetContactPointInfo(string configName); //!< コンタクトポイント情報リストをリセット
    [DllImport("HapticsDirect")] public static extern void setVibrationValues(string configName, double[] direction3, double magnitude, double frequency, double time); //!< 振動のパラメーターを設定する
    [DllImport("HapticsDirect")] public static extern void setSpringValues(string configName, double[] anchor, double magnitude); //!< スプリングFXのパラメータを設定する
    [DllImport("HapticsDirect")] public static extern void setConstantForceValues(string configName, double[] direction, double magnitude); //!< コンスタントフォースFXのパラメーターを設定する
    [DllImport("HapticsDirect")] public static extern void setGravityForce(string configName, double[] gForce3);
    //Cleanup functions
    //! Disconnects from all devices.
    [DllImport("HapticsDirect")] public static extern void disconnectAllDevices();
    //Error Handling Functions
    [DllImport("HapticsDirect")] public static extern int getHDError(StringBuilder Info, int len);
    //! DllImports


    Vector3 currentPosition;
    string deviceIdentifier = "Default Device";
    public List<ContactPointInfo> ContactPointsInfo = new List<ContactPointInfo>();
    public struct ContactPointInfo
    {
        public Vector3 Location;
        public Vector3 Normal;
        public float MaterialStiffness;
        public float MaterialDamping;
        public float MaterialForce;
        public float MaterialViscosity;
        public float MaterialFrictionStatic;
        public float MaterialFrictionDynamic;
        public float MaterialConstantForce;
        public Vector3 MatConstForceDir;
        public float MaterialSpring;
        public Vector3 MatSpringDir;

        public float MaterialMass;
        public float RigBodySpeed;
        public Vector3 RigBodyVelocity;
        public Vector3 RigBodyAngularVelocity;
        public float RigBodyMass;
        public Vector3 ColImpulse;
        public float PhxDeltaTime;
        public float ImpulseDepth;

        public string ColliderName;
    }


    private Vector3 CurrentPosition;
    private Vector3 CurrentVelocity;
    private Vector3 CurrentForce;
    private float MagForce;
    private Vector3 JointAngles;
    private Vector3 GimbalAngles;
    private GameObject collisionMesh;
    private GameObject visualizationMesh;
    float ScaleFactor = 1.0f;
    private Matrix4x4 DeviceTransformRaw;
    private Vector3 Adjustposition = new Vector3(-0.0f, -65.5f, -88.1f);
    private Vector3 DeviceTransformRawWhenrefreshed;



    

    private GameObject collideObj;


    public GameObject CollisionMeshPub { get => collisionMesh; set => collisionMesh = value; }
    public GameObject VisualizationMeshPub { get => visualizationMesh; set => visualizationMesh = value; }

    private bool startRunning = false;

    private GameObject target;
    private int counter;
    private Vector3 LastContact;
    private Vector3 LastContactNormal;
    private Vector3 lastMeshCorrectionNormal = Vector3.zero;
    private bool hasLastMeshCorrectionNormal = false;
    private GameObject startingPosition;
    private GameObject positionZero;



    private bool isCollisionEnter = false;

    private bool enableAndDisable = false;
    double[] temp_double_array_taku = new double[3];


    //  追加したパラメータ
    private Vector3 virtualProxyPos;     // 仮想拘束点の位置
    private Vector3 virtualProxyVel;     // 仮想拘束点の速度
    private float hapticDt = 0.001f;     // Touch制御周期(1kHz基準)
    private float stiffness = 1200.0f;   // バネ定数
    private float damping = 20.0f;       // ダンパ定数
    private float maxForce = 3.0f;       // 力の上限（N）

    private float currentPenetrationDistance = 0f;
    private Vector3 currentPenetrationDirection = Vector3.zero;

    private Vector3 targetBasePosition;
    private Vector3 deviceBasePosition;
    private bool hasMoveBase = false;
    private Vector3 previousDevicePosition;
    private Vector3 blockedDeviceOffset = Vector3.zero;
    private const float moveScale = 0.1f;
    private const float maxBlockedOffset = 5.0f;
    // AB5: 実際の力ではなく、試験用アンカー変位の上限(mm)。
    private const float ab5MaxAnchorOffset = 1.0f;
    private double ab5NextAnchorLogTime;
    private bool isHapticControlEnabled = false;
    private bool isDeviceReady = false;

    // Touch操作の種類
    private enum HapticControlMode
    {
        None,
        Move,
        Scale,
        Deform,
        FaceDeform
    }

    private HapticControlMode controlMode = HapticControlMode.None;

    // 拡大縮小用の基準値
    private Vector3 scaleBaseDevicePosition;
    private Vector3 scaleBaseLocalScale;
    private bool hasScaleBase = false;

    // 拡大縮小の感度
    // getPosition は mm 単位なので、0.01f なら 100mm 動かすと約2倍
    private float scaleSensitivity = 0.01f;

    // 拡大縮小の制限
    private float minScaleMultiplier = 0.2f;
    private float maxScaleMultiplier = 5.0f;

    //Mesh 接触位置調整用　仮置き
    private Vector3 lastMeshContactWorld;
    private Vector3 lastMeshNormalWorld;
    private bool hasLastMeshContact = false;

    // 変形用の基準値
    private Vector3 deformBaseDevicePosition;
    private Vector3 deformBaseLocalScale;
    private Quaternion deformBaseRotation;
    private bool hasDeformBase = false;

    // 変形開始時のオブジェクトのローカル軸をワールド方向として保存
    private Vector3 deformBaseRight;
    private Vector3 deformBaseUp;
    private Vector3 deformBaseForward;

    // 変形の感度
    // getPosition は mm 単位なので、0.01f なら 100mm 動かすと約2倍
    private float deformSensitivity = 0.01f;

    // 変形倍率の制限
    private float minDeformMultiplier = 0.2f;
    private float maxDeformMultiplier = 5.0f;


    // FaceDeform V1: AB5の移動・接触処理とは独立した面伸縮
    public enum DeformFace { Right, Left, Top, Bottom, Front, Back }
    private DeformFace selectedFace = DeformFace.Top;
    private bool hasFaceDeformBase;
    private Vector3 faceBaseDevicePosition, faceBaseLocalScale, faceBaseWorldPosition;
    private Vector3 faceAnchorLocalPosition, faceAnchorWorldPosition, faceWorldDirection;
    private int faceDeformAxis;
    private Vector3 faceLocalDirection;
    private Quaternion faceViewRotation;
    private Camera faceViewCamera;
    public bool IsFaceDeforming => controlMode == HapticControlMode.FaceDeform && hasFaceDeformBase;

    // 3組の対向面を視点の3軸に一対一で割り当てる。
    private bool TryResolveViewFace(Transform t, Quaternion viewRotation,
        DeformFace face, out Vector3 localDirection)
    {
        localDirection = Vector3.zero;
        Vector3[] localAxes = { Vector3.right, Vector3.up, Vector3.forward };
        Vector3[] viewAxes = { viewRotation * Vector3.right,
            viewRotation * Vector3.up, viewRotation * Vector3.forward };
        Vector3[] normals = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            normals[i] = t.worldToLocalMatrix.transpose.MultiplyVector(localAxes[i]).normalized;
            if (IsInvalid(normals[i]) || normals[i].sqrMagnitude < 0.5f) return false;
        }
        int[,] permutations = { {0,1,2}, {0,2,1}, {1,0,2}, {1,2,0}, {2,0,1}, {2,1,0} };
        float best = -1f;
        int bestIndex = 0;
        for (int p = 0; p < 6; p++)
        {
            float score = 0f;
            for (int i = 0; i < 3; i++)
                score += Mathf.Abs(Vector3.Dot(viewAxes[i], normals[permutations[p,i]]));
            if (score > best + 0.000001f) { best = score; bestIndex = p; }
        }
        int viewAxis = (int)face / 2;
        if (viewAxis < 0 || viewAxis > 2) return false;
        int axis = permutations[bestIndex, viewAxis];
        float sign = Vector3.Dot(viewAxes[viewAxis], normals[axis]) >= 0f ? 1f : -1f;
        if ((int)face % 2 != 0) sign = -sign;
        localDirection = localAxes[axis] * sign;
        return true;
    }

    public void DrawFacePreview(SceneView view, DeformFace requestedFace)
    {
        if (visualizationMesh == null || view == null || view.camera == null) return;
        // 操作中は開始時のSceneビューだけに固定された面を表示する。
        if (IsFaceDeforming && view.camera != faceViewCamera) return;
        Transform t = visualizationMesh.transform;
        MeshFilter filter = visualizationMesh.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        Vector3 direction;
        if (IsFaceDeforming) direction = faceLocalDirection;
        else if (!TryResolveViewFace(t, view.camera.transform.rotation, requestedFace, out direction)) return;
        int axis = direction.x != 0f ? 0 : direction.y != 0f ? 1 : 2;
        int u = (axis + 1) % 3, v = (axis + 2) % 3;
        Bounds b = filter.sharedMesh.bounds;
        Color previous = Handles.color;
        try
        {
            for (int side = 0; side < 2; side++)
            {
                bool positive = (direction[axis] > 0f) == (side == 0);
                Vector3[] corners = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    Vector3 point = b.center;
                    point[axis] = positive ? b.max[axis] : b.min[axis];
                    point[u] = (i == 1 || i == 2) ? b.max[u] : b.min[u];
                    point[v] = i >= 2 ? b.max[v] : b.min[v];
                    corners[i] = t.TransformPoint(point);
                }
                Color edge = side == 0 ? new Color(1f, 0.55f, 0.1f) : new Color(0.2f, 0.8f, 0.4f);
                Color fill = edge; fill.a = 0.18f;
                Handles.DrawSolidRectangleWithOutline(corners, fill, edge);
            }
        }
        finally { Handles.color = previous; }
    }
    private const float faceDeformSensitivity = 0.01f;
    private const float minFaceDeformMultiplier = 0.2f;
    private const float maxFaceDeformMultiplier = 5.0f;
    private const float faceDeformDeadZone = 1.0f;

    public CustomHapticEditor(GameObject startingPosition, GameObject positionZero)
    {
        this.startingPosition = startingPosition;
        this.positionZero = positionZero;
    }

    public void setTarget(GameObject newTarget)
    {
        target = newTarget;
        visualizationMesh = newTarget;
        collisionMesh = newTarget;

        // 選択しただけではTouch操作しない
        isHapticControlEnabled = false;
        controlMode = HapticControlMode.None;

        hasMoveBase = false;
        hasScaleBase = false;
        hasDeformBase = false;
        hasFaceDeformBase = false;

        ContactPointsInfo.Clear();

        if (isDeviceReady)
        {
            resetContactPointInfo(deviceIdentifier);
        }

        if (newTarget != null)
        {
            Debug.Log("操作対象候補を設定しました: " + newTarget.name);
        }
    }

    // 追加した関数　操作したオブジェクトの位置を保存し、操作する際いちいち初期位置に戻ることはなくなった
    private void ResetMoveBase()
    {
        if (visualizationMesh == null || startingPosition == null)
        {
            hasMoveBase = false;
            return;
        }

        Vector3 currentTargetPosition = visualizationMesh.transform.position;

        if (IsInvalid(currentTargetPosition))
        {
            Debug.LogError("ResetMoveBase: visualizationMesh の位置が NaN/Infinity です。基準を設定できません。");
            hasMoveBase = false;
            return;
        }

        GetDeviceTransformationRaw();
        Vector3 currentDevicePosition = DeviceTransformRaw.ExtractPosition();

        if (IsInvalid(currentDevicePosition))
        {
            Debug.LogError("ResetMoveBase: deviceBasePosition が NaN/Infinity です。基準を設定できません。");
            hasMoveBase = false;
            return;
        }

        targetBasePosition = currentTargetPosition;
        deviceBasePosition = currentDevicePosition;
        previousDevicePosition = currentDevicePosition;
        blockedDeviceOffset = Vector3.zero;

        startingPosition.transform.position = visualizationMesh.transform.position;
        DeviceTransformRawWhenrefreshed = deviceBasePosition;

        virtualProxyPos = visualizationMesh.transform.position;
        virtualProxyVel = Vector3.zero;

        hasMoveBase = true;

        Debug.Log("移動基準を更新しました: " + targetBasePosition);
    }

    private void ResetScaleBase()
    {
        if (visualizationMesh == null)
        {
            hasScaleBase = false;
            return;
        }

        if (!isDeviceReady)
        {
            hasScaleBase = false;
            return;
        }

        double[] posArray = new double[3];
        getPosition(deviceIdentifier, posArray);

        Vector3 currentDevicePosition = DoubleArrayToVector3(posArray);
        Vector3 currentScale = visualizationMesh.transform.localScale;

        if (IsInvalid(currentDevicePosition))
        {
            Debug.LogError("ResetScaleBase: Touch位置が NaN/Infinity です。");
            hasScaleBase = false;
            return;
        }

        if (IsInvalid(currentScale))
        {
            Debug.LogError("ResetScaleBase: localScale が NaN/Infinity です。");
            hasScaleBase = false;
            return;
        }

        scaleBaseDevicePosition = currentDevicePosition;
        scaleBaseLocalScale = currentScale;
        hasScaleBase = true;

        Debug.Log("拡大縮小基準を更新しました: device = " + scaleBaseDevicePosition + ", scale = " + scaleBaseLocalScale);
    }

    private void ResetDeformBase()
    {
        if (visualizationMesh == null)
        {
            hasDeformBase = false;
            return;
        }

        if (!isDeviceReady)
        {
            hasDeformBase = false;
            return;
        }

        double[] posArray = new double[3];
        getPosition(deviceIdentifier, posArray);

        Vector3 currentDevicePosition = DoubleArrayToVector3(posArray);
        Vector3 currentScale = visualizationMesh.transform.localScale;
        Quaternion currentRotation = visualizationMesh.transform.rotation;

        if (IsInvalid(currentDevicePosition))
        {
            Debug.LogError("ResetDeformBase: Touch位置が NaN/Infinity です。");
            hasDeformBase = false;
            return;
        }

        if (IsInvalid(currentScale))
        {
            Debug.LogError("ResetDeformBase: localScale が NaN/Infinity です。");
            hasDeformBase = false;
            return;
        }

        if (IsInvalid(currentRotation))
        {
            Debug.LogError("ResetDeformBase: rotation が NaN/Infinity です。");
            hasDeformBase = false;
            return;
        }

        deformBaseDevicePosition = currentDevicePosition;
        deformBaseLocalScale = currentScale;
        deformBaseRotation = currentRotation;
        // 変形開始時点の「回転後オブジェクトのローカル軸」を保存する
        deformBaseRight = visualizationMesh.transform.right.normalized;
        deformBaseUp = visualizationMesh.transform.up.normalized;
        deformBaseForward = visualizationMesh.transform.forward.normalized;

        hasDeformBase = true;

        Debug.Log(
            "変形基準を更新しました: device = " +
            deformBaseDevicePosition +
            ", scale = " +
            deformBaseLocalScale +
            ", right = " +
            deformBaseRight +
            ", up = " +
            deformBaseUp +
            ", forward = " +
            deformBaseForward
        );
    }

    public void setUp()
    {
        EnsureDeviceReady();
    }

    private bool EnsureDeviceReady()
    {
        if (isDeviceReady)
        {
            return true;
        }

        int result = initDevice(deviceIdentifier);
        startSchedulers();

        startRunning = true;
        isDeviceReady = true;

        Debug.Log("Touchデバイスを初期化しました。 result = " + result);

        return true;
    }

    public void refresh()
    {
        if (visualizationMesh == null)
        {
            Debug.LogWarning("操作対象のオブジェクトが選択されていません。");
            return;
        }
        initDevice(deviceIdentifier);
        startSchedulers();
        ResetMoveBase();
        if (startRunning)
        {
            collisionExit();
        }
        startRunning = !startRunning;
    }

    // Update is called once per frame
    public void Update()
    {
        if (!startRunning)
        {
            return;
        }

        // デバイス情報だけは更新してよい
        UpdateDeviceInformation();

        // ここから先は「操作ON」のときだけ
        if (!isHapticControlEnabled)
        {
            return;
        }

        if (controlMode == HapticControlMode.Scale)
        {
            UpdateScaleTransform();

            // 拡大縮小中は衝突・触覚送信をしない           
            return;
        }

        if (controlMode == HapticControlMode.Deform)
        {
            UpdateDeformTransform();

            // 変形中は衝突・触覚送信をしない
            return;
        }

        if (controlMode == HapticControlMode.FaceDeform)
        {
            UpdateFaceDeformTransform();
            return;
        }

        if (controlMode == HapticControlMode.Move)
        {
            UpdateRelativeMoveWithLegacyHaptics();
        }
    }

    private void UpdateRelativeMoveWithLegacyHaptics()
    {
        if (visualizationMesh == null || collisionMesh == null ||
            target == null || startingPosition == null ||
            startingPosition == visualizationMesh)
        {
            DisconnectDevice();
            return;
        }

        if (!hasMoveBase)
        {
            ResetMoveBase();
            return;
        }

        Transform trans = visualizationMesh.transform;
        Vector3 previousPosition = trans.position;
        Quaternion previousRotation = trans.rotation;
        Vector3 devicePosition = DeviceTransformRaw.ExtractPosition();
        Vector3 deviceDelta = devicePosition - previousDevicePosition;
        if (IsInvalid(devicePosition) || IsInvalid(deviceDelta) ||
            IsInvalid(previousPosition) || IsInvalid(previousRotation) ||
            IsInvalid(blockedDeviceOffset))
        {
            DisconnectDevice();
            return;
        }
        previousDevicePosition = devicePosition;

        Quaternion desiredRotation = DeviceTransformRaw.ExtractRotation();
        if (IsInvalid(desiredRotation))
            desiredRotation = previousRotation;

        // Restore Ver.7's retreat handling: first consume accumulated error.
        if (blockedDeviceOffset.sqrMagnitude > 1e-8f)
        {
            Vector3 blockedDirection = blockedDeviceOffset.normalized;
            float retreat = -Vector3.Dot(deviceDelta, blockedDirection);
            if (retreat > 0f)
            {
                float release = Mathf.Min(retreat, blockedDeviceOffset.magnitude);
                blockedDeviceOffset -= blockedDirection * release;
                deviceDelta += blockedDirection * release;
            }
        }
        else
        {
            blockedDeviceOffset = Vector3.zero;
        }

        Vector3 desiredPosition = previousPosition + deviceDelta * moveScale;
        if (IsInvalid(desiredPosition))
        {
            DisconnectDevice();
            return;
        }

        Rigidbody body = collisionMesh.GetComponent<Rigidbody>();
        if (body != null)
            body.drag = 0f;

        // Resolve the displayed pose with the unchanged Sweep functions.
        try
        {
            Physics.SyncTransforms();
            Vector3 resolvedPosition = ResolveMeshMovement(desiredPosition);
            Quaternion resolvedRotation = ResolveMeshRotation(resolvedPosition, desiredRotation);
            Vector3 residual = (desiredPosition - resolvedPosition) / moveScale;
            blockedDeviceOffset = Vector3.ClampMagnitude(
                blockedDeviceOffset + residual, maxBlockedOffset);
            if (IsInvalid(blockedDeviceOffset) || IsInvalid(resolvedPosition) ||
                IsInvalid(resolvedRotation))
            {
                DisconnectDevice();
                return;
            }

            trans.SetPositionAndRotation(resolvedPosition, resolvedRotation);
            Physics.SyncTransforms();

            // Same release probe as Ver.7, at the actual displayed pose.
            if (blockedDeviceOffset.sqrMagnitude > 1e-8f)
            {
                Vector3 dir = blockedDeviceOffset.normalized;
                const float probeDistance = 0.002f;
                Vector3 probe = ResolveMeshMovement(resolvedPosition + dir * probeDistance);
                if (Vector3.Dot(probe - resolvedPosition, dir) >= probeDistance * 0.95f)
                    blockedDeviceOffset = Vector3.zero;
            }

            // Keep the legacy contact path and coordinate conversion, but rebase
            // its reference to the virtual requested pose for this update.
            Vector3 virtualPosition = resolvedPosition + blockedDeviceOffset * moveScale;
            startingPosition.transform.position = virtualPosition;
            DeviceTransformRawWhenrefreshed = devicePosition;

            try
            {
                trans.SetPositionAndRotation(virtualPosition, desiredRotation);
                Physics.SyncTransforms();
                detectCollision();
                SendContactpoints();
            }
            finally
            {
                ContactPointsInfo.Clear();
                trans.SetPositionAndRotation(resolvedPosition, resolvedRotation);
                Physics.SyncTransforms();
            }
        }
        catch
        {
            DisconnectDevice();
            throw;
        }
    }

    // 追加した関数　ハプティックで操作するかどうかのオンオフを関数にて行う形に
    public void StartHapticControl()
    {
        if (visualizationMesh == null || collisionMesh == null)
        {
            Debug.LogWarning("操作対象が選択されていません。");
            return;
        }

        // デバイス未接続なら、ここで自動接続する
        if (!EnsureDeviceReady())
        {
            Debug.LogWarning("Touchデバイスの初期化に失敗したため、操作を開始できません。");
            return;
        }

        // 操作開始した瞬間の位置を基準にする
        ResetMoveBase();

        if (!hasMoveBase)
        {
            Debug.LogWarning("移動基準を設定できなかったため、Touch操作を開始しません。");
            return;
        }

        controlMode = HapticControlMode.Move;
        isHapticControlEnabled = true;

        Debug.Log("Touch移動操作を開始しました: " + visualizationMesh.name);
    }

    public void StartScaleControl()
    {
        if (visualizationMesh == null || collisionMesh == null)
        {
            Debug.LogWarning("操作対象が選択されていません。");
            return;
        }

        // デバイス未接続なら、ここで自動接続する
        if (!EnsureDeviceReady())
        {
            Debug.LogWarning("Touchデバイスの初期化に失敗したため、拡大縮小操作を開始できません。");
            return;
        }

        // 拡大縮小開始時のTouch位置と現在スケールを基準にする
        ResetScaleBase();

        if (!hasScaleBase)
        {
            Debug.LogWarning("拡大縮小基準を設定できなかったため、Touch拡大縮小操作を開始しません。");
            return;
        }

        // 拡大縮小中は過去の接触情報を残さない
        ContactPointsInfo.Clear();
        resetContactPointInfo(deviceIdentifier);

        controlMode = HapticControlMode.Scale;
        isHapticControlEnabled = true;

        Debug.Log("Touch拡大縮小操作を開始しました: " + visualizationMesh.name);
    }

    public void StartDeformControl()
    {
        if (visualizationMesh == null || collisionMesh == null)
        {
            Debug.LogWarning("操作対象が選択されていません。");
            return;
        }

        if (!EnsureDeviceReady())
        {
            Debug.LogWarning("Touchデバイスの初期化に失敗したため、変形操作を開始できません。");
            return;
        }

        ResetDeformBase();

        if (!hasDeformBase)
        {
            Debug.LogWarning("変形基準を設定できなかったため、Touch変形操作を開始しません。");
            return;
        }

        ContactPointsInfo.Clear();
        resetContactPointInfo(deviceIdentifier);

        controlMode = HapticControlMode.Deform;
        isHapticControlEnabled = true;

        Debug.Log("Touch変形操作を開始しました: " + visualizationMesh.name);
    }

    // 固定面の中心をMeshのローカルBoundsから求める。
    private bool ResetFaceDeformBase()
    {
        hasFaceDeformBase = false;
        if (visualizationMesh == null || !isDeviceReady) return false;
        Transform t = visualizationMesh.transform;
        MeshFilter filter = visualizationMesh.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null)
        {
            Debug.LogWarning("面変形にはMeshFilterが必要です。");
            return false;
        }
        Vector3 scale = t.localScale;
        if (IsInvalid(scale) || scale.x <= 0f || scale.y <= 0f || scale.z <= 0f)
        {
            Debug.LogWarning("面変形には正のScaleが必要です。");
            return false;
        }
        Bounds bounds = filter.sharedMesh.bounds;
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null || view.camera == null)
        {
            Debug.LogWarning("Sceneビューを開いてから面変形を開始してください。");
            return false;
        }
        faceViewCamera = view.camera;
        faceViewRotation = view.camera.transform.rotation;
        Vector3 direction;
        if (!TryResolveViewFace(t, faceViewRotation, selectedFace, out direction)) return false;
        faceLocalDirection = direction;
        faceDeformAxis = direction.x != 0f ? 0 : direction.y != 0f ? 1 : 2;

        if (IsInvalid(bounds.size) || IsInvalid(bounds.center) || bounds.size[faceDeformAxis] <= 0.000001f)
            return false;
        Vector3 anchor = bounds.center;
        anchor[faceDeformAxis] = direction[faceDeformAxis] > 0f
            ? bounds.min[faceDeformAxis] : bounds.max[faceDeformAxis];
        Vector3 worldDirection = t.TransformVector(direction);
        if (IsInvalid(worldDirection) || worldDirection.sqrMagnitude < 1e-12f) return false;
        double[] pos = new double[3];
        getPosition(deviceIdentifier, pos);
        faceBaseDevicePosition = DoubleArrayToVector3(pos);
        faceBaseLocalScale = scale;
        faceBaseWorldPosition = t.position;
        faceAnchorLocalPosition = anchor;
        faceAnchorWorldPosition = t.TransformPoint(anchor);
        faceWorldDirection = worldDirection.normalized;
        if (IsInvalid(faceBaseDevicePosition) || IsInvalid(faceBaseWorldPosition) ||
            IsInvalid(faceAnchorWorldPosition)) return false;
        hasFaceDeformBase = true;
        return true;
    }

    public void StartFaceDeformControl(DeformFace face)
    {
        if (visualizationMesh == null || collisionMesh == null ||
            visualizationMesh == startingPosition)
        {
            Debug.LogWarning("面変形の操作対象を選択してください。");
            return;
        }
        if (!EnsureDeviceReady()) return;
        StopHapticControl();
        // 面変形では接触情報を送信しない。以前の接触を空にして反映する。
        updateContactPointInfo(deviceIdentifier);
        selectedFace = face;
        if (!ResetFaceDeformBase())
        {
            Debug.LogWarning("面変形の基準を設定できません。");
            return;
        }
        controlMode = HapticControlMode.FaceDeform;
        isHapticControlEnabled = true;
        Debug.Log("Touch面変形操作を開始しました: " + visualizationMesh.name + " / " + selectedFace);
    }

    private void UpdateFaceDeformTransform()
    {
        if (visualizationMesh == null || !hasFaceDeformBase)
        {
            StopHapticControl();
            return;
        }
        Transform t = visualizationMesh.transform;
        Vector3 delta = CurrentPosition - faceBaseDevicePosition;
        if (IsInvalid(delta)) return;
        // V2.1: 左右・前後の入力を反転し、上下は維持。開始時の視点の軸へ変換する。
        Vector3 corrected = faceViewRotation * new Vector3(-delta.x, delta.y, -delta.z);
        float movement = Vector3.Dot(corrected, faceWorldDirection);
        if (float.IsNaN(movement) || float.IsInfinity(movement)) return;
        if (Mathf.Abs(movement) < faceDeformDeadZone) movement = 0f;
        float multiplier = Mathf.Clamp(1f + movement * faceDeformSensitivity,
            minFaceDeformMultiplier, maxFaceDeformMultiplier);
        Vector3 newScale = faceBaseLocalScale;
        newScale[faceDeformAxis] *= multiplier;
        if (IsInvalid(newScale)) return;
        // 基準位置に戻す操作は不要。現在の固定面の位置との差を補正する。
        Vector3 oldScale = t.localScale;
        Vector3 oldPosition = t.position;
        t.localScale = newScale;
        Vector3 newPosition = t.position + faceAnchorWorldPosition - t.TransformPoint(faceAnchorLocalPosition);
        if (IsInvalid(newPosition))
        {
            t.localScale = oldScale;
            return;
        }
        t.position = newPosition;
        if (oldScale.Equals(newScale) && oldPosition.Equals(newPosition)) return;
        Physics.SyncTransforms();
#if UNITY_EDITOR
        EditorUtility.SetDirty(t);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        if (visualizationMesh.scene.IsValid() && visualizationMesh.scene.isLoaded)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(visualizationMesh.scene);
        SceneView.RepaintAll();
#endif
    }

    public void StopHapticControl()
    {
        isHapticControlEnabled = false;
        controlMode = HapticControlMode.None;

        hasMoveBase = false;
        hasScaleBase = false;
        hasDeformBase = false;
        hasFaceDeformBase = false;

        ContactPointsInfo.Clear();

        if (isDeviceReady)
        {
            resetContactPointInfo(deviceIdentifier);
        }

        Debug.Log("Touch操作を停止しました。");
    }

    public string GetControlModeName()
    {
        switch (controlMode)
        {
            case HapticControlMode.Move:
                return "Touch移動操作中";

            case HapticControlMode.Scale:
                return "Touch拡大縮小操作中";

            case HapticControlMode.Deform:
                return "Touch変形操作中";

            case HapticControlMode.FaceDeform:
                return "Touch面変形操作中（視点固定）: " + selectedFace;

            default:
                return "停止中";
        }
    }

    public void DisconnectDevice()
    {
        StopHapticControl();

        if (isDeviceReady)
        {
            disconnectAllDevices();
            isDeviceReady = false;
            startRunning = false;

            controlMode = HapticControlMode.None;
            hasMoveBase = false;
            hasScaleBase = false;
            hasDeformBase = false;
            hasFaceDeformBase = false;

            ContactPointsInfo.Clear();

            Debug.Log("Touchデバイスを切断しました。");
        }
    }

    public void UpdateDeviceInformation()
    {
        double[] temp_double_array = new double[3];
        double[] temp_double_array2 = new double[3];

        getPosition(deviceIdentifier, temp_double_array);
        CurrentPosition = DoubleArrayToVector3(temp_double_array);


        getVelocity(deviceIdentifier, temp_double_array);
        CurrentVelocity = DoubleArrayToVector3(temp_double_array);


        getCurrentForce(deviceIdentifier, temp_double_array);
        CurrentForce = DoubleArrayToVector3(temp_double_array);

        MagForce = CurrentForce.magnitude;

        GetDeviceTransformationRaw();


        getJointAngles(deviceIdentifier, temp_double_array, temp_double_array2);
        JointAngles[0] = (float)temp_double_array[0] * Mathf.Rad2Deg;
        JointAngles[1] = (float)temp_double_array[1] * Mathf.Rad2Deg;
        JointAngles[2] = (float)temp_double_array[2] * Mathf.Rad2Deg;
        GimbalAngles[0] = (float)temp_double_array2[0] * Mathf.Rad2Deg;
        GimbalAngles[1] = (float)temp_double_array2[1] * Mathf.Rad2Deg;
        GimbalAngles[2] = (float)temp_double_array2[2] * Mathf.Rad2Deg;

    }

    // 変更点：オブジェクトの位置を記憶しその位置からの移動が可能に
    public void UpdateTransform()
    {
        // 操作対象が未設定なら何もしない
        if (visualizationMesh == null || collisionMesh == null)
        {
            return;
        }

        // 移動基準が未設定なら、ここで再設定する
        if (!hasMoveBase)
        {
            ResetMoveBase();
            return;
        }

        Matrix4x4 newMatrix = DeviceTransformRaw;

        // デバイスの現在位置を取得
        Vector3 deviceCurrentPosition = newMatrix.ExtractPosition();

        // デバイス位置が壊れていたら、このフレームの更新を中止
        if (IsInvalid(deviceCurrentPosition))
        {
            Debug.LogError("UpdateTransform: deviceCurrentPosition が NaN/Infinity です。");
            return;
        }

        // 基準デバイス位置が壊れていたら、移動基準を作り直す
        if (IsInvalid(deviceBasePosition))
        {
            Debug.LogError("UpdateTransform: deviceBasePosition が NaN/Infinity です。ResetMoveBase を実行します。");
            ResetMoveBase();
            return;
        }

        // 基準オブジェクト位置が壊れていたら、更新を中止
        if (IsInvalid(targetBasePosition))
        {
            Debug.LogError("UpdateTransform: targetBasePosition が NaN/Infinity です。");
            return;
        }

        // 選択時からのデバイス移動量
        Vector3 deviceDelta = deviceCurrentPosition - deviceBasePosition;

        if (IsInvalid(deviceDelta))
        {
            Debug.LogError("UpdateTransform: deviceDelta が NaN/Infinity です。");
            return;
        }

        // 選択時のオブジェクト位置 + デバイス移動量
        Vector3 newObjectPosition = targetBasePosition + deviceDelta * 0.1f;

        if (IsInvalid(newObjectPosition))
        {
            Debug.LogError("UpdateTransform: newObjectPosition が NaN/Infinity です。位置更新を中止します。");
            return;
        }

        // 回転もチェックする
        Quaternion newRotation = newMatrix.ExtractRotation();

        if (IsInvalid(newRotation))
        {
            Debug.LogError("UpdateTransform: newRotation が NaN/Infinity です。回転更新を中止し、位置だけ更新します。");

            Rigidbody rBodyOnlyPos = collisionMesh.GetComponent<Rigidbody>();
            if (rBodyOnlyPos != null)
            {
                rBodyOnlyPos.position = newObjectPosition;
                rBodyOnlyPos.drag = 0;
            }

            visualizationMesh.transform.position = newObjectPosition;
            return;
        }

        Rigidbody rBody = collisionMesh.GetComponent<Rigidbody>();

        if (rBody != null)
        {
            rBody.drag = 0;
        }

        visualizationMesh.transform.SetPositionAndRotation(
            newObjectPosition,
            newRotation
        );
    }

    private bool IsMeshOverlapping(
    Vector3 checkPosition,
    Quaternion checkRotation)
    {
        BoxCollider box =
            visualizationMesh.GetComponent<BoxCollider>();

        if (box == null)
            return false;

        Transform trans = visualizationMesh.transform;

        Vector3 halfExtents = Vector3.Scale(
            box.size * 0.5f,
            trans.lossyScale
        );

        halfExtents = new Vector3(
            Mathf.Abs(halfExtents.x),
            Mathf.Abs(halfExtents.y),
            Mathf.Abs(halfExtents.z)
        );

        // 現在のCollider中心のオフセット
        Vector3 currentCenterOffset =
            trans.TransformPoint(box.center)
            - trans.position;

        // 現在の回転から変更予定の回転への差
        Quaternion rotationDelta =
            checkRotation *
            Quaternion.Inverse(trans.rotation);

        // 変更予定の回転を反映したCollider中心
        Vector3 centerOffset =
            rotationDelta * currentCenterOffset;

        Vector3 checkCenter =
            checkPosition + centerOffset;

        Collider[] nearbyColliders = Physics.OverlapBox(
            checkCenter,
            halfExtents,
            checkRotation,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider other in nearbyColliders)
        {
            if (other == box)
                continue;

            if (!(other is MeshCollider))
                continue;

            Vector3 direction;
            float distance;

            bool overlapping = Physics.ComputePenetration(
                box,
                checkPosition,
                checkRotation,
                other,
                other.transform.position,
                other.transform.rotation,
                out direction,
                out distance
            );

            if (overlapping && distance > 0.000001f)
            {
                return true;
            }
        }

        return false;
    }

    // 指定した位置・回転でのMeshとのめり込み量を取得
    private Dictionary<Collider, float> GetMeshPenetrations(
        Vector3 checkPosition,
        Quaternion checkRotation)
    {
        Dictionary<Collider, float> penetrations =
            new Dictionary<Collider, float>();

        BoxCollider box =
            visualizationMesh.GetComponent<BoxCollider>();

        if (box == null)
            return penetrations;

        Transform trans = visualizationMesh.transform;

        Vector3 halfExtents = Vector3.Scale(
            box.size * 0.5f,
            trans.lossyScale
        );

        halfExtents = new Vector3(
            Mathf.Abs(halfExtents.x),
            Mathf.Abs(halfExtents.y),
            Mathf.Abs(halfExtents.z)
        );

        Vector3 currentCenterOffset =
            trans.TransformPoint(box.center)
            - trans.position;

        Quaternion rotationDelta =
            checkRotation *
            Quaternion.Inverse(trans.rotation);

        Vector3 checkCenter =
            checkPosition +
            rotationDelta * currentCenterOffset;

        Collider[] nearbyColliders = Physics.OverlapBox(
            checkCenter,
            halfExtents,
            checkRotation,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider other in nearbyColliders)
        {
            if (other == box)
                continue;

            if (!(other is MeshCollider))
                continue;

            Vector3 direction;
            float distance;

            bool overlapping = Physics.ComputePenetration(
                box,
                checkPosition,
                checkRotation,
                other,
                other.transform.position,
                other.transform.rotation,
                out direction,
                out distance
            );

            if (overlapping && distance > 0.000001f)
            {
                penetrations[other] = distance;
            }
        }

        return penetrations;
    }

    // めり込んでいる状態からの離脱処理
    private Vector3 ResolveMeshEscape(
        Vector3 currentPosition,
        Vector3 desiredPosition,
        Quaternion rotation)
    {
        Dictionary<Collider, float> before =
            GetMeshPenetrations(
                currentPosition,
                rotation
            );

        // Touchが要求している移動量
        Vector3 delta =
            desiredPosition - currentPosition;

        if (delta.sqrMagnitude < 0.000000000001f)
            return currentPosition;

        // 急激な移動を防ぐため、
        // 離脱時の移動量を小さく制限
        const float maxEscapeStep = 0.001f;

        Vector3 escapeDelta =
            Vector3.ClampMagnitude(
                delta,
                maxEscapeStep
            );

        Vector3 candidatePosition =
            currentPosition + escapeDelta;

        Dictionary<Collider, float> after =
            GetMeshPenetrations(
                candidatePosition,
                rotation
            );

        // 新しいめり込みや、
        // 既存のめり込みの増加を禁止
        foreach (KeyValuePair<Collider, float> pair in after)
        {
            float oldDepth;

            if (!before.TryGetValue(
                pair.Key,
                out oldDepth))
            {
                return currentPosition;
            }

            if (pair.Value > oldDepth)
            {
                return currentPosition;
            }
        }

        bool improved = false;

        foreach (KeyValuePair<Collider, float> pair in before)
        {
            float newDepth;

            if (!after.TryGetValue(
                pair.Key,
                out newDepth))
            {
                newDepth = 0f;
            }

            if (newDepth < pair.Value)
            {
                improved = true;
            }
        }

        // めり込み量が減る場合だけ移動を許可
        if (improved)
        {
            Debug.Log("Mesh拘束解除方向への移動を許可");

            return candidatePosition;
        }

        return currentPosition;
    }
    private Vector3 ResolveMeshMovement(
    Vector3 desiredPosition)
    {
        BoxCollider box =
            visualizationMesh.GetComponent<BoxCollider>();

        if (box == null)
            return desiredPosition;

        Transform trans = visualizationMesh.transform;

        Vector3 currentPos = trans.position;
        Quaternion rotation = trans.rotation;

        Vector3 halfExtents = Vector3.Scale(
            box.size * 0.5f,
            trans.lossyScale
        );

        halfExtents = new Vector3(
            Mathf.Abs(halfExtents.x),
            Mathf.Abs(halfExtents.y),
            Mathf.Abs(halfExtents.z)
        );

        Vector3 centerOffset =
            trans.TransformPoint(box.center)
            - currentPos;

        // 通常のSweep用パラメータ
        const float skinWidth = 0.001f;
        const int maxIterations = 8;

        // 衝突距離0の場合の判定用
        const float zeroHitThreshold = 0.000001f;
        const float zeroHitStep = 0.001f;

        Vector3 remainingMove =
            desiredPosition - currentPos;

        Vector3 resolvedPosition = currentPos;
        Vector3 lastSafePosition = currentPos;

        // 実際にめり込んでいる場合
        if (IsMeshOverlapping(currentPos, rotation))
        {
            return ResolveMeshEscape(
                currentPos,
                desiredPosition,
                rotation
            );
        }

        for (int iteration = 0;
             iteration < maxIterations;
             iteration++)
        {
            float moveDistance =
                remainingMove.magnitude;

            if (moveDistance < 0.000001f)
                break;

            Vector3 moveDirection =
                remainingMove / moveDistance;

            Vector3 castCenter =
                resolvedPosition + centerOffset;

            RaycastHit[] hits = Physics.BoxCastAll(
                castCenter,
                halfExtents,
                moveDirection,
                rotation,
                moveDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );

            bool foundHit = false;

            // 衝突距離0の検出用
            bool foundZeroHit = false;

            RaycastHit closestHit = new RaycastHit();

            float closestDistance = moveDistance;

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == box)
                    continue;

                if (!(hit.collider is MeshCollider))
                    continue;

                // -----------------------------
                // 衝突距離0は通常の衝突と分離
                // -----------------------------
                if (hit.distance <= zeroHitThreshold)
                {
                    foundZeroHit = true;
                    continue;
                }

                float moveDot = Vector3.Dot(
                    moveDirection,
                    hit.normal
                );

                // 表面から離れる方向は許可
                if (moveDot >= -0.0001f)
                    continue;

                if (hit.distance <= closestDistance)
                {
                    closestDistance = hit.distance;
                    closestHit = hit;
                    foundHit = true;
                }
            }

            // =================================
            // 衝突距離0専用の処理
            // =================================
            if (foundZeroHit)
            {
                // 大きな移動を禁止する
                float stepDistance = Mathf.Min(
                    moveDistance,
                    zeroHitStep
                );

                // 他に通常の衝突があれば
                // その衝突距離も考慮する
                if (foundHit)
                {
                    stepDistance = Mathf.Min(
                        stepDistance,
                        Mathf.Max(
                            0f,
                            closestDistance - skinWidth
                        )
                    );
                }

                if (stepDistance < 0.000001f)
                    break;

                Vector3 stepMove =
                    moveDirection * stepDistance;

                Vector3 candidatePosition =
                    resolvedPosition + stepMove;

                // 実際に重なる位置への移動は禁止
                if (IsMeshOverlapping(
                    candidatePosition,
                    rotation))
                {
                    return lastSafePosition;
                }

                // 重なっていなければ移動を許可
                resolvedPosition = candidatePosition;
                lastSafePosition = resolvedPosition;

                // 残りの移動量を再判定
                remainingMove -= stepMove;

                continue;
            }

            // =================================
            // 衝突がない場合
            // =================================
            if (!foundHit)
            {
                Vector3 candidatePosition =
                    resolvedPosition + remainingMove;

                if (IsMeshOverlapping(
                    candidatePosition,
                    rotation))
                {
                    return lastSafePosition;
                }

                resolvedPosition = candidatePosition;
                lastSafePosition = resolvedPosition;

                break;
            }

            // =================================
            // 通常のSweep and Slide
            // =================================
            float allowedDistance = Mathf.Max(
                0f,
                closestDistance - skinWidth
            );

            Vector3 allowedMove =
                moveDirection * allowedDistance;

            Vector3 nextPosition =
                resolvedPosition + allowedMove;

            if (IsMeshOverlapping(
                nextPosition,
                rotation))
            {
                return lastSafePosition;
            }

            resolvedPosition = nextPosition;
            lastSafePosition = resolvedPosition;

            Vector3 leftoverMove =
                remainingMove - allowedMove;

            float inwardAmount = Vector3.Dot(
                leftoverMove,
                closestHit.normal
            );

            // Mesh内部への移動成分を除去
            if (inwardAmount < 0f)
            {
                leftoverMove -=
                    closestHit.normal * inwardAmount;
            }

            if ((leftoverMove - remainingMove)
                .sqrMagnitude < 0.000000000001f)
            {
                break;
            }

            remainingMove = leftoverMove;
        }

        // 最終位置の安全確認
        if (IsMeshOverlapping(
            resolvedPosition,
            rotation))
        {
            return lastSafePosition;
        }

        return resolvedPosition;
    }

    // Meshとの接触を考慮した回転処理
    private Quaternion ResolveMeshRotation(
        Vector3 checkPosition,
        Quaternion desiredRotation)
    {
        Transform trans = visualizationMesh.transform;

        Quaternion currentRotation = trans.rotation;

        BoxCollider box =
            visualizationMesh.GetComponent<BoxCollider>();

        if (box == null)
        {
            return desiredRotation;
        }

        // 現在の回転状態が安全か確認
        if (IsMeshOverlapping(
            checkPosition,
            currentRotation))
        {
            return currentRotation;
        }

        // 現在の角度と希望する角度との差
        float angle = Quaternion.Angle(
            currentRotation,
            desiredRotation
        );

        // 回転量が十分小さい場合
        if (angle < 0.0001f)
        {
            return currentRotation;
        }

        // 1回の判定で回転させる最大角度
        const float rotationStepAngle = 1.0f;

        // 必要な分割数
        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(
                angle / rotationStepAngle
            )
        );

        // 最後に確認できた安全な回転
        Quaternion lastSafeRotation =
            currentRotation;

        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;

            // 回転途中の姿勢
            Quaternion candidateRotation =
                Quaternion.Slerp(
                    currentRotation,
                    desiredRotation,
                    t
                );

            // 回転後の姿勢でMeshと重なるか確認
            bool overlapping =
                IsMeshOverlapping(
                    checkPosition,
                    candidateRotation
                );

            // 重なった場合は直前の安全な姿勢を返す
            if (overlapping)
            {
                return lastSafeRotation;
            }

            // 安全な姿勢を保存
            lastSafeRotation = candidateRotation;
        }

        return lastSafeRotation;
    }

    private void UpdateScaleTransform()
    {
        if (visualizationMesh == null)
        {
            return;
        }

        if (!hasScaleBase)
        {
            ResetScaleBase();
            return;
        }

        // UpdateDeviceInformation() で CurrentPosition は更新済み
        Vector3 deviceCurrentPosition = CurrentPosition;

        if (IsInvalid(deviceCurrentPosition))
        {
            Debug.LogError("UpdateScaleTransform: Touch位置が NaN/Infinity です。");
            return;
        }

        if (IsInvalid(scaleBaseDevicePosition))
        {
            Debug.LogError("UpdateScaleTransform: scaleBaseDevicePosition が NaN/Infinity です。");
            ResetScaleBase();
            return;
        }

        if (IsInvalid(scaleBaseLocalScale))
        {
            Debug.LogError("UpdateScaleTransform: scaleBaseLocalScale が NaN/Infinity です。");
            return;
        }

        // Touchの上下方向の移動量を使う
        // 上に動かすと拡大、下に動かすと縮小
        float deviceDeltaY = deviceCurrentPosition.y - scaleBaseDevicePosition.y;

        // 小さな手ブレは無視する
        if (Mathf.Abs(deviceDeltaY) < 1.0f)
        {
            deviceDeltaY = 0.0f;
        }

        float scaleMultiplier = 1.0f + deviceDeltaY * scaleSensitivity;

        scaleMultiplier = Mathf.Clamp(
            scaleMultiplier,
            minScaleMultiplier,
            maxScaleMultiplier
        );

        Vector3 newScale = scaleBaseLocalScale * scaleMultiplier;

        if (IsInvalid(newScale))
        {
            Debug.LogError("UpdateScaleTransform: newScale が NaN/Infinity です。");
            return;
        }

        visualizationMesh.transform.localScale = newScale;

#if UNITY_EDITOR
        EditorUtility.SetDirty(visualizationMesh);
        SceneView.RepaintAll();
#endif
    }

    private void UpdateDeformTransform()
    {
        if (visualizationMesh == null)
        {
            return;
        }

        if (!hasDeformBase)
        {
            ResetDeformBase();
            return;
        }

        Vector3 deviceCurrentPosition = CurrentPosition;

        if (IsInvalid(deviceCurrentPosition))
        {
            Debug.LogError("UpdateDeformTransform: Touch位置が NaN/Infinity です。");
            return;
        }

        if (IsInvalid(deformBaseDevicePosition))
        {
            Debug.LogError("UpdateDeformTransform: deformBaseDevicePosition が NaN/Infinity です。");
            ResetDeformBase();
            return;
        }

        if (IsInvalid(deformBaseLocalScale))
        {
            Debug.LogError("UpdateDeformTransform: deformBaseLocalScale が NaN/Infinity です。");
            return;
        }

        Vector3 deviceDelta = deviceCurrentPosition - deformBaseDevicePosition;

        if (IsInvalid(deviceDelta))
        {
            Debug.LogError("UpdateDeformTransform: deviceDelta が NaN/Infinity です。");
            return;
        }

        // Touch座標の向きを、感覚に合うUnityワールド方向へ補正
        Vector3 correctedDelta = new Vector3(
            -deviceDelta.x,
             deviceDelta.y,
            -deviceDelta.z
        );

        if (IsInvalid(correctedDelta))
        {
            Debug.LogError("UpdateDeformTransform: correctedDelta が NaN/Infinity です。");
            return;
        }

        // Touch移動量を、変形開始時のオブジェクトの right/up/forward に射影する
        float localX = Vector3.Dot(correctedDelta, deformBaseRight);
        float localY = Vector3.Dot(correctedDelta, deformBaseUp);
        float localZ = Vector3.Dot(correctedDelta, deformBaseForward);

        // 小さな手ブレを無視
        if (Mathf.Abs(localX) < 1.0f) localX = 0.0f;
        if (Mathf.Abs(localY) < 1.0f) localY = 0.0f;
        if (Mathf.Abs(localZ) < 1.0f) localZ = 0.0f;

        float multiplierX = 1.0f + localX * deformSensitivity;
        float multiplierY = 1.0f + localY * deformSensitivity;
        float multiplierZ = 1.0f + localZ * deformSensitivity;

        multiplierX = Mathf.Clamp(multiplierX, minDeformMultiplier, maxDeformMultiplier);
        multiplierY = Mathf.Clamp(multiplierY, minDeformMultiplier, maxDeformMultiplier);
        multiplierZ = Mathf.Clamp(multiplierZ, minDeformMultiplier, maxDeformMultiplier);

        Vector3 newScale = new Vector3(
            deformBaseLocalScale.x * multiplierX,
            deformBaseLocalScale.y * multiplierY,
            deformBaseLocalScale.z * multiplierZ
        );

        if (IsInvalid(newScale))
        {
            Debug.LogError("UpdateDeformTransform: newScale が NaN/Infinity です。");
            return;
        }

        visualizationMesh.transform.localScale = newScale;

#if UNITY_EDITOR
        EditorUtility.SetDirty(visualizationMesh);
        SceneView.RepaintAll();
#endif
    }


    public void detectCollision()
    {
        // 変更点：　Physics.ComputePenetrationを用いて接触判定を行う　コライダーの種類にかかわらず判定可能
        bool isHitColliderOverlapped = false;

        Collider myCollider = target.GetComponent<Collider>();
        if (myCollider == null)
        {
            Debug.LogError("Target に Collider がありません。");
            return;
        }

        // 近傍のすべてのコライダーを取得（必要に応じて範囲調整）
        float searchRadius = myCollider.bounds.extents.magnitude + 0.2f;
        Collider[] nearbyColliders = Physics.OverlapSphere(target.transform.position, searchRadius);

        foreach (Collider other in nearbyColliders)
        {
            if (other == myCollider) continue; // 自分自身は無視

            Vector3 direction;
            float distance;

            bool isColliding = Physics.ComputePenetration(
                myCollider, target.transform.position, target.transform.rotation,
                other, other.transform.position, other.transform.rotation,
                out direction, out distance
            );

            if (isColliding)
            {
                currentPenetrationDistance = distance;
                currentPenetrationDirection = direction;

                // AB3: 仮想姿勢の補正方向を今回の接触法線に統一する。
                // 前の面の法線で押し戻さない。
                visualizationMesh.transform.position += direction * distance;

                isHitColliderOverlapped = true;

                if (!isCollisionEnter)
                {
                    collisionEnter();
                    isCollisionEnter = true;
                }

                collisionStay(other);
                collideObj = other.gameObject;
            }
        }

        // 離れたときの処理
        if (isCollisionEnter && !isHitColliderOverlapped)
        {
            currentPenetrationDistance = 0f;
            currentPenetrationDirection = Vector3.zero;

            collisionExit();
            isCollisionEnter = false;
            collideObj = null;
        }
    }


    public void GetDeviceTransformationRaw()
    {
        double[] matInput = new double[16];
        getTransform(deviceIdentifier, matInput);
        for (int ii = 0; ii < 16; ii++)
            if (ii % 4 != 3)
                matInput[ii] *= ScaleFactor;

        Matrix4x4 mat;
        mat.m00 = (float)matInput[0];
        mat.m01 = (float)matInput[1];
        mat.m02 = (float)matInput[2];
        mat.m03 = (float)matInput[3];
        mat.m10 = (float)matInput[4];
        mat.m11 = (float)matInput[5];
        mat.m12 = (float)matInput[6];
        mat.m13 = (float)matInput[7];
        mat.m20 = (float)matInput[8];
        mat.m21 = (float)matInput[9];
        mat.m22 = (float)matInput[10];
        mat.m23 = (float)matInput[11];
        mat.m30 = (float)matInput[12];
        mat.m31 = (float)matInput[13];
        mat.m32 = (float)matInput[14];
        mat.m33 = (float)matInput[15];
        DeviceTransformRaw = mat.transpose;

        //motonobasho position C
        DeviceTransformRaw.m03 -= Adjustposition.x;
        DeviceTransformRaw.m13 -= Adjustposition.y;
        DeviceTransformRaw.m23 -= Adjustposition.z;
    }

    private void SendContactpoints()
    {
        counter = 0;
        resetContactPointInfo(deviceIdentifier);
        for (int i = 0; i < ContactPointsInfo.Count; i++)
        {
            addContactPointInfo(deviceIdentifier,
                                Vector3ToDoubleArray(ContactPointsInfo[i].Location),
                                Vector3ToDoubleArray(ContactPointsInfo[i].Normal),
                                ContactPointsInfo[i].MaterialStiffness,
                                ContactPointsInfo[i].MaterialDamping,
                                Vector3ToDoubleArray(ContactPointsInfo[i].Location),
                                ContactPointsInfo[i].MaterialViscosity,
                                ContactPointsInfo[i].MaterialFrictionStatic,
                                ContactPointsInfo[i].MaterialFrictionDynamic,
                                Vector3ToDoubleArray(ContactPointsInfo[i].MatConstForceDir),
                                ContactPointsInfo[i].MaterialConstantForce,
                                Vector3ToDoubleArray(ContactPointsInfo[i].MatSpringDir),
                                ContactPointsInfo[i].MaterialSpring,
                                0.0f, 0.0f,
                                ContactPointsInfo[i].MaterialMass,
                                ContactPointsInfo[i].RigBodySpeed,
                                Vector3ToDoubleArray(ContactPointsInfo[i].RigBodyVelocity),
                                Vector3ToDoubleArray(ContactPointsInfo[i].RigBodyAngularVelocity),
                                ContactPointsInfo[i].RigBodyMass,
                                Vector3ToDoubleArray(ContactPointsInfo[i].ColImpulse),
                                ContactPointsInfo[i].PhxDeltaTime,
                                ContactPointsInfo[i].ImpulseDepth);
            counter++;

        }
        updateContactPointInfo(deviceIdentifier);

        try
        {
            Vector3 CubeSurfacePosition = calculateCollisionPoint(collideObj.GetComponent<Collider>());
            Vector3 CubesurfacePositionFromStartingPosition = startingPosition.transform.InverseTransformPoint(CubeSurfacePosition);

            
            //Debug.Log("tempPositionFromStartingPosition      " + CubesurfacePositionFromStartingPosition);
            Vector3 AnchoredPosition = Adjustposition + DeviceTransformRawWhenrefreshed+ (CubesurfacePositionFromStartingPosition * 10f);
            Vector3 anchorToSend = SelectAB5Anchor(AnchoredPosition);
            setAnchorPosition(deviceIdentifier, Vector3ToDoubleArray(anchorToSend));
            Debug.Log("Cubesurfaceposition   " + CubeSurfacePosition);
            Debug.Log("CubesurfacePositionFromStartingPosition" + CubesurfacePositionFromStartingPosition);
            Debug.Log("visualization" + visualizationMesh.transform.position);
            Debug.Log("current" + CurrentPosition);
            Debug.Log("AnchoredPosition" + AnchoredPosition);



        } catch (NullReferenceException)
        {
            //Debug.Log("Not detected any object");
        }
    }


    // AB5: AB3のアンカーの符号を保存し、Sweepの法線成分だけを利用する。
    // 単一接触で有効な投影が得られた場合だけ置き換える。
    // 接触情報の生成・DLL送信順序はAB3から変更しない。
    private Vector3 SelectAB5Anchor(Vector3 legacyAnchor)
    {
        if (ContactPointsInfo.Count != 1 || startingPosition == null)
            return legacyAnchor;

        Vector3 devicePosition = DeviceTransformRawWhenrefreshed + Adjustposition;
        Vector3 localOffset = startingPosition.transform.InverseTransformVector(blockedDeviceOffset);
        Vector3 normal = ContactPointsInfo[0].Normal;
        if (IsInvalid(devicePosition) || IsInvalid(legacyAnchor) ||
            IsInvalid(localOffset) || IsInvalid(normal) || normal.sqrMagnitude < 1e-8f)
            return legacyAnchor;

        normal.Normalize();
        Vector3 legacyError = devicePosition - legacyAnchor;
        float legacySigned = Vector3.Dot(legacyError, normal);
        float sweepDot = Vector3.Dot(localOffset, normal);
        if (float.IsNaN(legacySigned) || float.IsInfinity(legacySigned) ||
            float.IsNaN(sweepDot) || float.IsInfinity(sweepDot))
            return legacyAnchor;

        Vector3 result = legacyAnchor;
        bool useSweep = sweepDot > 0.0001f && Mathf.Abs(legacySigned) > 0.0001f;
        if (useSweep)
        {
            // AB3で確認された符号を保持し、変位を増やさない。
            float distance = Mathf.Min(sweepDot,
                Mathf.Min(Mathf.Abs(legacySigned), ab5MaxAnchorOffset));
            float signedDistance = Mathf.Sign(legacySigned) * distance;
            result = devicePosition - normal * signedDistance;
        }

        double now = EditorApplication.timeSinceStartup;
        if (now >= ab5NextAnchorLogTime)
        {
            ab5NextAnchorLogTime = now + 0.25;
            Vector3 sentError = devicePosition - result;
            Debug.Log("[AB5 Anchor]" +
                "\nMode = " + (useSweep ? "Sweep / AB3 sign" : "AB3 fallback") +
                "\nContact = " + ContactPointsInfo[0].ColliderName +
                "\nSweep offset(mm) = " + blockedDeviceOffset.magnitude.ToString("F4") +
                "\nSweep dot(mm) = " + sweepDot.ToString("F4") +
                "\nAB3 normal error(mm) = " + legacySigned.ToString("F4") +
                "\nAB5 normal error(mm) = " + Vector3.Dot(sentError, normal).ToString("F4") +
                "\nAB3 anchor error(mm) = " + legacyError.magnitude.ToString("F4") +
                "\nAB5 anchor error(mm) = " + sentError.magnitude.ToString("F4") +
                "\nNormal = " + normal.ToString("F4"));
        }
        return result;
    }

    public void UpdateCollision(Collider hitCollider)
    {
        UpdateForceOnCollision(hitCollider);
    }

    public void UpdateForceOnCollision(Collider collider)
    {
        // 変更点：　meshに接触した際の触覚フィードバックを調整する条件分岐を作成
        int sFac, vFac, impCorrection;
        sFac = 1;
        vFac = 0;

        HapticMaterial hapMat = collider.GetComponent<HapticMaterial>();
        if (hapMat != null)
        {
            impCorrection = -1;
            ContactPointInfo contInfo = new ContactPointInfo();

            Debug.Log("ContInfo");
            Debug.Log(contInfo.Location);

            contInfo.Normal = -startingPosition.transform.InverseTransformVector(calculateCollisionVector(collider));

            contInfo.MaterialMass = hapMat.hMass;

            // まず基本値を入れる
            contInfo.MaterialStiffness = hapMat.hStiffness * sFac;
            contInfo.MaterialDamping = hapMat.hDamping;

            // Mesh のときだけ penetration を使って調整
            if (getAttachedColliderType(collider) == colliderTypes.Mesh)
            {
                float penetration = currentPenetrationDistance;
                Debug.Log("penetration = " + penetration);

                // 剛性は前より控えめに
                contInfo.MaterialStiffness *= penetration * 1000f;

                // ダンピングを追加して振動を抑える
                contInfo.MaterialDamping = hapMat.hDamping + penetration * 300f;

                // 上限をかけて暴れを防ぐ
                contInfo.MaterialStiffness = Mathf.Clamp(contInfo.MaterialStiffness, 0f, 1.0f);
                contInfo.MaterialDamping = Mathf.Clamp(contInfo.MaterialDamping, 0f, 1.2f);
            }

            Debug.Log("stiffness = " + contInfo.MaterialStiffness);
            Debug.Log("damping = " + contInfo.MaterialDamping);

            contInfo.MaterialFrictionStatic = hapMat.hFrictionS;
            contInfo.MaterialFrictionDynamic = hapMat.hFrictionD;
            contInfo.MaterialViscosity = hapMat.hViscosity * vFac;
            contInfo.MaterialSpring = hapMat.hSpringMag;
            contInfo.MaterialConstantForce = hapMat.hConstForceMag;
            contInfo.MatConstForceDir = hapMat.hConstForceDir;

            if (hapMat.UseContactNormalCF)
            {
                contInfo.MatConstForceDir = contInfo.Normal;
                if (hapMat.ContactNormalInverseCF)
                {
                    contInfo.MatConstForceDir *= -1.0f;
                }
            }

            contInfo.MaterialSpring = hapMat.hSpringMag;
            contInfo.MatSpringDir = hapMat.hSpringDir;

            if (hapMat.SpringAnchorObj != null)
            {
                contInfo.MatSpringDir =
                    collisionMesh.transform.InverseTransformPoint(hapMat.SpringAnchorObj.transform.position) / ScaleFactor;
            }

            contInfo.RigBodySpeed = 0.0f;
            contInfo.RigBodyVelocity = Vector3.zero;
            contInfo.RigBodyAngularVelocity = Vector3.zero;
            contInfo.RigBodyMass = 1.0f;
            contInfo.ColImpulse = Vector3.zero;
            contInfo.PhxDeltaTime = Time.fixedDeltaTime;
            contInfo.ImpulseDepth = 0.0f;
            contInfo.ColliderName = collider.name;

            if (contInfo.Normal.magnitude > 0)
            {
                ContactPointsInfo.Add(contInfo);
            }

            LastContact = contInfo.Location;
            LastContactNormal = contInfo.Normal;
        }
    }

    //private bool CheckImpulseDirection(Collision collision)
    //{
    //    bool result = false;
    //    Vector3 ContPointSum = new Vector3(0.0f, 0.0f, 0.0f);

    //    for (int i = 0; i < collision.contactCount; i++)
    //    {

    //        ContPointSum = ContPointSum + startingPosition.transform.InverseTransformVector(collision.GetContact(i).normal);
    //    }

    //    float angle = Vector3.Angle(ContPointSum, collision.impulse);
    //    //Debug.Log("Normal / Impulse Angle: " + angle);

    //    if (angle > 150.0f)
    //    {
    //        result = true;
    //    }

    //    return result;
    //}

    // private bool TryGetBoxSdfResult(Collider boxCollider, out Vector3 closestPoint, out Vector3 normal, out float signedDistance)
    // {
    //     closestPoint = Vector3.zero;
    //     normal = Vector3.zero;
    //     signedDistance = float.PositiveInfinity;

    //     if (boxCollider == null)
    //         return false;

    //     BoxChouten boxChouten = new BoxChouten(boxCollider, visualizationMesh);
    //     signedDistance = boxChouten.SignedDistance(
    //         visualizationMesh.transform.position,
    //         out closestPoint,
    //         out normal
    //     );

    //     return true;
    // }

    private Vector3 calculateCollisionPoint(Collider hitCollider)
    {
        // 変更点：判定可能なコライダーの種類が増えたこと　partnerのコライダー（接触される側）のBoxは先行研究の内容、Meshが自分の成果である
        Collider partner = hitCollider;
        Vector3 collisionPoint = new Vector3(999, 999, 999);
        const float meshContactMargin = 0.002f;

        switch (getAttachedColliderType(visualizationMesh))
        {
            case colliderTypes.Box:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        collisionPoint = boxChouten.getClosestPoint(visualizationMesh);
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        MeshCollider meshCollider = partner as MeshCollider;
                        if (meshCollider != null)
                        {
                            MeshSDF meshSdf = new MeshSDF(meshCollider);

                            Vector3 cp, normal;
                            float d = meshSdf.SignedDistance(
                                visualizationMesh.transform.position,
                                out cp,
                                out normal
                            );

                            // AB3: 過去の面の接触点に固定せず、今回の最近傍点を使う。
                            collisionPoint = cp;

                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Capsule:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        collisionPoint = boxChouten.getClosestPoint(visualizationMesh);
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        MeshCollider meshCollider = partner as MeshCollider;
                        if (meshCollider != null)
                        {
                            MeshSDF meshSdf = new MeshSDF(meshCollider);

                            Vector3 cp, normal;
                            float d = meshSdf.SignedDistance(
                                visualizationMesh.transform.position,
                                out cp,
                                out normal
                            );

                            
                            
                            collisionPoint = cp;
                            
                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Sphere:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        collisionPoint = boxChouten.getClosestPoint(visualizationMesh);
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        MeshCollider meshCollider = partner as MeshCollider;
                        if (meshCollider != null)
                        {
                            MeshSDF meshSdf = new MeshSDF(meshCollider);

                            Vector3 cp, normal;
                            float d = meshSdf.SignedDistance(
                                visualizationMesh.transform.position,
                                out cp,
                                out normal
                            );

                            
                            
                            collisionPoint = cp;
                            
                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Mesh:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        collisionPoint = boxChouten.getClosestPoint(visualizationMesh);
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        if (partner != null)
                        {
                            collisionPoint = partner.ClosestPoint(visualizationMesh.transform.position);
                        }
                        break;
                    }
                }
                break;
            }
        }

        return collisionPoint;
    }

    private Vector3 calculateCollisionVector(Collider hitCollider)
    {
        // 変更点：判定可能なコライダーの種類が増えたこと　partnerのコライダー（接触される側）のBoxは先行研究の内容、Meshが自分の成果である
        Collider partner = hitCollider;
        Vector3 collisionVector = Vector3.zero;
        const float meshContactMargin = 0.01f;

        switch (getAttachedColliderType(visualizationMesh))
        {
            case colliderTypes.Box:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        boxChouten.getClosestPoint(visualizationMesh);
                        collisionVector = boxChouten.getHousenOfClosestSurface();
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        if (currentPenetrationDirection.sqrMagnitude > 1e-8f)
                        {
                            collisionVector = currentPenetrationDirection.normalized;
                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Capsule:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        boxChouten.getClosestPoint(visualizationMesh);
                        collisionVector = boxChouten.getHousenOfClosestSurface();
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        if (currentPenetrationDirection.sqrMagnitude > 1e-8f)
                        {
                            collisionVector = currentPenetrationDirection.normalized;
                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Sphere:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        boxChouten.getClosestPoint(visualizationMesh);
                        collisionVector = boxChouten.getHousenOfClosestSurface();
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        if (currentPenetrationDirection.sqrMagnitude > 1e-8f)
                        {
                            collisionVector = currentPenetrationDirection.normalized;
                        }
                        break;
                    }
                }
                break;
            }

            case colliderTypes.Mesh:
            {
                switch (getAttachedColliderType(partner))
                {
                    case colliderTypes.Box:
                    {
                        BoxChouten boxChouten = new BoxChouten(hitCollider, visualizationMesh);
                        boxChouten.getClosestPoint(visualizationMesh);
                        collisionVector = boxChouten.getHousenOfClosestSurface();
                        break;
                    }

                    case colliderTypes.Mesh:
                    {
                        if (partner != null)
                        {
                            Vector3 cp = partner.ClosestPoint(visualizationMesh.transform.position);
                            Vector3 dir = visualizationMesh.transform.position - cp;

                            if (dir.sqrMagnitude > 1e-8f)
                            {
                                collisionVector = dir.normalized;
                            }
                            else if (currentPenetrationDirection.sqrMagnitude > 1e-8f)
                            {
                                collisionVector = currentPenetrationDirection.normalized;
                            }
                        }
                        break;
                    }
                }
                break;
            }
        }

        return collisionVector;
    }

    private float calculateMeshPenetration(Collider hitCollider)
    {
        if (hitCollider == null)
            return 0f;

        MeshCollider meshCollider = hitCollider as MeshCollider;
        if (meshCollider == null)
            return 0f;

        MeshSDF meshSdf = new MeshSDF(meshCollider);

        Vector3 cp, normal;
        float d = meshSdf.SignedDistance(
            visualizationMesh.transform.position,
            out cp,
            out normal
        );

        // d < 0 のときだけめり込み
        float penetration = Mathf.Max(0f, -d);
        return penetration;
    }


    private colliderTypes getAttachedColliderType(GameObject checkTarget)
    {
        colliderTypes type = new colliderTypes();
        if (checkTarget.GetComponent<BoxCollider>())
            type = colliderTypes.Box;
        else if (checkTarget.GetComponent<CapsuleCollider>())
            type = colliderTypes.Capsule;
        else if (checkTarget.GetComponent<SphereCollider>())
            type = colliderTypes.Sphere;
        else if (checkTarget.GetComponent<MeshCollider>())
            type = colliderTypes.Mesh;
        else
            Debug.LogError("no corresponding collider attached");
        return type;
    }

    private colliderTypes getAttachedColliderType(Collider checkTarget)
    {
        colliderTypes type = new colliderTypes();
        if (checkTarget.GetComponent<BoxCollider>())
            type = colliderTypes.Box;
        else if (checkTarget.GetComponent<CapsuleCollider>())
            type = colliderTypes.Capsule;
        else if (checkTarget.GetComponent<SphereCollider>())
            type = colliderTypes.Sphere;
        else if (checkTarget.GetComponent<MeshCollider>())
            type = colliderTypes.Mesh;
        else
            Debug.LogError("no corresponding collider attached");
        return type;
    }

    private void collisionEnter()
    {
        Debug.Log("OnCollisionEnter");
    }

    private void collisionStay(Collider hitCollider)
    {
        Debug.Log("OnCollisionStay");

        if (hitCollider.name != "Sphere")
        {
            //Debug.Log(hitCollider);
            UpdateCollision(hitCollider);
            enableAndDisable = true;
        }
    }

    private void collisionExit()
    {
        Debug.Log("OnCollisionExit");
        ContactPointsInfo.Clear();
        resetContactPointInfo(deviceIdentifier);
        lastMeshCorrectionNormal = Vector3.zero;
        hasLastMeshCorrectionNormal = false;
    }

    private Vector3 DoubleArrayToVector3(double[] darray)
    {
        Vector3 vec3out;

        vec3out.x = (float)darray[0];
        vec3out.y = (float)darray[1];
        vec3out.z = (float)darray[2];

        return vec3out;
    }

    // オブジェクトが意図しない挙動を起こしたとき用のチェック関数
    private static bool IsInvalid(Vector3 v)
    {
        return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
               float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z);
    }

    private static bool IsInvalid(Quaternion q)
    {
        return float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z) || float.IsNaN(q.w) ||
               float.IsInfinity(q.x) || float.IsInfinity(q.y) || float.IsInfinity(q.z) || float.IsInfinity(q.w);
    }

    private static Vector3 SafeNormalize(Vector3 v)
    {
        if (IsInvalid(v) || v.sqrMagnitude < 1e-8f)
        {
            return Vector3.zero;
        }

        return v.normalized;
    }

    private static double[] Vector3ToDoubleArray(Vector3 vec)
    {
        double[] darray = new double[3];

        darray[0] = vec.x;
        darray[1] = vec.y;
        darray[2] = vec.z;

        return darray;
    }
}

enum colliderTypes
{
    Box,
    Capsule,
    Sphere,
    Mesh
}