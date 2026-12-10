using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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

    [Header("Time Controls")]
    [SerializeField] private bool enableKeyboardControls = true;

    public bool IsPaused { get; private set; }
    public float SelectedSpeed { get; private set; } = 1f;
    public bool IsFinished => CurrentState != GameState.Playing;

    private bool restartRequested;

    public event Action<GameState> OnStateChanged;
    public event Action OnTimeControlChanged;
    // Presentation may veto leaving a result whose settlement has not been saved.
    public event Func<bool> BeforeRestart;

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

        enemySpawner.EnemyEscapedWithDamage += HandleEnemyEscaped;

        castleHealth.OnHealthChanged += HandleCastleHealthChanged;
        castleHealth.OnDestroyed += HandleCastleDestroyed;
    }

    private void OnDisable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.EnemyEscapedWithDamage -= HandleEnemyEscaped;
        }

        if (castleHealth != null)
        {
            castleHealth.OnHealthChanged -= HandleCastleHealthChanged;
            castleHealth.OnDestroyed -= HandleCastleDestroyed;
        }
    }

    private void Update()
    {
        if (!enableKeyboardControls || restartRequested)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (IsFinished)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                RestartExpedition();
            return;
        }

        if (keyboard.pKey.wasPressedThisFrame)
            TogglePause();
        if (keyboard.f1Key.wasPressedThisFrame)
            SetNormalSpeed();
        else if (keyboard.f2Key.wasPressedThisFrame)
            SetDoubleSpeed();
    }

    public void SetNormalSpeed() => SetSpeed(1f);
    public void SetDoubleSpeed() => SetSpeed(2f);

    public void SetSpeed(float speed)
    {
        if (!isActiveAndEnabled || IsFinished || restartRequested ||
            (speed != 1f && speed != 2f))
            return;

        if (SelectedSpeed == speed)
            return;

        SelectedSpeed = speed;
        if (!IsPaused)
            Time.timeScale = SelectedSpeed;

        OnTimeControlChanged?.Invoke();
        Debug.Log($"Selected game speed: {SelectedSpeed:F0}x", this);
    }

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (!isActiveAndEnabled || IsFinished || restartRequested || IsPaused)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        OnTimeControlChanged?.Invoke();
        Debug.Log("Expedition paused.", this);
    }

    public void Resume()
    {
        if (!isActiveAndEnabled || IsFinished || restartRequested || !IsPaused)
            return;

        IsPaused = false;
        Time.timeScale = SelectedSpeed;
        OnTimeControlChanged?.Invoke();
        Debug.Log($"Expedition resumed at {SelectedSpeed:F0}x.", this);
    }

    // A completed wave schedule, not a UI button, authorizes victory.
    public bool TryCompleteExpedition(WaveManager completedWaves)
    {
        if (!isActiveAndEnabled || IsFinished || restartRequested ||
            completedWaves == null || castleHealth == null ||
            castleHealth.IsDestroyed || enemySpawner == null ||
            enemySpawner.ActiveCount != 0 ||
            completedWaves.CurrentState != WaveState.Finished ||
            completedWaves.TotalWaves < 1 ||
            completedWaves.CompletedWaveCount != completedWaves.TotalWaves)
            return false;

        FinishExpedition(GameState.Victory);
        return true;
    }

    public void RestartExpedition()
    {
        if (!isActiveAndEnabled || restartRequested)
            return;
        if (BeforeRestart != null)
            foreach (Func<bool> guard in BeforeRestart.GetInvocationList())
                if (!guard()) return;

        // Use this manager's owning scene, including when timeScale is zero.
        Scene scene = gameObject.scene;
        if (scene.buildIndex < 0)
        {
            Debug.LogError("Cannot restart: add the gameplay scene to the enabled Build Profiles scene list.", this);
            return;
        }

        restartRequested = true;
        try
        {
            SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single);
        }
        catch (Exception exception)
        {
            restartRequested = false;
            Debug.LogError($"Expedition restart failed: {exception.Message}", this);
        }
    }

    private void HandleEnemyEscaped(int? damage)
    {
        if (CurrentState != GameState.Playing)
            return;

        castleHealth.TakeDamage(damage ?? escapeDamage);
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

        FinishExpedition(GameState.Defeat);
    }

    private void FinishExpedition(GameState result)
    {
        if (IsFinished)
            return;

        CurrentState = result;
        IsPaused = false; // terminal freeze is distinct from a resumable pause
        enemySpawner.EndExpedition();
        Time.timeScale = 0f;

        Debug.Log(result == GameState.Victory
            ? "VICTORY! All expedition waves completed."
            : "GAME OVER! Castle destroyed.", this);

        OnStateChanged?.Invoke(CurrentState);
        OnTimeControlChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (IsFinished || IsPaused || SelectedSpeed != 1f)
            Time.timeScale = 1f;
    }
}
