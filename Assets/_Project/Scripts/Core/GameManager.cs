
using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CastleHealth castleHealth;
    [SerializeField] private EnemySpawner enemySpawner;

    [Header("Gameplay Settings")]
    [SerializeField, Min(1)]
    private int escapeDamage = 1;

    public GameState CurrentState { get; private set; }
        = GameState.Playing;

    public event Action<GameState> OnStateChanged;

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (castleHealth == null || enemySpawner == null)
        {
            Debug.LogError(
                "GameManager references are missing.", this);

            enabled = false;
            return;
        }

        enemySpawner.EnemyEscaped += HandleEnemyEscaped;

        castleHealth.OnHealthChanged += HandleCastleHealthChanged;
        castleHealth.OnDestroyed += HandleCastleDestroyed;
    }

    private void OnDisable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.EnemyEscaped -= HandleEnemyEscaped;
        }

        if (castleHealth != null)
        {
            castleHealth.OnHealthChanged -= HandleCastleHealthChanged;
            castleHealth.OnDestroyed -= HandleCastleDestroyed;
        }
    }

    private void HandleEnemyEscaped()
    {
        if (CurrentState != GameState.Playing)
            return;

        castleHealth.TakeDamage(escapeDamage);
    }

    private void HandleCastleHealthChanged(CastleHealth castle)
    {
        Debug.Log(
            $"Castle HP: {castle.CurrentHealth}/{castle.MaxHealth}");
    }

    private void HandleCastleDestroyed(CastleHealth castle)
    {
        if (CurrentState != GameState.Playing)
            return;

        CurrentState = GameState.Defeat;

        enemySpawner.StopSpawning();

        Time.timeScale = 0f;

        Debug.Log("GAME OVER! Castle destroyed.");

        OnStateChanged?.Invoke(CurrentState);
    }

    private void OnDestroy()
    {
        if (CurrentState == GameState.Defeat)
        {
            Time.timeScale = 1f;
        }
    }
}
