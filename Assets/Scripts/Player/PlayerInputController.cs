using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    //入力
    [SerializeField] private InputActionReference _moveAction = null;
    [SerializeField] private InputActionReference _shot1Action = null;
    [SerializeField] private InputActionReference _shot2Action = null;


    Vector2 _inputVer = Vector2.zero;
    //入力値を参照
    public Vector2 InputVer => _inputVer;

    //-----Script-----
    private StateManager _state = null;
    private MoveController _move = null;
    private AttackController _attack = null;

    private void Awake()
    {
        _state = GetComponent<StateManager>();
        _move = GetComponent<MoveController>();
        _attack = GetComponent<AttackController>();
    }

    /// <summary>
    /// キー入力の登録
    /// </summary>
    void OnEnable()
    {
        _moveAction.action.Enable();
        _moveAction.action.performed += OnMove;
        _moveAction.action.canceled += OnMove;
        _shot1Action.action.Enable();
        _shot1Action.action.performed += OnShot1;
        _shot1Action.action.canceled += OnShot1;
        _shot2Action.action.Enable();
        _shot2Action.action.performed += OnShot2;
        _shot2Action.action.canceled += OnShot2;
    }

    /// <summary>
    /// キー入力の解除
    /// </summary>
    void OnDisable()
    {
        _moveAction.action.Disable();
        _moveAction.action.performed -= OnMove;
        _moveAction.action.canceled -= OnMove;
        _shot1Action.action.Disable();
        _shot1Action.action.performed -= OnShot1;
        _shot1Action.action.canceled -= OnShot1;
        _shot2Action.action.Disable();
        _shot2Action.action.performed -= OnShot2;
        _shot2Action.action.canceled -= OnShot2;
    }


    /// <summary>
    /// 移動処理
    /// </summary>
    /// <param name="context"></param>
    public void OnMove(InputAction.CallbackContext context)
    {
        _inputVer = context.ReadValue<Vector2>();
        //入力の更新
        //state.UpdateMoveState(inputVer);
        _move.SetMoveInput(_inputVer);
    }


    /// <summary>
    /// 通常弾の発射
    /// </summary>
    /// <param name="context"></param>
    public void OnShot1(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            Debug.Log("Shot1");
            _attack.Attack(AttackState.Aim, AttackMode.Normal);
        }
        if (context.canceled)
        {
            Debug.Log("Shot1End");
            _attack.Attack(AttackState.Attack, AttackMode.Normal);
        }
    }

    /// <summary>
    /// バウンド弾の発射
    /// </summary>
    /// <param name="context"></param>
    public void OnShot2(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _attack.Attack(AttackState.Aim, AttackMode.Bounce);
        }
        if (context.canceled)
        {
            _attack.Attack(AttackState.Attack, AttackMode.Bounce);
        }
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
}
