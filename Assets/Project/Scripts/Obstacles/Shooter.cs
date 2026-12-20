using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace NonameGame
{
    public class Shooter : MonoBehaviour
    {
        [SerializeField] private Transform muzzlePoint;

        [Header("Стрельба")]
        [SerializeField] private float shotInterval = 2f;
        [SerializeField] private float shotForce = 14f;

        private List<ThrowableItem> throwableItemPool = new List<ThrowableItem>();
        private readonly HashSet<ThrowableItem> _syncedItems = new HashSet<ThrowableItem>();

        private NetworkRunner _runner;
        private bool _initialSyncDone;
        private float _poolSyncStartTime;
        private bool _timerInitialized;
        private float _nextShotTime;
        private float _nextAuthorityRequestTime;

        private void Awake()
        {
            throwableItemPool.AddRange(GetComponentsInChildren<ThrowableItem>(true));

            foreach (var item in throwableItemPool)
            {
                if (item != null)
                    item.HideForPoolBeforeSpawn();
            }
        }

        private void Update()
        {
            if (_runner == null || !_runner.IsRunning)
            {
                _runner = NetworkRunner.GetRunnerForGameObject(gameObject);
                if (_runner == null)
                    _runner = FindAnyObjectByType<NetworkRunner>();
                if (_runner == null || !_runner.IsRunning)
                    return;
            }

            if (!_initialSyncDone)
            {
                if (_poolSyncStartTime <= 0f)
                    _poolSyncStartTime = Time.time + 0.5f;

                if (Time.time >= _poolSyncStartTime)
                {
                    bool allSynced = true;
                    foreach (var item in throwableItemPool)
                    {
                        if (item == null || _syncedItems.Contains(item))
                            continue;

                        if (item.Object == null || !item.Object.IsValid)
                        {
                            allSynced = false;
                            continue;
                        }

                        if (item.IsInPool)
                            item.EnterPoolLocal();
                        else if (!item.IsHeld)
                            item.ForceActiveFromPool();

                        _syncedItems.Add(item);
                    }

                    if (allSynced)
                        _initialSyncDone = true;
                }
            }
            else
            {
                foreach (var item in throwableItemPool)
                {
                    if (item == null || item.Object == null || !item.Object.IsValid)
                        continue;

                    if (item.IsInPool && item.gameObject.activeSelf)
                        item.EnterPoolLocal();
                    else if (!item.IsInPool && !item.gameObject.activeSelf)
                        item.LeavePoolLocal();
                }
            }

            if (!_initialSyncDone || !_runner.IsSharedModeMasterClient)
                return;

            float now = SimulationTimeProvider.Instance != null
                ? SimulationTimeProvider.Time
                : (float)_runner.SimulationTime;

            if (!_timerInitialized)
            {
                _timerInitialized = true;
                _nextShotTime = now + shotInterval;
                _nextAuthorityRequestTime = now;
            }

            if (now >= _nextAuthorityRequestTime)
            {
                _nextAuthorityRequestTime = now + 0.25f;

                for (int i = 0; i < throwableItemPool.Count; i++)
                {
                    var item = throwableItemPool[i];
                    if (item == null || item.Object == null || !item.Object.IsValid)
                        continue;

                    if (item.IsInPool && !item.HasStateAuthority)
                        item.Object.RequestStateAuthority();
                }
            }

            if (now >= _nextShotTime)
            {
                _nextShotTime = now + shotInterval;
                TryShoot();
            }
        }

        private void TryShoot()
        {
            if (muzzlePoint == null)
                return;

            ThrowableItem firstReady = null;

            for (int i = 0; i < throwableItemPool.Count; i++)
            {
                var item = throwableItemPool[i];
                if (item == null || item.Object == null || !item.Object.IsValid)
                    continue;

                if (item.IsInPool)
                {
                    firstReady = item;
                    break;
                }
            }

            if (firstReady == null)
                return;

            if (!firstReady.HasStateAuthority)
            {
                firstReady.Object.RequestStateAuthority();
                return;
            }

            Vector3 force = muzzlePoint.forward * shotForce;
            firstReady.FireFromShooter(muzzlePoint.position, muzzlePoint.rotation, force);
        }
    }
}
