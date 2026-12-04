using UnityEngine;

[RequireComponent(typeof(BombCarrier), typeof(PlayerController))]
public class AIInputProvider : MonoBehaviour, IInputProvider
{
    private enum AIState { Wander, Chase, Flee, Recover, Taunt, Separate }
    [Header("Decisao")]
    [SerializeField] private float decisionInterval = 0.2f;
    [SerializeField] private float awarenessRadius = 6f;
    [Header("Obstaculos e Chao")]
    [SerializeField] private float jumpCheckDistance = 0.4f;
    [SerializeField] private float groundAheadOffset = 0.5f;
    [SerializeField] private float groundCheckDistance = 1.5f;
    [SerializeField] private LayerMask obstacleLayer;
    [Header("Wander")]
    [SerializeField] private float wanderRadius = 5f;
    [SerializeField] private float wanderInterval = 3f;
    [SerializeField] private float separationRadius = 1.5f;
    [Header("Dispersao")]
    [SerializeField] private float dangerDistance = 5f;
    [SerializeField] private float safeDistance = 7f;
    [SerializeField] private float spacingLookAhead = 1.5f;
    [SerializeField] private float spacingCommitment = 0.65f;
    private float spacingTimer, spacingDirection;
    [Header("Dash")]
    [SerializeField] private float fleeDashDistance = 2f;
    [SerializeField] private float chaseDashDistance = 3f;
    [SerializeField] private float dashTravelDistance = 4f;
    [Header("Anti-obstaculo")]
    [SerializeField] private float stuckCheckInterval = 0.8f;
    [SerializeField] private float stuckMovementThreshold = 0.3f;
    [SerializeField] private float recoveryDuration = 1f;
    [Header("Provocacao opcional")]
    [SerializeField] private bool enableTaunt = false;
    [SerializeField] private float tauntMinDistance = 4f;
    [SerializeField] private float tauntDuration = 1.5f;
    [Header("Debug")]
    [SerializeField] private AIState currentState;
    public float VisionMultiplier { get; set; } = 1f;

    private BombCarrier carrier, target, previousHolder;
    private PlayerController controller;
    private PlayerElimination elimination;
    private Collider2D body;
    private float horizontal, decisionTimer, stuckTimer, recoveryTimer;
    private float wanderTimer, wanderX, tauntTimer, tauntX;
    private float detourTimer, detourX, detourDirection;
    private float jumpCooldown;
    [SerializeField] private float fleeCommitment = 1.1f;
    [SerializeField] private float jumpCommitment = 0.65f;
    private float fleeLock, airLock, airDirection, fleeDirection;
    private float chaseProgressTimer, bestChaseDistance = float.MaxValue;
    private float escapeSide = 1f;
    private int inputFrame = -1;
    private bool jump, dash;
    private Vector2 lastPosition;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
    private Vector2 Position => transform.position;
    private Vector2 Center => body != null ? (Vector2)body.bounds.center : Position;
    private float HalfWidth => body != null ? body.bounds.extents.x : 0.2f;
    private Vector2 Feet => body != null ? new Vector2(body.bounds.center.x, body.bounds.min.y + 0.08f) : Position;

    private void Awake()
    {
        carrier = GetComponent<BombCarrier>();
        controller = GetComponent<PlayerController>();
        elimination = GetComponent<PlayerElimination>();
        foreach (var c in GetComponents<Collider2D>())
            if (!c.isTrigger) { body = c; break; }
        horizontal = Random.value < 0.5f ? -1f : 1f;
        PickWander();
        lastPosition = Position;
        stuckTimer = stuckCheckInterval;
    }

    private void UpdateAI()
    {
        jump = dash = false;
        var manager = BombManager.Instance;
        if (manager == null || Time.timeScale == 0f ||
            manager.Phase == BombManager.MatchPhase.WaitingToStart ||
            manager.Phase == BombManager.MatchPhase.Finished ||
            (elimination != null && elimination.IsDead))
        { horizontal = 0f; return; }

        float dt = Time.deltaTime;
        decisionTimer -= dt; recoveryTimer -= dt;
        wanderTimer -= dt; tauntTimer -= dt; detourTimer -= dt;
        jumpCooldown -= dt; spacingTimer -= dt;
        fleeLock -= dt; airLock -= dt; chaseProgressTimer -= dt;
        var holder = manager.CurrentCarrier;
        if (holder != previousHolder)
        {
            previousHolder = holder;
            target = null;
            decisionTimer = recoveryTimer = detourTimer = tauntTimer = fleeLock = airLock = 0f;
            bestChaseDistance = float.MaxValue; chaseProgressTimer = 1.8f; spacingTimer = 0f;
        }
        if (controller.IsDashing) return;
        if (!controller.IsGrounded && airLock > 0f)
        {
            horizontal = airDirection;
            return;
        }
        if (decisionTimer <= 0f)
        {
            Decide(manager, holder);
            decisionTimer = Mathf.Max(0.05f, decisionInterval);
        }
        CheckStuck();
        CheckMovement();
    }

    private void Decide(BombManager manager, BombCarrier holder)
    {
        if (recoveryTimer > 0f && carrier.HasBomb) return;
        float threatRange = Mathf.Min(Mathf.Max(0f, awarenessRadius * VisionMultiplier),
            currentState == AIState.Flee ? Mathf.Max(dangerDistance, safeDistance) : dangerDistance);
        bool danger = Valid(holder) && Vector2.Distance(Position, holder.transform.position) <= threatRange;
        if (carrier.HasBomb)
        {
            currentState = AIState.Chase;
            if (!Valid(target))
                target = FindTarget(manager);
            if (target != null)
            {
                Chase();
                return;
            }
        }
        else if (danger)
        {
            target = holder;
            bool enteringFlee = currentState != AIState.Flee;
            currentState = AIState.Flee;
            spacingTimer = 0f;
            float dx = Position.x - holder.transform.position.x;
            float away = Mathf.Abs(dx) > 0.25f ? Mathf.Sign(dx) : (horizontal != 0f ? Mathf.Sign(horizontal) : escapeSide);
            if (enteringFlee || fleeLock <= 0f)
            {
                fleeDirection = away;
                // Parede alta: inverte uma vez e mantém a saída.
                if (Wall(away) && !CanClearWall(away) && !Wall(-away))
                    fleeDirection = -away;
                fleeLock = fleeCommitment;
            }
            horizontal = fleeDirection;
            recoveryTimer = 0f;
            return;
        }
        target = null;
        recoveryTimer = 0f;
        bool crowded = false;
        foreach (var other in manager.ActivePlayers)
        {
            if (!Valid(other) || other == holder) continue;
            Vector2 d = Position - (Vector2)other.transform.position;
            if (Mathf.Abs(d.y) < 0.7f && Mathf.Abs(d.x) < separationRadius)
            { crowded = true; break; }
        }
        bool atWall = Wall(-1f) || Wall(1f);
        if (crowded || atWall || (currentState == AIState.Separate && spacingTimer > 0f))
        {
            if (currentState != AIState.Separate || spacingTimer <= 0f ||
                !SafeSpacingDirection(spacingDirection, holder))
            {
                float left = SpacingScore(manager, holder, -1f);
                float right = SpacingScore(manager, holder, 1f);
                spacingDirection = Mathf.Max(left, right) <= -90f ? 0f :
                    (Mathf.Abs(left - right) < 0.05f ? (Random.value < 0.5f ? -1f : 1f) : (left > right ? -1f : 1f));
                spacingTimer = spacingCommitment;
            }
            currentState = AIState.Separate;
            horizontal = spacingDirection;
            wanderTimer = 0f;
            return;
        }
        // A provocacao permanece opcional e nunca substitui a fuga.
        if (enableTaunt && Valid(holder) && controller.IsGrounded &&
            Vector2.Distance(Position, holder.transform.position) > Mathf.Max(tauntMinDistance, dangerDistance) &&
            Vector2.Distance(Position, holder.transform.position) <= awarenessRadius * VisionMultiplier &&
            Ground(-1f, 0.8f) && Ground(1f, 0.8f) && !Wall(-1f) && !Wall(1f))
        {
            if (currentState != AIState.Taunt && Random.value < 0.04f)
            { tauntX = Position.x; tauntTimer = tauntDuration; currentState = AIState.Taunt; }
            if (currentState == AIState.Taunt && tauntTimer > 0f)
            {
                if (Position.x > tauntX + 0.45f) horizontal = -1f;
                else if (Position.x < tauntX - 0.45f) horizontal = 1f;
                else if (horizontal == 0f) horizontal = 1f;
                return;
            }
        }
        currentState = AIState.Wander;
        if (wanderTimer <= 0f || Mathf.Abs(wanderX - Position.x) < 0.3f) PickWander();
        float dir = Mathf.Sign(wanderX - Position.x);
        if (!SafeSpacingDirection(dir, holder))
        {
            dir = SafeSpacingDirection(-dir, holder) ? -dir : 0f;
            if (dir != 0f) wanderX = Position.x + dir * wanderRadius;
        }
        horizontal = dir;
    }

    private bool SafeSpacingDirection(float dir, BombCarrier holder)
    {
        if (dir == 0f || Wall(dir) || !Ground(dir, groundAheadOffset)) return false;
        if (Valid(holder) && Vector2.Distance(Position, holder.transform.position) <= awarenessRadius * VisionMultiplier)
        {
            Vector2 next = Position + Vector2.right * dir * spacingLookAhead;
            if (Vector2.Distance(next, holder.transform.position) < dangerDistance) return false;
        }
        return true;
    }

    private float SpacingScore(BombManager manager, BombCarrier holder, float dir)
    {
        if (!SafeSpacingDirection(dir, holder)) return -100f;
        Vector2 next = Position + Vector2.right * dir * spacingLookAhead;
        float score = Ground(dir, spacingLookAhead) ? 1f : -2f;
        if (Solid(Center, Vector2.right * dir, spacingLookAhead + HalfWidth, out _)) score -= 4f;
        foreach (var other in manager.ActivePlayers)
        {
            if (!Valid(other) || other == holder) continue;
            Vector2 p = other.transform.position;
            if (Mathf.Abs(p.y - Position.y) >= 0.7f) continue;
            float distance = Mathf.Abs(next.x - p.x);
            score -= Mathf.Max(0f, separationRadius - distance) * 3f;
            // Favorece espaco livre, inclusive quando a repulsao simetrica se cancela.
            score += Mathf.Clamp(distance - Mathf.Abs(Position.x - p.x), -1f, 1f);
        }
        return score;
    }

    private void Chase()
    {
        Vector2 delta = (Vector2)target.transform.position - Position;
        float distance = delta.magnitude;
        if (distance < bestChaseDistance - 0.25f)
        { bestChaseDistance = distance; chaseProgressTimer = 1.8f; }
        if (chaseProgressTimer <= 0f && detourTimer <= 0f && controller.IsGrounded)
        {
            escapeSide = -escapeSide;
            detourDirection = escapeSide;
            if (Wall(detourDirection) && !CanClearWall(detourDirection)) detourDirection *= -1f;
            detourX = Position.x + detourDirection * 1.8f;
            detourTimer = 1.1f;
            chaseProgressTimer = 2.5f;
            bestChaseDistance = distance;
        }
        if (detourTimer > 0f)
        {
            if ((detourX - Position.x) * detourDirection > 0.05f)
            { horizontal = detourDirection; return; }
            detourTimer = 0f;
            if (controller.IsGrounded && delta.y > 0.35f)
            {
                horizontal = Mathf.Sign(delta.x);
                RequestJump();
                return;
            }
        }
        // Se existe uma plataforma solida entre o bot e o alvo,
        // procura primeiro a extremidade mais proxima.
        if (delta.y > 0.35f && Mathf.Abs(delta.x) < 1.2f && controller.IsGrounded &&
            Solid(Center, Vector2.up, Mathf.Min(delta.y + 0.3f, 3.2f), out var ceiling))
        {
            Bounds b = ceiling.collider.bounds;
            float left = b.min.x - HalfWidth - 0.18f;
            float right = b.max.x + HalfWidth + 0.18f;
            float leftCost = Mathf.Abs(Position.x - left) + (Wall(-1f) ? 10f : 0f);
            float rightCost = Mathf.Abs(Position.x - right) + (Wall(1f) ? 10f : 0f);
            detourX = leftCost < rightCost ? left : right;
            detourDirection = Mathf.Sign(detourX - Position.x);
            detourTimer = Mathf.Clamp(Mathf.Abs(detourX - Position.x) / 2f + 0.5f, 0.7f, 4f);
            horizontal = detourDirection;
            return;
        }
        // Nao oscila horizontalmente quando o alvo esta logo acima.
        horizontal = Mathf.Abs(delta.x) < 0.15f ? 0f : Mathf.Sign(delta.x);
        if (delta.y > 0.35f && Mathf.Abs(delta.x) < 0.3f && controller.IsGrounded && !Solid(Center, Vector2.up, 0.45f, out _))
            RequestJump();
    }

    private void CheckMovement()
    {
        if (!controller.IsGrounded) return;
        if (currentState == AIState.Chase && Valid(target) && detourTimer <= 0f &&
            target.transform.position.y - Position.y > 0.25f &&
            Mathf.Abs(target.transform.position.x - Position.x) < 1.5f &&
            !Solid(Center, Vector2.up, 0.4f, out _)) RequestJump();
        if (horizontal == 0f) return;
        float dir = Mathf.Sign(horizontal);
        if (currentState == AIState.Separate && (Wall(dir) || !Ground(dir, groundAheadOffset)))
        { horizontal = 0f; spacingTimer = 0f; decisionTimer = 0f; return; }
        if (Wall(dir))
        {
            if (CanClearWall(dir)) RequestJump();
            else if (currentState == AIState.Flee)
            {
                if (!Wall(-dir) || CanClearWall(-dir))
                { horizontal = fleeDirection = -dir; fleeLock = fleeCommitment; RequestJump(); }
                else RequestJump();
            }
            else if (recoveryTimer <= 0f)
            {
                horizontal = -dir;
                detourDirection = horizontal;
                detourX = Position.x + horizontal * 1.6f;
                detourTimer = 0.9f;
                recoveryTimer = 0.6f;
                RequestJump();
            }
            return;
        }
        if (!Ground(dir, groundAheadOffset))
        {
            if (currentState == AIState.Chase || currentState == AIState.Flee || currentState == AIState.Recover)
                RequestJump();
            else { horizontal = -dir; wanderX = Position.x + horizontal * wanderRadius; tauntTimer = 0f; }
            return;
        }
        if (jump || target == null || detourTimer > 0f) return;
        float distance = Vector2.Distance(Position, target.transform.position);
        bool wantsDash = currentState == AIState.Flee && distance <= fleeDashDistance ||
            currentState == AIState.Chase && distance > 1f && distance <= chaseDashDistance &&
            Mathf.Abs(target.transform.position.y - Position.y) < 0.5f;
        if (wantsDash && !Solid(Center, Vector2.right * dir, dashTravelDistance + HalfWidth, out _))
        {
            for (float d = 0.5f; d <= dashTravelDistance; d += 0.5f)
                if (!Ground(dir, d)) return;
            dash = true; // PlayerController continua controlando o cooldown.
        }
    }

    private void RequestJump()
    {
        if (jumpCooldown > 0f || !controller.IsGrounded || controller.VerticalVelocity > 0.1f ||
            !HasJumpSupport()) return;
        jump = true;
        airDirection = horizontal;
        airLock = jumpCommitment;
        jumpCooldown = 0.35f;
    }

    private bool HasJumpSupport()
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector2 origin = Feet + Vector2.up * 0.05f + Vector2.right * (HalfWidth * 0.65f * i);
            if (Solid(origin, Vector2.down, 0.22f, out var hit) && hit.normal.y >= 0.5f) return true;
        }
        return false;
    }

    private void CheckStuck()
    {
        stuckTimer -= Time.deltaTime;
        if (stuckTimer > 0f) return;
        stuckTimer = Mathf.Max(0.3f, stuckCheckInterval);
        float moved = Vector2.Distance(Position, lastPosition);
        lastPosition = Position;
        if (horizontal == 0f || !controller.IsGrounded || recoveryTimer > 0f ||
            (currentState == AIState.Taunt || currentState == AIState.Separate) || moved >= stuckMovementThreshold) return;
        if (currentState == AIState.Flee)
        {
            fleeDirection = -Mathf.Sign(horizontal);
            horizontal = fleeDirection;
            fleeLock = fleeCommitment;
            RequestJump();
            return;
        }
        detourTimer = 0f;
        horizontal = -horizontal;
        recoveryTimer = recoveryDuration;
        currentState = AIState.Recover;
        RequestJump();
    }

    private bool Valid(BombCarrier other) => other != null && other != carrier && other.gameObject.activeInHierarchy;
    private BombCarrier FindTarget(BombManager manager)
    {
        BombCarrier best = null, fallback = null;
        float score = float.MaxValue;
        foreach (var other in manager.ActivePlayers)
        {
            if (!Valid(other)) continue;
            fallback = other;
            Vector2 d = (Vector2)other.transform.position - Position;
            float cost = d.magnitude + Mathf.Abs(d.y);
            if (cost < score) { score = cost; best = other; }
        }
        return best != null ? best : fallback;
    }
    private void PickWander()
    { wanderX = Position.x + Random.Range(-wanderRadius, wanderRadius); wanderTimer = wanderInterval * Random.Range(0.8f, 1.2f); }
    private bool CanClearWall(float dir)
    {
        // Aproximacao: testa se a parede termina abaixo da altura util do salto.
        return !Solid(Center + Vector2.up * 2.2f, Vector2.right * dir,
            HalfWidth + jumpCheckDistance, out _);
    }
    private bool Wall(float dir) => Solid(Center, Vector2.right * dir, HalfWidth + jumpCheckDistance, out _);
    private bool Ground(float dir, float distance) => Solid(Feet + Vector2.right * dir * (HalfWidth + distance), Vector2.down, groundCheckDistance, out _);
    private bool Solid(Vector2 origin, Vector2 direction, float distance, out RaycastHit2D nearest)
    {
        nearest = default;
        float best = float.MaxValue;
        int count = Physics2D.RaycastNonAlloc(origin, direction, hits, distance, obstacleLayer);
        for (int i = 0; i < count; i++)
        {
            var c = hits[i].collider;
            if (c == null || c.isTrigger || c.transform == transform || c.transform.IsChildOf(transform) || c.GetComponentInParent<BombCarrier>() != null) continue;
            if (hits[i].distance < best) { best = hits[i].distance; nearest = hits[i]; }
        }
        return nearest.collider != null;
    }
    public float GetHorizontal()
    {
        if (inputFrame != Time.frameCount)
        {
            inputFrame = Time.frameCount;
            UpdateAI();
        }
        return horizontal;
    }
    public bool JumpPressed() => jump;
    public bool DashPressed() => dash;
}
