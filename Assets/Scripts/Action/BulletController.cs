using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;

public enum Reflection
{
    None,
    Zero,
    One,
}

public class BulletController : MonoBehaviour
{
    //EXPLOSION_PREFAB
    [SerializeField] private ParticleSystem _explosionPrefab = null;
    private const float SPEED = 5f;
    private Reflection _reflection = Reflection.None;
    
    //public GameObject _Owner { get; private set; }

    [SerializeField] private LayerMask _hitLayer = default;
    [SerializeField] private LayerMask _playerHitLayer = default;

    Rigidbody _rb = null;
    AttackController _attackController = null;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

   private void FixedUpdate()
    {
        if(_reflection == Reflection.None) { return; }

        Vector3 move = transform.forward * SPEED * Time.fixedDeltaTime;


        _rb.MovePosition(transform.position + move);
    }

    public void Shot(Vector3 startPos, AttackMode state)
    {
        transform.position = startPos;
        if(state == AttackMode.Bounce)
        {
            _reflection = Reflection.One;
        }
        else
        {
            _reflection = Reflection.Zero;
        }
    }

    void Bounce(Vector3 normal)
    {
        Vector3 reflectedDirection = Vector3.Reflect(transform.forward, normal).normalized;

        reflectedDirection.y = 0f;

        transform.rotation = Quaternion.LookRotation(
            reflectedDirection,
            Vector3.up);
    }

    /// <summary>
    /// AttackController取得,方向取得
    /// </summary>
    /// <param name="controller"></param>
    /// <param name="a"></param>
    public void SetAttackController(AttackController controller ,float a)
    {
        _attackController = controller;
    }

/*    /// <summary>
    /// 生成者を認識
    /// </summary>
    /// <param name="owner"></param>
    public void SetOwner(GameObject owner)
    {
        _Owner = owner;
    }*/

    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & _hitLayer) != 0)
        {
            if(_reflection == Reflection.One)
            {
                Bounce(collision.contacts[0].normal);
                _reflection = Reflection.Zero;
                return;
            }
            _attackController.BulletDestory();
            ParticleSystem effect = Instantiate(_explosionPrefab, transform.position, Quaternion.identity);
            effect.Play();
            Destroy(this.gameObject);
        }

        if (((1 << collision.gameObject.layer) & _playerHitLayer) != 0)
        {
            _attackController.BulletDestory();
            ParticleSystem obj = Instantiate(_explosionPrefab, transform.position, Quaternion.identity);
            obj.Play();
            Destroy(this.gameObject);
        }
    }
}
