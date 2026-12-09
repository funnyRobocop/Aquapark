using UnityEngine;

namespace NonameGame
{
    /// <summary>
    /// Простой навигатор бота: ведёт персонажа по цепочке BotWaypoint,
    /// проверяет обрыв и препятствие, добавляет задержки и ошибки.
    /// </summary>
    public class BotAgent : MonoBehaviour, IBotInputSource
    {
        [Header("Path")]
        [SerializeField] private BotWaypointPath _path;
        [SerializeField] private float _waypointReachRadius = 1.5f;

        [Header("Sensors")]
        [SerializeField] private float _lookAheadDistance = 5f;
        [SerializeField] private float _groundProbeDistance = 6f;
        [SerializeField] private float _obstacleProbeDistance = 2.6f;
        [SerializeField] private float _probeRadius = 0.35f;
        [SerializeField] private float _sideProbeDistance = 1.8f;
        [SerializeField] private float _sideProbeAngle = 35f;

        [Header("Humanization")]
        [SerializeField] private float _reactionMin = 0.15f;
        [SerializeField] private float _reactionMax = 0.3f;
        [SerializeField] private float _lateralOffset = 1.0f;
        [SerializeField] private float _directionErrorDegrees = 8f;
        [SerializeField] private float _microPauseMin = 0.2f;
        [SerializeField] private float _microPauseMax = 0.5f;
        [SerializeField] private float _microPauseIntervalMin = 8f;
        [SerializeField] private float _microPauseIntervalMax = 15f;
        [SerializeField] private float _jumpMistakeChance = 0.1f;
        [SerializeField] private float _jumpMistakeExtraDelay = 0.18f;

        [Header("Obstacle Waiting")]
        [SerializeField] private float _waitForWindowSeconds = 0.35f;
        [SerializeField] private float _maxWaitSeconds = 1.5f;

        private PlayerController _controller;
        private PlayerRaceData _raceData;
        private LayerMask _groundMask;
        private LayerMask _obstacleMask;

        private int _waypointIndex;
        private Vector3 _lastPosition;
        private Vector3 _stuckPosition;
        private float _stuckTimer;
        private float _sideOffset;
        private float _directionError;
        private float _reactionTimer;
        private float _microPauseTimer;
        private float _microPauseInterval;
        private float _blockedTimer;
        private float _clearTimer;
        private bool _waitingForWindow;
        private bool _jumpRequested;
        private bool _finished;
        private bool _isInitialized;

        public bool IsFinished => _finished;
        public bool IsMoving { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _raceData = GetComponent<PlayerRaceData>();
            _groundMask = ~((1 << 8) | (1 << 10) | (1 << 11) | (1 << 6));
            _obstacleMask = (1 << 0) | (1 << 6) | (1 << 13);
            _lastPosition = transform.position;
            _stuckPosition = transform.position;
            _microPauseInterval = Random.Range(_microPauseIntervalMin, _microPauseIntervalMax);
            RandomizeSteering();
        }

        private void Start()
        {
            InitializePath();
        }

        public void NotifyFinished()
        {
            _finished = true;
            IsMoving = false;
        }

        public bool TryGetInput(float deltaTime, out NetworkInputData input)
        {
            input = new NetworkInputData
            {
                Move = Vector2.zero,
                CameraRotationY = 0f,
                SpacePressed = false,
                PushPressed = false,
                GrabHeld = false,
            };

            if (_finished)
                return true;

            InitializePath();
            if (!_isInitialized)
                return true;

            if (_raceData != null && _raceData.HasFinished)
                return true;

            DetectTeleport();
            AdvanceWaypoint();

            Vector3 target = GetTargetPoint();
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = transform.forward;
            direction = Quaternion.Euler(0f, _directionError, 0f) * direction;
            direction.Normalize();

            _reactionTimer = Mathf.Max(0f, _reactionTimer - deltaTime);

            bool obstacleBlocked = IsObstacleBlocked(direction, out RaycastHit obstacleHit);
            bool gapAhead = !HasGroundAhead(direction);

            if (obstacleBlocked)
            {
                _clearTimer = 0f;
                HandleObstacle(direction, obstacleHit, deltaTime);
            }
            else if (_waitingForWindow)
            {
                _clearTimer += deltaTime;
                if (_clearTimer >= _waitForWindowSeconds)
                    _waitingForWindow = false;
            }

            if (gapAhead && _controller != null && _controller.IsGrounded)
                RequestJump();

            UpdateMicroPause(deltaTime, gapAhead || obstacleBlocked);
            UpdateStuck(deltaTime);

            if (_microPauseTimer > 0f || _waitingForWindow)
            {
                _microPauseTimer = Mathf.Max(0f, _microPauseTimer - deltaTime);
                IsMoving = false;
                return true;
            }

            if (_jumpRequested && _reactionTimer <= 0f)
            {
                _jumpRequested = false;
                input.SpacePressed = true;
            }

            input.Move = new Vector2(direction.x, direction.z).normalized;
            IsMoving = true;
            return true;
        }

        private void InitializePath()
        {
            if (_isInitialized)
                return;

            if (_path == null)
                _path = FindAnyObjectByType<BotWaypointPath>();

            if (_path == null)
                return;

            _path.EnsureInitialized();
            if (_path.Count == 0)
                return;

            _waypointIndex = _path.FindClosestIndex(transform.position);
            _isInitialized = true;
        }

        private void AdvanceWaypoint()
        {
            if (_waypointIndex < 0 || _waypointIndex >= _path.Count)
                return;

            int lastIndex = _path.Count - 1;
            while (_waypointIndex < lastIndex)
            {
                Vector3 waypointPosition = _path[_waypointIndex].Position;
                Vector3 flatDelta = waypointPosition - transform.position;
                flatDelta.y = 0f;

                float reach = _waypointReachRadius + Mathf.Abs(_sideOffset);
                if (flatDelta.sqrMagnitude > reach * reach)
                    break;

                _waypointIndex++;
                RandomizeSteering();
            }
        }

        private Vector3 GetTargetPoint()
        {
            Vector3 waypointPosition = _path[_waypointIndex].Position;
            Vector3 forward = waypointPosition - transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = transform.forward;

            Vector3 right = Vector3.Cross(Vector3.up, forward.normalized);
            return waypointPosition + right * _sideOffset;
        }

        private bool HasGroundAhead(Vector3 direction)
        {
            Vector3 origin = transform.position + direction * _lookAheadDistance + Vector3.up * 0.6f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                    _groundProbeDistance, _groundMask, QueryTriggerInteraction.Ignore))
                return false;

            return hit.normal.y > 0.3f;
        }

        private bool IsObstacleBlocked(Vector3 direction, out RaycastHit hit)
        {
            Vector3 origin = transform.position + Vector3.up * 1.0f + direction * 0.6f;
            if (!Physics.SphereCast(origin, _probeRadius, direction, out hit,
                    _obstacleProbeDistance, _obstacleMask, QueryTriggerInteraction.Ignore))
                return false;

            // Пологие поверхности (склоны, ступени) не считаем препятствием.
            return hit.normal.y <= 0.55f;
        }

        private void HandleObstacle(Vector3 direction, RaycastHit hit, float deltaTime)
        {
            if (hit.normal.y > 0.55f && hit.distance < 1.2f)
            {
                RequestJump();
                return;
            }

            bool isMovingObstacle = IsMovingObstacle(hit.collider);
            int side = ChooseSide(direction);

            if (isMovingObstacle)
            {
                _blockedTimer += deltaTime;
                if (side == 0 && _blockedTimer < _maxWaitSeconds)
                {
                    _waitingForWindow = true;
                    return;
                }

                _blockedTimer = 0f;
                _waitingForWindow = false;
                if (side != 0)
                    _sideOffset = Mathf.MoveTowards(_sideOffset, side * _lateralOffset, deltaTime * 6f);
                else
                    RequestJump();
                return;
            }

            if (side != 0)
            {
                _sideOffset = Mathf.MoveTowards(_sideOffset, side * _lateralOffset, deltaTime * 4f);
                return;
            }

            RequestJump();
        }

        private int ChooseSide(Vector3 direction)
        {
            bool leftClear = IsDirectionClear(Quaternion.Euler(0f, -_sideProbeAngle, 0f) * direction);
            bool rightClear = IsDirectionClear(Quaternion.Euler(0f, _sideProbeAngle, 0f) * direction);

            if (leftClear && !rightClear)
                return -1;
            if (rightClear && !leftClear)
                return 1;
            if (leftClear && rightClear)
                return Random.value < 0.5f ? -1 : 1;
            return 0;
        }

        private static bool IsMovingObstacle(Collider collider)
        {
            if (collider == null)
                return false;

            return collider.GetComponentInParent<Rotator>() != null
                || collider.GetComponentInParent<Pendulum>() != null
                || collider.GetComponentInParent<Mover>() != null
                || collider.GetComponentInParent<GateTrap>() != null
                || collider.GetComponentInParent<BoxingGlove>() != null;
        }

        private bool IsDirectionClear(Vector3 direction)
        {
            Vector3 origin = transform.position + Vector3.up * 1.0f + direction * 0.6f;
            return !Physics.SphereCast(origin, _probeRadius, direction, out RaycastHit _,
                _sideProbeDistance, _obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private void RequestJump()
        {
            if (_jumpRequested || _reactionTimer > 0f)
                return;

            _reactionTimer = Random.Range(_reactionMin, _reactionMax);
            if (Random.value < _jumpMistakeChance)
                _reactionTimer += _jumpMistakeExtraDelay;

            _jumpRequested = true;
        }

        private void UpdateMicroPause(float deltaTime, bool nearHazard)
        {
            if (nearHazard || _waitingForWindow)
                return;

            _microPauseInterval -= deltaTime;
            if (_microPauseInterval > 0f)
                return;

            _microPauseInterval = Random.Range(_microPauseIntervalMin, _microPauseIntervalMax);
            _microPauseTimer = Random.Range(_microPauseMin, _microPauseMax);
        }

        private void UpdateStuck(float deltaTime)
        {
            if (_waitingForWindow)
            {
                _stuckTimer = 0f;
                _stuckPosition = transform.position;
                return;
            }

            _stuckTimer += deltaTime;
            if (_stuckTimer < 2f)
                return;

            bool stuck = (transform.position - _stuckPosition).sqrMagnitude < 0.25f;
            _stuckTimer = 0f;
            _stuckPosition = transform.position;

            if (!stuck)
                return;

            _waypointIndex = _path.FindClosestIndex(transform.position);
            RandomizeSteering();
        }

        private void DetectTeleport()
        {
            if ((transform.position - _lastPosition).sqrMagnitude <= 9f)
            {
                _lastPosition = transform.position;
                return;
            }

            _lastPosition = transform.position;
            _waypointIndex = _path.FindClosestIndex(transform.position);
            _blockedTimer = 0f;
            _waitingForWindow = false;
            _jumpRequested = false;
            _reactionTimer = 0f;
            RandomizeSteering();
        }

        private void RandomizeSteering()
        {
            _sideOffset = Random.Range(-_lateralOffset, _lateralOffset);
            _directionError = Random.Range(-_directionErrorDegrees, _directionErrorDegrees);
        }

        private void OnDrawGizmosSelected()
        {
            if (_path == null)
                return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < _path.Count; i++)
            {
                if (i == _waypointIndex)
                    Gizmos.color = Color.yellow;

                Gizmos.DrawSphere(_path[i].Position, 0.25f);
                Gizmos.color = Color.cyan;
            }
        }
    }
}