using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NonameGame
{
    /// <summary>
    /// Спавнит тестовых ботов в загруженном уровне. Не участвует в лобби и ротации.
    /// </summary>
    public class BotSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject _botPrefab;
        [SerializeField] private int _botCount = 1;
        [SerializeField] private float _spawnDelay = 1.5f;
        [SerializeField] private float _lateralSpacing = 1.2f;
        [SerializeField] private int _levelBuildIndex = 1;

        private bool _spawned;
        private float _timer;

        private void Update()
        {
            if (_spawned || _botPrefab == null)
                return;

            NetworkRunner runner = FusionNetworkManager.Runner;
            if (runner == null)
                runner = FindAnyObjectByType<NetworkRunner>();

            if (runner == null || !runner.IsRunning)
                return;

            Scene scene = SceneManager.GetSceneByBuildIndex(_levelBuildIndex);
            if (!scene.isLoaded)
                return;

            InGameManager manager = InGameManager.Instance;
            if (manager == null)
                return;

            _timer += Time.deltaTime;
            if (_timer < _spawnDelay)
                return;

            SpawnBots(runner, manager);
            _spawned = true;
        }

        private void SpawnBots(NetworkRunner runner, InGameManager manager)
        {
            StartingPointBehaviour[] points = manager.startingPoints;
            BotWaypointPath path = FindAnyObjectByType<BotWaypointPath>();
            if (path != null)
                path.EnsureInitialized();

            for (int i = 0; i < _botCount; i++)
            {
                Vector3 position = transform.position;
                Quaternion rotation = transform.rotation;

                if (path != null && path.Count > 0)
                {
                    position = path[0].Position + Vector3.up * 0.5f;
                }
                else
                {
                    int pointIndex = i + 1;
                    if (points != null && pointIndex < points.Length && points[pointIndex] != null)
                    {
                        position = points[pointIndex].SpawnPosition;
                        rotation = points[pointIndex].SpawnRotation;
                    }
                }

                float offset = (i - (_botCount - 1) * 0.5f) * _lateralSpacing;
                position += rotation * Vector3.right * offset;

                runner.Spawn(_botPrefab, position, rotation, inputAuthority: null,
                    onBeforeSpawned: OnBeforeBotSpawned);
            }

            Debug.Log($"[BotSpawner] Spawned {_botCount} bot(s) on level {_levelBuildIndex}.");
        }

        private void OnBeforeBotSpawned(NetworkRunner runner, NetworkObject spawnedObject)
        {
            PlayerRaceData raceData = spawnedObject.GetComponent<PlayerRaceData>();
            if (raceData != null)
                raceData.MarkAsBot();

            if (spawnedObject.GetComponent<BotAgent>() == null)
                spawnedObject.gameObject.AddComponent<BotAgent>();
        }
    }
}