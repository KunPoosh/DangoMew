using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;
    [SerializeField] private Transform player;
    [SerializeField] private EnemyKnockback enemyKnockback;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float chaseSpeed = 2.8f;

    [Header("Detect")]
    [SerializeField] private float detectRange = 4f;
    [SerializeField] private float stopDistance = 0.8f;
    [SerializeField] private float patrolArriveThreshold = 0.05f;

    private bool _movingToRight = true;

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (visualRoot == null)
            visualRoot = transform;

        if (enemyKnockback == null)
            enemyKnockback = GetComponent<EnemyKnockback>();
    }

    private void FixedUpdate()
    {
        // 击退期间，AI暂停接管移动，让 EnemyKnockback 自己处理速度
        if (enemyKnockback != null && enemyKnockback.IsInKnockback)
        {
            return;
        }

        if (player == null)
        {
            Patrol();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        if (distanceToPlayer <= detectRange)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    private void Patrol()
    {
        if (leftPoint == null || rightPoint == null)
        {
            SetHorizontalVelocity(0f);
            return;
        }

        float targetX = _movingToRight ? rightPoint.position.x : leftPoint.position.x;
        float deltaX = targetX - transform.position.x;

        if (Mathf.Abs(deltaX) <= patrolArriveThreshold)
        {
            _movingToRight = !_movingToRight;
            targetX = _movingToRight ? rightPoint.position.x : leftPoint.position.x;
            deltaX = targetX - transform.position.x;
        }

        float dir = Mathf.Sign(deltaX);

        SetHorizontalVelocity(dir * moveSpeed);
        UpdateFacing(dir);
    }

    private void ChasePlayer()
    {
        float deltaX = player.position.x - transform.position.x;

        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            SetHorizontalVelocity(0f);
            return;
        }

        float dir = Mathf.Sign(deltaX);

        SetHorizontalVelocity(dir * chaseSpeed);
        UpdateFacing(dir);
    }

    private void SetHorizontalVelocity(float x)
    {
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void UpdateFacing(float dir)
    {
        if (Mathf.Approximately(dir, 0f) || visualRoot == null)
            return;

        Vector3 scale = visualRoot.localScale;
        scale.x = Mathf.Abs(scale.x) * (dir > 0f ? 1f : -1f);
        visualRoot.localScale = scale;
    }

    public void SetPlayer(Transform target)
    {
        player = target;
    }
}