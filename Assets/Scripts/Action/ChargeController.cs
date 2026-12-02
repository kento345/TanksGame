using UnityEngine;
using UnityEngine.UI;

public class ChargeController : MonoBehaviour
{
    [SerializeField] private float _maxChargeTime = 1.5f;
    [SerializeField] private Image _gaugeImage = null;
    private const float METER_SPEED = 1.0f;
    private Coroutine _meter = null;
    private AttackController _attackController = null;
    private StateManager _stateManager = null;

    private void Awake()
    {
        _attackController = GetComponent<AttackController>();
        _stateManager = GetComponent<StateManager>();
        //初期化
        _gaugeImage.fillAmount = 0;
    }

    private void Update()
    {
        float speed = 1f / _maxChargeTime;

        if (_stateManager._attackState == AttackState.Aim)
        {
            _gaugeImage.fillAmount += speed * Time.deltaTime;
        }
        else
        {
            _gaugeImage.fillAmount = 0;
        }
    }
}
