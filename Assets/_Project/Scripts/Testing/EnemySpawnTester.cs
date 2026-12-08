
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemySpawnTester : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;

    [SerializeField] private int enemiesPerBatch = 6;
    [SerializeField] private float spawnInterval = 1f;

    private IEnumerator Start()
    {
        for (int batch = 1; batch <= 2; batch++)
        {
            Debug.Log($"Starting test batch {batch}");

            for (int i = 0; i < enemiesPerBatch; i++)
            {
                EnemyMovement enemy = spawner.SpawnEnemy();

                if (enemy == null)
                    yield break;

                EnemyHealth health =
                    enemy.GetComponent<EnemyHealth>();

                Debug.Log(
                    $"Spawned ID: {enemy.GetInstanceID()} | " +
                    $"HP: {health.CurrentHealth} | " +
                    $"Active: {spawner.ActiveCount} | " +
                    $"Inactive: {spawner.InactiveCount} | " +
                    $"Total: {spawner.TotalCount}");

                yield return new WaitForSeconds(spawnInterval);
            }

            yield return new WaitUntil(
                () => spawner.ActiveCount == 0);

            Debug.Log($"Batch {batch} completed.");

            yield return new WaitForSeconds(2f);
        }

        Debug.Log("Enemy pooling test completed.");
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.hKey.wasPressedThisFrame)
        {
            EnemyHealth enemy =
                FindAnyObjectByType<EnemyHealth>();

            if (enemy != null)
            {
                Debug.Log($"Killing enemy ID: " +
                    enemy.GetComponent<EnemyMovement>()
                         .GetInstanceID());

                enemy.TakeDamage(enemy.MaxHealth);
            }
        }
    }
}
