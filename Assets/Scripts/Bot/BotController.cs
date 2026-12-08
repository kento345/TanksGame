using Mono.Cecil.Cil;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.GraphicsBuffer;

public class BotController : MonoBehaviour
{
    [Header("移動,回転設定")]
    Vector2 _inputVer;           //入力方向
    float _currentNearDistance;   //現在の近い距離
    
    GameObject _nearPlayer;      //近くのPlayer  
    GameObject _previousPlayer;  //前回のPlayer

    public Vector2 InputVer => _inputVer;  //入力値を参照

    [Header("攻撃設定")]
    [SerializeField] private float _bulletSpeed = 5f;  //弾速(BulletControllerの弾速と同じにする)
    private Vector3 _moveTarget = Vector3.zero;  
    private bool _hasMove = false;

    [Header("判定")]
    [SerializeField] private LayerMask _objectLayer;
    [SerializeField] private LayerMask _playerLayer;
    private float _direction = 5f; //Rayの距離
    Ray _ray = default; //Ray
    RaycastHit _hit = default; //RayHit情報

    //-----Component-----


    //-----Script-----
    MoveController _move = null;            //移動Script
    private AttackController _attack = null;   //攻撃Script
    private StateManager _state = null;      //ステートScript
    private SensorController _sensor = null; //センサーScript

    void Start()
    {
        _move  = GetComponent<MoveController>();
        _attack = GetComponent<AttackController>();
        _state = GetComponent<StateManager>();
        _sensor = GetComponentInChildren<SensorController>();
    }

    // Update is called once per frame
    void Update()
    {
        /*
         *-----BOTの行動パターン-----
         * 行動攻撃処理に移行できるのか
         * 　|-攻撃中return
         * 一番近くのPlayerを探査,登録
         *   |
         * ターゲット追跡
         *   |-ターゲットとの距離が指定以上中は追跡
         * チャージに移行
         *   |-距離が指定以上はチャージ
         * 移動停止,ターゲット方向に回転
         *   |-センサーに触れるまで回転
         * センサーがターゲットに触れたら攻撃
         *   |-
         *   
         */
        switch (_state._botState)
        {
            case BotState.None:
                //移動停止
                OnMove(Vector2.zero);
                if(_inputVer == Vector2.zero)
                {
                    _state.SetBotState(BotState.Search);
                }
                break;
            case BotState.Search:
                SearchPlayer();
                break;
            case BotState.Chase:
                Chase(_nearPlayer.transform.position);
                break;
            case BotState.Aime:
                Aime(_nearPlayer);
                break;
            case BotState.NormalAttack:
                Attack(_nearPlayer,AttackMode.Normal);
                break;
            case BotState.BounceAttack:
                Attack(_nearPlayer, AttackMode.Bounce);
                break;
            case BotState.Cooldown:
                break;
            case BotState.Dead:
                break;
        }  
    }

    /// <summary>
    /// Rayを作りPlayerの判定
    /// </summary>
    /// <returns></returns>
    bool CheckObj(Vector3 target)
    {
        Vector3 origin = transform.position + new Vector3(0, 0.5f, 0) + 0.8f * transform.forward;
        Vector3 dir = new Vector3(target.x, target.y + 0.5f, target.z) - origin;
        _ray = new Ray(origin, dir);
        Debug.DrawRay(origin, dir, Color.red);

        return Physics.Raycast(_ray, out _hit, dir.magnitude, _objectLayer);
    }

    /// <summary>
    /// 最も近いプレイヤーを検索し、nearPlayer と curentNearDistance を更新する。
    /// </summary>
    /// <remarks>自身および previousPlayer を除外し、GameManager.Instance.playerList の各プレイヤーとの距離を Vector3.Distance
    /// で比較する。最短距離が見つかれば nearPlayer に割り当て、curentNearDistance を更新する。処理開始時に curentNearDistance は Mathf.Infinity
    /// で初期化される。</remarks>
    void SearchPlayer()
    {
        //初期化
        _currentNearDistance = Mathf.Infinity;
        _nearPlayer = null;
        Vector3 myPos = transform.position;

        //PlayerListの中で一番近いPlayerを検索,取得
        //foreach (GameObject p in JoinDataHolder.instance.GetPlayerData.Keys)
        foreach (GameObject p in Manager.Instance.TargetList)
        {
            //除外処理(自身,null,前回のターゲット,死亡者)
            if (p == gameObject || p == null || p == _previousPlayer) continue;
            HitController life = p.GetComponent<HitController>();
            if(life != null)
            {
                // 死亡しているなら除外
                if (!life.IsAlive) continue;
            }

            //2点間の距離計算
            Vector3 dist = p.transform.position - myPos;
            //大小判別二乗の距離が出る
            float sqrDist = dist.sqrMagnitude;

            //_currentNearDistanceより小さい場合登録
            if (sqrDist < _currentNearDistance)
            {
                _currentNearDistance = sqrDist;
                _nearPlayer = p;
            }
        }
        if(_nearPlayer != null)
        {
            _state.SetBotState(BotState.Chase);
        }
        else
        {
            _state.SetBotState(BotState.None);
            return;
        }
    }

    /// <summary>
    /// 追跡処理
    /// </summary>
    void Chase(Vector3 targetPosition)
    {        //相手までの角度計算
        float angle = Vector3.SignedAngle(transform.forward,
                          Direction(targetPosition),
                          Vector3.up);

        if (Mathf.Abs(angle) > 5f)
        {
            //回転
            OnMove(new Vector2(Mathf.Sign(angle), 0f));
        }
        else
        {
            //正面移動
            OnMove(new Vector2(0, 1));
            if (Distance(targetPosition) <= 5f)
            {
                OnMove(Vector2.zero);
                _state.SetBotState(BotState.Aime);
                return;
            }
        }
    }

    void Aime(GameObject target)
    {
        _attack.Attack(AttackState.Aim, AttackMode.Normal);
        Vector3 targetPos = PredictPosition(target);

        Vector3 targetDir = Direction(targetPos);
        if (targetPos.sqrMagnitude < 0.01f)
        {
            OnMove(Vector2.zero);
        }
        float angle = Vector3.SignedAngle(transform.forward,
                                  targetDir,
                                  Vector3.up);

        if (Mathf.Abs(angle) > 5f)
        {
            //回転(-1->左, 1->右)
            OnMove(new Vector2(Mathf.Sign(angle), 0f));
        }
        else
        {
            //正面
            OnMove(Vector2.zero);
            if (!CheckObj(targetPos))
            {
                _state.SetBotState(BotState.NormalAttack);
                return;
            }
            else
            {
                _state.SetBotState(BotState.BounceAttack);
                return;
            }
        }
    }


    void Attack(GameObject target, AttackMode state)
    {
        if (Distance(target.transform.position) >= 5f)
        {
            OnMove(Vector2.zero);
            _state.SetBotState(BotState.Chase);
            return;
        }

        Vector3 targetPos = PredictPosition(target);

        // 反射攻撃
        if (state == AttackMode.Bounce)
        {
            if (!FindBounceDirection(target, out Vector3 shotDir))
            {
                OnMove(Vector2.zero);
                _state.SetBotState(BotState.Chase);
                return;
            }

            Vector3 aimPos = transform.position + shotDir * 10f;

            if (TargetRotate(aimPos))
            {
                Debug.Log("反射");
                _attack.Attack(AttackState.Attack, AttackMode.Bounce);
            }

            return;
        }

        // 通常攻撃
        if (TargetRotate(targetPos))
        {
            _attack.Attack(AttackState.Attack, AttackMode.Normal);
        }
    }


    /// <summary>
    /// 相手の予測位置(予測位置 = 現在位置 + 速度 * 時間)
    /// </summary>
    /// <param name="target"></param>
    /// <returns></returns>
    Vector3 PredictPosition(GameObject target)
    {
        //現在位置
        Vector3 targetPos = target.transform.position;
        Rigidbody rb = target.GetComponent<Rigidbody>();
        if(rb == null) { return targetPos; }

        float dist = Distance(targetPos);
        
        //到達時間 = 距離 ÷ 弾速
        float flightTime = dist / _bulletSpeed;

        Vector3 predictedPos = targetPos + rb.linearVelocity * flightTime;
        predictedPos.y = transform.position.y;

        return predictedPos;
    }

    bool TargetRotate(Vector3 targetPos)
    {
        Vector3 targetDir = Direction(targetPos);
        if (targetPos.sqrMagnitude < 0.01f)
        {
            OnMove(Vector2.zero);
            return false;
        }
        float angle = Vector3.SignedAngle(transform.forward,
                                  targetDir,
                                  Vector3.up);

        if (Mathf.Abs(angle) > 5f)
        {
            //回転(-1->左, 1->右)
            OnMove(new Vector2(Mathf.Sign(angle), 0f));
            return false;
        }
        else
        {
            //正面
            OnMove(Vector2.zero);
            return true;
        }
    }

    /// <summary>
    /// 二点間の距離
    /// </summary>
    /// <param name="targetPosition"></param>
    /// <returns></returns>
    float Distance(Vector3 targetPosition)
    {
        Vector3 dist = targetPosition - transform.position;
        dist.y = 0f;
        return dist.magnitude;
    }

    /// <summary>
    /// ターゲット方向(正規化)
    /// </summary>
    /// <param name="targetPosition"></param>
    /// <returns></returns>
    Vector3 Direction(Vector3 targetPosition)
    {
        Vector3 dir = targetPosition - transform.position;
        dir.y = 0;
        dir.Normalize();
        return dir; 
    }

    /// <summary>
    /// 入力値などの変更
    /// </summary>
    /// <param name="context"></param>
    void OnMove(Vector2 context)
    {
        _move.SetMoveInput(context);
        _inputVer = context;
    }

    /// <summary>
    /// 移動,攻撃処理を停止
    /// </summary>
    /// <param name="x"></param>
    public void OnMoveStop(bool x)
    {
        if (_move == null || _attack == null) { return; }
        _move.enabled = x;
        _attack.enabled = x;
    }



    /// <summary>
    /// 反射後にターゲットへ当たる発射方向を検索
    /// </summary>

    bool FindBounceDirection(
        GameObject target,
        out Vector3 shotDirection)
    {
        shotDirection = Vector3.zero;

        Vector3 origin = transform.position
                       + Vector3.up * 0.5f
                       + transform.forward * 0.8f;

        // 最短距離を保存
        float minDistance = Mathf.Infinity;

        // 最適な方向
        Vector3 bestDirection = Vector3.zero;

        // 5度ずつ方向を調べる
        for (int angle = 0; angle < 360; angle += 5)
        {
            Vector3 dir = Quaternion.Euler(0, angle, 0)
                        * transform.forward;

            // 1回目の衝突判定
            if (!Physics.Raycast(
                origin, dir, out RaycastHit firstHit,
                30f, _objectLayer))
            {
                continue;
            }

            // ターゲットに直接当たった場合は除外
            if (firstHit.collider.transform.root.gameObject == target)
                continue;

            // 反射方向
            Vector3 reflectDir =
                Vector3.Reflect(dir, firstHit.normal).normalized;

            Vector3 reflectOrigin =
                firstHit.point + reflectDir * 0.05f;

            // 2回目の衝突判定
            if (Physics.Raycast(
                reflectOrigin, reflectDir,
                out RaycastHit secondHit,
                30f, _playerLayer))
            {
                if (secondHit.collider.transform.root.gameObject != target)
                    continue;

                // 反射前 + 反射後の距離
                float totalDistance =
                    firstHit.distance + secondHit.distance;

                // 最短経路を保存
                if (totalDistance < minDistance)
                {
                    minDistance = totalDistance;
                    bestDirection = dir;
                }
            }
        }

        // 最適な経路が見つかった場合
        if (minDistance < Mathf.Infinity)
        {
            shotDirection = bestDirection;
            return true;
        }

        return false;
    }


}
