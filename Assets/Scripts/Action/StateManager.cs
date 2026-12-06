using System;
using UnityEngine;

/// <summary>
/// 移動ステート
/// </summary>
public enum MoveState
{
    Idle, //停止状態
    Walk, //移動状態
}
/// <summary>
/// 攻撃ステート
/// 攻撃力と統一可
/// </summary>
public enum AttackState
{
    None,    //なし
    Aim,  //チャージ中
    Attack,  //攻撃中
    Cooldown //クールダウン中
}
/// <summary>
/// 攻撃力
/// </summary>
public enum AttackMode
{
    Normal,   //弱攻撃
    Bounce, //強攻撃
}
/// <summary>
/// 状態ステート
/// </summary>
public enum State
{
    None,      //なし
    Rigid      //硬直中
}

public enum BotState
{
    None,
    Search,
    Chase,
    Aime,
    NormalAttack,
    BounceAttack,
    Cooldown,
    Dead,
}

public class StateManager : MonoBehaviour
{
    public MoveState _moveState {  get; private set; } = MoveState.Idle;
    public AttackState _attackState { get; private set; } = AttackState.None;
    public AttackMode _attackMode { get;private set; }   = AttackMode.Normal;
    public State _state { get; private set; } = State.None;

    public BotState _botState { get; private set; } = BotState.None;

    /// <summary>
    /// ステート更新
    /// </summary>
    public void UpdateMoveState(Vector2 inputVer)
    {
        _moveState = inputVer.sqrMagnitude > 0.01 ? MoveState.Walk:MoveState.Idle;
    }

    public void SetAttackState(AttackState state)
    {
        _attackState = state;
    }
    public void SetAttackMode(AttackMode power)
    {
        _attackMode = power;
    }
    public void SetState(State State)
    {
        _state = State;
    }

    public void SetBotState(BotState state)
    {
        _botState = state;
    }
}
