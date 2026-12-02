using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    //入力値
    Vector2 _inputVer;
    //入力値を参照
    public Vector2 InputVer => _inputVer;

    //-----Script-----
    private StateManager _state;
    private MoveController _move;
    private AttackController _attack;

    private void Awake()
    {
        _state = GetComponent<StateManager>();
        _move = GetComponent<MoveController>();
        _attack = GetComponent<AttackController>();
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
    /// 攻撃処理
    /// </summary>
    /// <param name="context"></param>
    public void OnShot1(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            _attack.Attack(AttackState.Aim, AttackMode.Normal);
        }
        if (context.canceled)
        {
            _attack.Attack(AttackState.Attack, AttackMode.Normal);
        }
    }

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
