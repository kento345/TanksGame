using Mono.Cecil.Cil;
using TMPro;
using Unity.VisualScripting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.GraphicsBuffer;

public class BotController : MonoBehaviour
{
    [Header("移動,回転設定")]
    Vector2 _inputVer = Vector2.zero;           //入力方向
    float _currentNearDistance = 0.0f;   //現在の近い距離
    
    GameObject _nearPlayer = null;      //近くのPlayer  
    GameObject _previousPlayer = null;  //前回のPlayer

    public Vector2 InputVer => _inputVer;  //入力値を参照

    [Header("攻撃設定")]
    [SerializeField] private float _bulletSpeed = 5f;  //弾速(BulletControllerの弾速と同じにする)

    [Header("判定")]
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private LayerMask _playerLayer;
    Ray _ray = default; //Ray
    RaycastHit _hit = default; //RayHit情報

    int _bounceAngle = -90;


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
         * 一定の距離に入ったら照準(照準中は移動できない)
         *   |-ターゲットと離れたら当てられなくても攻撃してreturn
         * ターゲットが正面なら攻撃に移行
         *   |-正面にいるが間に障害物がある場合反射
         *      |-反射の場合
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
    bool CheckPlayer(Vector3 target)
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f + Vector3.forward * 0.8f;
        Vector3 dir = (target - origin).normalized;
        _ray = new Ray(origin, dir);
        Debug.DrawRay(origin, dir, Color.red);

        return Physics.Raycast(_ray, out _hit, dir.magnitude, _playerLayer);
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
        Vector3 targetPos = PredictTargetPos(target);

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
            if (CheckPlayer(target.transform.position))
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
        Vector3 targetPos = PredictTargetPos(target);
        if (Distance(targetPos) >= 5f)
        {
            OnMove(Vector2.zero);
            _state.SetBotState(BotState.Chase);
            return;
        }

        // 反射攻撃
        if (state == AttackMode.Bounce)
        {
            Vector3 bouncePoint = A();
            if(bouncePoint != Vector3.zero)
            {
                Debug.Log("目標地点"+ bouncePoint);
            }
            return;
        }

        // 通常攻撃
        if (TargetRotate(targetPos))
        {
            _attack.Attack(AttackState.Attack, AttackMode.Normal);
        }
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



    Vector3 PredictTargetPos(GameObject target)
    {
        Vector3 targetPos = target.transform.position;
        float dist = Distance(targetPos);
        //rb
        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if (!targetRb) {return targetPos;}

        //弾の移動時間 = 距離/速度
        float time = dist / _bulletSpeed;

        return targetPos + targetRb.linearVelocity * time;  
    }

    Vector3 A()
    {
        Vector3 origin = transform.position
                       + Vector3.up * 0.1f
                       + transform.forward * 0.8f;

        Vector3 direction = transform.forward;

        Vector3 rayDire = Quaternion.Euler(0, _bounceAngle, 0) * direction;

        // 壁判定
        if (Physics.Raycast(origin, rayDire, out _hit, 100f, _groundLayer))
        {
            Debug.DrawRay(origin, rayDire * _hit.distance, Color.red);

            Vector3 refl = Vector3.Reflect(rayDire, _hit.normal);
            Vector3 reflectOrigin = _hit.point + refl * 0.01f;

            // Player判定
            if (Physics.Raycast(reflectOrigin, refl, out RaycastHit playerHit, 100f, _playerLayer))
            {
                Debug.DrawRay(reflectOrigin, refl * playerHit.distance, Color.green);

                Debug.Log("反射経路発見!");

                _bounceAngle = -90;
                return _hit.point;
            }
        }

        // 次のフレームで5度変更
        _bounceAngle += 5;

        if (_bounceAngle >= 90)
        {
            _bounceAngle = -90;
        }

        return Vector3.zero;
    }
}
